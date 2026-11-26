#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>Gera malhas por revolução (taco, luminária, pernas, anel da caçapa) e as salva em Assets/Models.</summary>
    public static class TTMeshGen
    {
        class Profile
        {
            public readonly List<float> r = new List<float>(), y = new List<float>();
            public readonly List<int> sub = new List<int>();
            public readonly List<bool> smooth = new List<bool>();
            public void Add(float radius, float height, int submesh = 0, bool smoothNormal = true)
            {
                r.Add(radius); y.Add(height); sub.Add(submesh); smooth.Add(smoothNormal);
            }
        }

        const string Dir = "Assets/Models/";

        public static Mesh Get(string name) => AssetDatabase.LoadAssetAtPath<Mesh>(Dir + name + ".asset");

        public static void GenerateAll()
        {
            Save(Cue(), "Cue");
            Save(LampShade(), "LampShade");
            Save(TableLeg(), "TableLeg");
            Save(PocketRing(), "PocketRing");
            Save(StoolPole(), "StoolPole");
            AssetDatabase.SaveAssets();
        }

        static void Save(Mesh m, string name)
        {
            string path = Dir + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { EditorUtility.CopySerialized(m, existing); Object.DestroyImmediate(m); }
            else AssetDatabase.CreateAsset(m, path);
        }

        static Mesh Lathe(Profile p, int segs, string name)
        {
            int n = p.r.Count;
            int segCount = n - 1;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
            var tris = new Dictionary<int, List<int>>();

            // normais 2D (nr, ny) de cada segmento: rotação de 90° da tangente
            var sn = new Vector2[segCount];
            float[] arc = new float[n];
            for (int k = 0; k < segCount; k++)
            {
                float dr = p.r[k + 1] - p.r[k], dy = p.y[k + 1] - p.y[k];
                float len = Mathf.Sqrt(dr * dr + dy * dy);
                sn[k] = len > 1e-6f ? new Vector2(dy, -dr) / len : Vector2.up;
                arc[k + 1] = arc[k] + len;
            }

            for (int k = 0; k < segCount; k++)
            {
                Vector2 n0 = sn[k], n1 = sn[k];
                if (p.smooth[k] && k > 0) n0 = (sn[k - 1] + sn[k]).normalized;
                if (p.smooth[k + 1] && k < segCount - 1) n1 = (sn[k] + sn[k + 1]).normalized;
                int baseIndex = verts.Count;
                for (int ring = 0; ring < 2; ring++)
                {
                    int pi = k + ring;
                    Vector2 nn = ring == 0 ? n0 : n1;
                    for (int i = 0; i <= segs; i++)
                    {
                        float th = (float)i / segs * Mathf.PI * 2f;
                        float c = Mathf.Cos(th), s = Mathf.Sin(th);
                        verts.Add(new Vector3(p.r[pi] * c, p.y[pi], p.r[pi] * s));
                        norms.Add(new Vector3(nn.x * c, nn.y, nn.x * s).normalized);
                        uvs.Add(new Vector2((float)i / segs, arc[pi]));
                    }
                }
                int sm = p.sub[k + 1];
                if (!tris.ContainsKey(sm)) tris[sm] = new List<int>();
                var list = tris[sm];
                for (int i = 0; i < segs; i++)
                {
                    int a = baseIndex + i, b = baseIndex + i + 1, c2 = baseIndex + segs + 1 + i, d = baseIndex + segs + 1 + i + 1;
                    list.Add(a); list.Add(c2); list.Add(b);
                    list.Add(b); list.Add(c2); list.Add(d);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
            int maxSub = 0; foreach (var kv in tris) maxSub = Mathf.Max(maxSub, kv.Key);
            mesh.subMeshCount = maxSub + 1;
            for (int s = 0; s <= maxSub; s++)
                mesh.SetTriangles(tris.ContainsKey(s) ? tris[s] : new List<int>(), s);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // submeshes: 0 borracha, 1 madeira escura, 2 dourado, 3 maple, 4 virola branca, 5 ponta azul
        static Mesh Cue()
        {
            var p = new Profile();
            p.Add(0f, 0f, 0, false);
            p.Add(0.0128f, 0f, 0, false);
            p.Add(0.0148f, 0.006f, 0, true);
            p.Add(0.0152f, 0.03f, 0, false);
            // cabo escuro
            p.Add(0.0152f, 0.03f, 1, false);
            p.Add(0.0151f, 0.24f, 1, false);
            // anel dourado 1
            p.Add(0.0156f, 0.24f, 2, false); p.Add(0.0156f, 0.256f, 2, false);
            p.Add(0.0150f, 0.256f, 1, false); p.Add(0.0148f, 0.43f, 1, false);
            // anel dourado 2
            p.Add(0.0153f, 0.43f, 2, false); p.Add(0.0153f, 0.438f, 2, false);
            p.Add(0.0147f, 0.438f, 1, false); p.Add(0.0146f, 0.56f, 1, false);
            // junta metálica
            p.Add(0.0150f, 0.56f, 2, false); p.Add(0.0150f, 0.576f, 2, false);
            // eixo de maple (afunila até a ponta)
            p.Add(0.0140f, 0.576f, 3, false); p.Add(0.0070f, 1.40f, 3, true);
            // virola
            p.Add(0.0070f, 1.40f, 4, false); p.Add(0.0069f, 1.438f, 4, false);
            // ponta com giz azul
            p.Add(0.0069f, 1.438f, 5, false); p.Add(0.0068f, 1.452f, 5, true);
            p.Add(0.0055f, 1.4575f, 5, true); p.Add(0.0025f, 1.4595f, 5, true); p.Add(0f, 1.46f, 5, true);
            return Lathe(p, 20, "Cue");
        }

        // submesh 0 = esmalte externo, 1 = interior claro
        static Mesh LampShade()
        {
            var p = new Profile();
            const int N = 14;
            for (int i = 0; i <= N; i++)
            {
                float phi = i / (float)N * Mathf.PI * 0.5f;
                p.Add(0.045f + 0.285f * Mathf.Cos(phi), 0.22f * Mathf.Sin(phi), 0, true);
            }
            // tampa do topo
            p.Add(0.036f, 0.228f, 0, false);
            for (int i = N; i >= 0; i--)
            {
                float phi = i / (float)N * Mathf.PI * 0.5f;
                p.Add(0.039f + 0.280f * Mathf.Cos(phi), 0.22f * Mathf.Sin(phi) - 0.008f, 1, true);
            }
            p.Add(0.330f, 0f, 0, false); // borda
            return Lathe(p, 40, "LampShade");
        }

        static Mesh TableLeg()
        {
            var p = new Profile();
            float[,] pts =
            {
                { 0.052f, 0.00f }, { 0.060f, 0.012f }, { 0.040f, 0.05f }, { 0.034f, 0.10f }, { 0.048f, 0.17f },
                { 0.062f, 0.23f }, { 0.060f, 0.29f }, { 0.040f, 0.36f }, { 0.036f, 0.42f }, { 0.052f, 0.50f },
                { 0.060f, 0.58f }, { 0.060f, 0.60f }
            };
            p.Add(0f, 0f, 0, false);
            for (int i = 0; i < pts.GetLength(0); i++) p.Add(pts[i, 0], pts[i, 1], 0, true);
            p.Add(0f, 0.60f, 0, false);
            return Lathe(p, 24, "TableLeg");
        }

        static Mesh PocketRing()
        {
            var p = new Profile();
            const float R = 0.068f, t = 0.016f;
            const int N = 12;
            for (int i = 0; i <= N; i++)
            {
                float a = -Mathf.PI * 0.5f + i / (float)N * Mathf.PI * 2f;
                p.Add(R + t * Mathf.Cos(a), t * Mathf.Sin(a), 0, true);
            }
            return Lathe(p, 24, "PocketRing");
        }

        static Mesh StoolPole()
        {
            var p = new Profile();
            p.Add(0f, 0f, 0, false);
            p.Add(0.20f, 0.0f, 0, false); p.Add(0.20f, 0.02f, 0, false); p.Add(0.14f, 0.05f, 0, true);
            p.Add(0.03f, 0.09f, 0, true); p.Add(0.025f, 0.30f, 0, true); p.Add(0.025f, 0.56f, 0, true);
            p.Add(0.06f, 0.60f, 0, false); p.Add(0.0f, 0.60f, 0, false);
            return Lathe(p, 24, "StoolPole");
        }
    }
}
#endif
