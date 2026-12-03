using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>Malhas arredondadas geradas por código (sem modelos externos). Só visual: não altera colliders.</summary>
    public static class SoftShapes
    {
        /// <summary>
        /// Bloco arredondado. 'size' é o tamanho final no mundo; a malha é devolvida dividida por 'scale',
        /// para substituir um cubo escalado sem mexer no Transform (nem no BoxCollider).
        /// </summary>
        public static Mesh Slab(Vector3 size, float corner, float edge, Vector3 scale, int axis)
        {
            int a = (axis + 1) % 3, b = (axis + 2) % 3;
            float ha = size[a] * 0.5f, hb = size[b] * 0.5f, ht = size[axis] * 0.5f;
            float half = Mathf.Min(ha, hb);
            edge = Mathf.Max(0.0005f, Mathf.Min(edge, Mathf.Min(ht, half) * 0.98f));
            corner = Mathf.Clamp(corner, edge, half);
            const int arc = 8, bevel = 4;

            var outC = new List<Vector2>();
            var outN = new List<Vector2>();
            float[] sx = { 1, -1, -1, 1 }, sy = { 1, 1, -1, -1 };
            for (int q = 0; q < 4; q++)
                for (int i = 0; i <= arc; i++)
                {
                    float ang = (q * 90f + 90f * i / arc) * Mathf.Deg2Rad;
                    outC.Add(new Vector2(sx[q] * (ha - corner), sy[q] * (hb - corner)));
                    outN.Add(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)));
                }
            outC.Add(outC[0]);
            outN.Add(outN[0]);
            int n = outC.Count;

            var v = new List<Vector3>();
            var nr = new List<Vector3>();
            var uv = new List<Vector2>();
            void Add(Vector2 p, float h, Vector3 normalAB)
            {
                Vector3 pos = Vector3.zero, nn = Vector3.zero;
                pos[a] = p.x; pos[b] = p.y; pos[axis] = h;
                nn[a] = normalAB.x; nn[b] = normalAB.y; nn[axis] = normalAB.z;
                v.Add(new Vector3(pos.x / scale.x, pos.y / scale.y, pos.z / scale.z));
                nr.Add(Vector3.Scale(nn, scale).normalized);
                uv.Add(new Vector2(p.x / (2f * ha) + 0.5f, p.y / (2f * hb) + 0.5f));
            }

            int rings = 0;
            for (int side = 1; side >= -1; side -= 2)
                for (int j = 0; j <= bevel; j++)
                {
                    float phi = side > 0 ? 90f * (bevel - j) / bevel : -90f * j / bevel;
                    float c = Mathf.Cos(phi * Mathf.Deg2Rad), s = Mathf.Sin(phi * Mathf.Deg2Rad);
                    float inset = edge * (1f - c);
                    float h = side * (ht - edge) + edge * s;
                    for (int i = 0; i < n; i++)
                        Add(outC[i] + outN[i] * (corner - inset), h, new Vector3(outN[i].x * c, outN[i].y * c, s));
                    rings++;
                }

            var tris = new List<int>();
            void Tri(int i0, int i1, int i2)
            {
                Vector3 face = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
                if (face.sqrMagnitude < 1e-14f) return;
                if (Vector3.Dot(face, nr[i0] + nr[i1] + nr[i2]) < 0f) { int t = i1; i1 = i2; i2 = t; }
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
            }
            for (int r = 0; r < rings - 1; r++)
                for (int i = 0; i < n - 1; i++)
                {
                    int p = r * n + i;
                    Tri(p, p + 1, p + n);
                    Tri(p + 1, p + n + 1, p + n);
                }
            int top = v.Count;
            Add(Vector2.zero, ht, new Vector3(0, 0, 1));
            int bot = v.Count;
            Add(Vector2.zero, -ht, new Vector3(0, 0, -1));
            for (int i = 0; i < n - 1; i++)
            {
                Tri(top, i, i + 1);
                Tri(bot, (rings - 1) * n + i, (rings - 1) * n + i + 1);
            }
            return Finish("Slab", v, nr, uv, tris);
        }

        /// <summary>Sólido de revolução em torno de Y. profile = (raio, y), de baixo para cima.</summary>
        public static Mesh Lathe(Vector2[] profile, int seg = 24)
        {
            var v = new List<Vector3>();
            var nr = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            int m = profile.Length;
            for (int j = 0; j < m; j++)
            {
                Vector2 t = profile[Mathf.Min(j + 1, m - 1)] - profile[Mathf.Max(j - 1, 0)];
                Vector2 pn = new Vector2(t.y, -t.x).normalized;
                if (profile[j].x < 1e-5f) pn = new Vector2(0f, j == 0 ? -1f : 1f);
                for (int i = 0; i <= seg; i++)
                {
                    float ang = i * Mathf.PI * 2f / seg;
                    float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                    v.Add(new Vector3(c * profile[j].x, profile[j].y, s * profile[j].x));
                    nr.Add(new Vector3(c * pn.x, pn.y, s * pn.x).normalized);
                    uv.Add(new Vector2((float)i / seg, (float)j / (m - 1)));
                }
            }
            int w = seg + 1;
            for (int j = 0; j < m - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int p = j * w + i;
                    tris.Add(p); tris.Add(p + w); tris.Add(p + 1);
                    tris.Add(p + 1); tris.Add(p + w); tris.Add(p + w + 1);
                }
            return Finish("Lathe", v, nr, uv, tris);
        }

        /// <summary>Cápsula afunilada pendurada: de y=0 (raio r0) até y=-length (raio r1).</summary>
        public static Mesh Limb(float r0, float r1, float length)
        {
            const int k = 6;
            var p = new List<Vector2>();
            for (int i = 0; i <= k; i++)
            {
                float a = (-90f + 90f * i / k) * Mathf.Deg2Rad;
                p.Add(new Vector2(Mathf.Cos(a) * r1, -length + Mathf.Sin(a) * r1));
            }
            for (int i = 0; i <= k; i++)
            {
                float a = (90f * i / k) * Mathf.Deg2Rad;
                p.Add(new Vector2(Mathf.Cos(a) * r0, Mathf.Sin(a) * r0));
            }
            p[0] = new Vector2(0f, p[0].y);
            p[p.Count - 1] = new Vector2(0f, p[p.Count - 1].y);
            return Lathe(p.ToArray(), 16);
        }

        static Mesh Finish(string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }
    }
}
