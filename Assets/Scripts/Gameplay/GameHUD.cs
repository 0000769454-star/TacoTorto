using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TacoTorto.Core;

namespace TacoTorto.Gameplay
{
    /// <summary>HUD escolar criada por código: placar de lousa com moldura de madeira, turno, força, mira, ajuda, balão de fala, pausa e resultado.</summary>
    public class GameHUD : MonoBehaviour
    {
        MatchController m;
        Font font;
        Text nameL, nameR, scoreL, scoreR, turnText, roundText, bannerText, bubbleText, hintText, powerLabel, resultTitle, resultSub, camTag;
        RectTransform powerFill;
        Image powerFillImg;
        GameObject powerGroup, pauseGO, resultGO, bubbleGO, reticle, helpGO;
        CanvasGroup bannerGroup;
        float bannerT, bubbleT;

        static readonly Color Wood = new Color(0.40f, 0.24f, 0.12f, 1f);
        static readonly Color WoodLight = new Color(0.62f, 0.40f, 0.20f, 1f);
        static readonly Color Board = new Color(0.09f, 0.20f, 0.16f, 0.96f);
        static readonly Color Chalk = new Color(0.94f, 0.95f, 0.88f, 1f);
        static readonly Color Yellow = new Color(1f, 0.86f, 0.25f, 1f);

        public static GameHUD Create(MatchController owner)
        {
            var go = new GameObject("HUD");
            var h = go.AddComponent<GameHUD>();
            h.Build(owner);
            return h;
        }

        // ---------- helpers ----------
        RectTransform Box(string n, Transform parent, Color c, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 pos, bool raycast = false)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.color = c;
            img.raycastTarget = raycast;
            return rt;
        }

