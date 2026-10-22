using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandOfWar.EditorTools
{
    /// <summary>
    /// Собирает остров: рельеф с холмом, круглый берег, океан с волнами и пеной,
    /// 25 зон 5x5 с моделями (ёлки, пальмы, камни, дома, башни, пшеница, кристаллы).
    /// Индекс зоны = row * 5 + col, как в MapManager.GetZone.
    /// </summary>
    public static class IOWBuildIslandMap
    {
        const string RootDir = "Assets/IOW";
        const string MeshDir = RootDir + "/Meshes";
        const string TexDir = RootDir + "/Textures";
        const string MatDir = RootDir + "/Materials";

        const int TerrainCells = 160;
        const int OceanCells = 160;
        const int DepthTexSize = 512;

        const ZoneType B = ZoneType.Base;
        const ZoneType R = ZoneType.Resource;
        const ZoneType T = ZoneType.Tactical;
        const ZoneType C = ZoneType.Center;

        static readonly ZoneType[,] Types =
        {
            { B, R, T, R, B },
            { R, R, C, R, R },
            { T, C, C, C, T },
            { R, R, C, R, R },
            { B, R, T, R, B },
        };

        const ResourceType N = ResourceType.None;
        const ResourceType W = ResourceType.Wood;
        const ResourceType F = ResourceType.Food;
        const ResourceType I = ResourceType.Iron;

        static readonly ResourceType[,] Res =
        {
            { N, W, N, F, N },
            { F, I, W, W, I },
            { N, I, F, W, N },
            { I, W, I, F, W },
            { N, F, N, I, N },
        };

        // ============================================================ точка входа
        [MenuItem("Tools/Island of War/3. Build Island Map (Game scene)")]
        public static void Build()
        {
            ZoneData[] oldZones = Object.FindObjectsByType<ZoneData>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            GameObject oldRoot = GameObject.Find("Island");
            if (oldZones.Length > 0 || oldRoot != null)
            {
                if (!EditorUtility.DisplayDialog("Island of War",
                        "В сцене уже есть остров/зоны (" + oldZones.Length + ").\nПересобрать остров с нуля?\n(Тип и ресурс зон берутся из таблицы в билдере.)",
                        "Пересобрать", "Отмена"))
                    return;
                foreach (ZoneData z in oldZones)
                    if (z != null) Undo.DestroyObjectImmediate(z.gameObject);
                oldRoot = GameObject.Find("Island");
                if (oldRoot != null) Undo.DestroyObjectImmediate(oldRoot);
            }

            Shader litSh = Shader.Find("IOW/Stylized Lit");
            Shader oceanSh = Shader.Find("IOW/Ocean");
            Shader unlitSh = Shader.Find("IOW/Unlit Color");
            if (litSh == null || oceanSh == null || unlitSh == null)
            {
                EditorUtility.DisplayDialog("Island of War",
                    "Не найдены шейдеры IOW (Assets/Shaders). Проверьте, что файлы .shader импортированы без ошибок (Console), и запустите команду снова.",
                    "OK");
                return;
            }

            EnsureDir(MeshDir); EnsureDir(TexDir); EnsureDir(MatDir);
            IOWIslandShape.Init();

            Light sun = EnsureLight();
            Vector3 lightDir = sun.transform.forward;

            Texture2D noiseTex = BakeNoiseTexture();
            Texture2D depthTex = BakeDepthTexture();

            Color haze = new Color(0.66f, 0.84f, 0.91f, 1f);

            Material matLit = MakeMat("Island_Lit", litSh);
            matLit.SetTexture("_Detail", noiseTex);
            matLit.SetFloat("_DetailScale", 2.6f);
            matLit.SetFloat("_DetailStrength", 0.3f);
            matLit.SetVector("_LightDir", lightDir);
            matLit.SetColor("_LightColor", new Color(1f, 0.95f, 0.86f, 1f));
            matLit.SetColor("_Ambient", new Color(0.46f, 0.54f, 0.64f, 1f));
            EditorUtility.SetDirty(matLit);

            Material matOcean = MakeMat("Island_Ocean", oceanSh);
            matOcean.SetTexture("_DepthTex", depthTex);
            matOcean.SetTexture("_Noise", noiseTex);
            matOcean.SetFloat("_MapExtent", IOWIslandShape.MapHalf);
            matOcean.SetVector("_LightDir", lightDir);
            matOcean.SetColor("_ShallowColor", new Color(0.25f, 0.78f, 0.78f, 1f));
            matOcean.SetColor("_DeepColor", new Color(0.05f, 0.28f, 0.5f, 1f));
            matOcean.SetColor("_FoamColor", Color.white);
            matOcean.SetColor("_HazeColor", haze);
            EditorUtility.SetDirty(matOcean);

            Material matOwner = MakeMat("Island_Owner", unlitSh);
            matOwner.SetColor("_Color", Color.white);
            Material matSelect = MakeMat("Island_Select", unlitSh);
            matSelect.SetColor("_Color", new Color(1f, 0.88f, 0.3f, 1f));
            EditorUtility.SetDirty(matOwner);
            EditorUtility.SetDirty(matSelect);

            GameObject root = new GameObject("Island");
            Undo.RegisterCreatedObjectUndo(root, "Build Island");

            MakeMeshObject("Terrain", root.transform, SaveMesh(BuildTerrainMesh(), "IslandTerrain"), matLit);
            MakeMeshObject("Ocean", root.transform, SaveMesh(BuildOceanMesh(), "OceanSurface"), matOcean);
            MakeMeshObject("Decor", root.transform, SaveMesh(IOWIslandProps.BuildDecorMesh(), "DecorProps"), matLit);

            float half = IOWIslandShape.TileSize * 0.5f;
            Mesh ownerMesh = SaveMesh(IOWIslandProps.BuildFrame("OwnerFrame", half - 0.12f, half - 0.30f, 0.045f), "OwnerFrame");
            Mesh selectMesh = SaveMesh(IOWIslandProps.BuildFrame("SelectFrame", half + 0.16f, half - 0.04f, 0.07f), "SelectFrame");

            List<ZoneData> zones = new List<ZoneData>();
            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    zones.Add(BuildZone(root.transform, r, c, matLit, matOwner, matSelect, ownerMesh, selectMesh));
                }
            }

            EnsureMapManager(zones);
            SetupCamera(haze);

            if (Object.FindFirstObjectByType<GameManager>() == null)
                Debug.LogWarning("[IOW] В сцене нет GameManager (нужен объект с GameManager + NetworkIdentity).");

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("[IOW] Остров собран: рельеф, океан, 25 зон. Сохраните сцену (Ctrl+S). Не двигайте объект Island (карта глубины океана привязана к началу координат).");
        }

        // ============================================================ зона
        static ZoneData BuildZone(Transform parent, int r, int c, Material matLit, Material matOwner, Material matSelect,
            Mesh ownerMesh, Mesh selectMesh)
        {
            ZoneType type = Types[r, c];
            ResourceType res = Res[r, c];
            int idx = r * 5 + c;

            GameObject zoneGo = new GameObject("Zone_" + r + "_" + c);
            zoneGo.transform.SetParent(parent, false);
            zoneGo.transform.localPosition = IOWIslandShape.ZoneCenter(r, c);

            // плитка + всё, что на ней стоит (один меш, один draw call)
            GameObject tile = new GameObject("Tile");
            tile.transform.SetParent(zoneGo.transform, false);
            Mesh mesh = SaveMesh(IOWIslandProps.BuildZoneMesh(type, res, idx), "Zone_" + r + "_" + c);
            tile.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = tile.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matLit;
            SetupRenderer(mr);

            // коллайдер по плитке (чуть выше, чтобы попадать по основанию деревьев)
            BoxCollider col = tile.AddComponent<BoxCollider>();
            float s = IOWIslandShape.TileSize;
            col.center = new Vector3(0f, -0.325f, 0f);
            col.size = new Vector3(s, 1.35f, s);

            GameObject owner = MakeMeshObject("OwnerMarker", zoneGo.transform, ownerMesh, matOwner);
            owner.SetActive(false);
            GameObject ring = MakeMeshObject("SelectionRing", zoneGo.transform, selectMesh, matSelect);
            ring.SetActive(false);

            if (zoneGo.GetComponent<Mirror.NetworkIdentity>() == null)
                zoneGo.AddComponent<Mirror.NetworkIdentity>();
            ZoneData zone = zoneGo.AddComponent<ZoneData>();
            zone.Type = type;
            zone.Resource = res;

            ZoneVisual vis = zoneGo.AddComponent<ZoneVisual>();
            vis.ownerMarker = owner.GetComponent<Renderer>();
            vis.selectionRing = ring;
            return zone;
        }

        // ============================================================ рельеф
        static Mesh BuildTerrainMesh()
        {
            int n = TerrainCells;
            int vc = n + 1;
            float half = IOWIslandShape.TerrainHalf;
            float step = 2f * half / n;

            Vector3[] v = new Vector3[vc * vc];
            float[] ws = new float[vc * vc];
            for (int j = 0; j < vc; j++)
            {
                for (int i = 0; i < vc; i++)
                {
                    float x = -half + i * step, z = -half + j * step;
                    float w;
                    float h = IOWIslandShape.Final(x, z, out w);
                    v[j * vc + i] = new Vector3(x, h, z);
                    ws[j * vc + i] = w;
                }
            }

            int[] tris = new int[n * n * 6];
            int t = 0;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a = j * vc + i, b = (j + 1) * vc + i, c = (j + 1) * vc + i + 1, d = j * vc + i + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                }
            }

            Mesh m = new Mesh();
            m.name = "IslandTerrain";
            m.indexFormat = IndexFormat.UInt32;
            m.vertices = v;
            m.triangles = tris;
            m.RecalculateNormals();

            Vector3[] nr = m.normals;
            Color[] colors = new Color[v.Length];
            for (int k = 0; k < v.Length; k++)
            {
                float x = v[k].x, z = v[k].z;
                float rr = Mathf.Sqrt(x * x + z * z);
                float th = Mathf.Atan2(z, x);
                float tt = rr / IOWIslandShape.CoastRadius(th);
                colors[k] = TerrainColor(x, z, v[k].y, 1f - nr[k].y, ws[k], tt, IOWIslandShape.Cliff(th));
            }
            m.colors = colors;
            m.RecalculateBounds();
            return m;
        }

        static Color TerrainColor(float x, float z, float h, float slope, float wsum, float t, float cliff)
        {
            float n1 = Mathf.PerlinNoise(x * 0.35f + 50f, z * 0.35f + 50f);
            float n2 = Mathf.PerlinNoise(x * 1.3f + 5f, z * 1.3f + 5f);

            if (h < 0f)
            {
                Color wet = IOWIslandProps.Col("#c9b47c"), deepC = IOWIslandProps.Col("#4f8b92");
                return Color.Lerp(wet, deepC, Mathf.Clamp01(-h / 2.2f));
            }

            Color sandL = IOWIslandProps.Col("#ecdba6"), sandW = IOWIslandProps.Col("#cdb67b");
            Color g1 = IOWIslandProps.Col("#68ad46"), g2 = IOWIslandProps.Col("#4c8c3a"), hi = IOWIslandProps.Col("#8db853");
            Color rock = IOWIslandProps.Col("#8b857b"), rockD = IOWIslandProps.Col("#6f6a62");
            Color dirt = IOWIslandProps.Col("#917349");

            Color grass = Color.Lerp(g1, g2, n1);
            grass = Color.Lerp(grass, hi, IOWIslandShape.Smooth(2.2f, 3.4f, h) * 0.8f);

            float beach = 1f - IOWIslandShape.Smooth(0.32f, 0.7f, h);
            Color sand = Color.Lerp(sandW, sandL, IOWIslandShape.Smooth(0f, 0.3f, h));
            Color col = Color.Lerp(grass, sand, beach);

            float rockW = IOWIslandShape.Smooth(0.08f, 0.22f, slope);
            rockW = Mathf.Max(rockW, cliff * IOWIslandShape.Smooth(0.78f, 0.9f, t) * IOWIslandShape.Smooth(0.2f, 0.5f, h));
            col = Color.Lerp(col, Color.Lerp(rock, rockD, n2), rockW);

            // тропинки между зонами
            col = Color.Lerp(col, dirt, Mathf.Clamp01(wsum) * (1f - beach) * 0.9f);
            return IOWIslandProps.Mul(col, 0.94f + 0.12f * n2);
        }

        // ============================================================ океан
        static Mesh BuildOceanMesh()
        {
            int n = OceanCells;
            int vc = n + 1;
            float big = 700f;

            Vector3[] v = new Vector3[vc * vc];
            for (int j = 0; j < vc; j++)
            {
                for (int i = 0; i < vc; i++)
                {
                    float u = (i / (float)n) * 2f - 1f;
                    float w = (j / (float)n) * 2f - 1f;
                    float x = big * Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 3f);
                    float z = big * Mathf.Sign(w) * Mathf.Pow(Mathf.Abs(w), 3f);
                    v[j * vc + i] = new Vector3(x, 0f, z);
                }
            }

            int[] tris = new int[n * n * 6];
            int t = 0;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a = j * vc + i, b = (j + 1) * vc + i, c = (j + 1) * vc + i + 1, d = j * vc + i + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                }
            }

            Mesh m = new Mesh();
            m.name = "OceanSurface";
            m.indexFormat = IndexFormat.UInt32;
            m.vertices = v;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        // ============================================================ текстуры
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        static int Wrap(int v, int period) { return ((v % period) + period) % period; }

        // бесшовный value-noise
        static float VNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = Wrap(x0, period), xb = Wrap(x0 + 1, period);
            int ya = Wrap(y0, period), yb = Wrap(y0 + 1, period);
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static Texture2D BakeNoiseTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int[] periods = { 4, 8, 16, 32 };
            float[] amps = { 0.5f, 0.25f, 0.125f, 0.0625f };
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = 0f;
                    for (int o = 0; o < 4; o++) n += amps[o] * VNoise(u * periods[o], v * periods[o], periods[o], 11 + o * 7);
                    float val = Mathf.Clamp01((n / 0.9375f - 0.5f) * 1.7f + 0.5f);
                    px[y * size + x] = new Color(val, val, val, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return SavePng(tex, TexDir + "/iow_noise.png", true, true);
        }

        static Texture2D BakeDepthTexture()
        {
            int size = DepthTexSize;
            float ext = IOWIslandShape.MapHalf;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            for (int py = 0; py < size; py++)
            {
                for (int pxi = 0; pxi < size; pxi++)
                {
                    float x = ((pxi + 0.5f) / size) * 2f * ext - ext;
                    float z = ((py + 0.5f) / size) * 2f * ext - ext;
                    float w;
                    float h = IOWIslandShape.Final(x, z, out w);
                    float d = Mathf.Clamp01(-h / IOWIslandShape.DepthMax);
                    px[py * size + pxi] = new Color(d, d, d, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return SavePng(tex, TexDir + "/iow_ocean_depth.png", false, false);
        }

        static Texture2D SavePng(Texture2D tex, string path, bool repeat, bool mips)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = false;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = mips;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaSource = TextureImporterAlphaSource.None;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ============================================================ утилиты
        static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        static Material MakeMat(string name, Shader sh)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = sh;
            }
            return m;
        }

        /// <summary>Сохраняет меш как ассет (перезаписывает существующий, сохраняя GUID).</summary>
        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = MeshDir + "/" + name + ".asset";
            mesh.name = name;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void SetupRenderer(MeshRenderer mr)
        {
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static GameObject MakeMeshObject(string name, Transform parent, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            SetupRenderer(mr);
            return go;
        }

        static Light EnsureLight()
        {
            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (sun == null)
            {
                GameObject go = new GameObject("Directional Light", typeof(Light));
                sun = go.GetComponent<Light>();
                sun.type = LightType.Directional;
                Undo.RegisterCreatedObjectUndo(go, "Create Light");
            }
            sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            sun.shadows = LightShadows.None; // тени не используются - остров дешёвый по GPU
            sun.color = new Color(1f, 0.95f, 0.86f, 1f);
            EditorUtility.SetDirty(sun);
            return sun;
        }

        static void EnsureMapManager(List<ZoneData> zones)
        {
            MapManager mm = Object.FindFirstObjectByType<MapManager>();
            if (mm == null)
            {
                GameObject go = new GameObject("MapManager");
                Undo.RegisterCreatedObjectUndo(go, "Create MapManager");
                go.AddComponent<Mirror.NetworkIdentity>();
                mm = go.AddComponent<MapManager>();
            }
            else if (mm.GetComponent<Mirror.NetworkIdentity>() == null)
            {
                mm.gameObject.AddComponent<Mirror.NetworkIdentity>();
            }
            mm.zones = zones;
            EditorUtility.SetDirty(mm);
        }

        static void SetupCamera(Color haze)
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                Undo.RegisterCreatedObjectUndo(go, "Create Camera");
                cam = go.GetComponent<Camera>();
            }

            RTSCamera rts = cam.GetComponent<RTSCamera>();
            if (rts == null) rts = cam.gameObject.AddComponent<RTSCamera>();
            if (Object.FindFirstObjectByType<ZoneClicker>() == null) cam.gameObject.AddComponent<ZoneClicker>();

            // лимиты камеры под остров побольше
            SerializedObject so = new SerializedObject(rts);
            SerializedProperty p;
            p = so.FindProperty("minZoom"); if (p != null) p.floatValue = 8f;
            p = so.FindProperty("maxZoom"); if (p != null) p.floatValue = 34f;
            p = so.FindProperty("panExtents"); if (p != null) p.vector2Value = new Vector2(24f, 24f);
            so.ApplyModifiedProperties();

            cam.transform.SetPositionAndRotation(new Vector3(-9f, 20f, -24f), Quaternion.Euler(52f, 20f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = haze;
            cam.farClipPlane = 1500f;
            EditorUtility.SetDirty(cam);
        }
    }
}
