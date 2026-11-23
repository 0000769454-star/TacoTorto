#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>Gera os sprites de interface (painéis, botões, sliders, vinhetas) proceduralmente.</summary>
    public static class TTUISprites
    {
        const string Dir = "Assets/Textures/UI/";

        public static void GenerateAll()
        {
            Panel(); ButtonFill(); ButtonRing(); Glow(); Track(); Ball(); Divider(); LeftShade(); Vignette(); Circle(); Card();
            AssetDatabase.SaveAssets();
        }

        public static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");

        static void Panel()
        {
            int s = 256; var t = TTDraw.New(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = TTDraw.SdRoundRect(x + 0.5f, y + 0.5f, s / 2f, s / 2f, s / 2f - 2f, s / 2f - 2f, 40f);
                    Color c = Color.clear;
                    float grain = TTDraw.Fbm(x * 0.05f, y * 0.9f, 3, 3);
                    // moldura de madeira escura
                    Color wood = Color.Lerp(new Color(0.16f, 0.085f, 0.045f), new Color(0.30f, 0.16f, 0.08f), grain);
                    float woodMask = TTDraw.Cover(d) * (1f - TTDraw.Cover(d + 17f));
                    c = TTDraw.Over(c, new Color(wood.r, wood.g, wood.b, woodMask));
                    // fio dourado
                    float goldBand = TTDraw.Cover(d + 17f) * (1f - TTDraw.Cover(d + 20f));
                    float hl = Mathf.Clamp01(1f - (x + y) / (2f * s));
                    Color gold = Color.Lerp(new Color(0.55f, 0.40f, 0.14f), new Color(0.93f, 0.76f, 0.38f), hl);
                    c = TTDraw.Over(c, new Color(gold.r, gold.g, gold.b, goldBand));
                    // miolo escuro esverdeado
                    float inner = TTDraw.Cover(d + 20f);
                    float felt = TTDraw.Fbm(x * 0.35f, y * 0.35f, 9, 2);
                    Color fill = Color.Lerp(new Color(0.035f, 0.055f, 0.045f), new Color(0.06f, 0.09f, 0.07f), felt);
                    c = TTDraw.Over(c, new Color(fill.r, fill.g, fill.b, inner * 0.9f));
                    t.SetPixel(x, y, c);
                }
            TTDraw.SavePng(t, Dir + "ui_panel.png");
            TTDraw.ImportSprite(Dir + "ui_panel.png", new Vector4(64, 64, 64, 64));
        }

        static void ButtonFill()
        {
            int w = 256, h = 128; var t = TTDraw.New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = TTDraw.SdRoundRect(x + 0.5f, y + 0.5f, w / 2f, h / 2f, w / 2f - 1f, h / 2f - 1f, 40f);
                    float a = TTDraw.Cover(d);
                    float g = Mathf.Lerp(0.72f, 1f, y / (float)h); // y cresce para cima
                    float felt = TTDraw.Fbm(x * 0.45f, y * 0.45f, 5, 2);
                    g *= Mathf.Lerp(0.93f, 1.05f, felt);
                    // brilho suave no topo
                    g += 0.08f * TTDraw.Smooth(0.55f, 1f, y / (float)h);
                    t.SetPixel(x, y, new Color(g, g, g, a));
                }
            TTDraw.SavePng(t, Dir + "ui_button_fill.png");
            TTDraw.ImportSprite(Dir + "ui_button_fill.png", new Vector4(48, 48, 48, 48));
        }

        static void ButtonRing()
        {
            int w = 256, h = 128; var t = TTDraw.New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = TTDraw.SdRoundRect(x + 0.5f, y + 0.5f, w / 2f, h / 2f, w / 2f - 1f, h / 2f - 1f, 40f);
                    float outer = TTDraw.Cover(d) * (1f - TTDraw.Cover(d + 4.5f));
                    float inner = TTDraw.Cover(d + 9f) * (1f - TTDraw.Cover(d + 10.8f)) * 0.55f;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(outer, inner)));
                }
            TTDraw.SavePng(t, Dir + "ui_button_ring.png");
            TTDraw.ImportSprite(Dir + "ui_button_ring.png", new Vector4(48, 48, 48, 48));
        }

        static void Glow()
        {
            int w = 256, h = 128; var t = TTDraw.New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = TTDraw.SdRoundRect(x + 0.5f, y + 0.5f, w / 2f, h / 2f, w / 2f - 44f, h / 2f - 44f, 36f);
                    float a = d <= 0f ? 0.5f : 0.5f * Mathf.Exp(-d / 11f);
                    t.SetPixel(x, y, new Color(1f, 0.82f, 0.45f, a));
                }
            TTDraw.SavePng(t, Dir + "ui_glow.png");
            TTDraw.ImportSprite(Dir + "ui_glow.png", new Vector4(60, 60, 60, 60));
        }

        static void Track()
        {
            int w = 128, h = 32; var t = TTDraw.New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = TTDraw.SdRoundRect(x + 0.5f, y + 0.5f, w / 2f, h / 2f, w / 2f - 1f, h / 2f - 1f, 15f);
                    float g = Mathf.Lerp(0.8f, 1f, y / (float)h);
                    t.SetPixel(x, y, new Color(g, g, g, TTDraw.Cover(d)));
                }
            TTDraw.SavePng(t, Dir + "ui_track.png");
            TTDraw.ImportSprite(Dir + "ui_track.png", new Vector4(16, 16, 16, 16));
        }

        // Bola de sinuca usada como "puxador" dos sliders
        static void Ball()
        {
            int s = 96; var t = TTDraw.New(s, s);
            Vector3 light = new Vector3(-0.45f, 0.6f, 0.66f).normalized;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f - s / 2f) / (s / 2f - 2f), ny = (y + 0.5f - s / 2f) / (s / 2f - 2f);
                    float r2 = nx * nx + ny * ny;
                    float d = (Mathf.Sqrt(r2) - 1f) * (s / 2f - 2f);
                    float a = TTDraw.Cover(d);
                    if (a <= 0f) { t.SetPixel(x, y, Color.clear); continue; }
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - r2));
                    Vector3 n = new Vector3(nx, ny, nz);
                    float diff = Mathf.Clamp01(Vector3.Dot(n, light)) * 0.75f + 0.28f;
                    float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(Vector3.Reflect(-light, n), Vector3.forward)), 28f) * 0.9f;
                    Color baseC = new Color(0.97f, 0.92f, 0.80f);
                    // pequeno ponto dourado no centro (como o número)
                    float dot = TTDraw.Smooth(0.34f, 0.28f, Mathf.Sqrt((nx * nx + ny * ny)));
                    baseC = Color.Lerp(baseC, new Color(0.72f, 0.52f, 0.16f), dot * 0.9f);
                    Color c = baseC * diff + Color.white * spec;
                    c.a = a;
                    t.SetPixel(x, y, c);
                }
            TTDraw.SavePng(t, Dir + "ui_handle_ball.png");
            TTDraw.ImportSprite(Dir + "ui_handle_ball.png", Vector4.zero);
        }

        static void Divider()
        {
            int w = 512, h = 24; var t = TTDraw.New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float edge = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.7f);
                    float line = TTDraw.Cover(Mathf.Abs(y + 0.5f - h / 2f) - 1.1f) * edge;
                    // losango central
                    float dx = Mathf.Abs(x + 0.5f - w / 2f), dy = Mathf.Abs(y + 0.5f - h / 2f);
                    float diamond = TTDraw.Cover((dx + dy) - 9f);
                    float gap = 1f - TTDraw.Cover((dx + dy) - 15f) * 0.9f;
                    float a = Mathf.Max(line * gap, diamond);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            TTDraw.SavePng(t, Dir + "ui_divider.png");
            TTDraw.ImportSprite(Dir + "ui_divider.png", Vector4.zero);
        }

        static void LeftShade()
        {
            int w = 512, h = 4; var t = TTDraw.New(w, h);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float a = 0.9f * Mathf.Pow(1f - u, 1.7f);
                for (int y = 0; y < h; y++) t.SetPixel(x, y, new Color(0.02f, 0.015f, 0.012f, a));
            }
            TTDraw.SavePng(t, Dir + "ui_left_shade.png");
            TTDraw.ImportSprite(Dir + "ui_left_shade.png", Vector4.zero);
        }

        static void Vignette()
        {
            int s = 512; var t = TTDraw.New(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f) / s * 2f - 1f, ny = (y + 0.5f) / s * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny) / 1.414f;
                    float a = Mathf.Pow(Mathf.Clamp01(r), 2.4f) * 0.85f;
                    t.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            TTDraw.SavePng(t, Dir + "ui_vignette.png");
            TTDraw.ImportSprite(Dir + "ui_vignette.png", Vector4.zero);
        }

        static void Circle()
        {
            int s = 64; var t = TTDraw.New(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - s / 2f) * (x + 0.5f - s / 2f) + (y + 0.5f - s / 2f) * (y + 0.5f - s / 2f)) - (s / 2f - 1f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, TTDraw.Cover(d)));
                }
            TTDraw.SavePng(t, Dir + "ui_circle.png");
            TTDraw.ImportSprite(Dir + "ui_circle.png", Vector4.zero);
        }

        // Cartão para modalidades (fundo mais claro que o painel, borda fina dourada)
        static void Card()
        {
            int w = 256, h = 256; var t = TTDraw.New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = TTDraw.SdRoundRect(x + 0.5f, y + 0.5f, w / 2f, h / 2f, w / 2f - 2f, h / 2f - 2f, 28f);
                    float body = TTDraw.Cover(d);
                    float border = body * (1f - TTDraw.Cover(d + 3f));
                    float felt = TTDraw.Fbm(x * 0.4f, y * 0.4f, 12, 2);
                    float g = Mathf.Lerp(0.85f, 1f, y / (float)h) * Mathf.Lerp(0.94f, 1.04f, felt);
                    Color c = new Color(g, g, g, body);
                    c = TTDraw.Over(c, new Color(1f, 1f, 1f, border * 0.0f));
                    t.SetPixel(x, y, c);
                }
            TTDraw.SavePng(t, Dir + "ui_card.png");
            TTDraw.ImportSprite(Dir + "ui_card.png", new Vector4(64, 64, 64, 64));
        }
    }
}
#endif
