using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandOfWar.EditorTools
{
    /// <summary>
    /// Собирает карту: большой остров-крест с 4 угловыми лопастями, фьордами и мостами,
    /// территории зон извилистой формы, холмы и низины, океан с волнами.
    /// Индекс зоны = row * 5 + col, как в MapManager.GetZone.
    /// </summary>
    public static class IOWBuildIslandMap
    {
        const string RootDir = "Assets/IOW";
        const string MeshDir = RootDir + "/Meshes";
        const string TexDir = RootDir + "/Textures";
        const string MatDir = RootDir + "/Materials";

        const int TerrainCells = 224;
        const int OceanCells = 280;
        const int DepthTexSize = 768;

        sealed class TerrainGrid
        {
            public int vc;
            public Vector3[] v;
            public float[] dist;   // vc*vc*SiteCount расстояний до центров зон
            public int[] s1;
            public int[] s2;
            public float[] margin;
            public float[] t;      // расстояние от берега внутрь суши
        }

        // ============================================================ точка входа
        [MenuItem("Tools/Island of War/3. Build Island Map (Game scene)")]
        public static void Build()
        {
            ZoneData[] oldZones = Object.FindObjectsByType<ZoneData>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            GameObject oldRoot = GameObject.Find("Island");
            if (oldZones.Length > 0 || oldRoot != null)
            {
                if (!EditorUtility.DisplayDialog("Island of War",
                        "В сцене уже есть остров/зоны (" + oldZones.Length + ").\nПересобрать карту с нуля?",
                        "Пересобрать", "Отмена"))
                    return;
                foreach (ZoneData z in oldZones)
                    if (z != null) Undo.DestroyObjectImmediate(z.gameObject);
                oldRoot = GameObject.Find("Island");
                if (oldRoot != null) Undo.DestroyObjectImmediate(oldRoot);
            }

            Shader litSh = Shader.Find("IOW/Stylized Lit");
            Shader oceanSh = Shader.Find("IOW/Ocean");
            Shader overlaySh = Shader.Find("IOW/Zone Overlay");
            if (litSh == null || oceanSh == null || overlaySh == null)
            {
                EditorUtility.DisplayDialog("Island of War",
                    "Не найдены шейдеры IOW (Assets/Shaders): Stylized Lit, Ocean, Zone Overlay.\nПроверьте, что файлы .shader импортированы без ошибок (Console), и запустите команду снова.",
                    "OK");
                return;
            }

            EnsureDir(MeshDir); EnsureDir(TexDir); EnsureDir(MatDir);
            EditorUtility.DisplayProgressBar("Island of War", "Расчёт формы острова...", 0.05f);
            try
            {
                IOWIslandShape.Init();

                Light sun = EnsureLight();
                Vector3 lightDir = sun.transform.forward;
                Color haze = new Color(0.66f, 0.84f, 0.91f, 1f);

                EditorUtility.DisplayProgressBar("Island of War", "Текстуры...", 0.15f);
                Texture2D noiseTex = BakeNoiseTexture();
                Texture2D depthTex = BakeDepthTexture();

                Material matLit = MakeMat("Island_Lit", litSh);
                matLit.SetTexture("_Detail", noiseTex);
                matLit.SetFloat("_DetailScale", 3.2f);
                matLit.SetFloat("_DetailStrength", 0.3f);
                matLit.SetVector("_LightDir", lightDir);
                matLit.SetColor("_LightColor", new Color(1f, 0.95f, 0.86f, 1f));
                matLit.SetColor("_Ambient", new Color(0.46f, 0.54f, 0.64f, 1f));
                EditorUtility.SetDirty(matLit);

                Material matOcean = MakeMat("Island_Ocean", oceanSh);
                matOcean.SetTexture("_DepthTex", depthTex);
                matOcean.SetTexture("_Noise", noiseTex);
                matOcean.SetFloat("_MapExtent", IOWIslandShape.MapHalf);
                matOcean.SetFloat("_HazeStart", 160f);
                matOcean.SetFloat("_HazeEnd", 520f);
                matOcean.SetVector("_LightDir", lightDir);
                matOcean.SetColor("_ShallowColor", new Color(0.25f, 0.78f, 0.78f, 1f));
                matOcean.SetColor("_DeepColor", new Color(0.05f, 0.28f, 0.5f, 1f));
                matOcean.SetColor("_FoamColor", Color.white);
                matOcean.SetColor("_HazeColor", haze);
                EditorUtility.SetDirty(matOcean);

                Material matOwner = MakeMat("Island_Owner", overlaySh);
                matOwner.SetColor("_Color", Color.white);
                matOwner.SetFloat("_Strength", 1f);
                Material matSelect = MakeMat("Island_Select", overlaySh);
                matSelect.SetColor("_Color", new Color(1f, 0.88f, 0.3f, 1f));
                matSelect.SetFloat("_Strength", 1f);
                EditorUtility.SetDirty(matOwner);
                EditorUtility.SetDirty(matSelect);

                GameObject root = new GameObject("Island");
                Undo.RegisterCreatedObjectUndo(root, "Build Island");

                // ---- рельеф
                EditorUtility.DisplayProgressBar("Island of War", "Рельеф и территории...", 0.3f);
                TerrainGrid grid;
                Mesh terrain = BuildTerrainMesh(out grid);
                MakeMeshObject("Terrain", root.transform, SaveMesh(terrain, "IslandTerrain"), matLit);

                // ---- территории (подсветка владельца / выделения / коллайдер)
                EditorUtility.DisplayProgressBar("Island of War", "Границы зон...", 0.5f);
                Vector3[] anchors = new Vector3[25];
                for (int i = 0; i < 25; i++) anchors[i] = IOWIslandShape.ZoneAnchor(i);
                Mesh[] ownerMeshes = new Mesh[25];
                Mesh[] selectMeshes = new Mesh[25];
                BuildOverlays(grid, anchors, ownerMeshes, selectMeshes);

                // ---- океан и декор
                EditorUtility.DisplayProgressBar("Island of War", "Океан и декор...", 0.65f);
                MakeMeshObject("Ocean", root.transform, SaveMesh(BuildOceanMesh(), "OceanSurface"), matOcean);
                MakeMeshObject("Decor", root.transform, SaveMesh(IOWIslandProps.BuildDecorMesh(), "DecorProps"), matLit);

                // ---- зоны
                List<ZoneData> zones = new List<ZoneData>();
                for (int r = 0; r < 5; r++)
                {
                    for (int c = 0; c < 5; c++)
                    {
                        EditorUtility.DisplayProgressBar("Island of War", "Зона " + (r * 5 + c + 1) + " / 25...", 0.7f + 0.25f * ((r * 5 + c) / 25f));
                        zones.Add(BuildZone(root.transform, r, c, anchors, ownerMeshes, selectMeshes, matLit, matOwner, matSelect));
                    }
                }

                EnsureMapManager(zones);
                SetupCamera(haze);

                if (Object.FindFirstObjectByType<GameManager>() == null)
                    Debug.LogWarning("[IOW] В сцене нет GameManager (нужен объект с GameManager + NetworkIdentity).");

                AssetDatabase.SaveAssets();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
                Selection.activeGameObject = root;
                Debug.Log("[IOW] Карта собрана: остров-крест с лопастями и мостами, 25 зон. Сохраните сцену (Ctrl+S). Не двигайте объект Island.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // ============================================================ зона
        static ZoneData BuildZone(Transform parent, int r, int c, Vector3[] anchors, Mesh[] ownerMeshes, Mesh[] selectMeshes,
            Material matLit, Material matOwner, Material matSelect)
        {
            ZoneType type = IOWIslandShape.Types[r, c];
            ResourceType res = IOWIslandShape.Res[r, c];
            int idx = r * 5 + c;
            Vector3 anchor = anchors[idx];

            GameObject zoneGo = new GameObject("Zone_" + r + "_" + c);
            zoneGo.transform.SetParent(parent, false);
            zoneGo.transform.localPosition = anchor;

            Mesh props, ownerMesh, selectMesh, colliderMesh;
            if (IOWIslandShape.HasSite(idx))
            {
                props = SaveMesh(IOWIslandProps.BuildLandZoneMesh(idx, anchor), "Zone_" + r + "_" + c);
                ownerMesh = SaveMesh(ownerMeshes[idx], "ZoneOwner_" + r + "_" + c);
                selectMesh = SaveMesh(selectMeshes[idx], "ZoneSelect_" + r + "_" + c);
                colliderMesh = ownerMesh;
            }
            else
            {
                int bi = IOWIslandShape.BridgeIndexOfZone(idx);
                props = SaveMesh(IOWIslandProps.BuildBridgeMesh(bi, anchor), "Zone_" + r + "_" + c);
                ownerMesh = SaveMesh(IOWIslandProps.BuildBridgeOverlay(bi, anchor, false), "ZoneOwner_" + r + "_" + c);
                selectMesh = SaveMesh(IOWIslandProps.BuildBridgeOverlay(bi, anchor, true), "ZoneSelect_" + r + "_" + c);
                colliderMesh = props;
            }

            // модели на территории
            GameObject propsGo = MakeMeshObject("Props", zoneGo.transform, props, matLit);

            // коллайдер территории: по нему кликает ZoneClicker
            GameObject region = new GameObject("Region");
            region.transform.SetParent(zoneGo.transform, false);
            MeshCollider mc = region.AddComponent<MeshCollider>();
            mc.sharedMesh = colliderMesh;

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
        static Mesh BuildTerrainMesh(out TerrainGrid g)
        {
            int n = TerrainCells;
            int vc = n + 1;
            float half = IOWIslandShape.TerrainHalf;
            float step = 2f * half / n;
            int sc = IOWIslandShape.SiteCount;

            g = new TerrainGrid();
            g.vc = vc;
            g.v = new Vector3[vc * vc];
            g.dist = new float[vc * vc * sc];
            g.s1 = new int[vc * vc];
            g.s2 = new int[vc * vc];
            g.margin = new float[vc * vc];
            g.t = new float[vc * vc];

            for (int j = 0; j < vc; j++)
            {
                for (int i = 0; i < vc; i++)
                {
                    int k = j * vc + i;
                    float x = -half + i * step, z = -half + j * step;
                    float t, m; int s1, s2;
                    float h = IOWIslandShape.Eval(x, z, g.dist, k * sc, out t, out s1, out s2, out m);
                    g.v[k] = new Vector3(x, h, z);
                    g.s1[k] = s1; g.s2[k] = s2; g.margin[k] = m; g.t[k] = t;
                }
            }

            int[] tris = new int[n * n * 6];
            int ti = 0;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a = j * vc + i, b = (j + 1) * vc + i, c = (j + 1) * vc + i + 1, d = j * vc + i + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            Mesh m2 = new Mesh();
            m2.name = "IslandTerrain";
            m2.indexFormat = IndexFormat.UInt32;
            m2.vertices = g.v;
            m2.triangles = tris;
            m2.RecalculateNormals();

            Vector3[] nr = m2.normals;
            Color[] colors = new Color[g.v.Length];
            for (int k = 0; k < g.v.Length; k++)
            {
                float x = g.v[k].x, z = g.v[k].z;
                colors[k] = TerrainColor(x, z, g.v[k].y, 1f - nr[k].y, g.t[k], g.s1[k], g.s2[k], g.margin[k]);
            }
            m2.colors = colors;
            m2.RecalculateBounds();
            return m2;
        }

        static Color ZoneTint(int zone)
        {
            ZoneType t = IOWIslandShape.Types[zone / 5, zone % 5];
            if (t == ZoneType.Base) return IOWIslandProps.Col("#9a7b50");
            if (t == ZoneType.Center)
            {
                ResourceType cr = IOWIslandShape.Res[zone / 5, zone % 5];
                if (cr == ResourceType.Iron) return IOWIslandProps.Col("#6c7782");
                if (cr == ResourceType.Wood) return IOWIslandProps.Col("#2c6a31");
                return IOWIslandProps.Col("#d9bb4a");
            }
            ResourceType r = IOWIslandShape.Res[zone / 5, zone % 5];
            if (r == ResourceType.Wood) return IOWIslandProps.Col("#3f8238");
            if (r == ResourceType.Food) return IOWIslandProps.Col("#bdb64a");
            if (r == ResourceType.Iron) return IOWIslandProps.Col("#7f8c78");
            return IOWIslandProps.Col("#5a9a40");
        }

        static Color TerrainColor(float x, float z, float h, float slope, float t, int s1, int s2, float margin)
        {
            float n1 = Mathf.PerlinNoise(x * 0.12f + 50f, z * 0.12f + 50f);
            float n2 = Mathf.PerlinNoise(x * 0.9f + 5f, z * 0.9f + 5f);

            if (h < 0f)
            {
                Color wet = IOWIslandProps.Col("#c9b47c"), deepC = IOWIslandProps.Col("#4f8b92");
                return Color.Lerp(wet, deepC, Mathf.Clamp01(-h / 2.2f));
            }

            Color sandL = IOWIslandProps.Col("#ecdba6"), sandW = IOWIslandProps.Col("#cdb67b");
            Color g1 = IOWIslandProps.Col("#68ad46"), g2 = IOWIslandProps.Col("#4c8c3a"), hi = IOWIslandProps.Col("#8db853");
            Color rock = IOWIslandProps.Col("#8b857b"), rockD = IOWIslandProps.Col("#6f6a62");
            Color dirt = IOWIslandProps.Col("#917349"), trail = IOWIslandProps.Col("#a58b5e");

            Color grass = Color.Lerp(g1, g2, n1);
            grass = Color.Lerp(grass, hi, IOWIslandShape.Smooth(2.6f, 4.2f, h) * 0.7f);

            float beach = (1f - IOWIslandShape.Smooth(2f, 6.5f, t)) * (1f - IOWIslandShape.Smooth(0.5f, 1.2f, h));
            Color sand = Color.Lerp(sandW, sandL, IOWIslandShape.Smooth(0f, 0.3f, h));
            Color col = Color.Lerp(grass, sand, beach);

            // оттенок территории (плавно через границу)
            float b = 0.5f - 0.5f * IOWIslandShape.Smooth(0f, 3f, margin);
            Color tint = Color.Lerp(ZoneTint(IOWIslandShape.SiteZone[s1]), ZoneTint(IOWIslandShape.SiteZone[s2]), b);
            float rockW = IOWIslandShape.Smooth(0.08f, 0.24f, slope);
            col = Color.Lerp(col, tint, 0.6f * (1f - beach) * (1f - rockW));

            col = Color.Lerp(col, Color.Lerp(rock, rockD, n2), rockW);

            // утоптанная земля вокруг башни базы, золотая площадка в центре
            for (int i = 0; i < IOWIslandShape.SiteCount; i++)
            {
                int zi = IOWIslandShape.SiteZone[i];
                if (IOWIslandShape.Types[zi / 5, zi % 5] != ZoneType.Base) continue;
                Vector2 sp = IOWIslandShape.SitePos[i];
                float d = Mathf.Sqrt((x - sp.x) * (x - sp.x) + (z - sp.y) * (z - sp.y));
                if (d < 9f) col = Color.Lerp(col, dirt, (1f - IOWIslandShape.Smooth(4.5f, 9f, d)) * 0.85f);
            }
            float dc = Mathf.Sqrt(x * x + z * z);
            if (dc < 9f) col = Color.Lerp(col, IOWIslandProps.Col("#cdb04a"), (1f - IOWIslandShape.Smooth(6f, 9f, dc)) * 0.6f);
            if (dc < 4.6f) col = Color.Lerp(col, IOWIslandProps.Col("#c9c2ac"), 1f - IOWIslandShape.Smooth(3.2f, 4.6f, dc));

            // тропа вдоль границы территорий
            float trailW = (1f - IOWIslandShape.Smooth(0f, 0.7f, margin)) * IOWIslandShape.Smooth(1.5f, 4f, t);
            col = Color.Lerp(col, trail, trailW * 0.8f);

            return IOWIslandProps.Mul(col, 0.94f + 0.12f * n2);
        }

        // ============================================================ территории зон
        static float Smooth(float a, float b, float x) { return IOWIslandShape.Smooth(a, b, x); }

        static void BuildOverlays(TerrainGrid g, Vector3[] anchors, Mesh[] ownerMeshes, Mesh[] selectMeshes)
        {
            int n = g.vc - 1;
            int vc = g.vc;
            int sc = IOWIslandShape.SiteCount;

            List<int>[] tris = new List<int>[sc];
            for (int i = 0; i < sc; i++) tris[i] = new List<int>();

            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a = j * vc + i, b = (j + 1) * vc + i, c = (j + 1) * vc + i + 1, d = j * vc + i + 1;
                    AddTriToSite(g, tris, a, b, c);
                    AddTriToSite(g, tris, a, c, d);
                }
            }

            for (int s = 0; s < sc; s++)
            {
                int zone = IOWIslandShape.SiteZone[s];
                ownerMeshes[zone] = BuildOverlayMesh(g, tris[s], s, anchors[zone], false, "ZoneOwner");
                selectMeshes[zone] = BuildOverlayMesh(g, tris[s], s, anchors[zone], true, "ZoneSelect");
            }
        }

        static void AddTriToSite(TerrainGrid g, List<int>[] tris, int a, int b, int c)
        {
            float avgT = (g.t[a] + g.t[b] + g.t[c]) / 3f;
            if (avgT < 0.3f) return;

            int sa = g.s1[a], sb = g.s1[b], sc2 = g.s1[c];
            int site = sa;
            if (sb == sc2) site = sb;       // большинство вершин решает
            else if (sa == sb || sa == sc2) site = sa;

            tris[site].Add(a); tris[site].Add(b); tris[site].Add(c);
        }

        static Mesh BuildOverlayMesh(TerrainGrid g, List<int> idx, int site, Vector3 anchor, bool select, string name)
        {
            int sc = IOWIslandShape.SiteCount;
            int count = idx.Count;
            Vector3[] verts = new Vector3[count];
            Color[] cols = new Color[count];
            int[] tri = new int[count];

            for (int i = 0; i < count; i++)
            {
                int k = idx[i];
                verts[i] = g.v[k] + Vector3.up * 0.08f - anchor;
                tri[i] = i;

                float own = g.dist[k * sc + site];
                float other = float.MaxValue;
                for (int q = 0; q < sc; q++)
                {
                    if (q == site) continue;
                    float dq = g.dist[k * sc + q];
                    if (dq < other) other = dq;
                }
                float m = (other - own) * 0.5f;

                float a;
                if (select) a = 0.05f + 0.95f * (1f - Smooth(0f, 1.4f, m));
                else a = 0.14f + 0.58f * (1f - Smooth(0f, 2.4f, m));
                a *= Smooth(-0.5f, 1.2f, g.t[k]); // не светим на воде

                cols[i] = new Color(1f, 1f, 1f, a);
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.triangles = tri;
            mesh.RecalculateBounds();
            return mesh;
        }

        // ============================================================ океан
        static Mesh BuildOceanMesh()
        {
            int n = OceanCells;
            int vc = n + 1;
            float big = 600f;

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
                    float h = IOWIslandShape.SeaFast(x, z);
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
            sun.shadows = LightShadows.None;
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

            // лимиты камеры под большую карту
            SerializedObject so = new SerializedObject(rts);
            SerializedProperty p;
            p = so.FindProperty("minZoom"); if (p != null) p.floatValue = 10f;
            p = so.FindProperty("maxZoom"); if (p != null) p.floatValue = 70f;
            p = so.FindProperty("panExtents"); if (p != null) p.vector2Value = new Vector2(64f, 64f);
            p = so.FindProperty("zoomSpeed"); if (p != null) p.floatValue = 8f;
            p = so.FindProperty("panSpeed"); if (p != null) p.floatValue = 2.4f;
            so.ApplyModifiedProperties();

            cam.transform.SetPositionAndRotation(new Vector3(-20f, 38f, -48f), Quaternion.Euler(52f, 20f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = haze;
            cam.farClipPlane = 1500f;
            EditorUtility.SetDirty(cam);
        }
    }
}
