using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace IslandOfWar.EditorTools
{
    /// <summary>Плитки зон и всё, что на них стоит: деревья, камни, дома, башни, пшеница, кристаллы.</summary>
    public static class IOWIslandProps
    {
        static Color curGround = Color.black;
        static bool curShadow;

        // ============================================================ цвета
        /// <summary>Hex -> цвет вершины (в Linear-проекте переводим в линейное пространство).</summary>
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

        // ============================================================ плитка зоны
        static void TilePalette(ZoneType type, ResourceType res, out Color a, out Color b, out Color sideTop, out Color sideBot)
        {
            sideTop = Col("#7b5b38");
            sideBot = Col("#4a3825");
            switch (type)
            {
                case ZoneType.Base:
                    a = Col("#a8764a"); b = Col("#94653c"); break;
                case ZoneType.Tactical:
                    a = Col("#b9c0c8"); b = Col("#a4abb3");
                    sideTop = Col("#8b9199"); sideBot = Col("#5a5f66"); break;
                case ZoneType.Center:
                    a = Col("#e3c056"); b = Col("#d2ad45");
                    sideTop = Col("#a98a3a"); sideBot = Col("#6b5524"); break;
                default:
                    if (res == ResourceType.Food) { a = Col("#a9be4a"); b = Col("#98ae3e"); }
                    else if (res == ResourceType.Iron) { a = Col("#6f9d5a"); b = Col("#608c4d"); }
                    else { a = Col("#4c9c3b"); b = Col("#3f8b33"); }
                    break;
            }
        }

        static Color TopColor(Color a, Color b, float x, float z, int idx)
        {
            float n = Mathf.PerlinNoise(x * 0.7f + idx * 3.1f + 20f, z * 0.7f + idx * 1.7f + 20f);
            float m = Mathf.PerlinNoise(x * 2.3f + idx * 0.9f + 40f, z * 2.3f + 60f);
            return Mul(Color.Lerp(a, b, n), 0.94f + 0.1f * m);
        }

        static void AddTile(IOWMeshBuilder mb, ZoneType type, ResourceType res, int idx)
        {
            float half = IOWIslandShape.TileSize * 0.5f;
            float bev = 0.14f;
            float inner = half - bev;
            float depth = 2.2f;

            Color a, b, sideTop, sideBot;
            TilePalette(type, res, out a, out b, out sideTop, out sideBot);
            curGround = Mul(Color.Lerp(a, b, 0.5f), 0.72f);

            Vector3 inside = new Vector3(0f, -1f, 0f);

            // верх: сетка квадратов с вариацией цвета
            int g = 6;
            float step = 2f * inner / g;
            for (int gz = 0; gz < g; gz++)
            {
                for (int gx = 0; gx < g; gx++)
                {
                    float x0 = -inner + gx * step, x1 = x0 + step;
                    float z0 = -inner + gz * step, z1 = z0 + step;
                    mb.QuadOut(new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1), new Vector3(x1, 0f, z0),
                        TopColor(a, b, x0, z0, idx), TopColor(a, b, x0, z1, idx),
                        TopColor(a, b, x1, z1, idx), TopColor(a, b, x1, z0, idx), inside);
                }
            }

            // фаска (светлая кромка)
            Color lip = Mul(a, 1.12f), edge = Mul(b, 0.9f);
            Vector3[] ci = { new Vector3(-inner, 0f, -inner), new Vector3(inner, 0f, -inner), new Vector3(inner, 0f, inner), new Vector3(-inner, 0f, inner) };
            Vector3[] co = { new Vector3(-half, -bev, -half), new Vector3(half, -bev, -half), new Vector3(half, -bev, half), new Vector3(-half, -bev, half) };
            for (int k = 0; k < 4; k++)
            {
                int k2 = (k + 1) % 4;
                mb.QuadOut(ci[k], ci[k2], co[k2], co[k], lip, lip, edge, edge, inside);
            }

            // стенки в две полосы (земля -> тёмный грунт)
            float y1 = -bev, y2 = -0.9f, y3 = -depth;
            Color mid = Color.Lerp(sideTop, sideBot, 0.5f);
            Vector3 insideSide = new Vector3(0f, -depth * 0.5f, 0f);
            for (int k = 0; k < 4; k++)
            {
                int k2 = (k + 1) % 4;
                Vector3 pa = co[k], pb = co[k2];
                mb.QuadOut(new Vector3(pa.x, y1, pa.z), new Vector3(pb.x, y1, pb.z),
                    new Vector3(pb.x, y2, pb.z), new Vector3(pa.x, y2, pa.z), sideTop, sideTop, mid, mid, insideSide);
                mb.QuadOut(new Vector3(pa.x, y2, pa.z), new Vector3(pb.x, y2, pb.z),
                    new Vector3(pb.x, y3, pb.z), new Vector3(pa.x, y3, pa.z), mid, mid, sideBot, sideBot, insideSide);
            }
        }

        // ============================================================ публичные сборщики
        public static Mesh BuildZoneMesh(ZoneType type, ResourceType res, int idx)
        {
            IOWMeshBuilder mb = new IOWMeshBuilder();
            System.Random rng = new System.Random(1000 + idx * 31);
            curShadow = true;
            AddTile(mb, type, res, idx);

            switch (type)
            {
                case ZoneType.Base: AddBaseProps(mb, rng); break;
                case ZoneType.Tactical: AddTacticalProps(mb, rng); break;
                case ZoneType.Center: AddCenterProps(mb, res, rng); break;
                default: AddResourceDecor(mb, res, Vector3.zero, 1f, rng); break;
            }
            return mb.ToMesh("Zone_" + (idx / 5) + "_" + (idx % 5));
        }

        public static Mesh BuildFrame(string name, float outerHalf, float innerHalf, float y)
        {
            IOWMeshBuilder mb = new IOWMeshBuilder();
            mb.SquareFrame(outerHalf, innerHalf, y, Color.white);
            return mb.ToMesh(name);
        }

        // ============================================================ наборы по типам зон
        static void AddBaseProps(IOWMeshBuilder mb, System.Random rng)
        {
            AddHouse(mb, new Vector3(-0.15f, 0f, 0.1f), Rnd(rng, -12f, 12f));
            AddBarrel(mb, new Vector3(0.95f, 0f, -0.55f));
            AddBarrel(mb, new Vector3(0.62f, 0f, -0.95f));
            Color wood = Col("#8a5f34"), woodT = Col("#b08350");
            mb.Box(new Vector3(-1.0f, 0.18f, -0.8f), new Vector3(0.36f, 0.36f, 0.36f), 20f, wood, woodT);
            mb.Box(new Vector3(-0.78f, 0.15f, -1.05f), new Vector3(0.3f, 0.3f, 0.3f), -10f, wood, woodT);
            AddBush(mb, new Vector3(1.0f, 0f, 0.95f), 0.9f, rng);
        }

        static void AddTacticalProps(IOWMeshBuilder mb, System.Random rng)
        {
            AddTower(mb, Vector3.zero, 1f);
            AddRock(mb, new Vector3(1.1f, 0f, -0.9f), 0.38f, rng, "#7a7f86", "#aab0b8");
            AddRock(mb, new Vector3(-1.05f, 0f, 0.95f), 0.46f, rng, "#7a7f86", "#aab0b8");
            AddRock(mb, new Vector3(-0.95f, 0f, -1.0f), 0.3f, rng, "#7a7f86", "#aab0b8");
            AddRock(mb, new Vector3(1.0f, 0f, 1.0f), 0.28f, rng, "#7a7f86", "#aab0b8");
        }

        static void AddCenterProps(IOWMeshBuilder mb, ResourceType res, System.Random rng)
        {
            Color goldB = Col("#c79a2e"), goldT = Col("#f0d36a"), pil = Col("#c9c4b4"), pilT = Col("#efe9d6");
            mb.Cylinder(Vector3.zero + Vector3.up * 0.01f, 1.6f, 1.5f, 0.1f, 22, 0f, goldB, goldT, true, false);
            float[] sx = { -1f, 1f, 1f, -1f };
            float[] sz = { -1f, -1f, 1f, 1f };
            for (int k = 0; k < 4; k++)
            {
                Vector3 p = new Vector3(sx[k] * 1.0f, 0.1f, sz[k] * 1.0f);
                mb.Cylinder(p, 0.14f, 0.12f, 0.75f, 7, 0f, pil, pilT, true, false);
                mb.Cone(p + Vector3.up * 0.75f, 0.17f, 0.2f, 7, 0f, goldB, goldT, true);
            }
            AddResourceDecor(mb, res, Vector3.up * 0.1f, 0.62f, rng);
        }

        static void AddResourceDecor(IOWMeshBuilder mb, ResourceType res, Vector3 origin, float s, System.Random rng)
        {
            switch (res)
            {
                case ResourceType.Wood:
                    List<Vector3> pts = Scatter(rng, 7, 1.25f * s, 0.7f * s);
                    for (int i = 0; i < pts.Count; i++)
                        AddConifer(mb, origin + pts[i], s * Rnd(rng, 0.8f, 1.25f), rng);
                    mb.Box(origin + new Vector3(0f, 0.1f * s, 1.2f * s), new Vector3(0.9f, 0.2f, 0.22f) * s, 12f,
                        Col("#5a3d24"), Col("#7d5733"));
                    break;

                case ResourceType.Food:
                    Color stalkB = Col("#7c9a36"), stalkT = Col("#e2c44c");
                    for (int ix = -2; ix <= 2; ix++)
                    {
                        for (int iz = -2; iz <= 2; iz++)
                        {
                            Vector3 p = origin + new Vector3(ix * 0.5f * s + Rnd(rng, -0.06f, 0.06f), 0f, iz * 0.5f * s + Rnd(rng, -0.06f, 0.06f));
                            AddWheat(mb, p, s, rng, stalkB, stalkT);
                        }
                    }
                    mb.Box(origin + new Vector3(1.15f * s, 0.17f * s, -1.15f * s), new Vector3(0.5f, 0.34f, 0.36f) * s, 25f,
                        Col("#b8903a"), Col("#e6c25a"));
                    break;

                case ResourceType.Iron:
                    AddRock(mb, origin + new Vector3(-0.55f, 0f, -0.35f) * s, 0.62f * s, rng, "#4f5864", "#8791a0");
                    AddRock(mb, origin + new Vector3(0.55f, 0f, 0.25f) * s, 0.5f * s, rng, "#4f5864", "#8791a0");
                    AddRock(mb, origin + new Vector3(-0.1f, 0f, 0.75f) * s, 0.42f * s, rng, "#4f5864", "#8791a0");
                    AddRock(mb, origin + new Vector3(0.8f, 0f, -0.8f) * s, 0.3f * s, rng, "#8a4b2a", "#c27a4a");
                    Vector2[] cr = { new Vector2(0.15f, -0.5f), new Vector2(-0.95f, 0.45f), new Vector2(1.0f, -0.15f), new Vector2(0.4f, 1.0f) };
                    for (int i = 0; i < cr.Length; i++)
                        AddCrystal(mb, origin + new Vector3(cr[i].x, 0f, cr[i].y) * s, s * Rnd(rng, 0.8f, 1.2f), rng);
                    break;

                default:
                    AddBush(mb, origin + new Vector3(-0.6f, 0f, -0.4f) * s, s, rng);
                    AddBush(mb, origin + new Vector3(0.7f, 0f, 0.5f) * s, s * 0.8f, rng);
                    AddRock(mb, origin + new Vector3(0.2f, 0f, -0.9f) * s, 0.35f * s, rng, "#6d6a64", "#9b968c");
                    break;
            }
        }

        static List<Vector3> Scatter(System.Random rng, int count, float ext, float minDist)
        {
            List<Vector3> pts = new List<Vector3>();
            int guard = 0;
            while (pts.Count < count && guard++ < 400)
            {
                Vector3 p = new Vector3(Rnd(rng, -ext, ext), 0f, Rnd(rng, -ext, ext));
                bool ok = true;
                for (int i = 0; i < pts.Count; i++)
                {
                    if ((pts[i] - p).sqrMagnitude < minDist * minDist) { ok = false; break; }
                }
                if (ok) pts.Add(p);
            }
            return pts;
        }

        // ============================================================ отдельные модели
        static void AddConifer(IOWMeshBuilder mb, Vector3 p, float s, System.Random rng)
        {
            float yaw = Rnd(rng) * 360f;
            float tint = 0.9f + 0.2f * Rnd(rng);
            Color trunkB = Col("#4b3322"), trunkT = Col("#6b4a2e");
            Color leafB = Mul(Col("#2a6130"), tint), leafT = Mul(Col("#5cab4c"), tint);

            if (curShadow) mb.Disc(p + Vector3.up * 0.014f, 0.55f * s, 10, curGround);
            mb.Cylinder(p, 0.11f * s, 0.08f * s, 0.55f * s, 6, yaw, trunkB, trunkT, false, false);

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
            Vector3 cur = p;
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
            if (curShadow) mb.Disc(p + Vector3.up * 0.014f, 0.42f * s, 8, curGround);
            mb.Rock(p + Vector3.up * 0.14f * s, 0.4f * s, new Vector3(1f, 0.75f, 1f), rng.Next(1, 9999),
                Rnd(rng) * 360f, Mul(Col("#3d8a38"), tint), Mul(Col("#74b84c"), tint));
        }

        static void AddRock(IOWMeshBuilder mb, Vector3 p, float r, System.Random rng, string baseHex, string topHex)
        {
            if (curShadow) mb.Disc(p + Vector3.up * 0.014f, r * 1.15f, 9, curGround);
            mb.Rock(p + Vector3.up * 0.18f * r, r, new Vector3(1f, 0.78f, 1f), rng.Next(1, 9999),
                Rnd(rng) * 360f, Col(baseHex), Col(topHex));
        }

        static void AddHouse(IOWMeshBuilder mb, Vector3 p, float yaw)
        {
            Color wallB = Col("#b89a6a"), wallT = Col("#dcc592");
            Color roofB = Col("#7a2f26"), roofT = Col("#bb4b3b");
            Color stone = Col("#8a8f96"), stoneT = Col("#acb1b8");
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);

            if (curShadow) mb.Box(p + Vector3.up * 0.012f, new Vector3(1.7f, 0.02f, 1.6f), yaw, curGround, curGround);
            mb.Box(p + Vector3.up * 0.4f, new Vector3(1.25f, 0.8f, 1.15f), yaw, wallB, wallT);
            mb.Cone(p + Vector3.up * 0.8f, 1.05f, 0.62f, 4, yaw + 45f, roofB, roofT, true);
            mb.Box(p + q * new Vector3(0.38f, 1.0f, 0.2f), new Vector3(0.2f, 0.5f, 0.2f), yaw, stone, stoneT);
            mb.Box(p + q * new Vector3(0f, 0.27f, 0.585f), new Vector3(0.3f, 0.5f, 0.04f), yaw, Col("#3b2a1c"), Col("#4a3626"));
            mb.Box(p + q * new Vector3(-0.38f, 0.5f, 0.585f), new Vector3(0.2f, 0.2f, 0.04f), yaw, Col("#6e8fa8"), Col("#9fc3d8"));
        }

        static void AddBarrel(IOWMeshBuilder mb, Vector3 p)
        {
            if (curShadow) mb.Disc(p + Vector3.up * 0.014f, 0.3f, 8, curGround);
            mb.Cylinder(p, 0.2f, 0.2f, 0.42f, 8, 0f, Col("#6f4a2a"), Col("#9a6c3c"), true, false);
        }

        static void AddTower(IOWMeshBuilder mb, Vector3 p, float s)
        {
            Color st = Col("#868b94"), stT = Col("#b6bbc3");
            Color wood = Col("#6e4b2a"), woodT = Col("#92703f");
            Color roof = Col("#a23a2e"), roofT = Col("#d65a4b");

            if (curShadow) mb.Disc(p + Vector3.up * 0.014f, 0.95f * s, 12, curGround);
            mb.Cylinder(p, 0.62f * s, 0.5f * s, 1.5f * s, 8, 0f, st, stT, false, false);
            mb.Cylinder(p + Vector3.up * 1.5f * s, 0.74f * s, 0.74f * s, 0.16f * s, 8, 0f, wood, woodT, true, false);
            for (int k = 0; k < 6; k++)
            {
                float a = (k / 6f) * Mathf.PI * 2f;
                Vector3 pos = p + Vector3.up * 1.76f * s + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.64f * s;
                mb.Box(pos, new Vector3(0.24f, 0.22f, 0.24f) * s, -a * Mathf.Rad2Deg, st, stT);
            }
            mb.Cone(p + Vector3.up * 1.66f * s, 0.5f * s, 0.85f * s, 8, 0f, roof, roofT, true);
            mb.Box(p + new Vector3(0f, 0.25f * s, 0.6f * s), new Vector3(0.26f, 0.5f, 0.06f) * s, 0f, Col("#33251a"), Col("#47362a"));
        }

        static void AddWheat(IOWMeshBuilder mb, Vector3 p, float s, System.Random rng, Color bottom, Color top)
        {
            if (curShadow) mb.Disc(p + Vector3.up * 0.012f, 0.2f * s, 6, Mul(curGround, 0.9f));
            for (int k = 0; k < 3; k++)
            {
                Vector3 o = new Vector3(Rnd(rng, -0.08f, 0.08f), 0f, Rnd(rng, -0.08f, 0.08f)) * s;
                float h = 0.42f * s * Rnd(rng, 0.85f, 1.15f);
                Vector3 shift = new Vector3(Rnd(rng, -0.05f, 0.05f), 0f, Rnd(rng, -0.05f, 0.05f)) * s;
                mb.Frustum(p + o, 0.035f * s, 0.022f * s, h, shift, Rnd(rng) * 90f, bottom, top);
            }
        }

        static void AddCrystal(IOWMeshBuilder mb, Vector3 p, float s, System.Random rng)
        {
            Color b = Col("#4f7da0"), t = Col("#a8dcff");
            if (curShadow) mb.Disc(p + Vector3.up * 0.012f, 0.2f * s, 6, curGround);
            mb.Frustum(p, 0.1f * s, 0.012f * s, Rnd(rng, 0.5f, 0.8f) * s,
                new Vector3(Rnd(rng, -0.06f, 0.06f), 0f, Rnd(rng, -0.06f, 0.06f)), Rnd(rng) * 90f, b, t);
        }

        // ============================================================ декор вокруг зон
        public static Mesh BuildDecorMesh()
        {
            IOWMeshBuilder mb = new IOWMeshBuilder();
            System.Random rng = new System.Random(777);
            curShadow = false;
            List<Vector3> placed = new List<Vector3>();

            for (int k = 0; k < 1400 && placed.Count < 280; k++)
            {
                float ang = Rnd(rng, 0f, Mathf.PI * 2f);
                float r = Rnd(rng, 2f, 22f);
                float x = Mathf.Cos(ang) * r, z = Mathf.Sin(ang) * r;
                float th = Mathf.Atan2(z, x);
                float rc = IOWIslandShape.CoastRadius(th);
                if (r > rc - 0.8f) continue;

                float ws;
                float h = IOWIslandShape.Final(x, z, out ws);
                if (ws > 0.001f || h < 0.2f) continue;

                float sl = Mathf.Abs(IOWIslandShape.Final(x + 0.6f, z, out ws) - h)
                         + Mathf.Abs(IOWIslandShape.Final(x, z + 0.6f, out ws) - h);
                if (sl > 0.7f) continue;

                bool tooClose = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    float dx = placed[i].x - x, dz = placed[i].z - z;
                    if (dx * dx + dz * dz < 1.2f * 1.2f) { tooClose = true; break; }
                }
                if (tooClose) continue;

                Vector3 pos = new Vector3(x, h, z);
                float roll = Rnd(rng);
                bool beach = h < 0.75f && r > rc - 4.5f;

                if (beach)
                {
                    if (roll < 0.35f) AddPalm(mb, pos, Rnd(rng, 0.9f, 1.3f), rng);
                    else if (roll < 0.5f) AddRock(mb, pos, Rnd(rng, 0.25f, 0.45f), rng, "#8d8578", "#bdb4a2");
                    else continue;
                }
                else
                {
                    if (roll < 0.58f) AddConifer(mb, pos, Rnd(rng, 0.8f, 1.4f), rng);
                    else if (roll < 0.8f) AddBush(mb, pos, Rnd(rng, 0.8f, 1.3f), rng);
                    else AddRock(mb, pos, Rnd(rng, 0.35f, 0.8f), rng, "#6d6a64", "#9b968c");
                }
                placed.Add(pos);
            }

            // камни, торчащие из воды у берега
            for (int k = 0; k < 160; k++)
            {
                float ang = Rnd(rng, 0f, Mathf.PI * 2f);
                float rc = IOWIslandShape.CoastRadius(ang);
                float r = rc + Rnd(rng, -0.5f, 3.5f);
                float x = Mathf.Cos(ang) * r, z = Mathf.Sin(ang) * r;
                float ws;
                float h = IOWIslandShape.Final(x, z, out ws);
                if (h > -0.1f || h < -1.3f) continue;
                AddRock(mb, new Vector3(x, 0.0f, z), Rnd(rng, 0.35f, 0.85f), rng, "#5f5c57", "#8d887e");
            }

            return mb.ToMesh("DecorProps");
        }
    }
}
