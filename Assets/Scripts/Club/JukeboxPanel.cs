using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TacoTorto.Core;
using TacoTorto.Game;
using TacoTorto.UI;

namespace TacoTorto.Club
{
    /// <summary>
    /// A vitrola do clube: veste o móvel (tubos de luz com bolhas, disco girando, cartões das faixas, botões cromados,
    /// grade) e desenha o painel de comando, como o de um aparelho de verdade. Quem toca a música é o Jukebox.
    /// </summary>
    public class JukeboxPanel : MonoBehaviour
    {
        public static JukeboxPanel Instance { get; private set; }

        Jukebox juke;
        Canvas canvas;
        RectTransform record, powerKnob;
        Image powerLamp, playLamp;
        TextMeshProUGUI nowTitle, nowArtist, state, playLabel, volText;
        Slider volume;
        CanvasGroup catalog;
        readonly List<Image> cards = new List<Image>();
        readonly List<Image> tubes = new List<Image>();
        readonly List<RectTransform> uiBubbles = new List<RectTransform>();
        Transform disc3d, arm3d;
        readonly List<Transform> bubbles = new List<Transform>();
        readonly List<Transform> keys = new List<Transform>();
        float spin;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        public bool Visible => canvas != null && canvas.gameObject.activeSelf;

        void Start()
        {
            juke = Jukebox.Instance;
            if (juke == null) { enabled = false; return; }
            Dress();
            ClubInteraction.Instance.Spots.Add(new Spot
            {
                Id = "jukebox", Radius = 1.9f, SeatedAllowed = true,
                Position = () => juke.transform.position,
                Label = () => "USAR A JUKEBOX",
                Use = () => juke.Open()
            });
        }

