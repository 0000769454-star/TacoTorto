using UnityEngine;

namespace TacoTorto.UI
{
    /// <summary>
    /// Troca o cursor do mouse por um taco de sinuca (ponta = ponto do clique).
    /// Aplicado automaticamente ao iniciar o jogo e vale em todas as cenas.
    ///
    /// Para usar uma imagem sua: coloque um PNG chamado "CueCursor" em qualquer pasta Resources
    /// (Import Settings: Texture Type = Cursor, Read/Write ligado). A ponta do taco deve ficar no canto superior esquerdo.
    /// </summary>
    public static class CueCursor
    {
        const int Size = 64;
        static Texture2D texture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            if (texture == null)
            {
                texture = Resources.Load<Texture2D>("CueCursor");
                if (texture == null) texture = Build();
            }
            Cursor.SetCursor(texture, new Vector2(4f, 4f), CursorMode.Auto);
        }

        // Desenha um taco na diagonal: ponta (giz azul) no canto superior esquerdo, cabo escuro no inferior direito.
        static Texture2D Build()
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "CueCursor_Generated",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[Size * Size];

            Vector2 a = new Vector2(4.5f, 4.5f);
            Vector2 b = new Vector2(Size - 5f, Size - 5f);
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;

            Color outline = new Color(0.08f, 0.05f, 0.03f, 1f);

            for (int y = 0; y < Size; y++)          // y a partir do topo
            {
                for (int x = 0; x < Size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    Vector2 closest = a + ab * tt;
                    float d = (p - closest).magnitude;
                    float r = Mathf.Lerp(1.7f, 3.8f, tt);   // o taco engrossa do bico para o cabo

                    float outlineA = Mathf.Clamp01(r + 1.5f - d);
                    float bodyA = Mathf.Clamp01(r + 0.5f - d);

                    Color c = Color.clear;
                    if (outlineA > 0f)
                    {
                        Color body = BodyColor(tt, d / Mathf.Max(0.01f, r));
                        c = Color.Lerp(outline, body, bodyA);
                        c.a = outlineA;
                    }
                    px[(Size - 1 - y) * Size + x] = c;   // textura tem y=0 embaixo
                }
            }

            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        static Color BodyColor(float tt, float edge)
        {
            Color c;
            if (tt < 0.05f) c = new Color(0.30f, 0.62f, 0.95f);        // giz azul
            else if (tt < 0.09f) c = new Color(0.95f, 0.95f, 0.92f);   // virola branca
            else if (tt < 0.62f) c = new Color(0.88f, 0.70f, 0.43f);   // madeira clara
            else if (tt < 0.66f) c = new Color(0.95f, 0.78f, 0.25f);   // anel dourado
            else c = new Color(0.36f, 0.20f, 0.10f);                    // cabo escuro

            float shade = 1f - 0.28f * Mathf.Clamp01(edge);           // volume: borda mais escura
            return new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
        }
    }
}
