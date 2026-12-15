using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TacoTorto.Core;
using TacoTorto.Game;
using TacoTorto.UI;

namespace TacoTorto.Club
{
    /// <summary>
    /// "Manual de Poderes": explica os poderes exatamente como o PowerUpManager os executa (nada aqui altera um poder).
    /// Abre pelo menu principal, pela pausa ou pela tecla M durante a partida.
    /// </summary>
    public class PowerManual : MonoBehaviour
    {
        public static PowerManual Instance { get; private set; }

        class Page { public string tab, name, description, how, activate, effect, when, duration, limits; public PowerUpType? type; }

        static readonly Page[] Pages =
        {
            new Page
            {
                tab = "COMO FUNCIONA", name = "OS PODERES DO BOLINHO",
                description = "Uma bola neon pode surgir na mesa. Quem faz uma bola encostar nela ganha um dos três poderes.",
                how = "No começo de uma vez, se não há bola neon na mesa e já passaram pelo menos 2 vezes desde a anterior, há 55% de chance de surgir uma. Nunca há mais de uma.",
                activate = "Encoste nela com a branca ou com uma colorida durante a tacada. O poder (sorteado entre os três, com a mesma chance) vai para quem tacou.",
                effect = "A tacada conta normalmente: não há jogada extra. Com o poder guardado, aperte ESPAÇO na sua vez, antes de tacar.",
                when = "Vale a pena desviar um pouco a tacada para pegar o neon quando isso não entrega a mesa ao adversário.",
                duration = "O poder fica guardado até você usar. Partida nova ou revanche zera tudo.",
                limits = "Cada jogador guarda um só: pegar outro troca o anterior. Não dá para ativar com bolas em movimento, carregando a tacada ou com uma janela aberta. O computador segue as mesmas regras."
            },
            new Page
            {
                tab = "QUARTA BOLA", type = PowerUpType.FourthBall, name = "QUARTA BOLA",
                description = "Uma bola nova cai do alto, quica no feltro e entra no jogo. Ela vem com um azar para os dois lados.",
                how = "A câmera mostra a queda. A Bola 4 conta como bola colorida: quem encaçapar pontua.",
                activate = "ESPAÇO na sua vez.",
                effect = "Enquanto ela estiver na mesa, TODA tacada, sua ou do adversário, tem 50% de chance de sair na direção contrária à mirada.",
                when = "Quando você está atrás no placar e quer embaralhar a partida, ou precisa de mais uma bola para pontuar.",
                duration = "A bola e o efeito ficam até a rodada acabar.",
                limits = "Não dá para usar se já houver uma quarta bola na mesa. O azar também vale para você."
            },
            new Page
            {
                tab = "CEGUEIRA", type = PowerUpType.Blindness, name = "CEGUEIRA",
                description = "O adversário faz a próxima tacada quase no escuro.",
                how = "Na vez dele, quando começa a mirar, as pálpebras se fecham e reabrem mostrando só o taco e as bolas sobre fundo preto. O HUD e a linha de mira somem.",
                activate = "ESPAÇO na sua vez. O efeito vai para o adversário.",
                effect = "Sem mesa, sem tabelas e sem linha de mira. Contra o computador, o erro de mira dele fica 4 vezes maior.",
                when = "Quando o adversário tem uma jogada que depende de tabela ou de um ângulo fino.",
                duration = "Uma tacada dele. Há um teto de 40 segundos.",
                limits = "A vez dele não é pulada e a física das bolas não muda."
            },
            new Page
            {
                tab = "TACADA INVERTIDA", type = PowerUpType.InvertedShot, name = "TACADA INVERTIDA",
                description = "A próxima tacada do adversário sai espelhada.",
                how = "O jogo pega o desvio da mira em relação à bola colorida mais próxima e inverte o lado: mirou um pouco à direita dela, sai o mesmo tanto à esquerda.",
                activate = "ESPAÇO na sua vez. O efeito vai para o adversário.",
                effect = "A linha de mira continua normal; só a tacada muda. Quem é afetado recebe apenas o aviso \"Você foi afetado por um poder desconhecido\".",
                when = "Quando o adversário está diante de uma jogada com corte, em que poucos graus decidem.",
                duration = "Uma tacada do adversário.",
                limits = "Quanto mais alinhado ele mirar com a bola mais próxima, menor o desvio. Quem desconfiar pode mirar do lado contrário."
            },
        };