        // ------------------------------------------------------------------ móvel 3D
        static Mesh Tube(Vector3[] path, float radius, int seg = 10)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 dir = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(dir, Vector3.forward).normalized;
                if (side.sqrMagnitude < 0.5f) side = Vector3.right;
                Vector3 up = Vector3.Cross(side, dir);
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    v.Add(path[i] + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius);
                }
            }
            int ring = seg + 1;
            for (int i = 0; i < path.Length - 1; i++)
                for (int s = 0; s < seg; s++)
                {
                    int k = i * ring + s;
                    t.Add(k); t.Add(k + 1); t.Add(k + ring); t.Add(k + ring); t.Add(k + 1); t.Add(k + ring + 1);
                }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Contorno: sobe pela lateral, dá a volta no arco e desce do outro lado.</summary>
        static Vector3[] Arch(float r, float bottom, float z)
        {
            var p = new List<Vector3>();
            for (int i = 0; i <= 8; i++) p.Add(new Vector3(r, Mathf.Lerp(bottom, 1.29f, i / 8f), z));
            for (int i = 1; i < 24; i++) { float a = i / 24f * Mathf.PI; p.Add(new Vector3(Mathf.Cos(a) * r, 1.29f + Mathf.Sin(a) * r, z)); }
            for (int i = 0; i <= 8; i++) p.Add(new Vector3(-r, Mathf.Lerp(1.29f, bottom, i / 8f), z));
            return p.ToArray();
        }

        void Dress()
        {
            var root = juke.transform;
            foreach (Transform c in root)
            {
                string n = c.name;
                if (n == "Base" || n == "Corpo_Baixo" || n == "Corpo_Alto" || n == "Arco") continue;
                var r = c.GetComponent<Renderer>(); if (r != null) r.enabled = false;
            }
            var dress = new GameObject("Vitrola_Detalhes").transform; dress.SetParent(root, false);
            var chrome = ClubProps.Metal("#D9DCE2", 0.9f); var dark = ClubProps.Solid("#120C09", 0.75f); var brass = ClubProps.Metal("#C39A52", 0.8f);

            var neon = new List<Renderer>();
            var amber = ClubProps.Glow("#FFB347", 1.5f); var rose = ClubProps.Glow("#FF5E7E", 1.4f); var teal = ClubProps.Glow("#48D6C4", 1.2f);
            neon.Add(ClubProps.Part(dress, "Tubo_Ambar", Tube(Arch(0.362f, 0.14f, 0.255f), 0.028f), amber).GetComponent<Renderer>());
            neon.Add(ClubProps.Part(dress, "Tubo_Rosa", Tube(Arch(0.295f, 0.78f, 0.25f), 0.016f), rose).GetComponent<Renderer>());
            ClubProps.Part(dress, "Aro_Externo", Tube(Arch(0.402f, 0.12f, 0.25f), 0.013f), chrome);
            ClubProps.Part(dress, "Aro_Interno", Tube(Arch(0.324f, 0.12f, 0.252f), 0.009f), chrome);

            // bolhas que sobem pelos tubos laterais
            var bubble = ClubProps.Glow("#FFF1C8", 2.2f);
            for (int i = 0; i < 10; i++)
                bubbles.Add(ClubProps.Prim(dress, PrimitiveType.Sphere, "Bolha", bubble, Vector3.zero, Vector3.one * (0.018f + (i % 3) * 0.006f)).transform);

            // vitrine com o disco
            ClubProps.Prim(dress, PrimitiveType.Cube, "Vitrine", dark, new Vector3(0f, 1.2f, 0.232f), new Vector3(0.5f, 0.38f, 0.012f));
            foreach (float y in new[] { 1.395f, 1.005f }) ClubProps.Prim(dress, PrimitiveType.Cube, "Friso", chrome, new Vector3(0f, y, 0.242f), new Vector3(0.53f, 0.016f, 0.016f));
            disc3d = new GameObject("Disco").transform; disc3d.SetParent(dress, false); disc3d.localPosition = new Vector3(-0.02f, 1.2f, 0.244f); disc3d.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ClubProps.Part(disc3d, "Vinil", ClubProps.Lathe("vinyl", new[] { new Vector2(0f, 0f), new Vector2(0.158f, 0f), new Vector2(0.158f, 0.004f), new Vector2(0f, 0.004f) }, 40), ClubProps.Solid("#0B0B0D", 0.92f));
            for (int i = 0; i < 4; i++)
            {
                float r = 0.072f + i * 0.022f;
                ClubProps.Part(disc3d, "Sulco", ClubProps.Lathe("groove" + i, new[] { new Vector2(r, 0.0046f), new Vector2(r + 0.0025f, 0.0046f) }, 40), ClubProps.Solid("#2C2C32", 0.9f));
            }
            ClubProps.Part(disc3d, "Selo", ClubProps.Lathe("seal", new[] { new Vector2(0f, 0.0052f), new Vector2(0.052f, 0.0052f) }, 28), ClubProps.Solid("#8E2B24", 0.5f));
            ClubProps.Prim(disc3d, PrimitiveType.Cube, "Marca", brass, new Vector3(0.028f, 0.0058f, 0f), new Vector3(0.03f, 0.001f, 0.007f));
            arm3d = new GameObject("Braco").transform; arm3d.SetParent(dress, false); arm3d.localPosition = new Vector3(0.2f, 1.33f, 0.256f);
            ClubProps.Prim(arm3d, PrimitiveType.Cylinder, "Haste", chrome, new Vector3(0f, -0.085f, 0f), new Vector3(0.011f, 0.085f, 0.011f));
            ClubProps.Prim(arm3d, PrimitiveType.Cube, "Agulha", brass, new Vector3(0f, -0.17f, -0.004f), new Vector3(0.022f, 0.034f, 0.012f));
            ClubProps.Prim(dress, PrimitiveType.Sphere, "Eixo", chrome, arm3d.localPosition, Vector3.one * 0.028f);

            // letreiro
            var sign = new GameObject("Letreiro"); sign.transform.SetParent(dress, false);
            sign.transform.localPosition = new Vector3(0f, 1.48f, 0.238f); sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = sign.AddComponent<TextMeshPro>(); if (ClubUI.TitleFont != null) tm.font = ClubUI.TitleFont;
            tm.text = "TACO TORTO"; tm.alignment = TextAlignmentOptions.Center; tm.fontSize = 0.55f; tm.color = new Color(1f, 0.86f, 0.55f);
            tm.rectTransform.sizeDelta = new Vector2(0.5f, 0.1f);

            // cartões das faixas
            var paper = ClubProps.Solid("#F2E8CF", 0.25f);
            for (int i = 0; i < juke.Count && i < 8; i++)
            {
                var at = new Vector3(i % 2 == 0 ? 0.128f : -0.128f, 0.955f - (i / 2) * 0.052f, 0.244f);
                ClubProps.Prim(dress, PrimitiveType.Cube, "Cartao", paper, at + Vector3.back * 0.006f, new Vector3(0.238f, 0.042f, 0.008f));
                var t = new GameObject("Faixa"); t.transform.SetParent(dress, false);
                t.transform.localPosition = at; t.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var tx = t.AddComponent<TextMeshPro>(); if (ClubUI.LabelFont != null) tx.font = ClubUI.LabelFont;
                tx.text = juke.Title(i); tx.color = new Color(0.22f, 0.06f, 0.04f); tx.alignment = TextAlignmentOptions.Center;
                tx.enableAutoSizing = true; tx.fontSizeMin = 0.08f; tx.fontSizeMax = 0.24f; tx.rectTransform.sizeDelta = new Vector2(0.22f, 0.036f);
            }
            // teclas
            for (int i = 0; i < 8; i++)
                keys.Add(ClubProps.Prim(dress, PrimitiveType.Cube, "Tecla", i % 4 == 0 ? rose : chrome, new Vector3(-0.21f + i * 0.06f, 0.73f, 0.247f), new Vector3(0.042f, 0.03f, 0.03f)).transform);
            // grade em leque
            ClubProps.Prim(dress, PrimitiveType.Cube, "Fundo_Grade", dark, new Vector3(0f, 0.41f, 0.232f), new Vector3(0.58f, 0.5f, 0.012f));
            for (int i = -5; i <= 5; i++)
            {
                float a = i * 11f;
                ClubProps.Prim(dress, PrimitiveType.Cylinder, "Barra", i % 2 == 0 ? chrome : brass,
                    new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.25f, 0.2f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.25f, 0.244f), new Vector3(0.012f, 0.165f, 0.012f), Quaternion.Euler(0f, 0f, -a));
            }
            neon.Add(ClubProps.Part(dress, "Meia_Lua", Tube(HalfMoon(0.085f, 0.19f), 0.014f), teal).GetComponent<Renderer>());
            juke.SetNeon(neon.ToArray());
        }

        static Vector3[] HalfMoon(float r, float y)
        {
            var p = new Vector3[17];
            for (int i = 0; i < 17; i++) { float a = i / 16f * Mathf.PI; p[i] = new Vector3(Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, 0.254f); }
            return p;
        }

        // ------------------------------------------------------------------ painel
        void Build()
        {
            canvas = ClubUI.NewCanvas("Painel_Jukebox", 39, transform);
            ClubUI.Shade(canvas, 0.6f);
            var body = ClubUI.Rect("Movel", canvas.transform, Vector2.zero, new Vector2(1000f, 1000f));
            PremiumUI.Layer(body, "Sombra", "shadow", new Color(0f, 0f, 0f, 0.85f), 46f);
            var wood = ClubUI.Rect("Madeira", body, Vector2.zero, new Vector2(1000f, 1000f));
            PremiumUI.Plate(wood, 1f, false);

            // colunas de luz com bolhas
            foreach (float x in new[] { -468f, 468f })
            {
                var col = ClubUI.Rect("Coluna", body, new Vector2(x, 0f), new Vector2(34f, 940f));
                tubes.Add(ClubUI.Fill(col, new Color(1f, 0.66f, 0.22f, 0.85f)));
                PremiumUI.Layer(col, "Aro", "frame_thin", PremiumUI.BrassLight, 4f);
                for (int i = 0; i < 9; i++)
                {
                    var b = ClubUI.Rect("Bolha", col, new Vector2(0f, 0f), Vector2.one * (10f + i % 3 * 5f));
                    ClubUI.Fill(b, new Color(1f, 0.97f, 0.85f, 0.85f), "disc");
                    uiBubbles.Add(b);
                }
            }
            ClubUI.Title(body, "TACO TORTO", 46f, new Vector2(0f, 442f), new Vector2(700f, 56f)).characterSpacing = 12f;
            ClubUI.Text(body, "VITROLA AUTOMÁTICA", 18f, new Vector2(0f, 405f), new Vector2(500f, 24f), TextAlignmentOptions.Center, PremiumUI.Muted, ClubUI.LabelFont).characterSpacing = 8f;

            // vitrine: disco girando + faixa atual
            var window = ClubUI.Rect("Vitrine", body, new Vector2(0f, 270f), new Vector2(820f, 220f));
            ClubUI.Fill(window, new Color(0.035f, 0.025f, 0.02f, 1f));
            PremiumUI.Layer(window, "Aro", "frame", PremiumUI.Brass, 6f);
            record = ClubUI.Rect("Disco", window, new Vector2(-280f, 0f), new Vector2(196f, 196f));
            ClubUI.Fill(record, new Color(0.04f, 0.04f, 0.05f, 1f), "disc");
            foreach (float d in new[] { 168f, 138f, 108f }) ClubUI.Fill(ClubUI.Rect("Sulco", record, Vector2.zero, Vector2.one * d), new Color(1f, 1f, 1f, 0.09f), "ring");
            ClubUI.Fill(ClubUI.Rect("Selo", record, Vector2.zero, Vector2.one * 70f), new Color(0.56f, 0.17f, 0.14f, 1f), "disc");
            ClubUI.Fill(ClubUI.Rect("Marca", record, new Vector2(22f, 0f), new Vector2(18f, 6f)), PremiumUI.BrassLight);
            nowTitle = ClubUI.Text(window, "", 38f, new Vector2(100f, 34f), new Vector2(560f, 52f), TextAlignmentOptions.Center, PremiumUI.BrassLight, ClubUI.TitleFont);
            nowArtist = ClubUI.Text(window, "", 20f, new Vector2(100f, -10f), new Vector2(560f, 28f), TextAlignmentOptions.Center, PremiumUI.Cream);
            state = ClubUI.Text(window, "", 18f, new Vector2(100f, -56f), new Vector2(560f, 26f), TextAlignmentOptions.Center, PremiumUI.Muted, ClubUI.LabelFont);
            state.characterSpacing = 6f;
            playLamp = ClubUI.Fill(ClubUI.Rect("Lampada", window, new Vector2(380f, 80f), Vector2.one * 20f), Color.gray, "disc");

            // catálogo em cartões, como numa vitrola de botequim
            var list = ClubUI.Rect("Catalogo", body, new Vector2(0f, -18f), new Vector2(860f, 330f));
            catalog = list.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < juke.Count; i++)
            {
                int index = i;
                var card = ClubUI.Rect("Faixa" + i, list, new Vector2(i % 2 == 0 ? -216f : 216f, 124f - (i / 2) * 76f), new Vector2(414f, 66f));
                var bg = ClubUI.Fill(card, new Color(0.95f, 0.91f, 0.81f, 1f), null, true);
                var b = card.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
                var cb = b.colors; cb.highlightedColor = new Color(1f, 0.93f, 0.74f); cb.selectedColor = Color.white; cb.pressedColor = new Color(0.82f, 0.72f, 0.5f); b.colors = cb;
                b.onClick.AddListener(() => { AudioManager.Click(); juke.Play(index); StartCoroutine(Press(card)); });
                PremiumUI.Layer(card, "Aro", "frame_thin", PremiumUI.Brass);
                var code = ClubUI.Text(card, "" + (char)('A' + i / 2) + (i % 2 + 1), 24f, new Vector2(-166f, 0f), new Vector2(60f, 40f), TextAlignmentOptions.Center, new Color(0.56f, 0.12f, 0.1f), ClubUI.TitleFont);
                code.raycastTarget = false;
                ClubUI.Text(card, juke.Title(i), 23f, new Vector2(30f, 12f), new Vector2(320f, 30f), TextAlignmentOptions.Left, new Color(0.16f, 0.07f, 0.04f), ClubUI.LabelFont);
                ClubUI.Text(card, juke.Artist(i), 16f, new Vector2(30f, -14f), new Vector2(320f, 22f), TextAlignmentOptions.Left, new Color(0.42f, 0.28f, 0.18f));
                cards.Add(bg);
            }

            // teclas cromadas
            Key(body, "ANTERIOR", new Vector2(-330f, -250f), () => juke.Next(-1));
            playLabel = Key(body, "TOCAR", new Vector2(-110f, -250f), () => juke.TogglePause());
            Key(body, "PRÓXIMA", new Vector2(110f, -250f), () => juke.Next(1));
            Key(body, "PARAR", new Vector2(330f, -250f), () => juke.Stop());

            // chave liga/desliga
            var sw = ClubUI.Rect("Chave", body, new Vector2(-330f, -356f), new Vector2(150f, 56f));
            var swBg = ClubUI.Fill(sw, new Color(0.06f, 0.04f, 0.03f, 1f), null, true);
            PremiumUI.Layer(sw, "Aro", "frame_thin", PremiumUI.Brass);
            var swb = sw.gameObject.AddComponent<Button>(); swb.targetGraphic = swBg;
            swb.onClick.AddListener(() => { AudioManager.Click(); juke.SetPower(!juke.Powered); });
            powerKnob = ClubUI.Rect("Alavanca", sw, new Vector2(-36f, 0f), new Vector2(64f, 44f));
            ClubUI.Fill(powerKnob, new Color(0.84f, 0.86f, 0.9f, 1f), "sheen"); PremiumUI.Layer(powerKnob, "Aro", "frame_thin", PremiumUI.BrassLight);
            ClubUI.Text(body, "LIGAR", 18f, new Vector2(-330f, -402f), new Vector2(160f, 24f), TextAlignmentOptions.Center, PremiumUI.Cream, ClubUI.LabelFont);
            powerLamp = ClubUI.Fill(ClubUI.Rect("Piloto", body, new Vector2(-222f, -356f), Vector2.one * 24f), Color.gray, "disc");

            // volume
            ClubUI.Text(body, "VOLUME", 18f, new Vector2(100f, -332f), new Vector2(380f, 24f), TextAlignmentOptions.Center, PremiumUI.Cream, ClubUI.LabelFont).characterSpacing = 6f;
            var sl = ClubUI.Rect("Volume", body, new Vector2(100f, -368f), new Vector2(420f, 30f));
            var track = ClubUI.Rect("Trilho", sl, Vector2.zero, new Vector2(420f, 8f));
            ClubUI.Fill(track, new Color(0.03f, 0.02f, 0.015f, 1f), null, true);
            var fillArea = ClubUI.Rect("Area", sl, Vector2.zero, new Vector2(420f, 8f));
            var fill = ClubUI.Rect("Cheio", fillArea, Vector2.zero, Vector2.zero); fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
            ClubUI.Fill(fill, PremiumUI.Brass);
            var handleArea = ClubUI.Rect("AreaPega", sl, Vector2.zero, new Vector2(390f, 30f));
            var handle = ClubUI.Rect("Pega", handleArea, Vector2.zero, new Vector2(34f, 0f));
            var hi = ClubUI.Fill(handle, new Color(0.9f, 0.91f, 0.94f, 1f), "ball", true);
            volume = sl.gameObject.AddComponent<Slider>(); volume.fillRect = fill; volume.handleRect = handle; volume.targetGraphic = hi;
            volume.value = juke.Volume; volume.onValueChanged.AddListener(v => juke.Volume = v);
            volText = ClubUI.Text(body, "", 22f, new Vector2(360f, -368f), new Vector2(90f, 30f), TextAlignmentOptions.Center, PremiumUI.BrassLight, ClubUI.LabelFont);

            ClubUI.Button(body, "FECHAR  (ESC)", new Vector2(330f, -440f), new Vector2(230f, 46f), () => juke.Close(), 19f);
            ClubUI.Text(body, "Kevin MacLeod (incompetech.com), licença CC BY 4.0. Banda do Taco Torto: música própria do jogo.", 14f,
                new Vector2(-115f, -446f), new Vector2(610f, 40f), TextAlignmentOptions.Left, PremiumUI.Muted);
        }

        TextMeshProUGUI Key(RectTransform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            var rt = ClubUI.Rect("Tecla_" + label, parent, pos, new Vector2(200f, 72f));
            var bg = ClubUI.Fill(rt, new Color(0.86f, 0.88f, 0.92f, 1f), null, true);
            PremiumUI.Layer(rt, "Brilho", "sheen", new Color(1f, 1f, 1f, 0.6f), 0f, false);
            PremiumUI.Layer(rt, "Aro", "frame", PremiumUI.Brass);
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
            var t = ClubUI.Text(rt, label, 24f, Vector2.zero, new Vector2(200f, 40f), TextAlignmentOptions.Center, new Color(0.14f, 0.09f, 0.06f), ClubUI.LabelFont);
            t.characterSpacing = 4f;
            b.onClick.AddListener(() => { AudioManager.Click(); action(); StartCoroutine(Press(rt)); });
            return t;
        }

        /// <summary>A tecla afunda e volta, no painel e no móvel.</summary>
        IEnumerator Press(RectTransform rt)
        {
            var k = keys.Count > 0 ? keys[Random.Range(0, keys.Count)] : null;
            float z = k != null ? 0.247f : 0f;
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                float s = Mathf.Sin(t / 0.2f * Mathf.PI);
                rt.localScale = Vector3.one * (1f - 0.07f * s);
                if (k != null) { var p = k.localPosition; p.z = z - 0.014f * s; k.localPosition = p; }
                yield return null;
            }
            rt.localScale = Vector3.one;
            if (k != null) { var p = k.localPosition; p.z = z; k.localPosition = p; }
        }

        public void Show()
        {
            if (canvas == null) Build();
            canvas.gameObject.SetActive(true);
            volume.value = juke.Volume;
            StartCoroutine(SlideIn((RectTransform)canvas.transform.Find("Movel")));
        }

        IEnumerator SlideIn(RectTransform rt)
        {
            for (float t = 0f; t < 0.28f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.28f);
                rt.anchoredPosition = new Vector2(0f, -90f * (1f - k)); rt.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, k);
                yield return null;
            }
            rt.anchoredPosition = Vector2.zero; rt.localScale = Vector3.one;
        }

        public void Hide() { if (canvas != null) canvas.gameObject.SetActive(false); }

        void Update()
        {
            if (juke == null) return;
            bool on = juke.Powered, playing = juke.IsPlaying;
            float dt = Time.unscaledDeltaTime;

            spin = Mathf.MoveTowards(spin, playing ? 200f : 0f, dt * 260f);
            if (disc3d != null) disc3d.Rotate(0f, spin * dt, 0f, Space.Self);
            if (arm3d != null) arm3d.localRotation = Quaternion.RotateTowards(arm3d.localRotation, Quaternion.Euler(0f, 0f, playing ? -48f : -6f), dt * 70f);
            for (int i = 0; i < bubbles.Count; i++)
            {
                bubbles[i].gameObject.SetActive(on);
                float k = Mathf.Repeat(Time.time * (playing ? 0.22f : 0.08f) + i * 0.217f, 1f);
                bubbles[i].localPosition = new Vector3(i % 2 == 0 ? -0.362f : 0.362f, 0.18f + k * 1.08f, 0.284f);
            }

            if (!Visible) return;
            if (record != null) record.Rotate(0f, 0f, -spin * dt);
            float pulse = on ? 0.72f + juke.Level * 0.5f + Mathf.Sin(Time.unscaledTime * 2f) * 0.06f : 0.16f;
            foreach (var t in tubes) t.color = new Color(1f * pulse, 0.66f * pulse, 0.22f * pulse, 1f);
            for (int i = 0; i < uiBubbles.Count; i++)
            {
                uiBubbles[i].gameObject.SetActive(on);
                float k = Mathf.Repeat(Time.unscaledTime * (playing ? 0.2f : 0.07f) + i * 0.113f, 1f);
                uiBubbles[i].anchoredPosition = new Vector2(Mathf.Sin(k * 20f + i) * 6f, Mathf.Lerp(-450f, 450f, k));
            }
            powerKnob.anchoredPosition = Vector2.MoveTowards(powerKnob.anchoredPosition, new Vector2(on ? 36f : -36f, 0f), dt * 480f);
            powerLamp.color = on ? new Color(0.45f, 1f, 0.5f) : new Color(0.3f, 0.1f, 0.08f);
            playLamp.color = playing ? new Color(1f, 0.78f, 0.3f) : new Color(0.25f, 0.2f, 0.16f);
            catalog.alpha = Mathf.MoveTowards(catalog.alpha, on ? 1f : 0.35f, dt * 3f);
            int cur = juke.Current;
            for (int i = 0; i < cards.Count; i++) cards[i].color = i == cur && on ? new Color(1f, 0.79f, 0.42f) : new Color(0.95f, 0.91f, 0.81f);
            nowTitle.text = !on ? "DESLIGADA" : cur >= 0 ? juke.Title(cur) : "Escolha um disco";
            nowArtist.text = on && cur >= 0 ? juke.Artist(cur) : "";
            state.text = !on ? "puxe a chave LIGAR" : cur < 0 ? "pronta" : playing ? "TOCANDO" : juke.Paused ? "EM PAUSA" : "PARADA";
            playLabel.text = playing ? "PAUSAR" : juke.Paused ? "CONTINUAR" : "TOCAR";
            volText.text = Mathf.RoundToInt(juke.Volume * 100f) + "%";
        }
    }
}
