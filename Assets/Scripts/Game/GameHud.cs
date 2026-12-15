using System.Collections;
using TMPro;
using TacoTorto.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TacoTorto.Core;

namespace TacoTorto.Game
{
    /// <summary>
    /// Interface da partida, montada em código: placar, indicador de vez, barra de força,
    /// avisos (faltas, pontos), legendas do adversário com fade in/out, pausa e fim de partida.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        public static GameHud Instance { get; private set; }
        public TMP_FontAsset DisplayFont => displayFont;
        public TMP_FontAsset BodyFont => bodyFont;
        public TMP_FontAsset LabelFont => labelFont != null ? labelFont : bodyFont;

        /// <summary>Esconde o HUD enquanto a câmera do clube mostra outra coisa (preparo do drinque).</summary>
        public void SetVisible(bool visible) { if (canvas != null) canvas.enabled = visible; }

        /// <summary>Cegueira: esconde todo o HUD da partida (os menus de pausa/fim continuam disponíveis).</summary>
        public void SetBlindHud(bool blind)
        {
            if (canvas == null) return;
            foreach (Transform c in canvas.transform)
            {
                string n = c.name;
                if (n == "Pausa" || n == "FimDeJogo" || n == "Configuracoes" || n == "Confirmar") continue;
                c.gameObject.SetActive(!blind);
            }
        }

        [SerializeField] TMP_FontAsset displayFont;
        [SerializeField] TMP_FontAsset bodyFont;
        [Tooltip("Rótulos e botões (sans semi-negrito). Vazio = usa a fonte de texto.")]
        [SerializeField] TMP_FontAsset labelFont;
        [SerializeField] string menuSceneName = "MainMenu";

        static readonly Color Gold = PremiumUI.BrassLight;
        static readonly Color Cream = PremiumUI.Cream;
        static readonly Color Dim = PremiumUI.Muted;

        Canvas canvas;
        TMP_Text[] names = new TMP_Text[2];
        TMP_Text[] scores = new TMP_Text[2];
        Image[] cards = new Image[2];      // filete de latão de cada placar
        Image[] turnMarks = new Image[2];  // marcador de quem joga
        TMP_Text turnLabel, roundLabel, hint, banner, subtitle, subtitleSpeaker, powerLabel;
        CanvasGroup bannerGroup, subtitleGroup, powerGroup, hintGroup;
        RectTransform powerFill;
        Image powerFillImage;
        CanvasGroup spinGroup;
        RectTransform spinDot;
                GameObject pausePanel, overPanel, settingsPanel, confirmPanel;
        TMP_Text overTitle, overSub;
        Coroutine bannerRoutine, subtitleRoutine;
        TurnManager tm;
        ShotController shots;
        bool paused;
        bool hintForced;

        void Awake()
        {
            Instance = this;
            Build();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            tm = TurnManager.Instance;
            shots = ShotController.Instance;
            if (tm == null) return;
            tm.Changed += Refresh;
            tm.FoulCommitted += (p, why) => Banner("FALTA!  " + why + "\nVez de " + tm.PlayerName(1 - p), PremiumUI.Garnet, 2.6f);
            tm.BallScored += (p, b) => Banner("ENCAÇAPOU!  " + tm.PlayerName(p), Gold, 1.8f);
            tm.RoundWon += w => Banner("RODADA PARA " + tm.PlayerName(w), Gold, 2.4f);
            tm.MatchWon += OnMatchWon;
            tm.TurnStarted += OnTurnStarted;
            Refresh();
        }

void OnTurnStarted(int p)
        {
            // o texto da dica é definido pelo PlayerController conforme o estado (andar / mirar)
            if (hint != null && tm.IsCpuTurn) hint.text = "";
        }

