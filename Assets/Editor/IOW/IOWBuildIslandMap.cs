using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandOfWar.EditorTools
{
    /// <summary>
    /// Собирает остров 5x5 по логике проекта: 4 базы в углах, 4 тактические зоны по краям,
    /// крест из 5 центральных зон и 12 ресурсных (по 4 дерева / еды / железа).
    /// Индекс зоны = row * 5 + col, как в MapManager.GetZone и GameManager.
    /// </summary>
    public static class IOWBuildIslandMap
    {
        const float Cell = 3.2f;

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

        // у каждой базы рядом по одному дереву / еде / железу; центр: еда в середине, по 2 дерева и железа
        static readonly ResourceType[,] Res =
        {
            { N, W, N, F, N },
            { F, I, W, W, I },
            { N, I, F, W, N },
            { I, W, I, F, W },
            { N, F, N, I, N },
        };

        // ------------------------------------------------------------ материалы
        static Material mBase, mResource, mTactical, mCenter, mSand, mSea, mHouse, mRoof, mTrunk, mFoliage,
            mWheat, mRock, mGold, mPillar, mMarker, mSelect;

        [MenuItem("Tools/Island of War/3. Build Island Map (Game scene)")]
        public static void Build()
        {
            var oldZones = Object.FindObjectsByType<ZoneData>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (oldZones.Length > 0)
            {
                if (!EditorUtility.DisplayDialog("Island of War",
                        "В сцене найдено зон: " + oldZones.Length + ".\nЗаменить их новым островом 5×5?\n(Тип и ресурс каждой зоны можно потом поправить в инспекторе ZoneData.)",
                        "Заменить", "Отмена"))
                    return;
                foreach (var z in oldZones)
                    if (z != null) Undo.DestroyObjectImmediate(z.gameObject);
            }

            var oldRoot = GameObject.Find("Island");
            if (oldRoot != null) Undo.DestroyObjectImmediate(oldRoot);

            CreateMaterials();

            var root = new GameObject("Island");
            Undo.RegisterCreatedObjectUndo(root, "Build Island");

            // море и песок
            Prim(PrimitiveType.Cube, "Sea", root.transform, new Vector3(0, -0.12f, 0), new Vector3(80, 0.2f, 80), mSea, true);
            float sand = Cell * 5f + 1.4f;
            Prim(PrimitiveType.Cube, "Sand", root.transform, new Vector3(0, 0.05f, 0), new Vector3(sand, 0.3f, sand), mSand, true);

            // зоны
            var zones = new List<ZoneData>();
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                    zones.Add(BuildZone(root.transform, r, c, Types[r, c], Res[r, c]));

            EnsureMapManager(zones);
            SetupCamera();
            EnsureLight();

            if (Object.FindFirstObjectByType<GameManager>() == null)
                Debug.LogWarning("[IOW] В сцене нет GameManager (нужен объект с GameManager + NetworkIdentity).");

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("[IOW] Остров собран: 25 зон. Сохраните сцену (Ctrl+S), чтобы Mirror присвоил зонам sceneId.");
        }

        // ============================================================ зона
        static ZoneData BuildZone(Transform parent, int r, int c, ZoneType type, ResourceType res)
        {
            float x = (c - 2) * Cell;
            float z = (r - 2) * Cell;

            var zoneGo = new GameObject("Zone_" + r + "_" + c);
            zoneGo.transform.SetParent(parent, false);
            zoneGo.transform.localPosition = new Vector3(x, 0f, z);

            float h;
            Material tileMat;
            switch (type)
            {
                case ZoneType.Base: h = 0.8f; tileMat = mBase; break;
                case ZoneType.Center: h = 0.6f; tileMat = mCenter; break;
                case ZoneType.Tactical: h = 0.7f; tileMat = mTactical; break;
                default: h = 0.5f; tileMat = mResource; break;
            }

            // плитка (с коллайдером - по нему кликает ZoneClicker)
            var tile = Prim(PrimitiveType.Cube, "Tile", zoneGo.transform, new Vector3(0, h / 2f, 0),
                new Vector3(Cell * 0.92f, h, Cell * 0.92f), tileMat, true);

            // рамка выделения и кольцо владельца
            var ring = Prim(PrimitiveType.Cube, "SelectionRing", zoneGo.transform, new Vector3(0, 0.03f, 0),
                new Vector3(Cell * 0.99f, 0.05f, Cell * 0.99f), mSelect, false);
            ring.SetActive(false);
            var marker = Prim(PrimitiveType.Cylinder, "OwnerMarker", zoneGo.transform, new Vector3(0, h + 0.02f, 0),
                new Vector3(Cell * 0.8f, 0.02f, Cell * 0.8f), mMarker, false);
            marker.SetActive(false);

            AddProps(zoneGo.transform, type, res, h);

            var zone = zoneGo.AddComponent<ZoneData>(); // NetworkIdentity добавится автоматически
            zone.Type = type;
            zone.Resource = res;

            var vis = zoneGo.AddComponent<ZoneVisual>();
            vis.ownerMarker = marker.GetComponent<Renderer>();
            vis.selectionRing = ring;
            return zone;
        }

        static void AddProps(Transform zone, ZoneType type, ResourceType res, float top)
        {
            float s = type == ZoneType.Center ? 0.8f : 1f;

            switch (type)
            {
                case ZoneType.Base:
                    Prim(PrimitiveType.Cube, "House", zone, new Vector3(0, top + 0.35f, 0), new Vector3(1.1f, 0.7f, 1.1f), mHouse, false);
                    var roof = Prim(PrimitiveType.Cube, "Roof", zone, new Vector3(0, top + 0.92f, 0), new Vector3(0.85f, 0.45f, 0.85f), mRoof, false);
                    roof.transform.localRotation = Quaternion.Euler(0, 45, 0);
                    return;

                case ZoneType.Tactical:
                    Prim(PrimitiveType.Cylinder, "Pillar", zone, new Vector3(0, top + 0.45f, 0), new Vector3(0.5f, 0.45f, 0.5f), mPillar, false);
                    Prim(PrimitiveType.Cube, "Cap", zone, new Vector3(0, top + 0.98f, 0), new Vector3(0.8f, 0.15f, 0.8f), mPillar, false);
                    return;

                case ZoneType.Center:
                    Prim(PrimitiveType.Cylinder, "Plate", zone, new Vector3(0, top + 0.06f, 0), new Vector3(1.9f, 0.06f, 1.9f), mGold, false);
                    break;
            }

            // ресурсные и центральные зоны: декор по типу ресурса
            switch (res)
            {
                case ResourceType.Wood:
                    Vector2[] trees = { new Vector2(-0.7f, -0.5f), new Vector2(0.6f, -0.4f), new Vector2(0f, 0.7f), new Vector2(-0.55f, 0.55f) };
                    foreach (var p in trees)
                    {
                        Prim(PrimitiveType.Cylinder, "Trunk", zone, new Vector3(p.x * s, top + 0.25f * s, p.y * s), new Vector3(0.14f, 0.25f, 0.14f) * s, mTrunk, false);
                        Prim(PrimitiveType.Sphere, "Foliage", zone, new Vector3(p.x * s, top + 0.8f * s, p.y * s), new Vector3(0.7f, 0.8f, 0.7f) * s, mFoliage, false);
                    }
                    break;

                case ResourceType.Food:
                    for (int ix = -1; ix <= 1; ix += 2)
                        for (int iz = -1; iz <= 1; iz += 2)
                            Prim(PrimitiveType.Cylinder, "Wheat", zone, new Vector3(ix * 0.5f * s, top + 0.22f * s, iz * 0.5f * s), new Vector3(0.32f, 0.22f, 0.32f) * s, mWheat, false);
                    break;

                case ResourceType.Iron:
                    var r1 = Prim(PrimitiveType.Cube, "Rock", zone, new Vector3(-0.5f * s, top + 0.25f * s, -0.3f * s), new Vector3(0.6f, 0.5f, 0.55f) * s, mRock, false);
                    r1.transform.localRotation = Quaternion.Euler(0, 20, 0);
                    var r2 = Prim(PrimitiveType.Cube, "Rock", zone, new Vector3(0.5f * s, top + 0.35f * s, 0.1f * s), new Vector3(0.5f, 0.7f, 0.5f) * s, mRock, false);
                    r2.transform.localRotation = Quaternion.Euler(0, -15, 0);
                    var r3 = Prim(PrimitiveType.Cube, "Rock", zone, new Vector3(0f, top + 0.18f * s, 0.65f * s), new Vector3(0.45f, 0.35f, 0.45f) * s, mRock, false);
                    r3.transform.localRotation = Quaternion.Euler(0, 40, 0);
                    break;
            }
        }

        // ============================================================ сцена
        static void EnsureMapManager(List<ZoneData> zones)
        {
            var mm = Object.FindFirstObjectByType<MapManager>();
            if (mm == null)
            {
                var go = new GameObject("MapManager"); // NetworkIdentity добавится через RequireComponent
                Undo.RegisterCreatedObjectUndo(go, "Create MapManager");
                mm = go.AddComponent<MapManager>();
            }
            mm.zones = zones;
            EditorUtility.SetDirty(mm);
        }

        static void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                Undo.RegisterCreatedObjectUndo(go, "Create Camera");
                cam = go.GetComponent<Camera>();
            }

            if (cam.GetComponent<RTSCamera>() == null) cam.gameObject.AddComponent<RTSCamera>();
            if (Object.FindFirstObjectByType<ZoneClicker>() == null) cam.gameObject.AddComponent<ZoneClicker>();

            // стартовая поза (в игре камера сама повернётся к базе игрока)
            cam.transform.SetPositionAndRotation(new Vector3(-6f, 14f, -12f), Quaternion.Euler(55f, 25f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.05f);
            EditorUtility.SetDirty(cam);
        }

        static void EnsureLight()
        {
            if (Object.FindFirstObjectByType<Light>() != null) return;
            var go = new GameObject("Directional Light", typeof(Light));
            var l = go.GetComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.1f;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Undo.RegisterCreatedObjectUndo(go, "Create Light");
        }

        // ============================================================ утилиты
        static void CreateMaterials()
        {
            mBase = Mat("Zone_Base", Hex("#8a5a34"));
            mResource = Mat("Zone_Resource", Hex("#2f7d3a"));
            mTactical = Mat("Zone_Tactical", Hex("#d9dde3"));
            mCenter = Mat("Zone_Center", Hex("#e2cf3a"));
            mSand = Mat("Island_Sand", Hex("#d8c38a"));
            mSea = Mat("Island_Sea", Hex("#2a6f97"));
            mHouse = Mat("Prop_House", Hex("#cbb58c"));
            mRoof = Mat("Prop_Roof", Hex("#8c3b2e"));
            mTrunk = Mat("Prop_Trunk", Hex("#6b4a2b"));
            mFoliage = Mat("Prop_Foliage", Hex("#1f6a2a"));
            mWheat = Mat("Prop_Wheat", Hex("#d6b544"));
            mRock = Mat("Prop_Rock", Hex("#59636f"));
            mGold = Mat("Prop_Gold", Hex("#f0c93a"));
            mPillar = Mat("Prop_Pillar", Hex("#aeb6bf"));
            mMarker = Mat("Owner_Marker", Color.white);
            mSelect = Mat("Selection_Ring", Hex("#ffe066"));
        }

        static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        static Material Mat(string name, Color color)
        {
            const string dir = "Assets/IOW/Materials";
            Directory.CreateDirectory(dir);
            string path = dir + "/" + name + ".mat";

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = null;
                if (GraphicsSettings.currentRenderPipeline != null)
                    shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale,
            Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }
    }
}
