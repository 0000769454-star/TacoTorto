#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TacoTorto.Core;
using TacoTorto.Menu;
using TacoTorto.UI;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Parte da interface do TTMenuBuilder: logo, telas (principal, jogar, modos, configurações),
    /// aviso, fade de abertura e ligação dos componentes de runtime.
    /// </summary>
    public static partial class TTMenuBuilder
    {
        static readonly Vector2 TL = new Vector2(0f, 1f);
        static readonly Vector2 BL = new Vector2(0f, 0f);
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        static readonly Vector2 TopMid = new Vector2(0.5f, 1f);
        const float PanelW = 1000f;

        static Sprite Spr(string n) => TTUISprites.Load(n);

        static void BuildUI()
        {
            backButtons.Clear();
            LoadUIAssets();
            BuildEventSystem();
            BuildCanvas();
            BuildBackdrop();
            BuildLogo();
            BuildMainScreen();
            var modes = EnsureModes();
            BuildPlayScreen(modes);
            BuildModesScreen(modes);
            BuildSettingsScreen();
            BuildFooter();
            BuildToast();
            BuildIntroFade();
            WireMenu();
            BindBalls();
        }

        // ------------------------------------------------------------------ recursos

        static void LoadUIAssets()
        {
            Directory.CreateDirectory("Assets/Textures/UI");
            AssetDatabase.Refresh();
            if (Spr("ui_panel") == null || Spr("ui_card") == null || Spr("ui_button_fill") == null || Spr("ui_handle_ball") == null)
            {
                TTUISprites.GenerateAll();
                AssetDatabase.Refresh();
            }
            if (Spr("logo_cue_c") == null)
            {
                TTLogoArt.Generate();
                AssetDatabase.Refresh();
            }
            sPanel = Spr("ui_panel"); sCard = Spr("ui_card"); sFill = Spr("ui_button_fill"); sRing = Spr("ui_button_ring");
            sGlow = Spr("ui_glow"); sTrack = Spr("ui_track"); sHandle = Spr("ui_handle_ball"); sDivider = Spr("ui_divider");
            sShade = Spr("ui_left_shade"); sVignette = Spr("ui_vignette"); sCircle = Spr("ui_circle"); sCue = Spr("logo_cue_c");
            sArrow = EnsureArrowSprite();

            fDisplay = TTFontTool.Display; fBody = TTFontTool.Body; fItalic = TTFontTool.BodyItalic;
            if (fDisplay == null) fDisplay = fBody;
            if (fBody == null) fBody = fDisplay;
            if (fItalic == null) fItalic = fBody;
            if (fDisplay == null) { fDisplay = fBody = fItalic = TMP_Settings.defaultFontAsset; }

            mLabel = FontMat(fDisplay, "TT_Label", Color.black, 0f, new Color(0f, 0f, 0f, 0.75f), 0.5f, -0.5f, 0.3f, 0.1f);
            mTitle = FontMat(fDisplay, "TT_Title", Ink, 0.22f, new Color(0f, 0f, 0f, 0.7f), 0.6f, -0.6f, 0.35f, 0.15f);
            AssetDatabase.SaveAssets();
        }

        static void BuildEventSystem()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            sc.matchWidthOrHeight = 0.5f;
            cv = (RectTransform)go.transform;
        }

        static void BuildBackdrop()
        {
            var shade = Img("SombraEsquerda", cv, sShade, Color.white);
            var r = shade.rectTransform;
            r.anchorMin = new Vector2(0f, 0f); r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(1300f, 0f);

            var vig = Img("Vinheta", cv, sVignette, Color.white);
            Stretch(vig.rectTransform);
        }

        // ------------------------------------------------------------------ logo

        static RectTransform LogoLetter(RectTransform parent, string ch, float size, Color color, Vector2 pos, float rot)
        {
            var t = Txt("L_" + ch, parent, ch, fDisplay, size, color, TextAlignmentOptions.Center, 0f, mTitle);
            float w = Measure(ch, size);
            Place(t.rectTransform, BL, Mid, pos, new Vector2(w + 20f, size * 1.3f));
            t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
            return t.rectTransform;
        }

        static void BuildLogo()
        {
            var root = Rect("Logo", cv);
            Place(root, TL, TL, new Vector2(90f, -50f), new Vector2(760f, 470f));
            var letters = new List<RectTransform>();

            const float s1 = 175f, s2 = 205f, kern = -8f;

            // linha 1: t a c o
            float wT = Measure("t", s1), wA = Measure("a", s1), wC = Measure("c", s1), wO = Measure("o", s1);
            float total1 = wT + wA + wC + wO + kern * 3f;
            float x = (760f - total1) * 0.5f;
            const float y1 = 345f;
            letters.Add(LogoLetter(root, "t", s1, Cream, new Vector2(x + wT * 0.5f, y1), 3f)); x += wT + kern;
            letters.Add(LogoLetter(root, "a", s1, Cream, new Vector2(x + wA * 0.5f, y1), -2f)); x += wA + kern;

            letters.Add(LogoLetter(root, "c", s1, Cream, new Vector2(x + wC * 0.5f, y1), -2f)); x += wC + kern;

            letters.Add(LogoLetter(root, "o", s1, Cream, new Vector2(x + wO * 0.5f, y1), 3f));

            // linha 2: torto (dourado, letras tortas)
            string word = "torto";
            float[] rot = { -4f, 3f, -2f, 4f, -3f };
            float[] dy = { 0f, 6f, -4f, 5f, -3f };
            var widths = new float[word.Length];
            float total2 = 0f;
            for (int i = 0; i < word.Length; i++) { widths[i] = Measure(word[i].ToString(), s2); total2 += widths[i]; }
            total2 += kern * (word.Length - 1);
            x = (760f - total2) * 0.5f;
            const float y2 = 165f;
            for (int i = 0; i < word.Length; i++)
            {
                letters.Add(LogoLetter(root, word[i].ToString(), s2, Gold, new Vector2(x + widths[i] * 0.5f, y2 + dy[i]), rot[i]));
                x += widths[i] + kern;
            }

            // subtítulo
            var sub = Rect("Subtitulo", root);
            Place(sub, BL, Mid, new Vector2(380f, 44f), new Vector2(760f, 80f));
            var subGroup = sub.gameObject.AddComponent<CanvasGroup>();
            var line = Img("Fio", sub, sDivider, new Color(Gold.r, Gold.g, Gold.b, 0.85f));
            Place(line.rectTransform, Mid, Mid, new Vector2(0f, 26f), new Vector2(720f, 22f));
            var st = Txt("Texto", sub, "SINUCA 3D<space=0.55em><color=#EDBD57>•</color><space=0.55em>A MIRA É TORTA, O ESTILO NÃO", fBody, 23f, Cream, TextAlignmentOptions.Center, 14f);
            st.richText = true; st.wordSpacing = 8f;
            Place(st.rectTransform, Mid, Mid, new Vector2(0f, -8f), new Vector2(760f, 44f));

            logoCtl = root.gameObject.AddComponent<LogoController>();
            var so = new SerializedObject(logoCtl);
            SetObj(so, "root", root);
            SetArr(so, "letters", letters);
            SetObj(so, "subtitle", sub);
            SetObj(so, "subtitleGroup", subGroup);
            SetVec2(so, "heroPosition", new Vector2(90f, -50f));
            SetFloat(so, "heroScale", 1f);
            SetVec2(so, "compactPosition", new Vector2(90f, -36f));
            SetFloat(so, "compactScale", 0.5f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ blocos reutilizáveis

        static UIScreen MakeScreen(string name, Vector2 pos, Vector2 size)
        {
            var r = Rect(name, cv);
            Place(r, TL, TL, pos, size);
            return r.gameObject.AddComponent<UIScreen>();
        }

        static void AddStagger(UIScreen screen, params RectTransform[] items)
        {
            var st = screen.gameObject.AddComponent<ScreenStagger>();
            var so = new SerializedObject(st);
            SetObj(so, "screen", screen);
            SetArr(so, "items", items);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void MakePanel(Transform parent)
        {
            var p = Img("Painel", parent, sPanel, Color.white, true, true);
            Stretch(p.rectTransform);
        }

        static void MakeTitle(Transform parent, string text, float y)
        {
            var t = Txt("Titulo", parent, text, fDisplay, 56f, Gold, TextAlignmentOptions.Center, 4f, mTitle);
            Place(t.rectTransform, TopMid, TopMid, new Vector2(0f, y), new Vector2(900f, 80f));
            var d = Img("Fio", parent, sDivider, new Color(Gold.r, Gold.g, Gold.b, 0.8f));
            Place(d.rectTransform, TopMid, TopMid, new Vector2(0f, y - 84f), new Vector2(620f, 22f));
        }

        static Button MakeButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, string hint,
            bool isBack = false, float fontSize = 44f)
        {
            var root = Rect(name, parent);
            Place(root, TL, TL, pos, size);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;

            var vis = Rect("Visual", root);
            Stretch(vis);
            float m = Mathf.Max(1f, 100f / size.y);

            var glow = Img("Brilho", vis, sGlow, new Color(1f, 0.82f, 0.45f, 0f), true);
            glow.pixelsPerUnitMultiplier = m;
            Stretch(glow.rectTransform, -34f, -34f, -34f, -34f);

            var fill = Img("Fundo", vis, sFill, isBack ? new Color(0.22f, 0.12f, 0.07f, 1f) : new Color(0.08f, 0.30f, 0.20f, 1f), true);
            fill.pixelsPerUnitMultiplier = m;
            Stretch(fill.rectTransform);

            var ring = Img("Moldura", vis, sRing, GoldDark, true);
            ring.pixelsPerUnitMultiplier = m;
            Stretch(ring.rectTransform);

            var label = Txt("Texto", vis, text, fDisplay, fontSize, Cream, TextAlignmentOptions.Center, 3f, mLabel);
            Stretch(label.rectTransform);

            var ab = root.gameObject.AddComponent<AnimatedButton>();
            var so = new SerializedObject(ab);
            SetObj(so, "visual", vis);
            SetObj(so, "frame", ring);
            SetObj(so, "glow", glow);
            SetObj(so, "label", label);
            SetString(so, "hint", hint);
            SetBool(so, "isBackButton", isBack);
            so.ApplyModifiedPropertiesWithoutUndo();

            if (isBack) backButtons.Add(btn);
            return btn;
        }

        static Button MakeArrow(Transform parent, string name, Vector2 anchor, Vector2 pos, bool flip)
        {
            var root = Rect(name, parent);
            Place(root, anchor, Mid, pos, new Vector2(56f, 56f));
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var b = root.gameObject.AddComponent<Button>();
            b.targetGraphic = hit;
            b.transition = Selectable.Transition.None;

            var arrow = Img("Seta", root, sArrow, Gold);
            Place(arrow.rectTransform, Mid, Mid, Vector2.zero, new Vector2(36f, 36f));
            if (flip) arrow.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            var ab = root.gameObject.AddComponent<AnimatedButton>();
            var so = new SerializedObject(ab);
            SetObj(so, "frame", arrow);
            SetColor(so, "frameNormal", Gold);
            SetColor(so, "frameHover", Cream);
            SetFloat(so, "hoverShift", 0f);
            SetFloat(so, "tiltDegrees", 0f);
            SetFloat(so, "hoverScale", 1.15f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return b;
        }

        static void MakeSelectorBody(RectTransform sel, out Button prev, out Button next, out TMP_Text value)
        {
            var bg = Img("Fundo", sel, sTrack, new Color(0.02f, 0.08f, 0.055f, 0.95f), true);
            bg.pixelsPerUnitMultiplier = 2.5f;
            Stretch(bg.rectTransform);
            prev = MakeArrow(sel, "Anterior", new Vector2(0f, 0.5f), new Vector2(40f, 0f), false);
            next = MakeArrow(sel, "Proximo", new Vector2(1f, 0.5f), new Vector2(-40f, 0f), true);
            var v = Txt("Valor", sel, "-", fDisplay, 32f, Cream, TextAlignmentOptions.Center, 1.5f, mLabel);
            Stretch(v.rectTransform, 80f, 0f, 80f, 0f);
            value = v;
        }

        static OptionSelector MakeSelector(Transform parent, string name, string title, float y)
        {
            var row = Rect(name, parent);
            Place(row, TL, new Vector2(0f, 0.5f), new Vector2(70f, y), new Vector2(860f, 64f));
            var lbl = Txt("Rotulo", row, title, fBody, 30f, CreamDim, TextAlignmentOptions.MidlineLeft, 1f);
            Place(lbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(320f, 50f));

            var sel = Rect("Seletor", row);
            Place(sel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(520f, 64f));
            var grp = sel.gameObject.AddComponent<CanvasGroup>();
            Button prev, next; TMP_Text val;
            MakeSelectorBody(sel, out prev, out next, out val);

            var os = sel.gameObject.AddComponent<OptionSelector>();
            var so = new SerializedObject(os);
            SetObj(so, "previous", prev);
            SetObj(so, "next", next);
            SetObj(so, "valueLabel", val);
            SetObj(so, "group", grp);
            so.ApplyModifiedPropertiesWithoutUndo();
            return os;
        }

        static Slider MakeSlider(Transform parent, string name, Vector2 pos, float width)
        {
            var root = Rect(name, parent);
            Place(root, TL, new Vector2(0f, 0.5f), pos, new Vector2(width, 40f));

            var bg = Img("Fundo", root, sTrack, new Color(0.02f, 0.08f, 0.055f, 1f), true, true);
            bg.pixelsPerUnitMultiplier = 2.5f;
            Stretch(bg.rectTransform, 0f, 9f, 0f, 9f);

            var fa = Rect("AreaPreenchimento", root);
            Stretch(fa, 22f, 13f, 22f, 13f); // mesma margem da área do puxador: o preenchimento termina no centro da bola
            var fill = Img("Preenchimento", fa, sTrack, Gold, true);
            fill.pixelsPerUnitMultiplier = 3f;
            Stretch(fill.rectTransform);

            var ha = Rect("AreaPuxador", root);
            Stretch(ha, 22f, 0f, 22f, 0f);
            var handle = Img("Puxador", ha, sHandle, Color.white, false, true);
            // o Slider estica o puxador na vertical (âncoras 0..1): altura final = 40 (área) + 4 = 44, igual à largura → bola redonda
            Place(handle.rectTransform, Mid, Mid, Vector2.zero, new Vector2(44f, 4f));

            var s = root.gameObject.AddComponent<Slider>();
            s.transition = Selectable.Transition.None;
            s.targetGraphic = handle;
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f; s.maxValue = 1f; s.wholeNumbers = false;
            s.value = 0.8f;
            return s;
        }

        // ------------------------------------------------------------------ tela principal

        static void BuildMainScreen()
        {
            mainScr = MakeScreen("Tela_Principal", new Vector2(90f, -552f), new Vector2(760f, 480f));
            var t = mainScr.transform;
            btnPlay = MakeButton(t, "Btn_Jogar", "JOGAR", new Vector2(0f, 0f), new Vector2(560f, 104f),
                "Monte uma partida contra o computador ou contra um amigo.");
            btnModes = MakeButton(t, "Btn_Modos", "MODOS DE JOGO", new Vector2(0f, -126f), new Vector2(560f, 104f),
                "Bola 8, Bola 9 e sinuca livre: três jeitos de errar.");
            btnSettings = MakeButton(t, "Btn_Config", "CONFIGURAÇÕES", new Vector2(0f, -252f), new Vector2(560f, 104f),
                "Volumes e qualidade gráfica. A mira torta não tem ajuste.");

            var hint = Txt("Dica", t, "", fItalic, 28f, CreamDim, TextAlignmentOptions.TopLeft, 0f);
            hint.textWrappingMode = TextWrappingModes.Normal;
            Place(hint.rectTransform, TL, TL, new Vector2(8f, -392f), new Vector2(720f, 80f));
            var hg = hint.gameObject.AddComponent<CanvasGroup>();
            var hl = hint.gameObject.AddComponent<MenuHintLabel>();
            var so = new SerializedObject(hl);
            SetObj(so, "text", hint);
            SetObj(so, "group", hg);
            so.ApplyModifiedPropertiesWithoutUndo();

            AddStagger(mainScr, (RectTransform)btnPlay.transform, (RectTransform)btnModes.transform, (RectTransform)btnSettings.transform);
        }

        // ------------------------------------------------------------------ jogar

        static void BuildPlayScreen(GameModeDefinition[] modes)
        {
            playScr = MakeScreen("Tela_Jogar", new Vector2(90f, -270f), new Vector2(PanelW, 770f));
            var t = playScr.transform;
            MakePanel(t);
            MakeTitle(t, "PREPARAR PARTIDA", -36f);

            var opponent = MakeSelector(t, "Sel_Adversario", "Adversário", -170f);
            var mode = MakeSelector(t, "Sel_Modalidade", "Modalidade", -256f);
            var difficulty = MakeSelector(t, "Sel_Dificuldade", "Dificuldade", -342f);
            var bestOf = MakeSelector(t, "Sel_Rodadas", "Partida", -428f);
            var table = MakeSelector(t, "Sel_Mesa", "Mesa", -514f);

            var summary = Txt("Resumo", t, "", fItalic, 26f, Gold, TextAlignmentOptions.Center, 0f);
            summary.textWrappingMode = TextWrappingModes.Normal;
            Place(summary.rectTransform, TL, TL, new Vector2(70f, -572f), new Vector2(860f, 70f));

            var back = MakeButton(t, "Btn_Voltar", "VOLTAR", new Vector2(70f, -666f), new Vector2(270f, 80f), "", true, 36f);
            var start = MakeButton(t, "Btn_Comecar", "COMEÇAR PARTIDA", new Vector2(360f, -666f), new Vector2(570f, 80f),
                "Vamos ver essa tacada.", false, 36f);

            var ps = playScr.gameObject.AddComponent<PlayScreen>();
            var so = new SerializedObject(ps);
            SetObj(so, "opponent", opponent);
            SetObj(so, "mode", mode);
            SetObj(so, "difficulty", difficulty);
            SetObj(so, "bestOf", bestOf);
            SetObj(so, "tableTheme", table);
            SetObj(so, "startButton", start);
            SetObj(so, "summary", summary);
            SetArr(so, "modes", modes);
            so.ApplyModifiedPropertiesWithoutUndo();

            AddStagger(playScr,
                (RectTransform)opponent.transform.parent, (RectTransform)mode.transform.parent, (RectTransform)difficulty.transform.parent,
                (RectTransform)bestOf.transform.parent, (RectTransform)table.transform.parent,
                summary.rectTransform, (RectTransform)back.transform, (RectTransform)start.transform);
        }

        // ------------------------------------------------------------------ modos

        static RectTransform MakeCard(Transform parent, GameModeDefinition def, Vector2 pos, Color ballColor, string number, Color numberColor)
        {
            var root = Rect("Cartao_" + def.id, parent);
            Place(root, TL, TL, pos, new Vector2(300f, 430f));
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;

            var vis = Rect("Visual", root);
            Stretch(vis);
            var glow = Img("Brilho", vis, sGlow, new Color(1f, 0.82f, 0.45f, 0f), true);
            Stretch(glow.rectTransform, -30f, -30f, -30f, -30f);
            var bg = Img("Fundo", vis, sCard, new Color(0.10f, 0.28f, 0.19f, 1f), true);
            Stretch(bg.rectTransform);
            var ring = Img("Moldura", vis, sRing, GoldDark, true);
            ring.pixelsPerUnitMultiplier = 1f;
            Stretch(ring.rectTransform);

            // bola decorativa
            var ball = Img("Bola", vis, sCircle, ballColor);
            Place(ball.rectTransform, TL, Mid, new Vector2(150f, -88f), new Vector2(116f, 116f));
            if (!string.IsNullOrEmpty(number))
            {
                var disc = Img("Disco", ball.transform, sCircle, Cream);
                Place(disc.rectTransform, Mid, Mid, Vector2.zero, new Vector2(60f, 60f));
                var n = Txt("Numero", disc.transform, number, fDisplay, 40f, Ink, TextAlignmentOptions.Center, 0f);
                Stretch(n.rectTransform);
            }
            else
            {
                var dot = Img("Ponto", ball.transform, sCircle, new Color(0.85f, 0.18f, 0.15f, 1f));
                Place(dot.rectTransform, Mid, Mid, new Vector2(-22f, 22f), new Vector2(18f, 18f));
            }

            var title = Txt("Titulo", vis, "", fDisplay, 38f, Cream, TextAlignmentOptions.Center, 2f, mLabel);
            Place(title.rectTransform, TL, TopMid, new Vector2(150f, -170f), new Vector2(280f, 56f));
            var desc = Txt("Descricao", vis, "", fBody, 23f, CreamDim, TextAlignmentOptions.Top, 0f);
            desc.textWrappingMode = TextWrappingModes.Normal;
            Place(desc.rectTransform, TL, TopMid, new Vector2(150f, -232f), new Vector2(252f, 130f));

            var badgeBg = Img("Selo", vis, sTrack, new Color(0.35f, 0.27f, 0.15f, 1f), true);
            badgeBg.pixelsPerUnitMultiplier = 2f;
            Place(badgeBg.rectTransform, TL, Mid, new Vector2(150f, -388f), new Vector2(180f, 40f));
            var badge = Txt("SeloTexto", badgeBg.transform, "EM BREVE", fDisplay, 20f, Cream, TextAlignmentOptions.Center, 2f);
            Stretch(badge.rectTransform);

            var ab = root.gameObject.AddComponent<AnimatedButton>();
            var abSo = new SerializedObject(ab);
            SetObj(abSo, "visual", vis);
            SetObj(abSo, "frame", ring);
            SetObj(abSo, "glow", glow);
            SetObj(abSo, "label", title);
            SetFloat(abSo, "hoverShift", 0f);
            SetFloat(abSo, "tiltDegrees", 1.2f);
            abSo.ApplyModifiedPropertiesWithoutUndo();

            var mc = root.gameObject.AddComponent<ModeCard>();
            var so = new SerializedObject(mc);
            SetObj(so, "definition", def);
            SetObj(so, "title", title);
            SetObj(so, "description", desc);
            SetObj(so, "badge", badge);
            SetObj(so, "badgeBackground", badgeBg);
            SetObj(so, "button", btn);
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static void BuildModesScreen(GameModeDefinition[] modes)
        {
            modesScr = MakeScreen("Tela_Modos", new Vector2(90f, -270f), new Vector2(PanelW, 720f));
            var t = modesScr.transform;
            MakePanel(t);
            MakeTitle(t, "MODOS DE JOGO", -36f);

            var items = new List<RectTransform>();
            var ballColors = new[] { new Color(0.07f, 0.07f, 0.09f, 1f), new Color(0.96f, 0.78f, 0.18f, 1f), new Color(0.97f, 0.95f, 0.90f, 1f) };
            var numbers = new[] { "8", "9", "" };
            for (int i = 0; i < modes.Length && i < 3; i++)
                items.Add(MakeCard(t, modes[i], new Vector2(22f + i * 326f, -150f), ballColors[i], numbers[i], Ink));

            var back = MakeButton(t, "Btn_Voltar", "VOLTAR", new Vector2(70f, -614f), new Vector2(270f, 80f), "", true, 36f);
            items.Add((RectTransform)back.transform);
            AddStagger(modesScr, items.ToArray());
        }

        // ------------------------------------------------------------------ configurações

        static TMP_Text MakeValueLabel(Transform parent, float y)
        {
            var v = Txt("Valor", parent, "100%", fDisplay, 32f, Gold, TextAlignmentOptions.MidlineRight, 1f, mLabel);
            Place(v.rectTransform, TL, new Vector2(0f, 0.5f), new Vector2(830f, y), new Vector2(100f, 44f));
            return v;
        }

        static RectTransform MakeRowLabel(Transform parent, string text, float y)
        {
            var l = Txt("Rotulo_" + text, parent, text, fBody, 30f, CreamDim, TextAlignmentOptions.MidlineLeft, 1f);
            Place(l.rectTransform, TL, new Vector2(0f, 0.5f), new Vector2(70f, y), new Vector2(320f, 50f));
            return l.rectTransform;
        }

        static void BuildSettingsScreen()
        {
            settingsScr = MakeScreen("Tela_Config", new Vector2(90f, -250f), new Vector2(PanelW, 810f));
            var t = settingsScr.transform;
            MakePanel(t);
            MakeTitle(t, "CONFIGURAÇÕES", -36f);
            var items = new List<RectTransform>();

            items.Add(MakeRowLabel(t, "Volume geral", -172f));
            var master = MakeSlider(t, "Sl_Geral", new Vector2(400f, -172f), 420f);
            var masterVal = MakeValueLabel(t, -172f);

            items.Add(MakeRowLabel(t, "Música", -254f));
            var music = MakeSlider(t, "Sl_Musica", new Vector2(400f, -254f), 420f);
            var musicVal = MakeValueLabel(t, -254f);

            items.Add(MakeRowLabel(t, "Efeitos sonoros", -336f));
            var sfx = MakeSlider(t, "Sl_Efeitos", new Vector2(400f, -336f), 420f);
            var sfxVal = MakeValueLabel(t, -336f);

            items.Add(MakeRowLabel(t, "Qualidade gráfica", -418f));
            var q = Rect("Seletor_Qualidade", t);
            Place(q, TL, new Vector2(0f, 0.5f), new Vector2(400f, -418f), new Vector2(530f, 64f));
            Button qPrev, qNext; TMP_Text qLabel;
            MakeSelectorBody(q, out qPrev, out qNext, out qLabel);

            items.Add(MakeRowLabel(t, "Tela cheia", -500f));
            var fs = MakeButton(t, "Btn_TelaCheia", "DESLIGADA", new Vector2(400f, -500f + 33f), new Vector2(530f, 66f),
                "Alterna entre janela e tela cheia.", false, 28f);
            var fsLabel = fs.GetComponentInChildren<TMP_Text>();

            var back = MakeButton(t, "Btn_Voltar", "VOLTAR", new Vector2(70f, -695f), new Vector2(270f, 78f), "", true, 36f);

            // separadores finos entre as configurações (ficam atrás dos controles)
            float[] rowY = { -172f, -254f, -336f, -418f, -500f };
            for (int i = 0; i < 4; i++)
            {
                var sep = Img("Sep_" + (i + 1), t, null, new Color(Gold.r, Gold.g, Gold.b, 0.16f));
                Place(sep.rectTransform, TL, new Vector2(0f, 0.5f), new Vector2(70f, (rowY[i] + rowY[i + 1]) * 0.5f), new Vector2(860f, 2f));
                sep.rectTransform.SetSiblingIndex(3 + i);
            }

            var ss = settingsScr.gameObject.AddComponent<SettingsScreen>();
            var so = new SerializedObject(ss);
            SetObj(so, "masterSlider", master); SetObj(so, "masterValue", masterVal);
            SetObj(so, "musicSlider", music); SetObj(so, "musicValue", musicVal);
            SetObj(so, "sfxSlider", sfx); SetObj(so, "sfxValue", sfxVal);
            SetObj(so, "qualityPrev", qPrev); SetObj(so, "qualityNext", qNext); SetObj(so, "qualityLabel", qLabel);
            SetObj(so, "fullscreenButton", fs); SetObj(so, "fullscreenLabel", fsLabel);
            so.ApplyModifiedPropertiesWithoutUndo();

            items.Add(master.GetComponent<RectTransform>()); items.Add(music.GetComponent<RectTransform>());
            items.Add(sfx.GetComponent<RectTransform>()); items.Add(q); items.Add((RectTransform)fs.transform);
            items.Add((RectTransform)back.transform);
            // apenas o que não tem posição ligada a outro item entra no escalonamento
            items.RemoveAll(r => r == null);
            AddStagger(settingsScr, items.ToArray());
        }

        // ------------------------------------------------------------------ extras

        static void BuildFooter()
        {
            var f = Txt("Rodape", cv, "Taco Torto  •  versão de desenvolvimento", fBody, 22f,
                new Color(CreamDim.r, CreamDim.g, CreamDim.b, 0.7f), TextAlignmentOptions.MidlineLeft, 1f);
            Place(f.rectTransform, BL, BL, new Vector2(90f, 30f), new Vector2(700f, 32f));
        }

        static void BuildToast()
        {
            var r = Rect("Aviso", cv);
            Place(r, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(820f, 76f));
            var bg = Img("Fundo", r, sFill, new Color(0.07f, 0.05f, 0.03f, 0.96f), true);
            bg.pixelsPerUnitMultiplier = 1.6f;
            Stretch(bg.rectTransform);
            var ring = Img("Borda", r, sRing, Gold, true);
            ring.pixelsPerUnitMultiplier = 1.6f;
            Stretch(ring.rectTransform);
            var tx = Txt("Texto", r, "", fBody, 28f, Cream, TextAlignmentOptions.Center, 0f);
            tx.textWrappingMode = TextWrappingModes.Normal;
            Stretch(tx.rectTransform, 24f, 0f, 24f, 0f);

            var toast = r.gameObject.AddComponent<Toast>();
            var so = new SerializedObject(toast);
            SetObj(so, "text", tx);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildIntroFade()
        {
            var f = Img("FadeAbertura", cv, null, Color.black);
            Stretch(f.rectTransform);
            introGroup = f.gameObject.AddComponent<CanvasGroup>();
            introGroup.alpha = 0f;
            introGroup.blocksRaycasts = false;
            introGroup.interactable = false;
            f.transform.SetAsLastSibling();
        }

        // ------------------------------------------------------------------ ligações

        static void WireMenu()
        {
            var sys = new GameObject("Sistema", typeof(ScreenManager), typeof(MainMenuController));
            var sm = sys.GetComponent<ScreenManager>();
            var mc = sys.GetComponent<MainMenuController>();

            var so = new SerializedObject(sm);
            SetObj(so, "initialScreen", mainScr);
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(mc);
            SetObj(so, "screens", sm);
            SetObj(so, "logo", logoCtl);
            SetObj(so, "cameraRig", cam.GetComponent<MenuCameraRig>());
            SetObj(so, "introFade", introGroup);
            SetObj(so, "mainScreen", mainScr);
            SetObj(so, "playScreen", playScr);
            SetObj(so, "modesScreen", modesScr);
            SetObj(so, "settingsScreen", settingsScr);
            SetObj(so, "playButton", btnPlay);
            SetObj(so, "modesButton", btnModes);
            SetObj(so, "settingsButton", btnSettings);
            SetArr(so, "backButtons", backButtons);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BindBalls()
        {
            if (ballRoot == null) return;
            var sim = ballRoot.gameObject.AddComponent<MenuBallSimulation>();
            var so = new SerializedObject(sim);
            SetArr(so, "balls", balls);
            SetFloat(so, "ballRadius", BallR);
            SetVec2(so, "halfExtents", new Vector2(1.27f, 0.635f));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
