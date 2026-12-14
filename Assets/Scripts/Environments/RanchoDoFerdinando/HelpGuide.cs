using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Janela "Como jogar" com ilustracoes desenhadas em codigo (teclas, mouse, mesa, barra de forca).
    ///  - Abre sozinha quando a partida comeca (e pausa o jogo enquanto estiver aberta).
    ///  - H ou F1 (ou o botao "? Ajuda", no canto superior direito) abrem e fecham a qualquer momento.
    ///  - Esc tambem fecha; setas esquerda/direita trocam de pagina.
    /// E criada automaticamente pelo BilliardGame.
    /// </summary>
    public class HelpGuide : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        /// <summary>true enquanto o mouse esta sobre o botao "? Ajuda" (evita que o clique carregue a forca da tacada).</summary>
        public static bool PointerOverUI { get; private set; }

        [Tooltip("Abre a janela sozinha quando a partida comeca.")]
        public bool openOnStart = true;

        const float RefH = 720f;
        const int PageCount = 4;
        static readonly string[] PageTitles = { "Objetivo", "Mirar e tacar", "Andar pelo rancho", "Atalhos" };

        static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        static readonly Color Ink = new Color(0.08f, 0.05f, 0.03f);
        static readonly Color Cream = new Color(0.95f, 0.91f, 0.8f);
        static readonly Color Soft = new Color(1f, 1f, 1f, 0.85f);
        static readonly Color Brown = new Color(0.45f, 0.27f, 0.12f);

        int page;
        float prevTimeScale = 1f;
        GUIStyle textStyle, buttonStyle;
        static Texture2D discTex, ringTex;

        // ------------------------------------------------------------------ ciclo de vida
        void Awake()
        {
            IsOpen = false;
            PointerOverUI = false;
        }

        void Start()
        {
            if (openOnStart) Open();
        }

        void OnDisable()
        {
            if (IsOpen)
            {
                IsOpen = false;
                Time.timeScale = 1f;
            }
            PointerOverUI = false;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            page = 0;
            prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Time.timeScale = prevTimeScale;
        }

        void Go(int delta)
        {
            page = Mathf.Clamp(page + delta, 0, PageCount - 1);
        }

        static Rect ButtonRect(float w) { return new Rect(w - 172f, 10f, 162f, 32f); }

        static bool ButtonVisible { get { return !IsOpen && !PauseMenu.IsOpen && !Jukebox.IsOpen; } }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (IsOpen)
                {
                    if (kb.escapeKey.wasPressedThisFrame || kb.hKey.wasPressedThisFrame || kb.f1Key.wasPressedThisFrame) Close();
                    else if (kb.rightArrowKey.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame) Go(1);
                    else if (kb.leftArrowKey.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame) Go(-1);
                }
                else if (!PauseMenu.IsOpen && !Jukebox.IsOpen && (kb.hKey.wasPressedThisFrame || kb.f1Key.wasPressedThisFrame))
                {
                    Open();
                }
            }

            PointerOverUI = false;
            var mouse = Mouse.current;
            if (ButtonVisible && mouse != null)
            {
                float s = Screen.height / RefH;
                Vector2 p = mouse.position.ReadValue();
                Vector2 g = new Vector2(p.x / s, (Screen.height - p.y) / s);
                PointerOverUI = ButtonRect(Screen.width / s).Contains(g);
            }
        }

        // ------------------------------------------------------------------ desenho basico
        void EnsureStyles()
        {
            if (textStyle != null) return;
            textStyle = new GUIStyle(GUI.skin.label) { richText = true, clipping = TextClipping.Overflow };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold };
        }

        static Texture2D MakeTex(bool ring)
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            var px = new Color[n * n];
            float c = (n - 1) * 0.5f, rad = n * 0.5f - 1f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(rad - d + 0.5f);
                    if (ring) a *= Mathf.Clamp01(d - (rad - 7f) + 0.5f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Disc(Vector2 c, float rad, Color col)
        {
            if (discTex == null) discTex = MakeTex(false);
            Color old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - rad, c.y - rad, rad * 2f, rad * 2f), discTex);
            GUI.color = old;
        }

        static void Ring(Vector2 c, float rad, Color col)
        {
            if (ringTex == null) ringTex = MakeTex(true);
            Color old = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - rad, c.y - rad, rad * 2f, rad * 2f), ringTex);
            GUI.color = old;
        }

        static void Line(Vector2 a, Vector2 b, float th, Color col)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, ang), Vector3.one);
            Fill(new Rect(0f, -th * 0.5f, len, th), col);
            GUI.matrix = old;
        }

        static void Dotted(Vector2 a, Vector2 b, float th, float dash, float gap, Color col)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            Vector2 u = d / len;
            for (float t = 0f; t < len; t += dash + gap)
                Line(a + u * t, a + u * Mathf.Min(t + dash, len), th, col);
        }

        static void Arrow(Vector2 a, Vector2 b, float th, Color col)
        {
            Line(a, b, th, col);
            Vector2 d = (b - a).normalized;
            Vector2 n = new Vector2(-d.y, d.x);
            Vector2 h = b - d * 9f;
            Line(b, h + n * 5f, th, col);
            Line(b, h - n * 5f, th, col);
        }

        static void Ball(Vector2 c, float rad, Color col)
        {
            Disc(c, rad + 1.5f, new Color(0f, 0f, 0f, 0.55f));
            Disc(c, rad, col);
            Disc(c + new Vector2(-rad * 0.32f, -rad * 0.32f), rad * 0.26f, new Color(1f, 1f, 1f, 0.3f));
        }

        void Txt(Rect r, string t, int size, Color c, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = true)
        {
            textStyle.fontSize = size;
            textStyle.fontStyle = fs;
            textStyle.alignment = a;
            textStyle.wordWrap = wrap;
            textStyle.normal.textColor = c;
            GUI.Label(r, t, textStyle);
        }

        void TxtShadow(Rect r, string t, int size, Color c, TextAnchor a)
        {
            Txt(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), t, size, new Color(0f, 0f, 0f, 0.85f), FontStyle.Bold, a, false);
            Txt(r, t, size, c, FontStyle.Bold, a, false);
        }

        // ------------------------------------------------------------------ ilustracoes
        /// <summary>Desenha uma tecla. Largura 0 = automatica.</summary>
        void KeyCap(float x, float y, string label, float w = 0f, bool hot = false)
        {
            if (w <= 0f) w = label.Length <= 1 ? 38f : (label.Length <= 3 ? 48f : 78f);
            Rect r = new Rect(x, y, w, 38f);
            Fill(new Rect(r.x, r.y + 3f, r.width, r.height), new Color(0f, 0f, 0f, 0.55f));
            Fill(r, hot ? new Color(0.62f, 0.45f, 0.08f) : new Color(0.45f, 0.42f, 0.36f));
            Fill(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 6f), hot ? Gold : Cream);
            Txt(new Rect(r.x, r.y - 1f, r.width, r.height - 4f), label, label.Length <= 1 ? 20 : 15, Ink, FontStyle.Bold, TextAnchor.MiddleCenter, false);
        }

        /// <summary>Mouse: hot 1 = botao esquerdo, 2 = botao direito. arrows = movimento lateral.</summary>
        void MouseIcon(Vector2 p, int hot, bool arrows)
        {
            Rect r = new Rect(p.x, p.y, 34f, 52f);
            Fill(new Rect(r.x - 1.5f, r.y - 1.5f, r.width + 3f, r.height + 3f), new Color(0.05f, 0.05f, 0.05f));
            Fill(r, new Color(0.7f, 0.68f, 0.63f));
            float bh = r.height * 0.42f, bw = (r.width - 3f) * 0.5f;
            Fill(new Rect(r.x, r.y, bw, bh), hot == 1 ? Gold : Cream);
            Fill(new Rect(r.x + bw + 3f, r.y, bw, bh), hot == 2 ? Gold : Cream);
            Fill(new Rect(r.center.x - 2f, r.y + 5f, 4f, bh - 10f), new Color(0.3f, 0.3f, 0.3f));
            if (arrows)
            {
                float cy = r.center.y;
                Arrow(new Vector2(r.x - 6f, cy), new Vector2(r.x - 24f, cy), 3f, Gold);
                Arrow(new Vector2(r.xMax + 6f, cy), new Vector2(r.xMax + 24f, cy), 3f, Gold);
            }
        }

        static void PowerBar(Rect r, float fill)
        {
            Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(0f, 0f, 0f, 0.6f));
            Fill(r, new Color(0.2f, 0.15f, 0.1f));
            const int seg = 24;
            float sw = r.width / seg;
            for (int i = 0; i < seg; i++)
            {
                float t = (i + 0.5f) / seg;
                if (t > fill) break;
                Fill(new Rect(r.x + i * sw, r.y, sw + 0.5f, r.height),
                     Color.Lerp(new Color(0.4f, 0.85f, 0.3f), new Color(0.95f, 0.25f, 0.15f), t));
            }
        }

        /// <summary>Mesa vista de cima: bola branca, bolas de jogo, cacapas, taco e linhas de mira.</summary>
        void Table(Rect r, bool labels)
        {
            Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), new Color(0f, 0f, 0f, 0.5f));
            Fill(r, new Color(0.38f, 0.22f, 0.1f));
            float m = Mathf.Max(8f, r.height * 0.07f);
            Rect f = new Rect(r.x + m, r.y + m, r.width - 2f * m, r.height - 2f * m);
            Fill(f, new Color(0.17f, 0.45f, 0.25f));

            float br = Mathf.Max(5f, r.height * 0.036f);
            float pr = br * 1.7f;
            Vector2 tr = new Vector2(f.xMax, f.yMin);
            Vector2[] pockets =
            {
                new Vector2(f.xMin, f.yMin), tr, new Vector2(f.xMin, f.yMax), new Vector2(f.xMax, f.yMax),
                new Vector2(f.center.x, f.yMin), new Vector2(f.center.x, f.yMax)
            };
            foreach (var p in pockets) Disc(p, pr, new Color(0.04f, 0.03f, 0.03f));

            Vector2 w = new Vector2(f.x + f.width * 0.27f, f.y + f.height * 0.74f);
            Vector2 b1 = Vector2.Lerp(w, tr, 0.62f);
            Vector2 dir = (tr - w).normalized;
            Vector2 ghost = b1 - dir * (2f * br);
            Vector2 b2 = new Vector2(f.x + f.width * 0.64f, f.y + f.height * 0.8f);
            Vector2 b3 = new Vector2(f.x + f.width * 0.42f, f.y + f.height * 0.3f);

            // taco
            Vector2 tip = w - dir * (br + 4f);
            Vector2 end = tip - dir * (r.width * 0.22f);
            Line(tip, end, 5f, new Color(0.78f, 0.56f, 0.3f));
            Line(tip, tip - dir * 6f, 5f, new Color(0.2f, 0.12f, 0.06f));

            // linhas de mira
            Dotted(w, ghost, 2.5f, 7f, 5f, Color.white);
            Dotted(b1, tr - dir * pr, 2.5f, 7f, 5f, Gold);
            Ring(ghost, br, new Color(1f, 1f, 1f, 0.8f));

            Ball(b1, br, Brown);
            Ball(b2, br, Brown);
            Ball(b3, br, Brown);
            Ball(w, br, Color.white);

            if (!labels) return;
            Color lc = Color.white;
            TxtShadow(new Rect(w.x - 50f, w.y + br + 3f, 100f, 16f), "Bola branca", 12, lc, TextAnchor.UpperCenter);
            TxtShadow(new Rect(b2.x - 60f, b2.y + br + 3f, 120f, 16f), "Bolas de jogo", 12, lc, TextAnchor.UpperCenter);
            TxtShadow(new Rect(tr.x - 100f, tr.y + pr + 2f, 94f, 16f), "Caçapa", 12, lc, TextAnchor.UpperRight);
            Vector2 mid = (w + ghost) * 0.5f;
            TxtShadow(new Rect(mid.x + 8f, mid.y + 2f, 110f, 16f), "Linha de mira", 12, lc, TextAnchor.UpperLeft);
            Vector2 cm = (tip + end) * 0.5f;
            TxtShadow(new Rect(cm.x - 10f, cm.y + 10f, 100f, 16f), "Taco de galho", 12, lc, TextAnchor.UpperLeft);
        }

        // ------------------------------------------------------------------ linhas de ajuda
        void Row(float x, ref float y, float w, float h, float iconW, Action<Rect> icon, string title, string desc)
        {
            Fill(new Rect(x, y + h - 1f, w, 1f), new Color(1f, 1f, 1f, 0.09f));
            icon(new Rect(x, y, iconW, h));
            Txt(new Rect(x + iconW + 10f, y + 3f, w - iconW - 10f, h - 6f),
                "<color=#FFD14D><b>" + title + "</b></color>\n" + desc, 14, Soft);
            y += h;
        }

        static float MidY(Rect r, float h) { return r.y + (r.height - h) * 0.5f; }

        // ------------------------------------------------------------------ paginas
        const string RulesText =
            "<color=#FFD14D><b>Como funciona a partida</b></color>\n\n" +
            "•  Mesa com <b>1 bola branca</b> e <b>3 bolas de jogo</b> (as marrons).\n\n" +
            "•  Encaçapou uma bola de jogo? <b>+1 ponto</b> e você joga de novo.\n\n" +
            "•  Não encaçapou nada? A vez passa para o Ferdinando.\n\n" +
            "•  <b>Falta</b>: encaçapar a bola branca custa <b>-1 ponto</b>; a vez passa e a branca volta para a mesa.\n\n" +
            "•  Quando as 3 bolas caírem, vence quem tiver mais pontos.\n\n" +
            "•  No placar, o nome em <color=#FFD14D>dourado</color> é de quem joga agora.";

        void PageGoal(Rect c)
        {
            Table(new Rect(c.x + 4f, c.y + 10f, 480f, 270f), true);
            Txt(new Rect(c.x + 4f, c.y + 302f, 480f, 90f),
                "<color=#FFD14D><b>Na sua vez:</b></color> mire a bola branca seguindo a linha pontilhada, segure <b>ESPAÇO</b> para dar força e solte para tacar. Veja a aba <b>Mirar e tacar</b>.",
                14, Soft);
            Txt(new Rect(c.x + 520f, c.y, c.width - 520f, c.height), RulesText, 15, Soft);
        }

        void PageAim(Rect c)
        {
            float y = c.y, x = c.x, w = 548f, h = 62f, iw = 204f;

            Row(x, ref y, w, h, iw, r =>
            {
                float ky = MidY(r, 38f);
                KeyCap(r.x, ky, "A"); KeyCap(r.x + 42f, ky, "D");
                Txt(new Rect(r.x + 86f, ky, 28f, 38f), "ou", 14, Soft, FontStyle.Normal, TextAnchor.MiddleCenter, false);
                KeyCap(r.x + 118f, ky, "←"); KeyCap(r.x + 160f, ky, "→");
            }, "Mirar com o teclado", "Gira o taco para os lados. Quanto mais tempo segurar, mais rápido ele gira.");

            Row(x, ref y, w, h, iw, r => KeyCap(r.x, MidY(r, 38f), "Shift"),
                "Ajuste fino", "Segure junto com a mira para girar bem devagar (1/4 da velocidade).");

            Row(x, ref y, w, h, iw, r => MouseIcon(new Vector2(r.x + 36f, MidY(r, 52f)), 2, true),
                "Mirar com o mouse", "Segure o <b>botão direito</b> e mova o mouse para os lados.");

            Row(x, ref y, w, h, iw, r =>
            {
                KeyCap(r.x, MidY(r, 38f), "Espaço", 84f, true);
                Txt(new Rect(r.x + 90f, MidY(r, 38f), 28f, 38f), "ou", 14, Soft, FontStyle.Normal, TextAnchor.MiddleCenter, false);
                MouseIcon(new Vector2(r.x + 128f, MidY(r, 52f)), 1, false);
            }, "Força e tacada", "Segure para encher a barra FORÇA e solte para tacar. Um toque curto demais não dá tacada.");

            Row(x, ref y, w, h, iw, r =>
            {
                float ky = MidY(r, 38f);
                KeyCap(r.x, ky, "Z"); KeyCap(r.x + 42f, ky, "X");
            }, "Efeito na bola branca", "<b>Z</b> = recuo, <b>X</b> = topo. Cada toque muda 25%; volta a zero a cada tacada.");

            Row(x, ref y, w, h, iw, r => KeyCap(r.x, MidY(r, 38f), "C"),
                "Câmera elevada", "Liga e desliga a vista de cima da mesa.");

            float x2 = c.x + 580f;
            Table(new Rect(x2, c.y + 6f, 264f, 150f), false);
            Txt(new Rect(x2, c.y + 166f, 264f, 50f),
                "<b>Linha pontilhada</b>: caminho da bola branca. O anel mostra onde ela encosta na outra bola.", 13, Soft);
            Txt(new Rect(x2, c.y + 226f, 264f, 20f), "FORÇA", 13, Cream, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            PowerBar(new Rect(x2 + 6f, c.y + 250f, 252f, 22f), 0.78f);
            Txt(new Rect(x2 + 6f, c.y + 276f, 120f, 18f), "fraca", 12, Soft, FontStyle.Normal, TextAnchor.UpperLeft, false);
            Txt(new Rect(x2 + 138f, c.y + 276f, 120f, 18f), "forte", 12, Soft, FontStyle.Normal, TextAnchor.UpperRight, false);
            Txt(new Rect(x2, c.y + 304f, 264f, 70f),
                "A barra enche enquanto você segura e passa de verde para vermelho. Ela só aparece na sua vez.", 13, Soft);
        }

        void PageWalk(Rect c)
        {
            float y = c.y, x = c.x, w = 564f, iw = 216f;

            Row(x, ref y, w, 62f, iw, r => KeyCap(r.x, MidY(r, 38f), "Tab", 64f, true),
                "Alternar mirar / andar", "Só na sua vez. Ao voltar para a mira, o personagem anda até a posição de tacada.");

            Row(x, ref y, w, 88f, iw, r =>
            {
                KeyCap(r.x + 42f, r.y + 5f, "W");
                KeyCap(r.x, r.y + 46f, "A"); KeyCap(r.x + 42f, r.y + 46f, "S"); KeyCap(r.x + 84f, r.y + 46f, "D");
                KeyCap(r.x + 134f, r.y + 46f, "Shift", 78f);
            }, "Andar e correr", "<b>W A S D</b> (ou as setas) andam. Segure <b>Shift</b> para correr.");

            Row(x, ref y, w, 62f, iw, r => MouseIcon(new Vector2(r.x + 36f, MidY(r, 52f)), 0, true),
                "Girar a câmera", "Mova o mouse (o cursor fica travado). Tab devolve o cursor.");

            Row(x, ref y, w, 62f, iw, r => KeyCap(r.x, MidY(r, 38f), "F", 0f, true),
                "Interagir", "Pega ovo ou leite no chão, ordenha a vaca e abre a Jukebox quando você está perto.");

            Row(x, ref y, w, 62f, iw, r => MouseIcon(new Vector2(r.x + 36f, MidY(r, 52f)), 1, false),
                "Usar o item", "Ovo na mão: arremessa (mire na mesa!). Garrafa de leite: bebe.");

            float x2 = c.x + 600f;
            Fill(new Rect(x2, c.y + 4f, 244f, 340f), new Color(1f, 1f, 1f, 0.06f));
            Txt(new Rect(x2 + 14f, c.y + 14f, 220f, 26f), "Ovos viram bolas!", 18, Gold, FontStyle.Bold, TextAnchor.UpperLeft, false);
            for (int i = 0; i < 5; i++)
            {
                Vector2 e = new Vector2(x2 + 34f + i * 44f, c.y + 68f);
                Disc(e, 14f, new Color(0.45f, 0.35f, 0.2f));
                Disc(e, 12f, new Color(0.98f, 0.94f, 0.84f));
            }
            Txt(new Rect(x2 + 12f, c.y + 90f, 220f, 20f), "5 ovos no feltro da mesa", 13, Soft, FontStyle.Normal, TextAnchor.UpperCenter, false);
            Arrow(new Vector2(x2 + 122f, c.y + 116f), new Vector2(x2 + 122f, c.y + 146f), 3f, Gold);
            Ball(new Vector2(x2 + 122f, c.y + 174f), 20f, Brown);
            Txt(new Rect(x2 + 12f, c.y + 200f, 220f, 20f), "1 bola nova para jogar", 13, Soft, FontStyle.Normal, TextAnchor.UpperCenter, false);
            Txt(new Rect(x2 + 14f, c.y + 236f, 218f, 100f),
                "Arremesse o ovo na direção da mesa. O contador <b>Ovos na mesa</b> aparece abaixo do placar.", 13, Soft);
        }

        void PageShortcuts(Rect c)
        {
            float xl = c.x, xr = c.x + 440f, w = 404f, iw = 132f;

            Txt(new Rect(xl, c.y, w, 24f), "Durante a partida", 17, Gold, FontStyle.Bold, TextAnchor.UpperLeft, false);
            float y = c.y + 30f;
            Row(xl, ref y, w, 62f, iw, r => KeyCap(r.x, MidY(r, 38f), "Esc", 56f),
                "Pausar", "Continuar, reiniciar a partida ou voltar ao menu.");
            Row(xl, ref y, w, 62f, iw, r =>
            {
                float ky = MidY(r, 38f);
                KeyCap(r.x, ky, "H", 38f, true);
                Txt(new Rect(r.x + 40f, ky, 28f, 38f), "ou", 14, Soft, FontStyle.Normal, TextAnchor.MiddleCenter, false);
                KeyCap(r.x + 70f, ky, "F1", 48f, true);
            }, "Abrir esta ajuda", "Também pelo botão <b>? Ajuda</b>, no canto superior direito.");
            Row(xl, ref y, w, 62f, iw, r => KeyCap(r.x, MidY(r, 38f), "R"),
                "Jogar de novo", "Na tela de fim de partida.");
            Row(xl, ref y, w, 62f, iw, r => KeyCap(r.x, MidY(r, 38f), "M"),
                "Voltar ao menu", "Na tela de fim de partida.");

            Txt(new Rect(xr, c.y, w, 24f), "Jukebox (perto do toca-discos)", 17, Gold, FontStyle.Bold, TextAnchor.UpperLeft, false);
            y = c.y + 30f;
            Row(xr, ref y, w, 62f, iw, r => KeyCap(r.x, MidY(r, 38f), "F", 0f, true),
                "Abrir e fechar", "Perto da jukebox. Esc também fecha.");
            Row(xr, ref y, w, 62f, iw, r => KeyCap(r.x, MidY(r, 38f), "Espaço", 84f),
                "Tocar / pausar", "Com a jukebox aberta.");
            Row(xr, ref y, w, 62f, iw, r => { float ky = MidY(r, 38f); KeyCap(r.x, ky, "←"); KeyCap(r.x + 42f, ky, "→"); },
                "Trocar de faixa", "Anterior e próxima.");
            Row(xr, ref y, w, 62f, iw, r => { float ky = MidY(r, 38f); KeyCap(r.x, ky, "↑"); KeyCap(r.x + 42f, ky, "↓"); },
                "Volume da música", "Aumenta e diminui.");
        }

        // ------------------------------------------------------------------ janela
        void OnGUI()
        {
            EnsureStyles();

            float s = Screen.height / RefH;
            float W = Screen.width / s;
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

            if (!IsOpen)
            {
                if (ButtonVisible)
                {
                    GUI.depth = -50;
                    if (GUI.Button(ButtonRect(W), "?  Ajuda (H)", buttonStyle)) Open();
                }
                GUI.matrix = oldMatrix;
                return;
            }

            GUI.depth = -200;
            Fill(new Rect(0f, 0f, W, RefH), new Color(0f, 0f, 0f, 0.68f));

            Rect panel = new Rect(W * 0.5f - 450f, 62f, 900f, 596f);
            Fill(new Rect(panel.x - 3f, panel.y - 3f, panel.width + 6f, panel.height + 6f), new Color(Gold.r, Gold.g, Gold.b, 0.9f));
            Fill(panel, new Color(0.09f, 0.06f, 0.035f, 0.98f));

            Txt(new Rect(panel.x + 28f, panel.y + 12f, 500f, 44f), "COMO JOGAR", 30, Gold, FontStyle.Bold, TextAnchor.MiddleLeft, false);
            if (GUI.Button(new Rect(panel.xMax - 180f, panel.y + 14f, 152f, 36f), "Fechar (Esc)", buttonStyle)) Close();

            for (int i = 0; i < PageCount; i++)
            {
                Rect tab = new Rect(panel.x + 28f + i * 208f, panel.y + 62f, 200f, 36f);
                bool sel = i == page;
                Fill(tab, sel ? Gold : new Color(1f, 1f, 1f, 0.09f));
                Txt(tab, (i + 1) + ". " + PageTitles[i], 16, sel ? Ink : Cream, FontStyle.Bold, TextAnchor.MiddleCenter, false);
                if (GUI.Button(tab, GUIContent.none, GUIStyle.none)) page = i;
            }
            Fill(new Rect(panel.x + 28f, panel.y + 100f, panel.width - 56f, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.5f));

            Rect c = new Rect(panel.x + 28f, panel.y + 112f, panel.width - 56f, 428f);
            switch (page)
            {
                case 0: PageGoal(c); break;
                case 1: PageAim(c); break;
                case 2: PageWalk(c); break;
                default: PageShortcuts(c); break;
            }

            float fy = panel.yMax - 56f;
            GUI.enabled = page > 0;
            if (GUI.Button(new Rect(panel.x + 28f, fy, 150f, 40f), "< Anterior", buttonStyle)) Go(-1);
            GUI.enabled = true;

            bool last = page == PageCount - 1;
            if (GUI.Button(new Rect(panel.xMax - 28f - 190f, fy, 190f, 40f), last ? "Entendi! Jogar" : "Próxima >", buttonStyle))
            {
                if (last) Close(); else Go(1);
            }
            Txt(new Rect(panel.x + 190f, fy, panel.width - 410f, 40f),
                (page + 1) + " / " + PageCount + "     •     ← → trocam de página     •     H ou Esc fecham",
                13, new Color(1f, 1f, 1f, 0.6f), FontStyle.Normal, TextAnchor.MiddleCenter, false);

            GUI.matrix = oldMatrix;
        }
    }
}
