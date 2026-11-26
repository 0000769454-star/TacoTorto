using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TacoTorto.Game
{
    /// <summary>
    /// Interface da partida, montada em código: placar, indicador de vez, barra de força,
    /// avisos (faltas, pontos), legendas do adversário com fade in/out, pausa e fim de partida.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        public static GameHud Instance { get; private set; }

        [SerializeField] TMP_FontAsset displayFont;
        [SerializeField] TMP_FontAsset bodyFont;
        [SerializeField] string menuSceneName = "MainMenu";

        static readonly Color Gold = new Color(1f, 0.78f, 0.35f, 1f);
        static readonly Color Cream = new Color(0.96f, 0.91f, 0.80f, 1f);
        static readonly Color Panel = new Color(0.07f, 0.045f, 0.035f, 0.82f);
        static readonly Color Dim = new Color(0.96f, 0.91f, 0.80f, 0.45f);

        Canvas canvas;
        TMP_Text[] names = new TMP_Text[2];
        TMP_Text[] scores = new TMP_Text[2];
        Image[] cards = new Image[2];
        TMP_Text turnLabel, roundLabel, hint, banner, subtitle, subtitleSpeaker, powerLabel;
        CanvasGroup bannerGroup, subtitleGroup, powerGroup, hintGroup;
        RectTransform powerFill;
        Image powerFillImage;
        CanvasGroup spinGroup;
        RectTransform spinDot;
                GameObject pausePanel, overPanel;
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
            tm.FoulCommitted += (p, why) => Banner("FALTA!  " + why + "\nVez de " + tm.PlayerName(1 - p), new Color(1f, 0.45f, 0.35f), 2.6f);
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
                && !(shots != null && shots.Charging) && !Jukebox.IsOpen && !Jukebox.ClosedThisFrame)
                TogglePause();

            if (shots != null && powerGroup != null)
            {
                bool show = tm != null && tm.IsHumanTurn && shots.Aiming;
                powerGroup.alpha = Mathf.MoveTowards(powerGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
                float p = shots.Power01;
                powerFill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
                powerFillImage.color = Color.Lerp(new Color(0.35f, 0.8f, 0.4f), new Color(0.95f, 0.25f, 0.2f), Mathf.InverseLerp(0.45f, 1f, p));
                powerLabel.text = "FORÇA  " + Mathf.RoundToInt(p * 100f) + "%";
            }
            if (hintGroup != null)
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, ((tm != null && tm.IsHumanTurn) || hintForced) ? 0.8f : 0f, Time.unscaledDeltaTime * 3f);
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
                cards[i].color = active ? new Color(0.30f, 0.17f, 0.07f, 0.92f) : Panel;
                names[i].color = active ? Gold : Dim;
            }
            turnLabel.text = tm.Phase == TurnPhase.MatchOver ? "FIM DE JOGO"
                : tm.Phase == TurnPhase.ShotRunning ? "BOLAS EM MOVIMENTO"
                : "VEZ DE  " + tm.PlayerName(tm.CurrentPlayer);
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
                var card = Rect("Placar_" + i, root, left ? new Vector2(0, 1) : new Vector2(1, 1), left ? new Vector2(30, -30) : new Vector2(-30, -30), new Vector2(360, 110));
                cards[i] = card.gameObject.AddComponent<Image>(); cards[i].color = Panel;
                names[i] = Text("Nome", card, 30, TextAlignmentOptions.TopLeft, true, new Vector2(20, -12), new Vector2(240, 40));
                scores[i] = Text("Pontos", card, 64, TextAlignmentOptions.Right, true, new Vector2(-20, -8), new Vector2(110, 90), true);
                scores[i].color = Cream;
            }

            var top = Rect("Vez", root, new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(760, 60));
            turnLabel = Text("VezTexto", top, 40, TextAlignmentOptions.Center, true, Vector2.zero, new Vector2(760, 60), false, true);
            turnLabel.color = Gold;
            var rd = Rect("Rodada", root, new Vector2(0.5f, 1), new Vector2(0, -88), new Vector2(760, 40));
            roundLabel = Text("RodadaTexto", rd, 24, TextAlignmentOptions.Center, false, Vector2.zero, new Vector2(760, 40), false, true);
            roundLabel.color = Dim;

            // barra de força
            var pw = Rect("Forca", root, new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(620, 54));
            powerGroup = pw.gameObject.AddComponent<CanvasGroup>(); powerGroup.alpha = 0f; powerGroup.blocksRaycasts = false;
            var pbg = pw.gameObject.AddComponent<Image>(); pbg.color = Panel;
            var fillRt = Rect("Preenchimento", pw, new Vector2(0, 0), Vector2.zero, Vector2.zero);
            fillRt.anchorMin = new Vector2(0, 0); fillRt.anchorMax = new Vector2(0, 1);
            fillRt.offsetMin = new Vector2(6, 6); fillRt.offsetMax = new Vector2(-6, -6);
            fillRt.pivot = new Vector2(0, 0.5f);
            powerFillImage = fillRt.gameObject.AddComponent<Image>();
            powerFill = fillRt;
            // a barra usa âncoras 0..p dentro do pai: ajuste de margens para respeitar o recuo
            powerFill.anchorMin = new Vector2(0, 0);
            powerLabel = Text("ForcaTexto", pw, 26, TextAlignmentOptions.Center, true, Vector2.zero, new Vector2(620, 54), false, true);
            powerLabel.color = Color.white;

            var hn = Rect("Dica", root, new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(1500, 36));
            hintGroup = hn.gameObject.AddComponent<CanvasGroup>(); hintGroup.alpha = 0f; hintGroup.blocksRaycasts = false;
            hint = Text("DicaTexto", hn, 22, TextAlignmentOptions.Center, false, Vector2.zero, new Vector2(1500, 36), false, true);
            hint.color = Cream;

            // aviso central
            var bn = Rect("Aviso", root, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1300, 160));
            bannerGroup = bn.gameObject.AddComponent<CanvasGroup>(); bannerGroup.alpha = 0f; bannerGroup.blocksRaycasts = false;
            banner = Text("AvisoTexto", bn, 52, TextAlignmentOptions.Center, true, Vector2.zero, new Vector2(1300, 160), false, true);

            // legendas do adversário
            var sb = Rect("Legenda", root, new Vector2(0.5f, 0), new Vector2(0, 220), new Vector2(1300, 120));
            subtitleGroup = sb.gameObject.AddComponent<CanvasGroup>(); subtitleGroup.alpha = 0f; subtitleGroup.blocksRaycasts = false;
            var sbg = sb.gameObject.AddComponent<Image>(); sbg.color = new Color(0f, 0f, 0f, 0.55f);
            subtitleSpeaker = Text("Falante", sb, 22, TextAlignmentOptions.Top, true, new Vector2(0, -8), new Vector2(1300, 30), false, true);
            subtitleSpeaker.color = Gold;
            subtitle = Text("Fala", sb, 40, TextAlignmentOptions.Center, false, new Vector2(0, -22), new Vector2(1260, 90), false, true);
            subtitle.color = Cream;

            pausePanel = BuildOverlay(root, "Pausa", "PAUSA", out var pt, out var ps);
            var pauseBody = pausePanel.transform.Find("Painel");
            ((RectTransform)pauseBody).sizeDelta = new Vector2(620, 440);
            AddButton(pauseBody, "CONTINUAR", new Vector2(0, 20), TogglePause);
            AddButton(pauseBody, "REINICIAR PARTIDA", new Vector2(0, -56), Rematch);
            AddButton(pauseBody, "VOLTAR AO MENU", new Vector2(0, -132), ToMenu);
            pausePanel.SetActive(false);

            // indicador de ponto de impacto (efeito) na bola branca durante a mira
            var sp = Rect("Efeito", root, new Vector2(1, 0), new Vector2(-46, 150), new Vector2(116, 116));
            spinGroup = sp.gameObject.AddComponent<CanvasGroup>(); spinGroup.alpha = 0f; spinGroup.blocksRaycasts = false;
            var spBg = sp.gameObject.AddComponent<Image>(); spBg.color = new Color(0.95f, 0.93f, 0.88f, 0.92f);
            var spRing = Rect("Borda", sp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104, 104));
            spRing.gameObject.AddComponent<Image>().color = new Color(0.15f, 0.1f, 0.08f, 0.25f);
            var spDot = Rect("Ponto", sp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
            spDot.gameObject.AddComponent<Image>().color = new Color(0.92f, 0.12f, 0.12f, 1f);
            spinDot = spDot;
            var spLbl = Text("EfeitoLbl", sp, "EFEITO", 16, TextAlignmentOptions.Center, true, new Vector2(0, 26), new Vector2(116, 22), false, true);
            spLbl.color = Cream;

            overPanel = BuildOverlay(root, "FimDeJogo", "FIM", out overTitle, out overSub);
            AddButton(overPanel.transform.Find("Painel"), "REVANCHE", new Vector2(0, -50), Rematch);
            AddButton(overPanel.transform.Find("Painel"), "VOLTAR AO MENU", new Vector2(0, -130), ToMenu);
            overPanel.SetActive(false);
        }

        GameObject BuildOverlay(RectTransform root, string name, string title, out TMP_Text t, out TMP_Text sub)
        {
            var rt = Rect(name, root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400, 1400));
            var img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0f, 0f, 0f, 0.7f);
            var panel = Rect("Painel", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 460));
            var pi = panel.gameObject.AddComponent<Image>(); pi.color = new Color(0.1f, 0.06f, 0.04f, 0.97f);
            t = Text("Titulo", panel, 56, TextAlignmentOptions.Center, true, new Vector2(0, -50), new Vector2(580, 80), false, true);
            t.text = title; t.color = Gold;
            sub = Text("Sub", panel, 28, TextAlignmentOptions.Center, false, new Vector2(0, -115), new Vector2(580, 40), false, true);
            sub.color = Cream;
            // os botões são filhos do painel
            return rt.gameObject;
        }

        TMP_Text AddButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var rt = Rect("Botao_" + label, (RectTransform)parent, new Vector2(0.5f, 0.5f), pos, new Vector2(440, 62));
            var img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0.32f, 0.18f, 0.08f, 1f);
            var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
            var cb = btn.colors; cb.highlightedColor = new Color(1f, 0.85f, 0.6f); cb.pressedColor = new Color(0.8f, 0.6f, 0.3f); btn.colors = cb;
            btn.onClick.AddListener(onClick);
            var tx = Text("Rotulo", rt, label, 28, TextAlignmentOptions.Center, true, Vector2.zero, new Vector2(440, 62), false, true);
            tx.text = label; tx.color = Cream; tx.raycastTarget = false;
            return tx;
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
