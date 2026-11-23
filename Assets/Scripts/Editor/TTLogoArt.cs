#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Desenha proceduralmente o "c" da logo: um taco de sinuca quebrado em três pedaços
    /// formando a letra, com ponta azul, virola branca, madeira clara, cabo escuro e anéis dourados.
    /// </summary>
    public static class TTLogoArt
    {
        struct Piece
        {
            public Vector2 a, b;
            public float wa, wb;
            public bool jagA, jagB;
            public int kind;   // 0 = ponta, 1 = meio, 2 = cabo
            public float seed;
            // calculados
            public Vector2 dir, perp;
            public float len;
        }

        static Piece[] pieces;

        static Piece Make(Vector2 a, Vector2 b, float wa, float wb, bool jagA, bool jagB, int kind, float seed)
        {
            var p = new Piece { a = a, b = b, wa = wa, wb = wb, jagA = jagA, jagB = jagB, kind = kind, seed = seed };
            Vector2 d = b - a;
            p.len = d.magnitude;
            p.dir = d / p.len;
            p.perp = new Vector2(-p.dir.y, p.dir.x);
            return p;
        }

        static float Tri(float x) => Mathf.Abs(x - Mathf.Floor(x) - 0.5f) * 2f;

        static float Jag(float v, float w, float seed)
        {
            float amp = 0.85f * w;
            return amp * (0.75f * Tri(v * 0.085f + seed) + 0.4f * Tri(v * 0.23f + seed * 1.7f)) + v * 0.18f * (seed > 0.5f ? 1f : -1f);
        }

        // Retorna true se o ponto está dentro da peça e preenche cor e distância à quebra
        static bool Sample(in Piece p, Vector2 pt, out Color col, out float breakDist)
        {
            col = Color.clear; breakDist = 99f;
            Vector2 rel = pt - p.a;
            float u = Vector2.Dot(rel, p.dir);
            float v = Vector2.Dot(rel, p.perp);
            float t = Mathf.Clamp01(u / p.len);
            float w = Mathf.Lerp(p.wa, p.wb, t);
            if (Mathf.Abs(v) > w) return false;

            float uMin = 0f, uMax = p.len;
            if (p.jagA) uMin = Jag(v, w, p.seed) + 4f;
            else { float cap = 0.5f * w; uMin = cap * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - (v / w) * (v / w)))); }
            if (p.jagB) uMax = p.len - Jag(v, w, p.seed + 0.37f) - 4f;
            else { float cap = 0.5f * w; uMax = p.len - cap * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - (v / w) * (v / w)))); }
            if (u < uMin || u > uMax) return false;

            if (p.jagA) breakDist = Mathf.Min(breakDist, u - uMin);
            if (p.jagB) breakDist = Mathf.Min(breakDist, uMax - u);

            // ---- cor base por seção ----
            Color baseC;
            float distFromA = u, distFromB = p.len - u;
            float grain = TTDraw.Fbm(u * 0.035f, v * 0.55f + p.seed * 9f, 4, 3);
            Color maple = Color.Lerp(new Color(0.80f, 0.60f, 0.33f), new Color(0.95f, 0.80f, 0.52f), grain);
            Color dark = Color.Lerp(new Color(0.17f, 0.075f, 0.045f), new Color(0.30f, 0.14f, 0.075f), grain);
            Color gold = new Color(0.90f, 0.72f, 0.28f);

            if (p.kind == 0)
            {
                if (distFromA < 11f) baseC = new Color(0.24f, 0.45f, 0.86f);                     // ponta com giz azul
                else if (distFromA < 14f) baseC = new Color(0.28f, 0.17f, 0.10f);                // couro
                else if (distFromA < 46f) baseC = new Color(0.96f, 0.94f, 0.88f);                // virola branca
                else if (distFromA < 50f) baseC = gold;                                          // fio de latão
                else baseC = maple;
            }
            else if (p.kind == 1) baseC = maple;
            else
            {
                if (distFromB < 16f) baseC = new Color(0.07f, 0.06f, 0.06f);                     // borracha do cabo
                else if (distFromA < 26f) baseC = maple;
                else if (distFromA < 32f) baseC = dark * 0.8f;
                else baseC = dark;
                float ringPos = p.len * 0.55f;
                if (Mathf.Abs(distFromA - ringPos) < 4.5f) baseC = gold;
                else if (Mathf.Abs(distFromA - ringPos - 11f) < 2.2f) baseC = new Color(0.93f, 0.9f, 0.82f);
                float ring2 = p.len * 0.82f;
                if (Mathf.Abs(distFromA - ring2) < 3.5f) baseC = gold;
                // pontas de madeira clara (inlay) no início do cabo escuro
                if (distFromA > 32f && distFromA < 72f)
                {
                    float tip = 1f - Mathf.Abs(v) / w;
                    float inlay = Mathf.Abs(((distFromA - 32f) / 40f) * 2f - 1f);
                    if (Mathf.Abs(v) < w * 0.35f * (1f - inlay)) baseC = maple;
                }
            }

            // ---- iluminação cilíndrica ----
            float nv = v / w;
            float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nv * nv));
            Vector2 n2 = p.perp * nv;
            Vector3 n = new Vector3(n2.x, n2.y, nz);
            Vector3 L = new Vector3(-0.5f, -0.58f, 0.64f).normalized;
            float lam = Mathf.Clamp01(Vector3.Dot(n, L));
            Vector3 H = (L + Vector3.forward).normalized;
            float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, H)), 36f);
            float shade = 0.38f + 0.78f * lam;
            Color c = baseC * shade;
            bool metal = baseC == gold;
            c += Color.white * spec * (metal ? 0.65f : 0.32f);

            // fibras claras nas quebras
            if (breakDist < 9f)
            {
                float k = 1f - breakDist / 9f;
                c = Color.Lerp(c, new Color(0.98f, 0.90f, 0.72f) * (0.7f + 0.3f * lam), k * 0.85f);
            }
            // fissura escura na linha de quebra
            if (breakDist < 2.2f) c *= 0.4f;

            c.a = 1f;
            col = c;
            return true;
        }

        public static void Generate()
        {
            pieces = new[]
            {
                Make(new Vector2(124, 146), new Vector2(116, 404), 27f, 31f, true, true, 1, 0.13f),   // meio (esquerda)
                Make(new Vector2(456, 104), new Vector2(146, 138), 13f, 23f, false, true, 0, 0.61f),  // ponta (topo)
                Make(new Vector2(146, 394), new Vector2(456, 420), 35f, 45f, true, false, 2, 0.83f)   // cabo (base)
            };

            const int S = 512, SS = 4;
            var rgb = new Color[S * S];
            var alpha = new float[S * S];
            var acc = new Vector4[S * S];

            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Vector4 sum = Vector4.zero;
                    float hits = 0f;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            Vector2 pt = new Vector2(x + (sx + 0.5f) / SS, y + (sy + 0.5f) / SS);
                            Color top = Color.clear; bool found = false;
                            for (int i = 0; i < pieces.Length; i++)
                            {
                                if (Sample(pieces[i], pt, out Color col, out float bd)) { top = col; found = true; }
                            }
                            if (found) { sum += new Vector4(top.r, top.g, top.b, 1f); hits += 1f; }
                        }
                    float a = hits / (SS * SS);
                    alpha[y * S + x] = a;
                    acc[y * S + x] = hits > 0f ? new Vector4(sum.x / hits, sum.y / hits, sum.z / hits, a) : Vector4.zero;
                }

            // contorno escuro (dilatação circular da máscara)
            var tex = TTDraw.New(S, S);
            const int R = 6;
            Color outline = new Color(0.075f, 0.04f, 0.025f, 1f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float maxA = 0f;
                    for (int dy = -R; dy <= R; dy++)
                    {
                        int yy = y + dy; if (yy < 0 || yy >= S) continue;
                        for (int dx = -R; dx <= R; dx++)
                        {
                            if (dx * dx + dy * dy > R * R) continue;
                            int xx = x + dx; if (xx < 0 || xx >= S) continue;
                            float a = alpha[yy * S + xx];
                            if (a > maxA) maxA = a;
                        }
                    }
                    Vector4 f = acc[y * S + x];
                    Color fill = new Color(f.x, f.y, f.z, f.w);
                    Color o = new Color(outline.r, outline.g, outline.b, maxA);
                    Color result = TTDraw.Over(o, fill);
                    // textura em coordenadas Unity (y para cima)
                    tex.SetPixel(x, S - 1 - y, result);
                }

            const string path = "Assets/Textures/UI/logo_cue_c.png";
            TTDraw.SavePng(tex, path);
            TTDraw.ImportSprite(path, Vector4.zero);
        }
    }
}
#endif
