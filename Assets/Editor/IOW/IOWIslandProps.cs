using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace IslandOfWar.EditorTools
{
    /// <summary>Модели и расстановка: башни баз, леса, поля, руда, центр, мосты, береговой декор.</summary>
    public static class IOWIslandProps
    {
        // ============================================================ цвета и случайные
        public static Color Col(string hex)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            return PlayerSettings.colorSpace == ColorSpace.Linear ? c.linear : c;
        }

        public static Color Mul(Color c, float k)
        {
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
        }

        static float Rnd(System.Random r) { return (float)r.NextDouble(); }
        static float Rnd(System.Random r, float a, float b) { return a + (b - a) * (float)r.NextDouble(); }

        static Vector3 OnGround(float x, float z, float sink)
        {
            return new Vector3(x, IOWIslandShape.HeightAt(x, z) - sink, z);
        }

        // ============================================================ модели
        static void AddConifer(IOWMeshBuilder mb, Vector3 p, float s, System.Random rng, float dark = 1f)
        {
            float yaw = Rnd(rng) * 360f;
            float tint = (0.9f + 0.2f * Rnd(rng)) * dark;
            Color trunkB = Col("#4b3322"), trunkT = Col("#6b4a2e");
            Color leafB = Mul(Col("#2a6130"), tint), leafT = Mul(Col("#5cab4c"), tint);

            mb.Cylinder(p - Vector3.up * 0.1f * s, 0.11f * s, 0.08f * s, 0.65f * s, 6, yaw, trunkB, trunkT, false, false);

            float[] rad = { 0.78f, 0.6f, 0.42f };
            float[] hgt = { 0.95f, 0.85f, 0.75f };
            float y = 0.32f * s;
            for (int k = 0; k < 3; k++)
            {
                Color baseC = Color.Lerp(leafB, leafT, 0.1f + 0.25f * k);
                mb.Cone(p + Vector3.up * y, rad[k] * s, hgt[k] * s, 7, yaw + k * 20f, baseC, leafT, k == 0);
                y += hgt[k] * 0.5f * s;
            }
        }

        static void AddPalm(IOWMeshBuilder mb, Vector3 p, float s, System.Random rng)
        {
            float lean = Rnd(rng) * Mathf.PI * 2f;
            Vector3 leanDir = new Vector3(Mathf.Cos(lean), 0f, Mathf.Sin(lean));
            Color trunkB = Col("#8a6a45"), trunkT = Col("#ad8a58");
            Vector3 cur = p - Vector3.up * 0.1f * s;
            for (int k = 0; k < 4; k++)
            {
                float r0 = Mathf.Lerp(0.12f, 0.075f, k / 4f) * s;
                float r1 = Mathf.Lerp(0.12f, 0.075f, (k + 1) / 4f) * s;
                mb.Cylinder(cur, r0, r1, 0.36f * s, 6, 0f, trunkB, trunkT, false, false);
                cur += Vector3.up * 0.36f * s + leanDir * (0.05f + 0.04f * k) * s;
            }

            Color leafB = Col("#3f8f3a"), leafT = Col("#79bd52");
            int fronds = 7;
            for (int f = 0; f < fronds; f++)
            {
                float ang = (f / (float)fronds) * Mathf.PI * 2f + Rnd(rng) * 0.3f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x) * 0.22f * s;
                Vector3 m = cur + dir * 0.6f * s + Vector3.up * 0.28f * s;
                Vector3 tip = cur + dir * 1.2f * s + Vector3.down * 0.05f * s;
                mb.TriBoth(cur, m + side, m - side, leafB, leafT, leafT);
                mb.TriBoth(m + side, tip, m - side, leafT, leafT, leafT);
            }
        }

        static void AddBush(IOWMeshBuilder mb, Vector3 p, float s, System.Random rng)
        {
            float tint = 0.9f + 0.2f * Rnd(rng);
            mb.Rock(p + Vector3.up * 0.14f * s, 0.4f * s, new Vector3(1f, 0.75f, 1f), rng.Next(1, 9999),
                Rnd(rng) * 360f, Mul(Col("#3d8a38"), tint), Mul(Col("#74b84c"), tint));
        }

        static void AddRock(IOWMeshBuilder mb, Vector3 p, float r, System.Random rng, string baseHex, string topHex)
        {
            mb.Rock(p + Vector3.up * 0.18f * r, r, new Vector3(1f, 0.78f, 1f), rng.Next(1, 9999),
                Rnd(rng) * 360f, Col(baseHex), Col(topHex));
        }

        static void AddBarrel(IOWMeshBuilder mb, Vector3 p, float s)
        {
            mb.Cylinder(p, 0.2f * s, 0.2f * s, 0.42f * s, 8, 0f, Col("#6f4a2a"), Col("#9a6c3c"), true, false);
        }

        static void AddCrate(IOWMeshBuilder mb, Vector3 p, float s, float yaw)
        {
            mb.Box(p + Vector3.up * 0.18f * s, new Vector3(0.36f, 0.36f, 0.36f) * s, yaw, Col("#8a5f34"), Col("#b08350"));
        }

        static void AddTower(IOWMeshBuilder mb, Vector3 p, float s)
        {
            Color st = Col("#868b94"), stT = Col("#b6bbc3");
            Color wood = Col("#6e4b2a"), woodT = Col("#92703f");
            Color roof = Col("#a23a2e"), roofT = Col("#d65a4b");

            mb.Cylinder(p - Vector3.up * 0.2f * s, 0.7f * s, 0.5f * s, 1.7f * s, 8, 0f, st, stT, false, false);
            mb.Cylinder(p + Vector3.up * 1.5f * s, 0.74f * s, 0.74f * s, 0.16f * s, 8, 0f, wood, woodT, true, false);
            for (int k = 0; k < 6; k++)
            {
                float a = (k / 6f) * Mathf.PI * 2f;
                Vector3 pos = p + Vector3.up * 1.76f * s + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.64f * s;
                mb.Box(pos, new Vector3(0.24f, 0.22f, 0.24f) * s, -a * Mathf.Rad2Deg, st, stT);
            }
            mb.Cone(p + Vector3.up * 1.66f * s, 0.5f * s, 0.85f * s, 8, 0f, roof, roofT, true);
            mb.Box(p + new Vector3(0f, 0.25f * s, 0.55f * s), new Vector3(0.26f, 0.5f, 0.08f) * s, 0f,
                Col("#33251a"), Col("#47362a"));
            mb.Box(p + new Vector3(0f, 1.1f * s, 0.5f * s), new Vector3(0.14f, 0.24f, 0.08f) * s, 0f,
                Col("#26303a"), Col("#3a4856"));
        }

        /// <summary>Один колос: тонкий стебель-лента + колос из двух зернистых сегментов с остью.</summary>
        static void AddWheatEar(IOWMeshBuilder mb, Vector3 p, float s, Vector2 lean, System.Random rng, bool royal = false)
        {
            float h = Rnd(rng, 0.78f, 1.0f) * s;
            float k = 0.9f + 0.2f * Rnd(rng);

            Vector3 baseP = p - Vector3.up * 0.06f * s;
            Vector3 top = p + new Vector3(lean.x, 0f, lean.y) * 0.35f * s + Vector3.up * h;

            // стебель - двусторонняя лента
            float phi = Rnd(rng) * Mathf.PI;
            Vector3 w = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi)) * 0.028f * s;
            Color stB = Mul(Col("#58802a"), k), stT = Mul(Col("#b9b342"), k);
            mb.TriBoth(baseP - w, baseP + w, top + w * 0.6f, stB, stB, stT);
            mb.TriBoth(baseP - w, top + w * 0.6f, top - w * 0.6f, stB, stT, stT);

            // колос: два сегмента + ость
            Vector3 dir = (new Vector3(lean.x, 0f, lean.y) * 0.55f + Vector3.up).normalized;
            float segLen = 0.2f * s;
            Vector3 p0 = top - dir * 0.02f * s;
            Vector3 p1 = p0 + dir * segLen;
            Vector3 p2 = p1 + dir * segLen;
            Vector3 p3 = p2 + dir * 0.17f * s;

            Color gold1 = Mul(Col(royal ? "#e0a41a" : "#cf9d27"), k), gold2 = Mul(Col(royal ? "#f5c93a" : "#e8bd42"), k);
            Color gold3 = Mul(Col(royal ? "#ffe27a" : "#f3d676"), k), pale = Mul(Col("#fbeab0"), k);
            float tw = Rnd(rng) * 90f;
            mb.Tube4(p0, p1, 0.055f * s, 0.075f * s, gold1, gold2, tw);
            mb.Tube4(p1, p2, 0.075f * s, 0.05f * s, gold2, gold3, tw + 45f);
            mb.Tube4(p2, p3, 0.05f * s, 0f, gold3, pale, tw);
        }

        /// <summary>Густое поле рядами: в каждой точке пучок из трёх колосьев.</summary>
        static void AddWheatField(IOWMeshBuilder mb, int zone, System.Random rng, float density, List<Vector3> avoid,
            float clearRadius = 0f, float scale = 1.35f, bool royal = false)
        {
            Vector2 c = IOWIslandShape.SiteOfZone(zone);
            float ext = IOWIslandShape.Cell * 1.1f;
            float ang = Rnd(rng) * Mathf.PI;
            Vector2 rowDir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Vector2 colDir = new Vector2(-rowDir.y, rowDir.x);

            float k = 1f / Mathf.Sqrt(Mathf.Max(0.2f, density));
            float rowStep = 1.0f * k, alongStep = 0.7f * k;
            Vector2 wind = new Vector2(0.55f, 0.35f);

            for (float a = -ext; a <= ext; a += rowStep)
            {
                for (float b = -ext; b <= ext; b += alongStep)
                {
                    float x = c.x + rowDir.x * b + colDir.x * (a + Rnd(rng, -0.08f, 0.08f)) + Rnd(rng, -0.1f, 0.1f);
                    float z = c.y + rowDir.y * b + colDir.y * (a + Rnd(rng, -0.08f, 0.08f)) + Rnd(rng, -0.1f, 0.1f);

                    float t; int zn;
                    float h = IOWIslandShape.Probe(x, z, out t, out zn);
                    if (zn != zone || t < 2.5f || h < 0.35f) continue;
                    if (clearRadius > 0f && (x - c.x) * (x - c.x) + (z - c.y) * (z - c.y) < clearRadius * clearRadius) continue;
                    if (IOWIslandShape.BridgeDistance(x, z) < 5f) continue;

                    float h1 = IOWIslandShape.HeightAt(x + 0.9f, z), h2 = IOWIslandShape.HeightAt(x, z + 0.9f);
                    if (Mathf.Abs(h1 - h) + Mathf.Abs(h2 - h) > 0.9f) continue;

                    bool blocked = false;
                    for (int i = 0; i < avoid.Count; i++)
                    {
                        float dx = avoid[i].x - x, dz = avoid[i].z - z;
                        if (dx * dx + dz * dz < 1.5f * 1.5f) { blocked = true; break; }
                    }
                    if (blocked) continue;

                    for (int e = 0; e < 3; e++)
                    {
                        float ea = Rnd(rng) * Mathf.PI * 2f;
                        float er = Rnd(rng, 0.05f, 0.3f);
                        Vector3 ep = new Vector3(x + Mathf.Cos(ea) * er, h, z + Mathf.Sin(ea) * er);
                        Vector2 lean = wind + new Vector2(Rnd(rng, -0.25f, 0.25f), Rnd(rng, -0.25f, 0.25f));
                        AddWheatEar(mb, ep, scale, lean, rng, royal);
                    }
                }
            }
        }

        static void AddCrystal(IOWMeshBuilder mb, Vector3 p, float s, System.Random rng)
        {
            Color b = Col("#4f7da0"), t = Col("#a8dcff");
            mb.Frustum(p - Vector3.up * 0.05f, 0.1f * s, 0.012f * s, Rnd(rng, 0.5f, 0.85f) * s,
                new Vector3(Rnd(rng, -0.06f, 0.06f), 0f, Rnd(rng, -0.06f, 0.06f)) * s, Rnd(rng) * 90f, b, t);
        }

        static void AddHayBale(IOWMeshBuilder mb, Vector3 p, float s, float yaw)
        {
            mb.Box(p + Vector3.up * 0.2f * s, new Vector3(0.55f, 0.4f, 0.4f) * s, yaw, Col("#b8903a"), Col("#e6c25a"));
        }

        static void AddLog(IOWMeshBuilder mb, Vector3 p, float s, float yaw)
        {
            mb.Box(p + Vector3.up * 0.12f * s, new Vector3(1.1f, 0.24f, 0.24f) * s, yaw, Col("#5a3d24"), Col("#7d5733"));
        }

        // ============================================================ расстановка по территории зоны
        static List<Vector3> ScatterZone(int zone, System.Random rng, int count, float minDist, float maxSlope, float minT, int attempts)
        {
            List<Vector3> pts = new List<Vector3>();
            Vector2 c = IOWIslandShape.SiteOfZone(zone);
            float ext = IOWIslandShape.Cell * 1.1f;
            float md2 = minDist * minDist;

            for (int a = 0; a < attempts && pts.Count < count; a++)
            {
                float x = c.x + Rnd(rng, -ext, ext), z = c.y + Rnd(rng, -ext, ext);
                float t; int zn;
                float h = IOWIslandShape.Probe(x, z, out t, out zn);
                if (zn != zone || t < minT || h < 0.35f) continue;
                if (IOWIslandShape.BridgeDistance(x, z) < 5f) continue;

                float h1 = IOWIslandShape.HeightAt(x + 0.9f, z), h2 = IOWIslandShape.HeightAt(x, z + 0.9f);
                if (Mathf.Abs(h1 - h) + Mathf.Abs(h2 - h) > maxSlope) continue;

                bool ok = true;
                for (int i = 0; i < pts.Count; i++)
                {
                    float dx = pts[i].x - x, dz = pts[i].z - z;
                    if (dx * dx + dz * dz < md2) { ok = false; break; }
                }
                if (ok) pts.Add(new Vector3(x, h, z));
            }
            return pts;
        }

        // ============================================================ меши зон
        public static Mesh BuildLandZoneMesh(int zone, Vector3 anchor)
        {
            IOWMeshBuilder mb = new IOWMeshBuilder();
            System.Random rng = new System.Random(1000 + zone * 31);
            ZoneType type = IOWIslandShape.Types[zone / 5, zone % 5];
            ResourceType res = IOWIslandShape.Res[zone / 5, zone % 5];

            if (type == ZoneType.Base) BaseProps(mb, zone, rng);
            else if (type == ZoneType.Center)
            {
                if (res == ResourceType.Food) CenterFood(mb, zone, rng);
                else if (res == ResourceType.Iron) CenterIron(mb, zone, rng);
                else CenterWood(mb, zone, rng);
            }
            else ResourceProps(mb, zone, res, rng, 1f);

            return mb.ToMesh("Zone_" + (zone / 5) + "_" + (zone % 5), anchor);
        }

        static void BaseProps(IOWMeshBuilder mb, int zone, System.Random rng)
        {
            Vector2 site = IOWIslandShape.SiteOfZone(zone);
            Vector3 c = OnGround(site.x, site.y, 0f);

            // главная башня базы
            AddTower(mb, c, 1.8f);

            // частокол с двумя проходами
            Color wood = Col("#6b4a2b"), woodT = Col("#9b7344");
            int stakes = 26;
            for (int k = 0; k < stakes; k++)
            {
                if (k % 13 < 2) continue;
                float a = (k / (float)stakes) * Mathf.PI * 2f;
                float px = site.x + Mathf.Cos(a) * 6.4f, pz = site.y + Mathf.Sin(a) * 6.4f;
                Vector3 p = OnGround(px, pz, 0.25f);
                mb.Frustum(p, 0.2f, 0.1f, 1.7f + Rnd(rng) * 0.35f, Vector3.zero, Rnd(rng) * 90f, wood, woodT);
            }

            // склад у башни
            for (int k = 0; k < 4; k++)
            {
                float a = 0.6f + k * 0.55f;
                AddBarrel(mb, OnGround(site.x + Mathf.Cos(a) * 3.3f, site.y + Mathf.Sin(a) * 3.3f, 0f), 1.5f);
            }
            AddCrate(mb, OnGround(site.x - 3.2f, site.y + 1.6f, 0f), 1.5f, 20f);
            AddCrate(mb, OnGround(site.x - 3.5f, site.y + 0.4f, 0f), 1.5f, -10f);
            AddCrate(mb, OnGround(site.x - 3.35f, site.y + 1.0f, 0f) + Vector3.up * 0.55f, 1.2f, 35f);

            // деревья и кусты за частоколом
            List<Vector3> pts = ScatterZone(zone, rng, 16, 3.4f, 0.9f, 3f, 900);
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pts[i].x - site.x, dz = pts[i].z - site.y;
                if (dx * dx + dz * dz < 9f * 9f) continue;
                float roll = Rnd(rng);
                if (roll < 0.6f) AddConifer(mb, pts[i], Rnd(rng, 1.2f, 2.0f), rng);
                else if (roll < 0.85f) AddBush(mb, pts[i], Rnd(rng, 1.3f, 2.0f), rng);
                else AddRock(mb, pts[i], Rnd(rng, 0.8f, 1.5f), rng, "#6d6a64", "#9b968c");
            }
        }

        // ---- центр: еда. Поле-колосья вокруг каменного постамента с золотым обелиском.
        static void CenterFood(IOWMeshBuilder mb, int zone, System.Random rng)
        {
            Vector3 c = OnGround(0f, 0f, 0f);
            Color stone = Col("#b9b19a"), stoneT = Col("#e3dcc6");
            Color goldB = Col("#c79a2e"), goldT = Col("#f0d36a");
            Color pil = Col("#c9c4b4"), pilT = Col("#efe9d6");

            // ступенчатый постамент и обелиск в виде колоса
            mb.Cylinder(c + Vector3.up * -0.2f, 3.8f, 3.4f, 0.55f, 28, 0f, stone, stoneT, true, false);
            mb.Cylinder(c + Vector3.up * 0.3f, 2.7f, 2.5f, 0.35f, 24, 0f, stone, stoneT, true, false);
            mb.Frustum(c + Vector3.up * 0.6f, 0.8f, 0.3f, 5.2f, Vector3.zero, 15f, goldB, goldT);
            mb.Cone(c + Vector3.up * 5.8f, 0.5f, 1.1f, 4, 15f, goldB, goldT, true);

            // снопы вокруг постамента
            for (int k = 0; k < 6; k++)
            {
                float a = (k / 6f) * Mathf.PI * 2f + 0.3f;
                Vector3 p = OnGround(Mathf.Cos(a) * 3.1f, Mathf.Sin(a) * 3.1f, 0f);
                AddHayBale(mb, p + Vector3.up * 0.45f, 1.3f, -a * Mathf.Rad2Deg);
            }

            // кольцо колонн по краю поля
            for (int k = 0; k < 8; k++)
            {
                float a = (k / 8f) * Mathf.PI * 2f + 0.39f;
                Vector3 p = OnGround(Mathf.Cos(a) * 8.6f, Mathf.Sin(a) * 8.6f, 0.2f);
                mb.Cylinder(p, 0.34f, 0.28f, 2.6f, 8, 0f, pil, pilT, true, false);
                mb.Cone(p + Vector3.up * 2.6f, 0.46f, 0.5f, 8, 0f, goldB, goldT, true);
            }

            // густое золотое поле вокруг (внутри территории зоны)
            AddWheatField(mb, zone, rng, 1.0f, new List<Vector3>(), 4.4f, 1.7f, true);
        }

        // ---- центр: железо. Карьер: шахта с крепью, рельсы, вагонетка, скалы, крупные кристаллы.
        static void CenterIron(IOWMeshBuilder mb, int zone, System.Random rng)
        {
            Vector2 site = IOWIslandShape.SiteOfZone(zone);
            Vector2 toCenter = (-site).normalized;
            float yaw = Mathf.Atan2(toCenter.x, toCenter.y) * Mathf.Rad2Deg; // вход смотрит на центр карты
            Vector3 entrance = OnGround(site.x, site.y, 0f);
            AddMineEntrance(mb, entrance, yaw);

            List<Vector3> rocks = ScatterZone(zone, rng, 11, 4.4f, 2.2f, 2.5f, 2500);
            for (int i = 0; i < rocks.Count; i++)
            {
                if ((rocks[i] - entrance).sqrMagnitude < 7f * 7f) continue;
                AddRock(mb, rocks[i], Rnd(rng, 1.6f, 3.4f), rng, "#3f4852", "#7a8794");
            }

            List<Vector3> rust = ScatterZone(zone, rng, 6, 4f, 2.2f, 2.5f, 1000);
            for (int i = 0; i < rust.Count; i++)
            {
                if ((rust[i] - entrance).sqrMagnitude < 6f * 6f) continue;
                AddRock(mb, rust[i], Rnd(rng, 0.8f, 1.5f), rng, "#8a4b2a", "#c27a4a");
            }

            // гроздья крупных кристаллов
            List<Vector3> clusters = ScatterZone(zone, rng, 9, 5.5f, 2.2f, 3f, 2000);
            for (int i = 0; i < clusters.Count; i++)
            {
                if ((clusters[i] - entrance).sqrMagnitude < 7f * 7f) continue;
                int n = rng.Next(3, 6);
                for (int k = 0; k < n; k++)
                {
                    float a = Rnd(rng) * Mathf.PI * 2f, r = Rnd(rng, 0.2f, 1.3f);
                    Vector3 cp = OnGround(clusters[i].x + Mathf.Cos(a) * r, clusters[i].z + Mathf.Sin(a) * r, 0f);
                    AddCrystal(mb, cp, Rnd(rng, 2.6f, 4.2f), rng);
                }
            }
        }

        static void AddMineEntrance(IOWMeshBuilder mb, Vector3 p, float yawDeg)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 fwd = q * Vector3.forward, right = q * Vector3.right;
            Color dark = Col("#14171b"), darkT = Col("#262c33");
            Color wood = Col("#5a3d24"), woodT = Col("#8a6234");
            Color steel = Col("#59626c"), steelT = Col("#9aa4b0");

            // холм позади входа и тёмный проём
            mb.Rock(p - fwd * 2.4f + Vector3.up * 1.4f, 4.4f, new Vector3(1.3f, 0.85f, 1f), 4242, yawDeg,
                Col("#434b54"), Col("#79848f"));
            mb.Box(p + fwd * 0.1f + Vector3.up * 1.4f, new Vector3(2.7f, 2.8f, 0.5f), yawDeg, dark, darkT);

            // деревянная крепь
            mb.Box(p + right * 1.6f + Vector3.up * 1.55f, new Vector3(0.5f, 3.2f, 0.6f), yawDeg, wood, woodT);
            mb.Box(p - right * 1.6f + Vector3.up * 1.55f, new Vector3(0.5f, 3.2f, 0.6f), yawDeg, wood, woodT);
            mb.Box(p + fwd * 0.15f + Vector3.up * 3.15f, new Vector3(4.1f, 0.55f, 0.75f), yawDeg, wood, woodT);

            // шпалы и рельсы наружу
            for (int i = 0; i < 6; i++)
                mb.Box(p + fwd * (1.0f + i * 0.9f) + Vector3.up * 0.07f, new Vector3(1.7f, 0.12f, 0.26f), yawDeg, wood, woodT);
            mb.Box(p + fwd * 3.6f + right * 0.55f + Vector3.up * 0.18f, new Vector3(0.1f, 0.12f, 5.6f), yawDeg, steel, steelT);
            mb.Box(p + fwd * 3.6f - right * 0.55f + Vector3.up * 0.18f, new Vector3(0.1f, 0.12f, 5.6f), yawDeg, steel, steelT);

            // вагонетка с рудой
            Vector3 cart = p + fwd * 4.7f;
            mb.Box(cart + Vector3.up * 0.75f, new Vector3(1.4f, 0.7f, 1.1f), yawDeg, steel, steelT);
            mb.Rock(cart + Vector3.up * 1.2f, 0.55f, new Vector3(1.2f, 0.8f, 1f), 99, yawDeg, Col("#8a4b2a"), Col("#c27a4a"));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    mb.Box(cart + right * (0.7f * sx) + fwd * (0.4f * sz) + Vector3.up * 0.3f, new Vector3(0.14f, 0.5f, 0.5f), yawDeg, dark, darkT);
        }

        // ---- центр: дерево. Старый тёмный лес из очень высоких сосен с пнями и поваленными стволами.
        static void CenterWood(IOWMeshBuilder mb, int zone, System.Random rng)
        {
            List<Vector3> pts = ScatterZone(zone, rng, 34, 2.7f, 1.2f, 2.5f, 2800);
            for (int i = 0; i < pts.Count; i++)
                AddConifer(mb, pts[i], Rnd(rng, 2.3f, 3.7f), rng, 0.78f);

            List<Vector3> stumps = ScatterZone(zone, rng, 5, 5f, 0.8f, 3f, 600);
            for (int i = 0; i < stumps.Count; i++)
            {
                mb.Cylinder(stumps[i] - Vector3.up * 0.1f, 0.65f, 0.55f, 0.7f, 8, 0f, Col("#4b3322"), Col("#8a6a45"), true, false);
                AddLog(mb, stumps[i] + new Vector3(Rnd(rng, 1.5f, 2.5f), 0f, Rnd(rng, -1f, 1f)), 2.8f, Rnd(rng) * 180f);
            }
        }

        static void ResourceProps(IOWMeshBuilder mb, int zone, ResourceType res, System.Random rng, float density)
        {
            switch (res)
            {
                case ResourceType.Wood:
                {
                    List<Vector3> pts = ScatterZone(zone, rng, Mathf.RoundToInt(40 * density), 2.4f, 1.1f, 2.5f, 2600);
                    for (int i = 0; i < pts.Count; i++)
                        AddConifer(mb, pts[i], Rnd(rng, 1.4f, 2.4f), rng);
                    List<Vector3> logs = ScatterZone(zone, rng, 3, 5f, 0.6f, 4f, 400);
                    for (int i = 0; i < logs.Count; i++) AddLog(mb, logs[i], 2f, Rnd(rng) * 180f);
                    break;
                }
                case ResourceType.Food:
                {
                    // сначала тюки сена (поле обходит их стороной), затем плотное поле рядами
                    List<Vector3> bales = ScatterZone(zone, rng, 5, 4.5f, 0.5f, 4f, 600);
                    for (int i = 0; i < bales.Count; i++) AddHayBale(mb, bales[i], 2f, Rnd(rng) * 180f);
                    AddWheatField(mb, zone, rng, density, bales);
                    break;
                }
                case ResourceType.Iron:
                {
                    List<Vector3> rocks = ScatterZone(zone, rng, Mathf.RoundToInt(9 * density), 4.2f, 1.6f, 3f, 1500);
                    for (int i = 0; i < rocks.Count; i++)
                        AddRock(mb, rocks[i], Rnd(rng, 1.3f, 2.8f), rng, "#4f5864", "#8791a0");
                    List<Vector3> rust = ScatterZone(zone, rng, 3, 4f, 1.6f, 3f, 700);
                    for (int i = 0; i < rust.Count; i++)
                        AddRock(mb, rust[i], Rnd(rng, 0.7f, 1.2f), rng, "#8a4b2a", "#c27a4a");
                    List<Vector3> cr = ScatterZone(zone, rng, Mathf.RoundToInt(16 * density), 2.4f, 1.2f, 3f, 1500);
                    for (int i = 0; i < cr.Count; i++) AddCrystal(mb, cr[i], Rnd(rng, 1.8f, 2.8f), rng);
                    break;
                }
                default:
                {
                    List<Vector3> pts = ScatterZone(zone, rng, 8, 3.5f, 0.9f, 3f, 600);
                    for (int i = 0; i < pts.Count; i++) AddBush(mb, pts[i], Rnd(rng, 1.3f, 2.0f), rng);
                    break;
                }
            }
        }

        // ============================================================ территории: рамки/подсветка по рельефу
        // (меши территорий строятся в билдере по сетке рельефа - здесь только мосты)

        // ============================================================ мосты
        static void AddDeck(IOWMeshBuilder mb, Vector2 a, Vector2 b, bool pillarsEverywhere)
        {
            float deckY = IOWIslandShape.BridgeDeckY;
            float w = IOWIslandShape.BridgeWidth;
            Vector2 d = b - a;
            float len = d.magnitude;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 2.2f));
            float seg = len / n;
            float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Vector2 dir = d / len;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            Color plankB = Col("#6a4829"), plankT = Col("#9a7040");
            Color plankB2 = Col("#5f4024"), plankT2 = Col("#8a6438");
            Color railB = Col("#5a3d24"), railT = Col("#7d5733");
            Color pillarB = Col("#4a3a2c"), pillarT = Col("#6a5742");

            for (int i = 0; i < n; i++)
            {
                Vector2 c = a + d * ((i + 0.5f) / n);
                bool alt = (i % 2) == 0;
                mb.Box(new Vector3(c.x, deckY - 0.18f, c.y), new Vector3(seg + 0.03f, 0.36f, w), yaw,
                    alt ? plankB : plankB2, alt ? plankT : plankT2);

                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    Vector2 e = c + perp * (sgn * (w * 0.5f - 0.12f));
                    mb.Box(new Vector3(e.x, deckY + 0.85f, e.y), new Vector3(seg + 0.03f, 0.12f, 0.12f), yaw, railB, railT);
                    mb.Box(new Vector3(e.x, deckY + 0.45f, e.y), new Vector3(seg + 0.03f, 0.1f, 0.1f), yaw, railB, railT);

                    // стойка на стыке секций
                    Vector2 pe = a + d * (i / (float)n) + perp * (sgn * (w * 0.5f - 0.12f));
                    mb.Box(new Vector3(pe.x, deckY + 0.5f, pe.y), new Vector3(0.18f, 1.0f, 0.18f), yaw, railB, railT);

                    // опоры в воде (и на склонах)
                    if (pillarsEverywhere || (i % 2) == 0)
                    {
                        Vector2 pp = c + perp * (sgn * (w * 0.5f - 0.5f));
                        float gy = IOWIslandShape.HeightAt(pp.x, pp.y) - 0.3f;
                        float top = deckY - 0.36f;
                        if (gy < top - 0.5f)
                            mb.Cylinder(new Vector3(pp.x, gy, pp.y), 0.4f, 0.34f, top - gy, 6, 0f, pillarB, pillarT, false, false);
                    }
                }
            }
            // последняя стойка
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Vector2 pe = b + perp * (sgn * (w * 0.5f - 0.12f));
                mb.Box(new Vector3(pe.x, deckY + 0.5f, pe.y), new Vector3(0.18f, 1.0f, 0.18f), yaw, railB, railT);
            }
        }

        public static Mesh BuildBridgeMesh(int bridge, Vector3 anchor)
        {
            BridgeInfo b = IOWIslandShape.Bridges[bridge];
            IOWMeshBuilder mb = new IOWMeshBuilder();
            AddDeck(mb, b.L, b.R, true);
            AddDeck(mb, b.J, b.A, false);
            AddTower(mb, new Vector3(b.J.x, IOWIslandShape.BridgeDeckY - 0.1f, b.J.y), 1.0f);
            return mb.ToMesh("Bridge_" + (b.zone / 5) + "_" + (b.zone % 5), anchor);
        }

        /// <summary>Подсветка моста: полупрозрачный слой по настилу (по краям ярче).</summary>
        public static Mesh BuildBridgeOverlay(int bridge, Vector3 anchor, bool selectStyle)
        {
            BridgeInfo b = IOWIslandShape.Bridges[bridge];
            IOWMeshBuilder mb = new IOWMeshBuilder();
            AddOverlayStrip(mb, b.L, b.R, selectStyle);
            AddOverlayStrip(mb, b.J, b.A, selectStyle);
            return mb.ToMesh((selectStyle ? "BridgeSelect_" : "BridgeOwner_") + (b.zone / 5) + "_" + (b.zone % 5), anchor);
        }

        static void AddOverlayStrip(IOWMeshBuilder mb, Vector2 a, Vector2 b, bool selectStyle)
        {
            float y = IOWIslandShape.BridgeDeckY + 0.06f;
            float w = IOWIslandShape.BridgeWidth;
            Vector2 d = b - a;
            float len = d.magnitude;
            Vector2 dir = d / len;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 2f));

            float edgeA = selectStyle ? 1f : 0.75f;
            float midA = selectStyle ? 0.12f : 0.28f;
            Color ce = new Color(1f, 1f, 1f, edgeA), cm = new Color(1f, 1f, 1f, midA);

            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = a + d * (i / (float)n), p1 = a + d * ((i + 1) / (float)n);
                Vector3 l0 = V3(p0 + perp * (w * 0.5f), y), m0 = V3(p0, y), r0 = V3(p0 - perp * (w * 0.5f), y);
                Vector3 l1 = V3(p1 + perp * (w * 0.5f), y), m1 = V3(p1, y), r1 = V3(p1 - perp * (w * 0.5f), y);
                Vector3 inside = m0 - Vector3.up;
                mb.QuadOut(l0, m0, m1, l1, ce, cm, cm, ce, inside);
                mb.QuadOut(m0, r0, r1, m1, cm, ce, ce, cm, inside);
            }
        }

        static Vector3 V3(Vector2 p, float y) { return new Vector3(p.x, y, p.y); }

        // ============================================================ береговой декор
        public static Mesh BuildDecorMesh()
        {
            IOWMeshBuilder mb = new IOWMeshBuilder();
            System.Random rng = new System.Random(777);
            List<Vector3> placed = new List<Vector3>();

            // пальмы и камни на пляже
            for (int k = 0; k < 6000 && placed.Count < 150; k++)
            {
                float x = Rnd(rng, -55f, 55f), z = Rnd(rng, -55f, 55f);
                float t = IOWIslandShape.CoastT(x, z);
                if (t < 1.5f || t > 6.5f) continue;
                if (IOWIslandShape.BridgeDistance(x, z) < 7f) continue;

                float h = IOWIslandShape.HeightAt(x, z);
                if (h < 0.2f || h > 0.9f) continue;

                bool tooClose = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    float dx = placed[i].x - x, dz = placed[i].z - z;
                    if (dx * dx + dz * dz < 4.5f * 4.5f) { tooClose = true; break; }
                }
                if (tooClose) continue;

                Vector3 pos = new Vector3(x, h, z);
                float roll = Rnd(rng);
                if (roll < 0.6f) AddPalm(mb, pos, Rnd(rng, 1.7f, 2.5f), rng);
                else AddRock(mb, pos, Rnd(rng, 0.6f, 1.2f), rng, "#8d8578", "#bdb4a2");
                placed.Add(pos);
            }

            // камни, торчащие из воды у берега
            int rocks = 0;
            for (int k = 0; k < 8000 && rocks < 130; k++)
            {
                float x = Rnd(rng, -58f, 58f), z = Rnd(rng, -58f, 58f);
                float t = IOWIslandShape.CoastT(x, z);
                if (t > -0.5f || t < -7f) continue;
                if (IOWIslandShape.BridgeDistance(x, z) < 7f) continue;
                float h = IOWIslandShape.SeaFast(x, z);
                if (h > -0.2f || h < -1.5f) continue;
                AddRock(mb, new Vector3(x, 0f, z), Rnd(rng, 0.7f, 1.7f), rng, "#5f5c57", "#8d887e");
                rocks++;
            }

            return mb.ToMesh("DecorProps");
        }
    }
}