        /// <summary>Dica fixa na parte inferior (usada pelo jogador andando/mirando).</summary>
        public void SetHint(string text, bool visible = true)
        {
            if (hint != null) hint.text = text;
            hintForced = visible;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && tm != null && tm.Phase != TurnPhase.MatchOver
                && !(shots != null && shots.Charging) && !Jukebox.IsOpen && !Jukebox.ClosedThisFrame && !TacoTorto.Club.ClubUI.BlocksEscape)
            {
                // ESC volta um nível: confirmação / configurações -> pausa -> jogo
                if (confirmPanel != null && confirmPanel.activeSelf) confirmPanel.SetActive(false);
                else if (settingsPanel != null && settingsPanel.activeSelf) { settingsPanel.SetActive(false); GameSettings.Save(); }
                else TogglePause();
            }

            if (shots != null && powerGroup != null)
            {
                bool show = tm != null && tm.IsHumanTurn && shots.Aiming;
                powerGroup.alpha = Mathf.MoveTowards(powerGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
                float p = shots.Power01;
                powerFill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
                powerFillImage.color = Color.Lerp(PremiumUI.Brass, new Color(0.72f, 0.20f, 0.16f), Mathf.InverseLerp(0.45f, 1f, p));
                powerLabel.text = "FORÇA  " + Mathf.RoundToInt(p * 100f) + "%";
            }
            if (hintGroup != null)
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, (((tm != null && tm.IsHumanTurn) || hintForced) && !string.IsNullOrEmpty(hint.text)) ? 0.9f : 0f, Time.unscaledDeltaTime * 3f);
            if (shots != null && spinGroup != null)
            {
                bool showSpin = tm != null && tm.IsHumanTurn && shots.Aiming;
                spinGroup.alpha = Mathf.MoveTowards(spinGroup.alpha, showSpin ? 1f : 0f, Time.unscaledDeltaTime * 5f);
                if (spinDot != null) spinDot.anchoredPosition = shots.SpinOffset * 38f;
            }
        }

        // ---------------- API pública ----------------
        public void Banner(string text, Color color, float seconds)
        {
            banner.text = text; banner.color = color;
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(FadeRoutine(bannerGroup, 0.25f, seconds, 0.45f));
        }

        /// <summary>Legenda na parte inferior da tela, com fade in e fade out.</summary>
        public void ShowDialogue(string speaker, string text, float seconds = 3.2f)
        {
            subtitleSpeaker.text = speaker.ToUpperInvariant();
            subtitle.text = text;
            if (subtitleRoutine != null) StopCoroutine(subtitleRoutine);
            subtitleRoutine = StartCoroutine(FadeRoutine(subtitleGroup, 0.35f, seconds, 0.6f));
        }

        IEnumerator FadeRoutine(CanvasGroup g, float fin, float hold, float fout)
        {
            float t = 0f;
            while (t < fin) { t += Time.unscaledDeltaTime; g.alpha = t / fin; yield return null; }
            g.alpha = 1f;
            yield return new WaitForSecondsRealtime(hold);
            t = 0f;
            while (t < fout) { t += Time.unscaledDeltaTime; g.alpha = 1f - t / fout; yield return null; }
            g.alpha = 0f;
        }

        // ---------------- estado ----------------
        void Refresh()
        {
            if (tm == null) return;
            for (int i = 0; i < 2; i++)
            {
                names[i].text = tm.PlayerName(i);
                scores[i].text = tm.Scores[i].ToString();
                bool active = tm.CurrentPlayer == i && tm.Phase != TurnPhase.MatchOver;
                cards[i].color = active ? PremiumUI.BrassLight : PremiumUI.BrassDim;
                turnMarks[i].enabled = active;
                scores[i].alpha = active ? 1f : 0.62f;
                names[i].color = active ? Gold : Dim;
            }
            turnLabel.text = tm.Phase == TurnPhase.MatchOver ? "FIM DE JOGO"
                : tm.Phase == TurnPhase.ShotRunning ? "BOLAS EM MOVIMENTO"
                : tm.VsComputer && tm.CurrentPlayer == 0 ? "SUA VEZ" : "VEZ DE " + tm.PlayerName(tm.CurrentPlayer);
            roundLabel.text = "BOLINHO  •  RODADA " + tm.Round + "   (" + tm.RoundWins[0] + " x " + tm.RoundWins[1] + ")";
        }

        void OnMatchWon(int winner)
        {
            overTitle.text = tm.VsComputer && winner == 1 ? "VOCÊ PERDEU" : (tm.VsComputer ? "VOCÊ VENCEU!" : tm.PlayerName(winner) + " VENCEU!");
            overSub.text = "Rodadas  " + tm.RoundWins[0] + " x " + tm.RoundWins[1];
            overPanel.SetActive(true);
        }

        void TogglePause()
        {
            paused = !paused;
            pausePanel.SetActive(paused);
            if (GameManager.Instance != null) GameManager.Instance.SetState(paused ? GameState.Paused : GameState.Playing);
            else Time.timeScale = paused ? 0f : 1f;
        }

        void Rematch()
        {
            if (paused) TogglePause();
            overPanel.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Playing);
            tm.Rematch();
        }

        void ToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        }


        // ---------------- configurações (durante a pausa) ----------------
        const string ControlsText =
            "<b>MOVIMENTO</b>\nWASD  andar        SHIFT  passinhos        MOUSE  olhar\n\n" +
            "<b>MIRA E TACADA</b>\nQ  ir para a mesa / voltar a andar\n" +
            "BOTÃO DIREITO (segurar)  girar a mira  (+ SHIFT: ajuste fino)\n" +
            "BOTÃO ESQUERDO (segurar)  carregar a força  —  soltar executa a tacada\n" +
            "SETAS  ponto de impacto na bola (efeito)        R  centralizar\n\n" +
            "<b>OUTROS</b>\nE  interagir (sentar, bar, conversar, jukebox, quadros)    ESC  pausa / voltar\nC  visão de cima        ESPAÇO  usar o poder guardado        M  manual de poderes";

        void BuildSettings(RectTransform root)
        {
            var rt = Rect("Configuracoes", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400, 1400));
            rt.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.014f, 0.01f, 0.84f);
            var panel = Rect("Painel", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060, 960));
            PremiumUI.Plate(panel);
            var t = Text("Titulo", panel, 44, TextAlignmentOptions.Center, true, new Vector2(0, -32), new Vector2(1000, 70), false, true);
            t.text = "CONFIGURAÇÕES"; PremiumUI.StyleTitle(t);
            PremiumUI.Rule(panel, new Vector2(0.5f, 1f), new Vector2(0, -108), 560);
            var sh = Lbl(Text("SomTitulo", panel, 24, TextAlignmentOptions.TopLeft, true, new Vector2(64, -130), new Vector2(400, 36)), 5f);
            sh.text = "SOM"; sh.color = PremiumUI.Brass;
            AddSlider(panel, "Volume geral", new Vector2(64, -172), GameSettings.Master, GameSettings.SetMaster);
            AddSlider(panel, "Música", new Vector2(64, -228), GameSettings.Music, GameSettings.SetMusic);
            AddSlider(panel, "Efeitos sonoros", new Vector2(64, -284), GameSettings.Sfx, GameSettings.SetSfx);
            AddSlider(panel, "Linha de mira", new Vector2(64, -340), GameSettings.AimOpacity, GameSettings.SetAimOpacity, 0.15f);
            var ch = Lbl(Text("ControlesTitulo", panel, 24, TextAlignmentOptions.TopLeft, true, new Vector2(64, -414), new Vector2(400, 36)), 5f);
            ch.text = "CONTROLES"; ch.color = PremiumUI.Brass;
            var ct = Text("ControlesTexto", panel, 23, TextAlignmentOptions.TopLeft, false, new Vector2(64, -456), new Vector2(932, 280));
            ct.text = ControlsText; ct.color = Cream; ct.richText = true; ct.lineSpacing = 2f;
            AddButton(panel, "VOLTAR", new Vector2(0, -422), () => { settingsPanel.SetActive(false); GameSettings.Save(); });
            settingsPanel = rt.gameObject;
            settingsPanel.SetActive(false);
        }

        void BuildConfirm(RectTransform root)
        {
            var rt = Rect("Confirmar", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400, 1400));
            rt.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.014f, 0.01f, 0.82f);
            var panel = Rect("Painel", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 400));
            PremiumUI.Plate(panel);
            var t = Text("Titulo", panel, 36, TextAlignmentOptions.Center, true, new Vector2(0, -44), new Vector2(620, 60), false, true);
            t.text = "VOLTAR AO MENU?"; PremiumUI.StyleTitle(t);
            PremiumUI.Rule(panel, new Vector2(0.5f, 1f), new Vector2(0, -112), 400);
            var s = Text("Sub", panel, 26, TextAlignmentOptions.Center, false, new Vector2(0, -128), new Vector2(600, 44), false, true);
            s.text = "A partida em andamento será perdida."; s.color = Cream;
            AddButton(panel, "SIM, SAIR", new Vector2(0, -42), ToMenu);
            AddButton(panel, "CONTINUAR JOGANDO", new Vector2(0, -120), () => confirmPanel.SetActive(false));
            confirmPanel = rt.gameObject;
            confirmPanel.SetActive(false);
        }

        void AddSlider(RectTransform parent, string label, Vector2 pos, float value, System.Action<float> setter, float min = 0f)
        {
            var row = Rect("Slider_" + label, parent, new Vector2(0, 1), pos, new Vector2(932, 48));
            var lb = Text("Rotulo", row, 24, TextAlignmentOptions.Left, false, Vector2.zero, new Vector2(260, 48));
            lb.text = label; lb.color = Cream;
            var vt = Text("Valor", row, 24, TextAlignmentOptions.Right, false, new Vector2(832, 0), new Vector2(100, 48));
            vt.color = Gold;
            var sr = Rect("Slider", row, new Vector2(0, 0.5f), new Vector2(290, 0), new Vector2(560, 24));
            var bg = Rect("Fundo", sr, new Vector2(0, 0), Vector2.zero, Vector2.zero);
            bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;
            bg.offsetMin = new Vector2(0, 8); bg.offsetMax = new Vector2(0, -8);
            bg.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.022f, 0.018f, 0.9f);
            var fillArea = Rect("AreaPreench", sr, new Vector2(0, 0), Vector2.zero, Vector2.zero);
            fillArea.anchorMin = Vector2.zero; fillArea.anchorMax = Vector2.one; fillArea.offsetMin = new Vector2(1, 9); fillArea.offsetMax = new Vector2(-14, -9);
            var fill = Rect("Preench", fillArea, new Vector2(0, 0), Vector2.zero, new Vector2(10, 0));
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.pivot = new Vector2(0, 0.5f);
            fill.gameObject.AddComponent<Image>().color = PremiumUI.Brass;
            var handleArea = Rect("AreaCursor", sr, new Vector2(0, 0), Vector2.zero, Vector2.zero);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one; handleArea.offsetMin = new Vector2(10, 0); handleArea.offsetMax = new Vector2(-10, 0);
            var handle = Rect("Cursor", handleArea, new Vector2(0, 0.5f), Vector2.zero, new Vector2(24, 40));
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.pivot = new Vector2(0.5f, 0.5f); handle.sizeDelta = new Vector2(30, 6);
            var hi = handle.gameObject.AddComponent<Image>(); hi.sprite = PremiumUI.Sprite("ball"); hi.color = PremiumUI.BrassLight;
            var sl = sr.gameObject.AddComponent<Slider>();
            sl.fillRect = fill; sl.handleRect = handle; sl.targetGraphic = hi;
            sl.minValue = min; sl.maxValue = 1f; sl.wholeNumbers = false;
            sl.SetValueWithoutNotify(value);
            vt.text = Mathf.RoundToInt(value * 100f) + "%";
            sl.onValueChanged.AddListener(v => { setter(v); vt.text = Mathf.RoundToInt(v * 100f) + "%"; });
            var evt = sr.gameObject; // o raycast precisa de um alvo: o fundo
            bg.GetComponent<Image>().raycastTarget = true;
        }

        // ---------------- construção da UI ----------------
        void Build()
        {
            var go = new GameObject("HUD");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)go.transform;

            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                var card = Rect("Placar_" + i, root, left ? new Vector2(0, 1) : new Vector2(1, 1), left ? new Vector2(36, -34) : new Vector2(-36, -34), new Vector2(372, 104));
                cards[i] = PremiumUI.Plate(card, 0.94f);
                turnMarks[i] = PremiumUI.Layer(card, "Vez", null, PremiumUI.BrassLight, 0f, false);
                var mk = turnMarks[i].rectTransform; mk.anchorMin = mk.anchorMax = mk.pivot = new Vector2(0, 0); mk.anchoredPosition = new Vector2(26, 24); mk.sizeDelta = new Vector2(54, 3);
                names[i] = Lbl(Text("Nome", card, 23, TextAlignmentOptions.TopLeft, true, new Vector2(26, -26), new Vector2(240, 36)), 5f);
                names[i].textWrappingMode = TextWrappingModes.NoWrap; names[i].overflowMode = TextOverflowModes.Ellipsis;
                scores[i] = Text("Pontos", card, 56, TextAlignmentOptions.Right, true, new Vector2(-28, -7), new Vector2(110, 90), true);
                PremiumUI.StyleTitle(scores[i], 0f);
            }

            var top = Rect("Vez", root, new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(860, 96));
            PremiumUI.Layer(top, "Penumbra", "fade", new Color(0.03f, 0.02f, 0.015f, 0.72f), 0f, false);
            turnLabel = Text("VezTexto", top, 30, TextAlignmentOptions.Center, true, new Vector2(0, -10), new Vector2(860, 46), false, true);
            PremiumUI.StyleTitle(turnLabel, 6f);
            PremiumUI.Rule(top, new Vector2(0.5f, 1f), new Vector2(0, -59), 460);
            var rd = Rect("Rodada", root, new Vector2(0.5f, 1), new Vector2(0, -97), new Vector2(760, 26));
            roundLabel = Lbl(Text("RodadaTexto", rd, 18, TextAlignmentOptions.Center, false, Vector2.zero, new Vector2(760, 26), false, true), 6f);
            roundLabel.color = Dim;

            // barra de força
            var pw = Rect("Forca", root, new Vector2(0.5f, 0), new Vector2(0, 78), new Vector2(560, 30));
            powerGroup = pw.gameObject.AddComponent<CanvasGroup>(); powerGroup.alpha = 0f; powerGroup.blocksRaycasts = false;
            PremiumUI.Layer(pw, "Sombra", "shadow", new Color(0f, 0f, 0f, 0.7f), 26f);
            PremiumUI.Layer(pw, "Fundo", null, new Color(0.045f, 0.033f, 0.026f, 0.95f));
            var fillRt = Rect("Preenchimento", pw, new Vector2(0, 0), Vector2.zero, Vector2.zero);
            fillRt.anchorMin = new Vector2(0, 0); fillRt.anchorMax = new Vector2(0, 1);
            fillRt.offsetMin = new Vector2(5, 5); fillRt.offsetMax = new Vector2(-5, -5);
            fillRt.pivot = new Vector2(0, 0.5f);
            powerFillImage = fillRt.gameObject.AddComponent<Image>();
            powerFill = fillRt;
            // a barra usa âncoras 0..p dentro do pai: ajuste de margens para respeitar o recuo
            powerFill.anchorMin = new Vector2(0, 0);
            PremiumUI.Layer(pw, "Filete", "frame_thin", PremiumUI.Brass, 3f);
            var pl = Rect("Rotulo", pw, new Vector2(0.5f, 1f), new Vector2(0, 32), new Vector2(560, 28));
            powerLabel = Lbl(Text("ForcaTexto", pl, 20, TextAlignmentOptions.Center, true, Vector2.zero, new Vector2(560, 28), false, true), 6f);
            powerLabel.color = Cream;

            var hn = Rect("Dica", root, new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1500, 36));
            PremiumUI.Layer(hn, "Penumbra", "fade", new Color(0.03f, 0.02f, 0.015f, 0.7f), 0f, false);
            hintGroup = hn.gameObject.AddComponent<CanvasGroup>(); hintGroup.alpha = 0f; hintGroup.blocksRaycasts = false;
            hint = Text("DicaTexto", hn, 20, TextAlignmentOptions.Center, false, Vector2.zero, new Vector2(1500, 36), false, true);
            hint.characterSpacing = 1.5f;
            hint.color = Cream;

            // aviso central
            var bn = Rect("Aviso", root, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1300, 160));
            bannerGroup = bn.gameObject.AddComponent<CanvasGroup>(); bannerGroup.alpha = 0f; bannerGroup.blocksRaycasts = false;
            PremiumUI.Layer(bn, "Penumbra", "fade", new Color(0.03f, 0.02f, 0.015f, 0.8f), 0f, false);
            PremiumUI.Rule(bn, new Vector2(0.5f, 1f), Vector2.zero, 760); PremiumUI.Rule(bn, new Vector2(0.5f, 0f), Vector2.zero, 760);
            banner = Text("AvisoTexto", bn, 42, TextAlignmentOptions.Center, true, Vector2.zero, new Vector2(1300, 160), false, true);
            PremiumUI.StyleTitle(banner, 3f, false);

            // legendas do adversário
            var sb = Rect("Legenda", root, new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(1240, 104)); // no alto: não cobre a bola branca
            subtitleGroup = sb.gameObject.AddComponent<CanvasGroup>(); subtitleGroup.alpha = 0f; subtitleGroup.blocksRaycasts = false;
            PremiumUI.Layer(sb, "Penumbra", "fade", new Color(0.03f, 0.02f, 0.015f, 0.86f), 0f, false);
            subtitleSpeaker = Lbl(Text("Falante", sb, 20, TextAlignmentOptions.Top, true, new Vector2(0, -10), new Vector2(1240, 28), false, true), 6f);
            subtitleSpeaker.color = PremiumUI.Brass;
            subtitle = Text("Fala", sb, 32, TextAlignmentOptions.Center, false, new Vector2(0, -34), new Vector2(1160, 64), false, true);
            subtitle.color = Cream;

            pausePanel = BuildOverlay(root, "Pausa", "PAUSA", out var pt, out var ps);
            var pauseBody = pausePanel.transform.Find("Painel");
            ((RectTransform)pauseBody).sizeDelta = new Vector2(640, 660);
            AddButton(pauseBody, "CONTINUAR", new Vector2(0, 50), TogglePause);
            AddButton(pauseBody, "CONFIGURAÇÕES", new Vector2(0, -26), () => settingsPanel.SetActive(true));
            AddButton(pauseBody, "REINICIAR PARTIDA", new Vector2(0, -102), Rematch);
            AddButton(pauseBody, "VOLTAR AO MENU", new Vector2(0, -178), () => confirmPanel.SetActive(true));
            AddButton(pauseBody, "MANUAL DE PODERES  (M)", new Vector2(0, -254), () => { var manual = TacoTorto.Club.PowerManual.Instance; if (manual != null) manual.Open(); });
            pausePanel.SetActive(false);
            BuildSettings(root);
            BuildConfirm(root);

            // indicador de ponto de impacto (efeito) na bola branca durante a mira
            var sp = Rect("Efeito", root, new Vector2(1, 0), new Vector2(-60, 70), new Vector2(124, 124));
            sp.SetAsFirstSibling(); // atrás dos painéis: a pausa escurece o indicador junto com o resto
            spinGroup = sp.gameObject.AddComponent<CanvasGroup>(); spinGroup.alpha = 0f; spinGroup.blocksRaycasts = false;
            PremiumUI.Layer(sp, "Sombra", "shadow", new Color(0f, 0f, 0f, 0.7f), 30f);
            PremiumUI.Layer(sp, "Bola", "ball", Color.white, 0f, false);
            var spRing = Rect("Borda", sp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(144, 144));
            var spr = spRing.gameObject.AddComponent<Image>(); spr.sprite = PremiumUI.Sprite("ring"); spr.color = PremiumUI.Brass; spr.raycastTarget = false;
            var spDot = Rect("Ponto", sp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
            var sdi = spDot.gameObject.AddComponent<Image>(); sdi.sprite = PremiumUI.Sprite("disc"); sdi.color = new Color(0.66f, 0.14f, 0.13f, 1f); sdi.raycastTarget = false;
            spinDot = spDot;
            var spLbl = Lbl(Text("EfeitoLbl", sp, "EFEITO", 17, TextAlignmentOptions.Center, true, new Vector2(0, 42), new Vector2(160, 22), false, true), 6f);
            spLbl.color = Cream;

            overPanel = BuildOverlay(root, "FimDeJogo", "FIM", out overTitle, out overSub);
            AddButton(overPanel.transform.Find("Painel"), "REVANCHE", new Vector2(0, -50), Rematch);
            AddButton(overPanel.transform.Find("Painel"), "VOLTAR AO MENU", new Vector2(0, -130), ToMenu);
            overPanel.SetActive(false);
        }

        GameObject BuildOverlay(RectTransform root, string name, string title, out TMP_Text t, out TMP_Text sub)
        {
            var rt = Rect(name, root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400, 1400));
            var img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0.02f, 0.014f, 0.01f, 0.72f);
            var panel = Rect("Painel", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 460));
            PremiumUI.Plate(panel);
            t = Text("Titulo", panel, 48, TextAlignmentOptions.Center, true, new Vector2(0, -38), new Vector2(580, 80), false, true);
            t.text = title; PremiumUI.StyleTitle(t, 8f);
            PremiumUI.Rule(panel, new Vector2(0.5f, 1f), new Vector2(0, -124), 400);
            sub = Text("Sub", panel, 28, TextAlignmentOptions.Center, false, new Vector2(0, -138), new Vector2(580, 40), false, true);
            sub.color = Cream;
            // os botões são filhos do painel
            return rt.gameObject;
        }

        TMP_Text AddButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var rt = Rect("Botao_" + label, (RectTransform)parent, new Vector2(0.5f, 0.5f), pos, new Vector2(440, 62));
            var btn = rt.gameObject.AddComponent<Button>(); PremiumUI.StyleButton(rt, btn);
            btn.onClick.AddListener(onClick);
            var tx = Lbl(Text("Rotulo", rt, label, 24, TextAlignmentOptions.Center, true, Vector2.zero, new Vector2(440, 62), false, true), 6f);
            tx.text = label; tx.color = Cream; tx.raycastTarget = false;
            return tx;
        }

        /// <summary>Rótulo: fonte semi-negrito em caixa alta com espaçamento entre letras (hierarquia: título serifado, rótulo, texto).</summary>
        TMP_Text Lbl(TMP_Text t, float spacing)
        {
            if (LabelFont != null) t.font = LabelFont;
            t.characterSpacing = spacing;
            return t;
        }

        RectTransform Rect(string name, RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // Sobrecarga com o conteúdo do texto já definido (usada por AddButton e pelo rótulo EFEITO).
        TMP_Text Text(string name, RectTransform parent, string content, float size, TextAlignmentOptions align, bool display, Vector2 pos, Vector2 box,
            bool rightAnchor = false, bool centered = false)
        {
            var tx = Text(name, parent, size, align, display, pos, box, rightAnchor, centered);
            tx.text = content;
            return tx;
        }

        TMP_Text Text(string name, RectTransform parent, float size, TextAlignmentOptions align, bool display, Vector2 pos, Vector2 box,
            bool rightAnchor = false, bool centered = false)
        {
            var rt = Rect(name, parent, centered ? new Vector2(0.5f, 0.5f) : (rightAnchor ? new Vector2(1, 1) : new Vector2(0, 1)), pos, box);
            if (centered)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
                if (parent.sizeDelta == box) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f); rt.offsetMin = rt.offsetMax = Vector2.zero; }
            }
            var tx = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var font = display ? displayFont : bodyFont;
            if (font != null) tx.font = font;
            tx.fontSize = size;
            tx.alignment = align;
            tx.textWrappingMode = TextWrappingModes.Normal;
            tx.raycastTarget = false;
            tx.color = Cream;
            return tx;
        }
    }
}
