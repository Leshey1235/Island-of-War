using UnityEngine;

namespace IslandOfWar.EditorTools
{
    public struct BridgeInfo
    {
        public int zone;     // индекс зоны (row*5+col)
        public Vector2 J;    // центр моста
        public Vector2 L, R; // концы пролёта через фьорд (на берегах соседних лопастей)
        public Vector2 A;    // конец отростка к кресту
    }

    /// <summary>
    /// Форма карты. Центральный крест + 4 угловые лопасти (база + 3 ресурсные зоны), между ними фьорды,
    /// через которые переброшены мосты (тактические зоны). Территории зон - не квадраты, а извилистые
    /// области (диаграмма Вороного с деформацией), всё симметрично при повороте на 90 градусов.
    /// </summary>
    public static class IOWIslandShape
    {
        public const float Cell = 16f;
        public const float SeaDepth = 3.8f;
        public const float DepthMax = 3.0f;
        public const float TerrainHalf = 64f;
        public const float MapHalf = 100f;
        public const float BridgeDeckY = 2.4f;
        public const float BridgeWidth = 3.4f;
        public const int SiteCount = 21;

        const ZoneType B = ZoneType.Base;
        const ZoneType R = ZoneType.Resource;
        const ZoneType T = ZoneType.Tactical;
        const ZoneType C = ZoneType.Center;

        // индекс зоны = row * 5 + col (как в MapManager.GetZone)
        public static readonly ZoneType[,] Types =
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

        // Расстановка ресурсов (симметрична поворотом на 90 градусов для зон вокруг каждой базы):
        //  - у каждого игрока рядом с базой: дерево и еда, "третья" зона (ближняя к центру) - железо;
        //  - центр: еда посередине, дерево сверху/снизу и железо слева/справа (у каждой лопасти - по одному каждого).
        public static readonly ResourceType[,] Res =
        {
            { N, W, N, F, N },
            { F, I, W, I, W },
            { N, I, F, I, N },
            { W, I, W, I, F },
            { N, F, N, W, N },
        };

        public static readonly Vector2[] SitePos = new Vector2[SiteCount];
        public static readonly int[] SiteZone = new int[SiteCount];
        static readonly bool[] siteIsBase = new bool[SiteCount];
        static readonly float[] basePad = new float[SiteCount];
        static readonly int[] zoneSite = new int[25];
        public static readonly BridgeInfo[] Bridges = new BridgeInfo[4];
        static float centerPad;
        static bool padsReady;
        static readonly float[] tmpDist = new float[SiteCount];

        // ============================================================ утилиты
        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float N2(float x, float z, float o)
        {
            return Mathf.PerlinNoise(x + o + 200f, z + o * 1.31f + 200f);
        }

        /// <summary>Шум, инвариантный к повороту на 90 градусов (среднее по 4 поворотам).</summary>
        static float SymNoise(float x, float z, float freq, float o)
        {
            float sum = 0f;
            float px = x, pz = z;
            for (int k = 0; k < 4; k++)
            {
                sum += N2(px * freq, pz * freq, o);
                float t = px; px = -pz; pz = t; // поворот на 90
            }
            return sum * 0.25f;
        }

        // ============================================================ инициализация
        public static void Init()
        {
            padsReady = false;
            int s = 0, b = 0;
            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 5; c++)
                {
                    int idx = r * 5 + c;
                    Vector2 p = new Vector2((c - 2) * Cell, (r - 2) * Cell);
                    if (Types[r, c] == ZoneType.Tactical)
                    {
                        zoneSite[idx] = -1;
                        Vector2 outDir = p.normalized;
                        Vector2 perp = new Vector2(outDir.y, -outDir.x);
                        BridgeInfo bi = new BridgeInfo();
                        bi.zone = idx;
                        bi.J = p;
                        bi.L = p + perp * 0.65f * Cell;
                        bi.R = p - perp * 0.65f * Cell;
                        bi.A = p - outDir * 0.85f * Cell;
                        Bridges[b++] = bi;
                        continue;
                    }
                    SitePos[s] = p;
                    SiteZone[s] = idx;
                    siteIsBase[s] = Types[r, c] == ZoneType.Base;
                    zoneSite[idx] = s;
                    s++;
                }
            }