        Canvas canvas;
        int index;
        TextMeshProUGUI title, description, detail;
        Image icon, iconRing;
        RectTransform stage, iconBox;
        readonly List<Button> tabs = new List<Button>();
        float opened;
        // peças da demonstração
        readonly List<GameObject> demo = new List<GameObject>();
        RectTransform cue, target, extra, stick, lidTop, lidBottom, aim, shot, orb;
        TextMeshProUGUI demoText;
        Image dark, felt;

        public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;
        public int PageIndex => index;
        public static int PageCount => Pages.Length;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (IsOpen && (kb.escapeKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame)) Close();
                else if (!IsOpen && kb.mKey.wasPressedThisFrame && TurnManager.Instance != null && Time.timeScale > 0f && !ClubUI.AnyOpen && !Jukebox.IsOpen) Open();
                else if (IsOpen && kb.rightArrowKey.wasPressedThisFrame) Show((index + 1) % Pages.Length);
                else if (IsOpen && kb.leftArrowKey.wasPressedThisFrame) Show((index + Pages.Length - 1) % Pages.Length);
            }
            if (IsOpen) Animate(Time.unscaledTime - opened);
        }

        public void Open() { Open(0); }
        public void Open(int page)
        {
            if (canvas == null) Build();
            ClubUI.Open(canvas.gameObject);
            Show(page);
        }

        public void Close() { if (IsOpen) ClubUI.Close(canvas.gameObject); }

        void Build()
        {
            canvas = ClubUI.NewCanvas("Manual_De_Poderes", 60, transform);
            ClubUI.Shade(canvas, 0.9f);
            var book = ClubUI.Rect("Manual", canvas.transform, Vector2.zero, new Vector2(1640f, 960f));
            PremiumUI.Plate(book, 1f);
            ClubUI.Title(book, "MANUAL DE PODERES", 42f, new Vector2(0f, 432f), new Vector2(900f, 52f)).characterSpacing = 10f;
            PremiumUI.Rule(book, new Vector2(0.5f, 0.5f), new Vector2(0f, 396f), 900f);
            for (int i = 0; i < Pages.Length; i++)
            {
                int k = i;
                tabs.Add(ClubUI.Button(book, Pages[i].tab, new Vector2(-585f + i * 390f, 348f), new Vector2(370f, 54f), () => Show(k), 20f));
            }

            iconBox = ClubUI.Rect("Icone", book, new Vector2(-700f, 228f), new Vector2(140f, 140f));
            ClubUI.Fill(iconBox, new Color(0.03f, 0.02f, 0.015f, 1f), "disc");
            iconRing = ClubUI.Fill(ClubUI.Rect("Aro", iconBox, Vector2.zero, Vector2.one * 150f), PremiumUI.Brass, "ring");
            icon = ClubUI.Fill(ClubUI.Rect("Desenho", iconBox, Vector2.zero, Vector2.one * 96f), Color.white);
            title = ClubUI.Text(book, "", 40f, new Vector2(-150f, 264f), new Vector2(900f, 52f), TextAlignmentOptions.Left, PremiumUI.BrassLight, ClubUI.TitleFont);
            description = ClubUI.Text(book, "", 26f, new Vector2(-40f, 204f), new Vector2(1120f, 68f), TextAlignmentOptions.TopLeft, PremiumUI.Cream);
            description.enableAutoSizing = true; description.fontSizeMin = 19f; description.fontSizeMax = 26f;

            detail = ClubUI.Text(book, "", 22f, new Vector2(-370f, -130f), new Vector2(810f, 560f), TextAlignmentOptions.TopLeft, PremiumUI.Cream);
            detail.enableAutoSizing = true; detail.fontSizeMin = 15f; detail.fontSizeMax = 22f;

            ClubUI.Text(book, "EXEMPLO", 18f, new Vector2(430f, 126f), new Vector2(700f, 26f), TextAlignmentOptions.Center, PremiumUI.Brass, ClubUI.LabelFont).characterSpacing = 10f;
            stage = ClubUI.Rect("Demonstracao", book, new Vector2(430f, -84f), new Vector2(720f, 380f));
            stage.gameObject.AddComponent<RectMask2D>();
            demoText = ClubUI.Text(book, "", 20f, new Vector2(430f, -308f), new Vector2(720f, 56f), TextAlignmentOptions.Center, PremiumUI.Muted);

            ClubUI.Button(book, "FECHAR  (ESC)", new Vector2(640f, -424f), new Vector2(280f, 54f), Close, 20f);
            ClubUI.Text(book, "M abre e fecha durante a partida   •   SETAS trocam de página", 18f, new Vector2(-370f, -424f), new Vector2(810f, 30f), TextAlignmentOptions.Left, PremiumUI.Muted);
            canvas.gameObject.SetActive(false);
        }

        public void Show(int page)
        {
            index = Mathf.Clamp(page, 0, Pages.Length - 1);
            var p = Pages[index];
            title.text = p.name; description.text = p.description;
            var c = p.type.HasValue ? PowerUpHud.ColorOf(p.type.Value) : PremiumUI.BrassLight;
            title.color = c; iconRing.color = c;
            // o mesmo ícone que aparece na partida
            icon.sprite = p.type.HasValue ? PowerUpHud.MakeIcon((int)p.type.Value) : PremiumUI.Sprite("ball");
            icon.color = p.type.HasValue ? Color.Lerp(c, Color.white, 0.25f) : Color.white;
            string Head(string s) => "<color=#CCA663><size=85%>" + s + "</size></color>\n";
            detail.text = Head("COMO FUNCIONA") + p.how + "\n\n" + Head("COMO ATIVAR") + p.activate + "\n\n" + Head("EFEITO") + p.effect
                + "\n\n" + Head("QUANDO É VANTAJOSO") + p.when + "\n\n" + Head("DURAÇÃO") + p.duration + "\n\n" + Head("RESTRIÇÕES") + p.limits;
            for (int i = 0; i < tabs.Count; i++) tabs[i].GetComponentInChildren<TextMeshProUGUI>().color = i == index ? PremiumUI.BrassLight : PremiumUI.Muted;
            BuildDemo();
            opened = Time.unscaledTime;
        }

        // ------------------------------------------------------------------ demonstrações animadas
        RectTransform Dot(string name, Color color, float size, string sprite = "disc")
        {
            var rt = ClubUI.Rect(name, stage, Vector2.zero, Vector2.one * size);
            ClubUI.Fill(rt, color, sprite); demo.Add(rt.gameObject);
            return rt;
        }

        RectTransform Bar(string name, Color color, float width, float height)
        {
            var rt = ClubUI.Rect(name, stage, Vector2.zero, new Vector2(width, height));
            rt.pivot = new Vector2(0f, 0.5f);
            ClubUI.Fill(rt, color); demo.Add(rt.gameObject);
            return rt;
        }

        void BuildDemo()
        {
            foreach (var g in demo) if (g != null) { g.SetActive(false); Destroy(g); }
            demo.Clear(); cue = target = extra = stick = lidTop = lidBottom = aim = shot = orb = null; dark = null;
            var cloth = ClubUI.Rect("Pano", stage, Vector2.zero, new Vector2(720f, 380f));
            felt = ClubUI.Fill(cloth, new Color(0.03f, 0.25f, 0.38f, 1f)); demo.Add(cloth.gameObject);
            var rim = ClubUI.Rect("Borda", stage, Vector2.zero, new Vector2(720f, 380f));
            PremiumUI.Layer(rim, "Aro", "frame", PremiumUI.Brass); demo.Add(rim.gameObject);
            var type = Pages[index].type;
            if (type == PowerUpType.Blindness)
            {
                dark = ClubUI.Fill(ClubUI.Rect("Escuro", stage, Vector2.zero, new Vector2(720f, 380f)), new Color(0f, 0f, 0f, 0f));
                demo.Add(dark.gameObject);
            }
            cue = Dot("Branca", new Color(0.96f, 0.94f, 0.88f), 34f);
            target = Dot("Colorida", new Color(0.78f, 0.2f, 0.16f), 34f);
            stick = Bar("Taco", new Color(0.74f, 0.55f, 0.3f), 150f, 9f);
            if (!type.HasValue) orb = Dot("Neon", new Color(0.3f, 1f, 0.8f), 30f);
            if (type == PowerUpType.FourthBall) extra = Dot("Bola4", PowerUpHud.ColorOf(type.Value), 34f);
            if (type == PowerUpType.FourthBall || type == PowerUpType.InvertedShot)
            {
                aim = Bar("Mira", new Color(1f, 1f, 1f, 0.55f), 300f, 4f);
                shot = Bar("Saida", PowerUpHud.ColorOf(type.Value), 300f, 6f);
            }
            if (type == PowerUpType.Blindness)
            {
                lidTop = ClubUI.Rect("PalpebraCima", stage, new Vector2(0f, 290f), new Vector2(760f, 200f));
                lidBottom = ClubUI.Rect("PalpebraBaixo", stage, new Vector2(0f, -290f), new Vector2(760f, 200f));
                ClubUI.Fill(lidTop, Color.black); ClubUI.Fill(lidBottom, Color.black); demo.Add(lidTop.gameObject); demo.Add(lidBottom.gameObject);
            }
        }

        static float Seg(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        void Cue(Vector2 ball, float angle, float pull)
        {
            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            stick.anchoredPosition = ball - dir * (175f + pull * 0.6f);
            stick.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        static void Line(RectTransform l, Vector2 from, float angle, float length, float alpha)
        {
            l.anchoredPosition = from; l.localRotation = Quaternion.Euler(0f, 0f, angle); l.sizeDelta = new Vector2(length, l.sizeDelta.y);
            var im = l.GetComponent<Image>(); var c = im.color; c.a = alpha; im.color = c;
        }

        void Animate(float time)
        {
            if (cue == null) return;
            var type = Pages[index].type;
            float t = Mathf.Repeat(time, 6f);
            var home = new Vector2(-130f, -20f); var red = new Vector2(150f, -20f);
            cue.anchoredPosition = home; target.anchoredPosition = red;
            iconBox.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(time * 3f));

            if (!type.HasValue)
            {
                var spot = new Vector2(40f, -20f);
                float pull = t < 1.2f ? Seg(t, 0f, 1.2f) * 70f : 70f * (1f - Seg(t, 1.2f, 1.4f));
                Cue(home, 0f, t < 1.4f ? pull : 0f); stick.gameObject.SetActive(t < 1.6f);
                float go = Seg(t, 1.4f, 3f);
                cue.anchoredPosition = Vector2.Lerp(home, new Vector2(110f, -20f), go);
                orb.anchoredPosition = spot + Vector2.up * Mathf.Sin(time * 2.4f) * 4f;
                bool got = cue.anchoredPosition.x > spot.x - 28f;
                float burst = got ? Seg(t, 1.9f, 2.6f) : 0f;
                orb.localScale = Vector3.one * (got ? 1f + burst * 2.4f : 1f + 0.08f * Mathf.Sin(time * 5f));
                var im = orb.GetComponent<Image>(); var c = Color.HSVToRGB(Mathf.Repeat(time * 0.12f, 1f), 0.75f, 1f); c.a = 1f - burst; im.color = c;
                demoText.text = t < 1.9f ? "A bola neon espera na mesa..." : "Encostou: o poder é de quem tacou. A jogada segue normal.";
            }
            else if (type == PowerUpType.FourthBall)
            {
                // queda com quiques e depois uma tacada que pode sair ao contrário
                bool inverted = Mathf.Repeat(time, 12f) >= 6f;
                float fall = Mathf.Clamp01(t / 1.6f);
                float h = 230f * Mathf.Abs(Mathf.Cos(fall * Mathf.PI * 2.5f)) * (1f - fall) * (1f - fall * 0.3f);
                extra.anchoredPosition = new Vector2(40f, 90f + h);
                extra.localScale = Vector3.one * (1f + h / 500f);
                float a = 0f;
                Cue(home, a, t < 3.2f ? Seg(t, 2f, 3.2f) * 70f : 0f);
                stick.gameObject.SetActive(t > 1.8f && t < 3.5f);
                Line(aim, home + new Vector2(20f, 0f), a, 260f, t > 1.8f && t < 3.4f ? 0.55f : 0f);
                float go = Seg(t, 3.4f, 4.8f);
                Vector2 end = inverted ? new Vector2(-320f, -20f) : new Vector2(114f, -20f);
                cue.anchoredPosition = Vector2.Lerp(home, end, go);
                if (!inverted && go > 0.85f) target.anchoredPosition = red + new Vector2((go - 0.85f) * 900f, 0f);
                Line(shot, home, inverted ? 180f : 0f, 150f * go, t > 3.4f ? 0.9f : 0f);
                demoText.text = t < 1.8f ? "A Bola 4 cai e quica no feltro." : t < 3.4f ? "Agora cada tacada é um sorteio..." : inverted ? "50%: saiu AO CONTRÁRIO." : "50%: saiu normal.";
            }
            else if (type == PowerUpType.Blindness)
            {
                Cue(home, 0f, 20f + Mathf.Sin(time * 2f) * 18f);
                float close = Seg(t, 1.2f, 1.9f) * (1f - Seg(t, 2.3f, 3f)) + Seg(t, 5f, 5.5f) * (1f - Seg(t, 5.5f, 6f));
                lidTop.anchoredPosition = new Vector2(0f, Mathf.Lerp(295f, 95f, close));
                lidBottom.anchoredPosition = new Vector2(0f, Mathf.Lerp(-295f, -95f, close));
                bool blind = t > 2.1f && t < 5.5f;
                dark.color = new Color(0f, 0f, 0f, blind ? 1f : 0f);
                demoText.text = !blind ? "O adversário começa a mirar..." : "Só o taco e as bolas. Sem mesa, sem linha de mira.";
            }
            else
            {
                float a = 9f;
                Cue(home, a, t < 2.6f ? Seg(t, 0.8f, 2.6f) * 70f : 0f);
                stick.gameObject.SetActive(t < 2.9f);
                Line(aim, home, a, 320f, t < 2.8f ? 0.6f : 0.25f);
                float go = Seg(t, 2.8f, 4.6f);
                var dir = new Vector2(Mathf.Cos(-a * Mathf.Deg2Rad), Mathf.Sin(-a * Mathf.Deg2Rad));
                cue.anchoredPosition = home + dir * (330f * go);
                Line(shot, home, -a, 320f * go, go > 0f ? 0.9f : 0f);
                demoText.text = t < 2.8f ? "Ele mira um pouco ACIMA da bola..." : "...e a branca sai o mesmo tanto ABAIXO.";
            }
        }

        // ------------------------------------------------------------------ botão no menu principal
        /// <summary>Põe o botão "MANUAL DE PODERES" na tela inicial (some junto com ela).</summary>
        public void AttachToMenu(Component menu)
        {
            var field = menu.GetType().GetField("mainScreen", BindingFlags.NonPublic | BindingFlags.Instance);
            var screen = field != null ? field.GetValue(menu) as Component : null;
            Transform parent = screen != null ? screen.transform : null;
            if (parent == null) return;
            var b = ClubUI.Button(parent, "MANUAL DE PODERES", new Vector2(0f, -348f), new Vector2(520f, 60f), Open, 22f, new Vector2(0f, 1f));
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            var f = PremiumUI.Title; if (f != null) label.font = f;
        }
    }
}
