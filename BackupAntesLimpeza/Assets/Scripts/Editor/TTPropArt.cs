#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>Texturas procedurais (feltro, madeira, papel de parede, bolas, tapete) e materiais URP do salão.</summary>
    public static class TTPropArt
    {
        const string TexDir = "Assets/Textures/Props/";
        const string MatDir = "Assets/Materials/";

        static readonly Color[] BallColors =
        {
            Color.white,
            new Color(0.97f, 0.78f, 0.08f), new Color(0.10f, 0.26f, 0.78f), new Color(0.85f, 0.11f, 0.09f),
            new Color(0.38f, 0.10f, 0.55f), new Color(0.95f, 0.42f, 0.07f), new Color(0.04f, 0.48f, 0.20f),
            new Color(0.48f, 0.08f, 0.10f), new Color(0.03f, 0.03f, 0.03f)
        };

        public static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + name + ".mat");

        public static void GenerateAll()
        {
            Felt(); WoodDark(); WoodFloor(); WallPaper(); Rug(); Chalkboard();
            for (int i = 0; i <= 15; i++) BallTexture(i);
            AssetDatabase.SaveAssets();
            CreateMaterials();
        }

        // ---------------- texturas ----------------
        static void Felt()
        {
            int s = 512; var t = TTDraw.New(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float fine = TTDraw.Fbm(x * 0.22f, y * 0.22f, 31, 2, 0);
                    float weave = 0.5f + 0.5f * Mathf.Sin(x * 1.9f) * Mathf.Sin(y * 1.9f);
                    float cloud = TTDraw.Fbm(x / 80f, y / 80f, 44, 3, 6);
                    float g = 0.74f + 0.2f * fine + 0.07f * weave + 0.2f * (cloud - 0.5f);
                    t.SetPixel(x, y, new Color(0.10f * g * 1.7f, 0.50f * g, 0.27f * g, 1f));
                }
            TTDraw.SavePng(t, TexDir + "felt.png");
            TTDraw.ImportTexture(TexDir + "felt.png");
        }

        static void WoodDark()
        {
            int s = 512; var t = TTDraw.New(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float warp = TTDraw.Fbm(x / 120f, y / 24f, 61, 3, 4) * 2.4f;
                    float rings = Mathf.Sin((y / 512f * 11f + warp) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float fiber = TTDraw.Fbm(x / 160f, y * 0.7f, 70, 3, 3);
                    float g = 0.55f + 0.30f * rings + 0.25f * fiber;
                    Color c = Color.Lerp(new Color(0.12f, 0.055f, 0.03f), new Color(0.40f, 0.20f, 0.10f), Mathf.Clamp01(g - 0.3f));
                    t.SetPixel(x, y, c);
                }
            TTDraw.SavePng(t, TexDir + "wood_dark.png");
            TTDraw.ImportTexture(TexDir + "wood_dark.png");
        }

        static void WoodFloor()
        {
            int s = 512; var t = TTDraw.New(s, s);
            int planks = 4;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int p = Mathf.Min(planks - 1, y * planks / s);
                    float local = (y % (s / planks)) / (float)(s / planks);
                    float shift = (p * 137) % 512;
                    float warp = TTDraw.Fbm((x + shift) / 130f, y / 30f, 81 + p, 3, 4) * 2.2f;
                    float rings = Mathf.Sin(((y % (s / planks)) / 128f * 3f + warp + p) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float g = 0.5f + 0.35f * rings + 0.25f * TTDraw.Fbm(x / 120f, y * 0.5f, 90 + p, 3, 3);
                    Color c = Color.Lerp(new Color(0.16f, 0.08f, 0.045f), new Color(0.42f, 0.23f, 0.12f), Mathf.Clamp01(g - 0.25f));
                    float tone = 0.8f + 0.25f * Hash01(p);
                    c *= tone; c.a = 1f;
                    // juntas entre tábuas
                    float seam = Mathf.Min(local, 1f - local) * 128f;
                    if (seam < 1.6f) c *= 0.25f + 0.75f * seam / 1.6f;
                    // juntas de topo
                    int endCut = (int)((p * 211) % 512);
                    if (Mathf.Abs(x - endCut) < 1.2f) c *= 0.35f;
                    t.SetPixel(x, y, c);
                }
            TTDraw.SavePng(t, TexDir + "wood_floor.png");
            TTDraw.ImportTexture(TexDir + "wood_floor.png");
        }

        static float Hash01(int i) { return Mathf.Abs(Mathf.Sin(i * 12.9898f) * 43758.5453f) % 1f; }

        static void WallPaper()
        {
            int s = 256; var t = TTDraw.New(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float fx = x / (float)s, fy = y / (float)s;
                    // padrão de losangos (tileable)
                    float dx = Mathf.Abs(Mathf.Repeat(fx * 4f, 1f) - 0.5f), dy = Mathf.Abs(Mathf.Repeat(fy * 4f, 1f) - 0.5f);
                    float diamond = Mathf.Abs(dx + dy - 0.5f);
                    float line = 1f - Mathf.Clamp01(diamond * 30f);
                    float dx2 = Mathf.Abs(Mathf.Repeat(fx * 4f + 0.5f, 1f) - 0.5f), dy2 = Mathf.Abs(Mathf.Repeat(fy * 4f + 0.5f, 1f) - 0.5f);
                    float dot = 1f - Mathf.Clamp01((dx2 + dy2) * 9f);
                    float flock = TTDraw.Fbm(x * 0.5f, y * 0.5f, 5, 2, 0);
                    Color baseC = Color.Lerp(new Color(0.045f, 0.085f, 0.06f), new Color(0.07f, 0.12f, 0.085f), flock);
                    Color gold = new Color(0.42f, 0.32f, 0.14f);
                    Color c = Color.Lerp(baseC, gold, line * 0.35f + dot * 0.35f);
                    c.a = 1f;
                    t.SetPixel(x, y, c);
                }
            TTDraw.SavePng(t, TexDir + "wall_paper.png");
            TTDraw.ImportTexture(TexDir + "wall_paper.png");
        }

        static void Rug()
        {
            int s = 256; var t = TTDraw.New(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float nx = Mathf.Abs(x + 0.5f - s / 2f) / (s / 2f), ny = Mathf.Abs(y + 0.5f - s / 2f) / (s / 2f);
                    float m = Mathf.Max(nx, ny);
                    Color c = new Color(0.28f, 0.05f, 0.06f);
                    float weave = TTDraw.Fbm(x * 0.8f, y * 0.8f, 8, 2, 0);
                    c *= 0.85f + 0.3f * weave;
                    if (m > 0.86f && m < 0.9f) c = new Color(0.62f, 0.47f, 0.2f);
                    if (m > 0.93f && m < 0.95f) c = new Color(0.62f, 0.47f, 0.2f);
                    if (m > 0.9f && m <= 0.93f) c = new Color(0.12f, 0.03f, 0.035f);
                    if (m > 0.98f) c = new Color(0.55f, 0.43f, 0.22f);
                    float diamond = Mathf.Abs(Mathf.Repeat(nx * 5f, 1f) - 0.5f) + Mathf.Abs(Mathf.Repeat(ny * 5f, 1f) - 0.5f);
                    if (m < 0.8f && Mathf.Abs(diamond - 0.5f) < 0.04f) c = Color.Lerp(c, new Color(0.5f, 0.38f, 0.16f), 0.6f);
                    c.a = 1f;
                    t.SetPixel(x, y, c);
                }
            TTDraw.SavePng(t, TexDir + "rug.png");
            TTDraw.ImportTexture(TexDir + "rug.png", false);
        }

        static void Chalkboard()
        {
            int w = 512, h = 320; var t = TTDraw.New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float n = TTDraw.Fbm(x * 0.06f, y * 0.06f, 14, 3, 0);
                    float smudge = TTDraw.Fbm(x * 0.012f, y * 0.02f, 21, 3, 0);
                    float g = 0.08f + 0.04f * n + 0.05f * smudge;
                    t.SetPixel(x, y, new Color(g * 0.9f, g * 1.05f, g, 1f));
                }
            TTDraw.SavePng(t, TexDir + "chalkboard.png");
            TTDraw.ImportTexture(TexDir + "chalkboard.png", false);
        }

        // Fonte 3x5 para números nas bolas
        static readonly string[] Digits =
        {
            "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
            "111100111001111", "111100111101111", "111001010100100", "111101111101111", "111101111001111"
        };

        static void DrawNumber(Texture2D t, int number, int cx, int cy, int scale)
        {
            string s = number.ToString();
            int charW = 3 * scale, gap = scale;
            int totalW = s.Length * charW + (s.Length - 1) * gap;
            int x0 = cx - totalW / 2, y0 = cy + (5 * scale) / 2;
            for (int ci = 0; ci < s.Length; ci++)
            {
                string d = Digits[s[ci] - '0'];
                for (int row = 0; row < 5; row++)
                    for (int col = 0; col < 3; col++)
                        if (d[row * 3 + col] == '1')
                            for (int sy = 0; sy < scale; sy++)
                                for (int sx = 0; sx < scale; sx++)
                                {
                                    int px = x0 + ci * (charW + gap) + col * scale + sx;
                                    int py = y0 - row * scale - sy;
                                    px = ((px % 256) + 256) % 256;
                                    if (py >= 0 && py < 128) t.SetPixel(px, py, new Color(0.04f, 0.04f, 0.04f, 1f));
                                }
            }
        }

        static void BallTexture(int number)
        {
            int w = 256, h = 128; var t = TTDraw.New(w, h);
            Color col = number == 0 ? Color.white : BallColors[number <= 8 ? number : number - 8];
            bool stripe = number > 8;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = (y + 0.5f) / h;
                    Color c = stripe ? (Mathf.Abs(v - 0.5f) < 0.2f ? col : new Color(0.96f, 0.94f, 0.88f)) : (number == 0 ? new Color(0.96f, 0.94f, 0.88f) : col);
                    t.SetPixel(x, y, c);
                }
            if (number > 0)
            {
                foreach (int cx in new[] { 0, 128 })
                {
                    for (int y = 0; y < h; y++)
                        for (int x = -24; x <= 24; x++)
                        {
                            int px = ((cx + x) % 256 + 256) % 256;
                            float d = Mathf.Sqrt(x * x + (y - 64) * (y - 64)) - 19f;
                            if (d < 1f) t.SetPixel(px, y, Color.Lerp(t.GetPixel(px, y), new Color(0.97f, 0.95f, 0.9f), Mathf.Clamp01(1f - d)));
                        }
                    DrawNumber(t, number, cx, 64, 3);
                }
            }
            else
            {
                // bola branca com um pontinho vermelho (marca de giz)
                for (int y = 0; y < h; y++)
                    for (int x = -5; x <= 5; x++)
                    {
                        int px = ((128 + x) % 256 + 256) % 256;
                        if (Mathf.Sqrt(x * x + (y - 64) * (y - 64)) < 4f) t.SetPixel(px, y, new Color(0.8f, 0.15f, 0.12f));
                    }
            }
            string path = TexDir + "ball_" + number.ToString("00") + ".png";
            TTDraw.SavePng(t, path);
            TTDraw.ImportTexture(path, false, true, 4);
        }

        // ---------------- materiais ----------------
        static Material Lit(string name, Color color, float smooth, float metal, string tex = null, Vector2? tiling = null, Color? emission = null)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                var tx = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + tex + ".png");
                m.SetTexture("_BaseMap", tx);
                m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void CreateMaterials()
        {
            Lit("mat_felt", Color.white, 0.12f, 0f, "felt", new Vector2(5f, 2.6f));
            Lit("mat_cushion", new Color(0.78f, 0.9f, 0.82f), 0.15f, 0f, "felt", new Vector2(10f, 1f));
            Lit("mat_wood_table", new Color(1f, 0.9f, 0.82f), 0.62f, 0f, "wood_dark", new Vector2(2f, 1f));
            Lit("mat_wood_wall", new Color(0.85f, 0.75f, 0.7f), 0.35f, 0f, "wood_dark", new Vector2(4f, 1.2f));
            Lit("mat_floor", Color.white, 0.38f, 0f, "wood_floor", new Vector2(5f, 5f));
            Lit("mat_wallpaper", Color.white, 0.08f, 0f, "wall_paper", new Vector2(8f, 3f));
            Lit("mat_rug", Color.white, 0.05f, 0f, "rug");
            Lit("mat_chalkboard", Color.white, 0.05f, 0f, "chalkboard");
            Lit("mat_gold", new Color(0.85f, 0.64f, 0.25f), 0.72f, 1f);
            Lit("mat_leather", new Color(0.10f, 0.05f, 0.035f), 0.4f, 0f);
            Lit("mat_pocket", new Color(0.005f, 0.005f, 0.005f), 0.1f, 0f);
            Lit("mat_pearl", new Color(0.95f, 0.92f, 0.82f), 0.8f, 0f);
            Lit("mat_lamp_enamel", new Color(0.04f, 0.17f, 0.10f), 0.82f, 0.15f);
            Lit("mat_lamp_inner", new Color(1f, 0.86f, 0.62f), 0.3f, 0f, null, null, new Color(0.55f, 0.35f, 0.14f) * 0.4f);
            Lit("mat_bulb", new Color(1f, 0.85f, 0.55f), 0.5f, 0f, null, null, new Color(1f, 0.72f, 0.38f) * 3.2f);
            Lit("mat_cord", new Color(0.03f, 0.03f, 0.03f), 0.3f, 0f);
            Lit("mat_cue_rubber", new Color(0.03f, 0.03f, 0.03f), 0.2f, 0f);
            Lit("mat_cue_dark", new Color(0.30f, 0.13f, 0.07f), 0.6f, 0f, "wood_dark", new Vector2(1f, 3f));
            Lit("mat_cue_maple", new Color(0.93f, 0.76f, 0.48f), 0.55f, 0f);
            Lit("mat_cue_ferrule", new Color(0.95f, 0.93f, 0.88f), 0.5f, 0f);
            Lit("mat_cue_tip", new Color(0.2f, 0.42f, 0.85f), 0.2f, 0f);
            Lit("mat_stool_leather", new Color(0.30f, 0.07f, 0.06f), 0.45f, 0f);
            Lit("mat_metal_dark", new Color(0.08f, 0.08f, 0.08f), 0.65f, 1f);
            Lit("mat_wall_trim", new Color(0.3f, 0.2f, 0.12f), 0.5f, 0f, "wood_dark", new Vector2(6f, 1f));
            Lit("mat_ceiling", new Color(0.05f, 0.04f, 0.035f), 0.05f, 0f);
            for (int i = 0; i <= 15; i++)
                Lit("mat_ball_" + i.ToString("00"), Color.white, 0.92f, 0f, "ball_" + i.ToString("00"));
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