            // высоты площадок под башни баз и центр считаем по "чистому" рельефу
            for (int i = 0; i < SiteCount; i++)
                if (siteIsBase[i]) basePad[i] = HeightAt(SitePos[i].x, SitePos[i].y);
            centerPad = HeightAt(0f, 0f);
            padsReady = true;
        }

        public static bool HasSite(int zone) { return zoneSite[zone] >= 0; }
        public static int SiteIndex(int zone) { return zoneSite[zone]; }
        public static Vector2 SiteOfZone(int zone) { return SitePos[zoneSite[zone]]; }

        public static int BridgeIndexOfZone(int zone)
        {
            for (int i = 0; i < 4; i++) if (Bridges[i].zone == zone) return i;
            return -1;
        }

        public static Vector3 ZoneAnchor(int zone)
        {
            if (zoneSite[zone] >= 0)
            {
                Vector2 p = SitePos[zoneSite[zone]];
                return new Vector3(p.x, HeightAt(p.x, p.y), p.y);
            }
            int bi = BridgeIndexOfZone(zone);
            if (bi >= 0) return new Vector3(Bridges[bi].J.x, BridgeDeckY, Bridges[bi].J.y);
            return Vector3.zero;
        }

        // ============================================================ береговая линия
        static float SdRoundBox(float x, float z, float hx, float hz, float r)
        {
            float qx = Mathf.Abs(x) - (hx - r), qz = Mathf.Abs(z) - (hz - r);
            float ox = Mathf.Max(qx, 0f), oz = Mathf.Max(qz, 0f);
            return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(qx, qz), 0f) - r;
        }

        static float SdSeg(float px, float pz, float ax, float az, float bx, float bz)
        {
            float pax = px - ax, paz = pz - az, bax = bx - ax, baz = bz - az;
            float h = Mathf.Clamp01((pax * bax + paz * baz) / (bax * bax + baz * baz));
            float dx = pax - bax * h, dz = paz - baz * h;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Расстояние до берега в метрах: отрицательное - суша, положительное - море.</summary>
        public static float CoastSdf(float x, float z)
        {
            float u = x / Cell, v = z / Cell;

            // крест в центре
            float d = Mathf.Min(SdRoundBox(u, v, 1.5f, 0.5f, 0.2f), SdRoundBox(u, v, 0.5f, 1.5f, 0.2f));

            // четыре угловые лопасти (эталон в углу (-1.5,-1.5), остальные - поворотом)
            float px = u, pz = v;
            for (int k = 0; k < 4; k++)
            {
                d = Mathf.Min(d, SdRoundBox(px + 1.5f, pz + 1.5f, 1.2f, 1.2f, 0.6f));
                float t = px; px = -pz; pz = t;
            }

            float meters = d * Cell;
            meters -= (SymNoise(x, z, 0.06f, 5.5f) - 0.5f) * 2f * 12f; // извилистый берег
            return meters;
        }

        public static float CoastT(float x, float z) { return -CoastSdf(x, z); }

        static float Cliff(float x, float z)
        {
            return Smooth(0.5f, 0.55f, SymNoise(x, z, 0.035f, 9.9f));
        }

        // ============================================================ деформированные территории
        static void Disp0(float x, float z, out float dx, out float dz)
        {
            dx = (N2(x * 0.045f, z * 0.045f, 3.1f) - 0.5f) * 2f * 6f + (N2(x * 0.11f, z * 0.11f, 7.7f) - 0.5f) * 2f * 2.2f;
            dz = (N2(x * 0.045f, z * 0.045f, 13.3f) - 0.5f) * 2f * 6f + (N2(x * 0.11f, z * 0.11f, 17.9f) - 0.5f) * 2f * 2.2f;
        }

        /// <summary>Симметричная деформация плоскости (эквивариантна повороту на 90 градусов).</summary>
        public static void Warp(float x, float z, out float wx, out float wz)
        {
            float ax = 0f, az = 0f;
            float px = x, pz = z;
            for (int k = 0; k < 4; k++)
            {
                float dx, dz;
                Disp0(px, pz, out dx, out dz);
                float rx = dx, rz = dz;
                for (int j = 0; j < k; j++) { float t = rx; rx = rz; rz = -t; } // обратный поворот смещения
                ax += rx; az += rz;
                float tt = px; px = -pz; pz = tt; // поворот точки
            }
            ax *= 0.25f * 1.6f;
            az *= 0.25f * 1.6f;
            float m = Mathf.Sqrt(ax * ax + az * az);
            float lim = 0.36f * Cell;
            if (m > lim) { ax *= lim / m; az *= lim / m; }
            wx = x + ax;
            wz = z + az;
        }

        public static void Distances(float wx, float wz, float[] d, int off)
        {
            for (int i = 0; i < SiteCount; i++)
            {
                float dx = wx - SitePos[i].x, dz = wz - SitePos[i].y;
                d[off + i] = Mathf.Sqrt(dx * dx + dz * dz);
            }
        }

        public static void Nearest(float[] d, int off, out int n1, out int n2, out float margin)
        {
            int a = -1, b = -1;
            float da = float.MaxValue, db = float.MaxValue;
            for (int i = 0; i < SiteCount; i++)
            {
                float v = d[off + i];
                if (v < da) { b = a; db = da; a = i; da = v; }
                else if (v < db) { b = i; db = v; }
            }
            n1 = a; n2 = b;
            margin = (db - da) * 0.5f;
        }

        // ============================================================ рельеф по типам зон
        static float ZoneOffset(int zone)
        {
            ZoneType t = Types[zone / 5, zone % 5];
            if (t == ZoneType.Base) return 0.9f;
            ResourceType r = Res[zone / 5, zone % 5];
            if (t == ZoneType.Center)
            {
                if (r == ResourceType.Iron) return 2.7f;
                if (r == ResourceType.Wood) return 1.9f;
                return 1.5f;
            }
            if (r == ResourceType.Wood) return 1.3f;
            if (r == ResourceType.Food) return 0.8f;
            if (r == ResourceType.Iron) return 2.1f;
            return 1.0f;
        }

        static float ZoneRelief(int zone)
        {
            ZoneType t = Types[zone / 5, zone % 5];
            if (t == ZoneType.Base) return 0.35f;
            ResourceType r = Res[zone / 5, zone % 5];
            if (t == ZoneType.Center)
            {
                if (r == ResourceType.Iron) return 1.4f;
                if (r == ResourceType.Wood) return 0.8f;
                return 0.35f;
            }
            if (r == ResourceType.Wood) return 1.0f;
            if (r == ResourceType.Food) return 0.3f;
            if (r == ResourceType.Iron) return 1.5f;
            return 0.6f;
        }

        static float LandHeight(float x, float z, float t, int s1, int s2, float margin)
        {
            float cliff = Cliff(x, z);
            float ramp = Mathf.Lerp(5.0f, 2.2f, cliff);
            float shoreH = Mathf.Lerp(0.6f, 1.6f, cliff);
            float s = Smooth(0f, ramp, t);
            float mask = Smooth(0f, 14f, t);

            float b = 0.5f - 0.5f * Smooth(0f, 3f, margin);
            float off = Mathf.Lerp(ZoneOffset(SiteZone[s1]), ZoneOffset(SiteZone[s2]), b);
            float rs = Mathf.Lerp(ZoneRelief(SiteZone[s1]), ZoneRelief(SiteZone[s2]), b);

            float relief = (SymNoise(x, z, 0.022f, 1.7f) - 0.5f) * 2f * 2.6f * 1.8f
                         + (SymNoise(x, z, 0.07f, 8.3f) - 0.5f) * 2f * 1.0f * 1.8f;

            float h = s * shoreH + mask * (off + relief * rs);

            // внутренняя суша не проваливается до уровня пляжа: ниже этого "пола" только у самой воды
            float floorH = Smooth(0.5f, 8f, t) * 1.0f;
            h = Mathf.Max(h, floorH);
            return h;
        }

        static float ApplyPads(float x, float z, float h, float t)
        {
            if (!padsReady) return h;

            for (int i = 0; i < SiteCount; i++)
            {
                if (!siteIsBase[i]) continue;
                float dx = x - SitePos[i].x, dz = z - SitePos[i].y;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 10f) h = Mathf.Lerp(h, basePad[i], 1f - Smooth(5f, 10f, d));
            }

            float dc = Mathf.Sqrt(x * x + z * z);
            if (dc < 13f) h = Mathf.Lerp(h, centerPad, 1f - Smooth(7f, 13f, dc));

            float reach = BridgeWidth * 1.6f;
            for (int k = 0; k < 4; k++)
            {
                BridgeInfo b = Bridges[k];
                float d1 = SdSeg(x, z, b.L.x, b.L.y, b.R.x, b.R.y);
                float d2 = SdSeg(x, z, b.J.x, b.J.y, b.A.x, b.A.y);
                float d = Mathf.Min(d1, d2);
                if (d < reach)
                {
                    float w = (1f - Smooth(BridgeWidth * 0.55f, reach, d)) * Smooth(0.5f, 4f, t);
                    h = Mathf.Lerp(h, BridgeDeckY - 0.18f, w);
                }
            }
            return h;
        }

        // ============================================================ главный расчёт
        /// <summary>Высота + данные территории. dist (если не null) получает расстояния до 21 центра в деформированном пространстве.</summary>
        public static float Eval(float x, float z, float[] dist, int off,
            out float t, out int s1, out int s2, out float margin)
        {
            t = -CoastSdf(x, z);

            float wx, wz;
            Warp(x, z, out wx, out wz);
            float[] dd = dist;
            int o = off;
            if (dd == null) { dd = tmpDist; o = 0; }
            Distances(wx, wz, dd, o);
            Nearest(dd, o, out s1, out s2, out margin);

            if (t <= 0f) return -SeaDepth * Smooth(0f, 14f, -t);

            float h = LandHeight(x, z, t, s1, s2, margin);
            return ApplyPads(x, z, h, t);
        }

        public static float HeightAt(float x, float z)
        {
            float t, m; int s1, s2;
            return Eval(x, z, null, 0, out t, out s1, out s2, out m);
        }

        public static float Probe(float x, float z, out float t, out int zone)
        {
            float m; int s1, s2;
            float h = Eval(x, z, null, 0, out t, out s1, out s2, out m);
            zone = SiteZone[s1];
            return h;
        }

        /// <summary>Быстрая высота только для моря (суша = 1) - для карты глубины океана.</summary>
        public static float SeaFast(float x, float z)
        {
            float t = -CoastSdf(x, z);
            return t <= 0f ? -SeaDepth * Smooth(0f, 14f, -t) : 1f;
        }

        public static float BridgeDistance(float x, float z)
        {
            float best = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                BridgeInfo b = Bridges[k];
                best = Mathf.Min(best, SdSeg(x, z, b.L.x, b.L.y, b.R.x, b.R.y));
                best = Mathf.Min(best, SdSeg(x, z, b.J.x, b.J.y, b.A.x, b.A.y));
            }
            return best;
        }
    }
}
