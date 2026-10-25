using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandOfWar.EditorTools
{
    /// <summary>
    /// Накопитель low-poly геометрии: плоские нормали, цвет на каждую вершину.
    /// Из него собираются плитки зон, деревья, камни, дома и т.д.
    /// </summary>
    public sealed class IOWMeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<int> tris = new List<int>();

        // ------------------------------------------------------------ треугольники
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            norms.Add(n); norms.Add(n); norms.Add(n);
            cols.Add(ca); cols.Add(cb); cols.Add(cc);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>Нормаль всегда смотрит от точки inside (для выпуклых тел порядок вершин не важен).</summary>
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            Vector3 centroid = (a + b + c) / 3f;
            if (Vector3.Dot(n, centroid - inside) < 0f) Tri(a, c, b, ca, cc, cb);
            else Tri(a, b, c, ca, cb, cc);
        }

        /// <summary>Двусторонний треугольник (листья пальмы).</summary>
        public void TriBoth(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            Tri(a, b, c, ca, cb, cc);
            Tri(a, c, b, ca, cc, cb);
        }

        public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Color ca, Color cb, Color cc, Color cd, Vector3 inside)
        {
            TriOut(a, b, c, ca, cb, cc, inside);
            TriOut(a, c, d, ca, cc, cd, inside);
        }

        // ------------------------------------------------------------ примитивы
        /// <summary>Параллелепипед с поворотом вокруг Y. Цвет: снизу bottomCol, сверху topCol.</summary>
        public void Box(Vector3 center, Vector3 size, float yawDeg, Color bottomCol, Color topCol)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 h = size * 0.5f;
            Vector3[] p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3 o = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                p[i] = center + q * o;
            }
            AddHexFaces(p, bottomCol, topCol, center);
        }

        /// <summary>Усечённая пирамида/колос: основание baseHalf, верх topHalf со смещением topShift.</summary>
        public void Frustum(Vector3 baseCenter, float baseHalf, float topHalf, float height, Vector3 topShift,
            float yawDeg, Color bottomCol, Color topCol)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3[] p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                bool top = (i & 2) != 0;
                float hx = (i & 1) == 0 ? -1f : 1f;
                float hz = (i & 4) == 0 ? -1f : 1f;
                float hs = top ? topHalf : baseHalf;
                Vector3 o = new Vector3(hx * hs, top ? height : 0f, hz * hs);
                if (top) o += topShift;
                p[i] = baseCenter + q * o;
            }
            AddHexFaces(p, bottomCol, topCol, baseCenter + q * new Vector3(0f, height * 0.5f, 0f));
        }

        void AddHexFaces(Vector3[] p, Color bottomCol, Color topCol, Vector3 inside)
        {
            int[][] f =
            {
                new[] { 0, 1, 3, 2 }, new[] { 4, 5, 7, 6 },
                new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 },
                new[] { 0, 2, 6, 4 }, new[] { 1, 3, 7, 5 }
            };
            for (int k = 0; k < 6; k++)
            {
                int a = f[k][0], b = f[k][1], c = f[k][2], d = f[k][3];
                QuadOut(p[a], p[b], p[c], p[d],
                    (a & 2) == 0 ? bottomCol : topCol, (b & 2) == 0 ? bottomCol : topCol,
                    (c & 2) == 0 ? bottomCol : topCol, (d & 2) == 0 ? bottomCol : topCol, inside);
            }
        }

        /// <summary>Четырёхгранная трубка от a до b (колосья, шипы). rb = 0 даёт острие.</summary>
        public void Tube4(Vector3 a, Vector3 b, float ra, float rb, Color ca, Color cb, float twistDeg)
        {
            Vector3 axis = b - a;
            if (axis.sqrMagnitude < 1e-10f) return;
            Vector3 ax = axis.normalized;
            Vector3 side = Vector3.Cross(ax, Mathf.Abs(ax.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            Vector3 up2 = Vector3.Cross(ax, side);
            Quaternion q = Quaternion.AngleAxis(twistDeg, ax);
            side = q * side;
            up2 = q * up2;

            Vector3[] d =
            {
                (side + up2) * 0.7071f, (-side + up2) * 0.7071f,
                (-side - up2) * 0.7071f, (side - up2) * 0.7071f
            };
            Vector3 inside = (a + b) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                int i2 = (i + 1) % 4;
                QuadOut(a + d[i] * ra, a + d[i2] * ra, b + d[i2] * rb, b + d[i] * rb, ca, ca, cb, cb, inside);
            }
        }

        /// <summary>Цилиндр/конус. rTop = 0 даёт конус.</summary>
        public void Cylinder(Vector3 baseCenter, float rBase, float rTop, float height, int seg, float yawDeg,
            Color bottomCol, Color topCol, bool capTop, bool capBottom)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 top = baseCenter + Vector3.up * height;
            Vector3 inside = baseCenter + Vector3.up * (height * 0.5f);
            for (int i = 0; i < seg; i++)
            {
                float a0 = (i / (float)seg) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)seg) * Mathf.PI * 2f;
                Vector3 d0 = q * new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = q * new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 b0 = baseCenter + d0 * rBase, b1 = baseCenter + d1 * rBase;
                Vector3 t0 = top + d0 * rTop, t1 = top + d1 * rTop;
                QuadOut(b0, b1, t1, t0, bottomCol, bottomCol, topCol, topCol, inside);
                if (capTop && rTop > 0f) TriOut(top, t0, t1, topCol, topCol, topCol, inside);
                if (capBottom) TriOut(baseCenter, b0, b1, bottomCol, bottomCol, bottomCol, inside);
            }
        }

        public void Cone(Vector3 baseCenter, float r, float h, int seg, float yawDeg, Color baseCol, Color tipCol, bool cap)
        {
            Cylinder(baseCenter, r, 0f, h, seg, yawDeg, baseCol, tipCol, false, cap);
        }

        /// <summary>Плоский диск, смотрит вверх (контактные тени).</summary>
        public void Disc(Vector3 center, float r, int seg, Color col)
        {
            Vector3 inside = center - Vector3.up;
            for (int i = 0; i < seg; i++)
            {
                float a0 = (i / (float)seg) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)seg) * Mathf.PI * 2f;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r;
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
                TriOut(center, p0, p1, col, col, col, inside);
            }
        }

        /// <summary>Квадратная рамка на высоте y (рамка владельца / выделения зоны).</summary>
        public void SquareFrame(float outerHalf, float innerHalf, float y, Color col)
        {
            Vector3 inside = new Vector3(0f, y - 1f, 0f);
            Vector3[] o =
            {
                new Vector3(-outerHalf, y, -outerHalf), new Vector3(outerHalf, y, -outerHalf),
                new Vector3(outerHalf, y, outerHalf), new Vector3(-outerHalf, y, outerHalf)
            };
            Vector3[] n =
            {
                new Vector3(-innerHalf, y, -innerHalf), new Vector3(innerHalf, y, -innerHalf),
                new Vector3(innerHalf, y, innerHalf), new Vector3(-innerHalf, y, innerHalf)
            };
            for (int k = 0; k < 4; k++)
            {
                int k2 = (k + 1) % 4;
                QuadOut(o[k], o[k2], n[k2], n[k], col, col, col, col, inside);
            }
        }

        // ------------------------------------------------------------ камень (икосфера с шумом)
        static readonly Vector3[] IcoVerts = BuildIco();

        static readonly int[] IcoFaces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        static Vector3[] BuildIco()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] v =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized;
            return v;
        }

        public void Rock(Vector3 center, float radius, Vector3 squash, int seed, float yawDeg, Color baseCol, Color topCol)
        {
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            for (int f = 0; f < IcoFaces.Length; f += 3)
            {
                Vector3 a = IcoVerts[IcoFaces[f]], b = IcoVerts[IcoFaces[f + 1]], c = IcoVerts[IcoFaces[f + 2]];
                Vector3 ab = ((a + b) * 0.5f).normalized;
                Vector3 bc = ((b + c) * 0.5f).normalized;
                Vector3 ca = ((c + a) * 0.5f).normalized;
                RockTri(a, ab, ca, center, radius, squash, seed, q, baseCol, topCol);
                RockTri(b, bc, ab, center, radius, squash, seed, q, baseCol, topCol);
                RockTri(c, ca, bc, center, radius, squash, seed, q, baseCol, topCol);
                RockTri(ab, bc, ca, center, radius, squash, seed, q, baseCol, topCol);
            }
        }

        void RockTri(Vector3 d0, Vector3 d1, Vector3 d2, Vector3 center, float radius, Vector3 squash,
            int seed, Quaternion q, Color baseCol, Color topCol)
        {
            TriOut(RockPoint(d0, center, radius, squash, seed, q),
                   RockPoint(d1, center, radius, squash, seed, q),
                   RockPoint(d2, center, radius, squash, seed, q),
                   RockColor(d0, seed, baseCol, topCol), RockColor(d1, seed, baseCol, topCol),
                   RockColor(d2, seed, baseCol, topCol), center);
        }

        static float RockNoise(Vector3 d, int seed)
        {
            return Mathf.PerlinNoise(d.x * 1.8f + 10f + seed * 7.13f, d.y * 1.4f + d.z * 1.8f + 10f + seed * 3.1f);
        }

        static Vector3 RockPoint(Vector3 d, Vector3 center, float radius, Vector3 squash, int seed, Quaternion q)
        {
            float rr = radius * (0.7f + 0.55f * RockNoise(d, seed));
            Vector3 o = new Vector3(d.x * squash.x, Mathf.Max(d.y, -0.35f) * squash.y, d.z * squash.z) * rr;
            return center + q * o;
        }

        static Color RockColor(Vector3 d, int seed, Color baseCol, Color topCol)
        {
            Color c = Color.Lerp(baseCol, topCol, Mathf.Clamp01(d.y * 0.5f + 0.55f));
            float k = 0.88f + 0.12f * RockNoise(d * 1.7f, seed + 5);
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        // ------------------------------------------------------------ результат
        public Mesh ToMesh(string name) { return ToMesh(name, Vector3.zero); }

        /// <summary>Меш со сдвигом: вершины в мировых координатах переводятся в локальные (root зоны стоит в anchor).</summary>
        public Mesh ToMesh(string name, Vector3 offset)
        {
            Mesh m = new Mesh();
            m.name = name;
            m.indexFormat = IndexFormat.UInt32;
            if (offset != Vector3.zero)
            {
                List<Vector3> shifted = new List<Vector3>(verts.Count);
                for (int i = 0; i < verts.Count; i++) shifted.Add(verts[i] - offset);
                m.SetVertices(shifted);
            }
            else m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetColors(cols);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