        Text Label(string n, Transform parent, string s, int size, TextAnchor al, Color c, Vector2 anchor, Vector2 size2, Vector2 pos)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size2;
            rt.anchoredPosition = pos;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.alignment = al; t.color = c; t.text = s;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        void MakeButton(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var rt = Box("Btn_" + text, parent, WoodLight, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(420, 70), pos, true);
            var btn = rt.gameObject.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.95f, 0.75f); cb.pressedColor = new Color(0.8f, 0.7f, 0.5f);
            btn.colors = cb;
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(() => { AudioManager.Click(); onClick(); });
            Label("T", rt, text, 32, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 0.5f), new Vector2(400, 60), Vector2.zero);
        }

        // ---------- construção ----------
        void Build(MatchController owner)
        {
            m = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Transform root = transform;

            // placar (lousa com moldura de madeira)
            var frame = Box("Placar", root, Wood, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1000, 120), new Vector2(0, -14));
            var inner = Box("Lousa", frame, Board, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(984, 104), Vector2.zero);
            nameL = Label("NomeE", inner, "JOGADOR", 30, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 0.5f), new Vector2(360, 40), new Vector2(-310, 24));
            scoreL = Label("PontosE", inner, "0 / 2", 50, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 0.5f), new Vector2(360, 56), new Vector2(-310, -22));
            nameR = Label("NomeD", inner, "RIVAL", 30, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 0.5f), new Vector2(360, 40), new Vector2(310, 24));
            scoreR = Label("PontosD", inner, "0 / 2", 50, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 0.5f), new Vector2(360, 56), new Vector2(310, -22));
            turnText = Label("Turno", inner, "", 26, TextAnchor.MiddleCenter, Yellow, new Vector2(0.5f, 0.5f), new Vector2(260, 40), new Vector2(0, 22));
            roundText = Label("Rodada", inner, "", 20, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 0.5f), new Vector2(260, 50), new Vector2(0, -22));

            // barra de força
            var pf = Box("Forca", root, new Color(0.08f, 0.05f, 0.03f, 0.88f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(720, 56), new Vector2(0, 64));
            powerGroup = pf.gameObject;
            var track = Box("Trilho", pf, new Color(0.22f, 0.20f, 0.18f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700, 36), Vector2.zero);
            var area = Box("AreaPreench", track, new Color(0, 0, 0, 0), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(4f, 4f); area.offsetMax = new Vector2(-4f, -4f);   // margem interna: o preenchimento nunca encosta/ultrapassa o trilho
            var fill = Box("Preench", area, Color.green, new Vector2(0f, 0f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.anchorMin = new Vector2(0f, 0f); fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            powerFill = fill;
            powerFillImg = fill.GetComponent<Image>();
            powerLabel = Label("Rotulo", pf, "FORÇA", 24, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 1f), new Vector2(200, 30), new Vector2(0, 22));

            // mira
            var rt0 = Box("Mira", root, new Color(0, 0, 0, 0), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(60, 60), Vector2.zero);
            reticle = rt0.gameObject;
            Color rc = new Color(1f, 1f, 1f, 0.85f);
            Box("p", rt0, rc, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(5, 5), Vector2.zero);
            Box("t", rt0, rc, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(3, 16), new Vector2(0, 22));
            Box("b", rt0, rc, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(3, 16), new Vector2(0, -22));
            Box("l", rt0, rc, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(16, 3), new Vector2(-22, 0));
            Box("r", rt0, rc, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(16, 3), new Vector2(22, 0));

            // dica contextual
            hintText = Label("Dica", root, "", 30, TextAnchor.MiddleCenter, Yellow, new Vector2(0.5f, 0f), new Vector2(1000, 44), new Vector2(0, 178));   // acima do rótulo FORÇA (sem sobreposição)
            hintText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);

            // ajuda
            var help = Box("Ajuda", root, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(560, 168), new Vector2(20, 20));
            helpGO = help.gameObject;
            var ht = Label("Texto", help, "WASD andar    SHIFT correr\nMOUSE câmera / mira\nE pegar lápis / tacar (E cancela)\nESPAÇO segurar e soltar = força da tacada\nC câmera superior    ESC pausa    H ocultar", 22,
                TextAnchor.MiddleLeft, Chalk, new Vector2(0.5f, 0.5f), new Vector2(530, 150), Vector2.zero);
            ht.fontStyle = FontStyle.Normal;

            // balão de fala do jogador
            var bub = Box("Balao", root, new Color(1f, 1f, 0.92f, 0.97f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(640, 100), new Vector2(20, 200));
            bubbleGO = bub.gameObject;
            bubbleText = Label("Fala", bub, "", 28, TextAnchor.MiddleLeft, new Color(0.25f, 0.13f, 0.05f), new Vector2(0.5f, 0.5f), new Vector2(600, 84), Vector2.zero);

            // faixa de aviso
            var ban = Box("Aviso", root, new Color(0f, 0f, 0f, 0.62f), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), new Vector2(820, 110), Vector2.zero);
            bannerGroup = ban.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerText = Label("Texto", ban, "", 56, TextAnchor.MiddleCenter, Yellow, new Vector2(0.5f, 0.5f), new Vector2(800, 100), Vector2.zero);

            camTag = Label("CamTag", root, "CÂMERA SUPERIOR  •  C para voltar", 24, TextAnchor.MiddleLeft, Chalk, new Vector2(0f, 1f), new Vector2(520, 36), new Vector2(290, -36));

            // pausa
            var pause = Box("Pausa", root, new Color(0, 0, 0, 0.62f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, true);
            pause.anchorMin = Vector2.zero; pause.anchorMax = Vector2.one; pause.offsetMin = pause.offsetMax = Vector2.zero;
            pauseGO = pause.gameObject;
            var pc = Box("Card", pause, Wood, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(560, 570), Vector2.zero, true);
            Box("In", pc, Board, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(540, 550), Vector2.zero);
            GameSettings.Load();
            MakeSlider(pc, "Música", new Vector2(0, 160), GameSettings.Music, GameSettings.SetMusic);
            MakeSlider(pc, "Efeitos", new Vector2(0, 110), GameSettings.Sfx, GameSettings.SetSfx);
            Label("Titulo", pc, "PAUSADO", 54, TextAnchor.MiddleCenter, Yellow, new Vector2(0.5f, 1f), new Vector2(500, 70), new Vector2(0, -60));
            MakeButton(pc, "Continuar", new Vector2(0, 40), () => m.SetPaused(false));
            MakeButton(pc, "Reiniciar partida", new Vector2(0, -50), () => m.Restart());
            MakeButton(pc, "Menu principal", new Vector2(0, -140), () => m.BackToMenu());
            pauseGO.SetActive(false);

            // resultado
            var res = Box("Resultado", root, new Color(0, 0, 0, 0.66f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, true);
            res.anchorMin = Vector2.zero; res.anchorMax = Vector2.one; res.offsetMin = res.offsetMax = Vector2.zero;
            resultGO = res.gameObject;
            var rc2 = Box("Card", res, Wood, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(620, 440), Vector2.zero, true);
            Box("In", rc2, Board, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 420), Vector2.zero);
            resultTitle = Label("Titulo", rc2, "", 60, TextAnchor.MiddleCenter, Yellow, new Vector2(0.5f, 1f), new Vector2(580, 80), new Vector2(0, -64));
            resultSub = Label("Sub", rc2, "", 28, TextAnchor.MiddleCenter, Chalk, new Vector2(0.5f, 1f), new Vector2(560, 70), new Vector2(0, -138));
            MakeButton(rc2, "Jogar de novo", new Vector2(0, -20), () => m.Restart());
            MakeButton(rc2, "Menu principal", new Vector2(0, -110), () => m.BackToMenu());
            resultGO.SetActive(false);

            bubbleGO.SetActive(false);
            powerGroup.SetActive(false);
            reticle.SetActive(false);
        }

        // ---------- API ----------
        public void Banner(string text) { bannerText.text = text; bannerT = 2.0f; }
        public void Say(string line) { bubbleText.text = m.NameOf(0) + ": " + line; bubbleT = 3.8f; bubbleGO.SetActive(true); }
        public void ShowPause(bool on) { if (pauseGO != null) pauseGO.SetActive(on); if (!on) GameSettings.Save(); }
        public void HideOverlays() { pauseGO.SetActive(false); resultGO.SetActive(false); }

        public void ShowResult(int winner)
        {
            resultGO.SetActive(true);
            if (m.vsComputer)
            {
                resultTitle.text = winner == 0 ? "VITÓRIA!" : "DERROTA";
                resultSub.text = (winner == 0 ? "Você encaçapou a última bolinha!" : "O rival encaçapou a última bolinha.") + Tally();
                Say(winner == 0 ? "Eu ganhei! Eu ganhei!" : "Quero revanche no próximo recreio!");
            }
            else
            {
                resultTitle.text = "FIM DE JOGO";
                resultSub.text = m.NameOf(winner) + " encaçapou a última bolinha e venceu!" + Tally();
            }
        }

        // ---------- atualização ----------
        void Update()
        {
            if (m == null || m.cue == null) return;
            float dt = Time.unscaledDeltaTime;
            var kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame) helpGO.SetActive(!helpGO.activeSelf);

            scoreL.text = m.score[0].ToString();
            scoreR.text = m.score[1].ToString();
            bool over = m.phase == MatchPhase.GameOver;
            nameL.color = (!over && m.current == 0) ? Yellow : Chalk;
            nameR.color = (!over && m.current == 1) ? Yellow : Chalk;
            nameL.text = m.NameOf(0);
            nameR.text = m.NameOf(1);
            bool picking = m.phase == MatchPhase.Pickup;
            turnText.text = over ? "FIM DE JOGO" : picking ? "PEGUE O LÁPIS" : m.vsComputer ? (m.current == 0 ? "SUA VEZ" : "VEZ DO RIVAL") : "VEZ DO " + m.NameOf(m.current);
            string left = m.BallsRemaining == 1 ? "Resta 1 bolinha" : "Restam " + m.BallsRemaining + " bolinhas";
            roundText.text = MatchSetup.BestOf > 1
                ? "Rodada " + m.round + "  •  Ganhas " + m.roundWins[0] + " x " + m.roundWins[1] + "\n" + left
                : "Última bolinha vence\n" + left;

            bool cueOn = m.cue.Visible;
            powerGroup.SetActive(cueOn);
            if (cueOn)
            {
                float p = Mathf.Clamp01(m.cue.Power);
                // largura 100% proporcional ao trilho (ancoras), sem sizeDelta: nao ultrapassa em nenhuma resolucao
                powerFill.anchorMin = new Vector2(0f, 0f);
                powerFill.anchorMax = new Vector2(p, 1f);
                powerFill.offsetMin = powerFill.offsetMax = Vector2.zero;
                powerFill.gameObject.SetActive(p > 0.001f);
                powerFillImg.color = p < 0.5f ? Color.Lerp(new Color(0.3f, 0.85f, 0.3f), Yellow, p * 2f) : Color.Lerp(Yellow, new Color(0.95f, 0.2f, 0.15f), (p - 0.5f) * 2f);
            }
            reticle.SetActive(m.phase == MatchPhase.Aiming && m.IsHumanTurn);

            string hint = "";
            if (m.phase == MatchPhase.Aiming && m.IsHumanTurn && !m.cue.Striking) hint = "Mire com o mouse  •  segure ESPAÇO e solte para tacar  •  E cancela";
            else if (m.phase == MatchPhase.Free && m.IsHumanTurn) hint = (m.human != null && m.human.CanAim) ? "Aperte E para tacar" : (m.board.AnyMoving() ? "Aguarde as bolinhas pararem..." : "Chegue perto da mesa e aperte E");
            else if (m.phase == MatchPhase.Free && !m.IsHumanTurn) hint = "O rival está se preparando...";
            else if (picking)
            {
                var who = m.ControlledActor;
                if (who.HasPencil) hint = m.playerTwo.HasPencil ? "Lápis na mão! A partida vai começar..." : "Lápis na mão! Aguardando o rival...";
                else if (m.CanPickPencil(who.Index)) hint = "Aperte E para pegar o seu lápis " + (who.Index == 0 ? "amarelo" : "vermelho");
                else hint = "Vá até a mesa do professor e pegue o lápis " + (who.Index == 0 ? "amarelo" : "vermelho");
            }
            hintText.text = over || m.paused ? "" : hint;

            camTag.gameObject.SetActive(m.rig != null && m.rig.mode == GameCameraRig.Mode.Top);

            if (bannerT > 0f) { bannerT -= dt; bannerGroup.alpha = Mathf.Clamp01(bannerT / 0.4f); } else bannerGroup.alpha = 0f;
            if (bubbleT > 0f) { bubbleT -= dt; if (bubbleT <= 0f) bubbleGO.SetActive(false); }
        }
    

string Tally()
        {
            string s = "\nBolinhas na rodada: " + m.score[0] + " x " + m.score[1];
            if (MatchSetup.BestOf > 1) s += "  •  Rodadas: " + m.roundWins[0] + " x " + m.roundWins[1];
            return s;
        }


void MakeSlider(Transform parent, string text, Vector2 pos, float value, UnityEngine.Events.UnityAction<float> onChange)
        {
            Label("L_" + text, parent, text, 26, TextAnchor.MiddleLeft, Chalk, new Vector2(0.5f, 0.5f), new Vector2(150, 40), pos + new Vector2(-190, 0));
            var bg = Box("Slider_" + text, parent, new Color(0.22f, 0.20f, 0.18f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300, 26), pos + new Vector2(60, 0), true);
            var area = Box("Area", bg, new Color(0, 0, 0, 0), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.offsetMin = new Vector2(4, 4); area.offsetMax = new Vector2(-4, -4);
            var fill = Box("Fill", area, Yellow, new Vector2(0f, 0f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(value, 1f); fill.offsetMin = fill.offsetMax = Vector2.zero;
            var sl = bg.gameObject.AddComponent<Slider>();
            sl.targetGraphic = bg.GetComponent<Image>();
            sl.fillRect = fill;
            sl.direction = Slider.Direction.LeftToRight;
            sl.minValue = 0f; sl.maxValue = 1f;
            sl.SetValueWithoutNotify(value);
            sl.onValueChanged.AddListener(onChange);
        }
}
}
