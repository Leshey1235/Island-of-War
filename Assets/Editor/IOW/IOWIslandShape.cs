using UnityEngine;

namespace IslandOfWar.EditorTools
{
    /// <summary>
    /// Форма острова: круглая береговая линия с шумом, холм в центре, пляж, скалы,
    /// выровненные площадки под 25 зон. Всё детерминировано - остров одинаков у всех игроков.
    /// </summary>
    public static class IOWIslandShape
    {
        public const float Cell = 4.2f;            // шаг между центрами зон
        public const float TileSize = 3.7f;        // размер плитки зоны
        public const float IslandRadius = 18.5f;   // средний радиус берега
        public const float SeaDepth = 3.8f;        // глубина дна у края карты
        public const float DepthMax = 3.0f;        // глубина, на которой вода считается "глубокой"
        public const float TerrainHalf = 36f;      // половина стороны меша рельефа
        public const float MapHalf = 64f;          // половина стороны карты глубины для океана

        static readonly float[] plateau = new float[25];

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float PN(float x, float z, float o)
        {
            return Mathf.PerlinNoise(x + o + 100f, z + o * 1.37f + 100f);
        }

        static float Fbm(float x, float z)
        {
            return PN(x * 0.11f, z * 0.11f, 17.3f) * 0.6f
                 + PN(x * 0.27f, z * 0.27f, 41.7f) * 0.3f
                 + PN(x * 0.6f, z * 0.6f, 5.1f) * 0.1f;
        }

        public static float CoastRadius(float theta)
        {
            return IslandRadius * (1f + 0.05f * Mathf.Sin(3f * theta + 0.7f)
                                      + 0.03f * Mathf.Sin(5f * theta + 2.1f)
                                      + 0.02f * Mathf.Sin(9f * theta + 4.0f));
        }

        /// <summary>0..1: где берег скалистый (обрывы), а где пологий пляж.</summary>
        public static float Cliff(float theta)
        {
            float n = PN(Mathf.Cos(theta) * 1.6f + 3f, Mathf.Sin(theta) * 1.6f + 3f, 9.9f);
            return Smooth(0.55f, 0.75f, n);
        }

        /// <summary>Рельеф без учёта площадок под зоны.</summary>
        public static float Raw(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float th = Mathf.Atan2(z, x);
            float rc = CoastRadius(th);
            float t = r / rc;

            if (t >= 1f)
            {
                float u = Smooth(0f, 0.38f, t - 1f);
                return -SeaDepth * u;
            }

            float cliff = Cliff(th);
            float ramp = Mathf.Lerp(0.20f, 0.07f, cliff);
            float shoreH = Mathf.Lerp(0.55f, 1.5f, cliff);
            float s = Smooth(0f, ramp, 1f - t);
            float inland = Mathf.Pow(Mathf.Clamp01(1f - t), 1.35f) * 2.7f;
            float inlandMask = Smooth(0f, 0.35f, 1f - t);
            float noise = (Fbm(x, z) - 0.5f) * 2.2f * inlandMask;

            float h = s * shoreH + inland + noise;
            if (t < 0.88f) h = Mathf.Max(h, 0.12f); // без внутренних озёр
            return h;
        }

        public static void Init()
        {
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                    plateau[r * 5 + c] = Mathf.Max(0.8f, Raw((c - 2) * Cell, (r - 2) * Cell) + 0.25f);
        }

        public static float Plateau(int r, int c) { return plateau[r * 5 + c]; }

        public static Vector3 ZoneCenter(int r, int c)
        {
            return new Vector3((c - 2) * Cell, plateau[r * 5 + c], (r - 2) * Cell);
        }

        /// <summary>
        /// Итоговая высота: рельеф, выровненный под плитки зон. wsum - насколько точка
        /// "занята" зонами (0 - свободная земля, 1 - под плиткой): по нему красим тропинки между зонами.
        /// </summary>
        public static float Final(float x, float z, out float wsum)
        {
            float h = Raw(x, z);
            wsum = 0f;

            int ix = Mathf.RoundToInt(x / Cell) + 2;
            int iz = Mathf.RoundToInt(z / Cell) + 2;
            float half = TileSize * 0.5f;
            float hsum = 0f;

            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = ix + dx, cz = iz + dz;
                    if (cx < 0 || cx > 4 || cz < 0 || cz > 4) continue;

                    float ox = Mathf.Max(Mathf.Abs(x - (cx - 2) * Cell) - half, 0f);
                    float oz = Mathf.Max(Mathf.Abs(z - (cz - 2) * Cell) - half, 0f);
                    float od = Mathf.Sqrt(ox * ox + oz * oz);
                    float target = plateau[cz * 5 + cx] - 0.14f;

                    if (od <= 0f)
                    {
                        wsum = 1f;
                        return target; // под плиткой - строго высота площадки
                    }

                    float w = 1f - Smooth(0f, 0.9f, od);
                    if (dx == 0 && dz == 0) w *= 3f;
                    if (w <= 0f) continue;
                    wsum += w;
                    hsum += w * target;
                }
            }

            if (wsum > 0f)
            {
                float blend = Mathf.Min(1f, wsum);
                h = Mathf.Lerp(h, hsum / wsum, blend);
                wsum = blend;
            }
            return h;
        }
    }
}
