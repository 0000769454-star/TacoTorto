using System.Collections;
using System.Collections.Generic;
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
    /// O bar visto pelo jogador: conversa com o barman, cardápio de duas páginas, aviso de embriaguez, história de cada
    /// bebida, câmera durante o preparo e a hora de beber.
    /// </summary>
    public class BarMenu : MonoBehaviour
    {
        public const string Warning = "AVISO: ESTA BEBIDA VAI TE DEIXAR BÊBADO DENTRO DO JOGO. QUANTO MAIOR O TEOR ALCOÓLICO, MAIS DIFÍCIL SERÁ CONTROLAR SUA MIRA.";
        public static BarMenu Instance { get; private set; }

        Barman barman;
        Canvas canvas, captionCanvas;
        RectTransform root, detail, storyBox, warning;
        readonly RectTransform[] pages = new RectTransform[2];
        Image flipShade;
        Button prev, next, order;
        TextMeshProUGUI pageNumber, dName, dAbv, dInfo, dText, storyText, storyCount, warnLevel, caption, captionHint;
        RawImage dImage;
        CanvasGroup detailGroup;
        readonly Dictionary<string, RenderTexture> pictures = new Dictionary<string, RenderTexture>();
        Drink selected, preparing, ready;
        int page, storyLine, drinker;
        bool flipping, cine;
        Coroutine typing;
        readonly List<Renderer> hidden = new List<Renderer>();

        public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;
        public int Page => page;
        public bool Flipping => flipping;
        public Drink Selected => selected;
        public Drink Ready => ready;
        public bool WarningShown => warning != null && warning.gameObject.activeSelf;

        void Awake() { Instance = this; }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var t in pictures.Values) if (t != null) t.Release();
        }

        void Start()
        {
            barman = Barman.Instance;
            ClubInteraction.Instance.Spots.Add(new Spot
            {
                Id = "bar", Radius = 2.1f, SeatedAllowed = true,
                Position = () => new Vector3(-0.9f, 1.1f, -3.85f),
                Label = () => ready != null ? "PEGAR E BEBER" : "FALAR COM O BARMAN",
                Enabled = () => barman != null && barman.enabled && !barman.Busy,
                Use = () => { if (ready != null) StartCoroutine(Drink()); else Open(); }
            });
        }

        /// <summary>ESC volta um passo (aviso, história, cardápio); as setas viram a página.</summary>
        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (!IsOpen || kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (warning.gameObject.activeSelf) warning.gameObject.SetActive(false);
                else if (storyBox.gameObject.activeSelf) StopStory();
                else Close();
            }
            else if (!warning.gameObject.activeSelf && !storyBox.gameObject.activeSelf)
            {
                if (kb.rightArrowKey.wasPressedThisFrame) Turn(1);
                else if (kb.leftArrowKey.wasPressedThisFrame) Turn(0);
            }
        }

        // ------------------------------------------------------------------ construção
        void Build()
        {
            canvas = ClubUI.NewCanvas("Cardapio_Do_Bar", 40, transform);
            root = (RectTransform)canvas.transform;
            ClubUI.Shade(canvas, 0.86f);

            var bookPos = new Vector2(-455f, 24f);
            var cover = ClubUI.Rect("Capa", root, bookPos, new Vector2(912f, 956f));
            PremiumUI.Layer(cover, "Sombra", "shadow", new Color(0f, 0f, 0f, 0.8f), 40f);
            ClubUI.Fill(cover, new Color(0.17f, 0.085f, 0.05f, 1f), null, true);
            for (int p = 0; p < 2; p++) pages[p] = BuildPage(p, bookPos);
            var spine = ClubUI.Rect("Lombada", root, bookPos + new Vector2(-448f, 0f), new Vector2(16f, 956f));
            ClubUI.Fill(spine, new Color(0.09f, 0.045f, 0.03f, 1f));

            prev = ClubUI.Button(root, "‹  PÁGINA 1", new Vector2(-750f, -496f), new Vector2(240f, 46f), () => Turn(0), 20f);
            next = ClubUI.Button(root, "PÁGINA 2  ›", new Vector2(-160f, -496f), new Vector2(240f, 46f), () => Turn(1), 20f);
            pageNumber = ClubUI.Text(root, "", 22f, new Vector2(-455f, -496f), new Vector2(200f, 40f), TextAlignmentOptions.Center, PremiumUI.Muted, ClubUI.LabelFont);
            ClubUI.Button(root, "FECHAR  (ESC)", new Vector2(720f, -496f), new Vector2(280f, 46f), Close, 20f);

            BuildDetail();
            BuildStory();
            BuildWarning();
            canvas.gameObject.SetActive(false);
        }

        RectTransform BuildPage(int p, Vector2 bookPos)
        {
            var rt = ClubUI.Rect("Pagina" + (p + 1), root, bookPos, new Vector2(880f, 928f));
            rt.pivot = new Vector2(0f, 0.5f); rt.anchoredPosition = bookPos + new Vector2(-440f, 0f);
            ClubUI.Fill(rt, new Color(0.065f, 0.048f, 0.04f, 1f), null, true);
            PremiumUI.Layer(rt, "Filete", "frame", PremiumUI.Brass, -14f);
            var title = ClubUI.Title(rt, p == 0 ? "DRINQUES DA CASA" : "CLÁSSICOS DA NOITE", 34f, new Vector2(0f, 402f), new Vector2(800f, 46f));
            title.characterSpacing = 6f;
            ClubUI.Text(rt, p == 0 ? "frescos, longos e gelados" : "fortes, secos e um tinto", 20f, new Vector2(0f, 362f), new Vector2(800f, 28f), TextAlignmentOptions.Center, PremiumUI.Muted).fontStyle = FontStyles.Italic;
            PremiumUI.Rule(rt, new Vector2(0.5f, 0.5f), new Vector2(0f, 336f), 640f);
            for (int i = 0; i < DrinkData.PerPage; i++)
            {
                int index = p * DrinkData.PerPage + i;
                if (index >= DrinkData.All.Length) break;
                var d = DrinkData.All[index];
                var cell = ClubUI.Rect("Bebida_" + d.id, rt, new Vector2(i % 2 == 0 ? -207f : 207f, 228f - (i / 2) * 188f), new Vector2(398f, 176f));
                var bg = ClubUI.Fill(cell, new Color(1f, 0.86f, 0.6f, 0f), null, true);
                var b = cell.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
                var cb = b.colors; cb.normalColor = Color.white; cb.selectedColor = Color.white; b.transition = Selectable.Transition.ColorTint;
                bg.color = new Color(0.8f, 0.65f, 0.39f, 0.16f);
                cb.normalColor = new Color(1f, 1f, 1f, 0f); cb.selectedColor = new Color(1f, 1f, 1f, 0f); cb.highlightedColor = Color.white; cb.pressedColor = new Color(1f, 1f, 1f, 0.6f);
                b.colors = cb;
                b.onClick.AddListener(() => { AudioManager.Click(); Select(d); });
                var img = ClubUI.Rect("Imagem", cell, new Vector2(-132f, 0f), new Vector2(128f, 168f));
                var raw = img.gameObject.AddComponent<RawImage>(); raw.texture = Picture(d); raw.raycastTarget = false;
                var name = ClubUI.Text(cell, d.name.ToUpperInvariant(), 23f, new Vector2(70f, 22f), new Vector2(250f, 72f), TextAlignmentOptions.BottomLeft, PremiumUI.BrassLight, ClubUI.TitleFont);
                name.characterSpacing = 1f;
                ClubUI.Text(cell, d.AbvRounded + "% de álcool", 19f, new Vector2(70f, -34f), new Vector2(250f, 28f), TextAlignmentOptions.TopLeft, PremiumUI.Muted);
            }
            ClubUI.Text(rt, "Teores aproximados, calculados pelas medidas da casa.", 16f, new Vector2(0f, -432f), new Vector2(800f, 24f), TextAlignmentOptions.Center, PremiumUI.Muted);
            return rt;
        }

        void BuildDetail()
        {
            detail = ClubUI.Rect("Detalhe", root, new Vector2(478f, 24f), new Vector2(880f, 956f));
            detailGroup = detail.gameObject.AddComponent<CanvasGroup>();
            PremiumUI.Plate(detail, 0.97f);
            var img = ClubUI.Rect("Imagem", detail, new Vector2(-246f, 236f), new Vector2(330f, 440f));
            PremiumUI.Layer(img, "Borda", "frame_thin", PremiumUI.Brass, 4f);
            dImage = img.gameObject.AddComponent<RawImage>(); dImage.raycastTarget = false;
            dName = ClubUI.Title(detail, "", 40f, new Vector2(178f, 408f), new Vector2(470f, 100f));
            dName.enableAutoSizing = true; dName.fontSizeMin = 24f; dName.fontSizeMax = 40f;
            dAbv = ClubUI.Text(detail, "", 24f, new Vector2(178f, 336f), new Vector2(470f, 32f), TextAlignmentOptions.Center, PremiumUI.BrassLight, ClubUI.LabelFont);
            dInfo = ClubUI.Text(detail, "", 21f, new Vector2(182f, 164f), new Vector2(450f, 290f), TextAlignmentOptions.TopLeft, PremiumUI.Cream);
            dInfo.enableAutoSizing = true; dInfo.fontSizeMin = 15f; dInfo.fontSizeMax = 21f;
            PremiumUI.Rule(detail, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), 720f);
            dText = ClubUI.Text(detail, "", 22f, new Vector2(0f, -200f), new Vector2(800f, 340f), TextAlignmentOptions.TopLeft, PremiumUI.Cream);
            dText.enableAutoSizing = true; dText.fontSizeMin = 16f; dText.fontSizeMax = 22f;
            ClubUI.Button(detail, "OUVIR A HISTÓRIA", new Vector2(-200f, -424f), new Vector2(360f, 58f), TellStory, 22f);
            order = ClubUI.Button(detail, "PEDIR", new Vector2(200f, -424f), new Vector2(360f, 58f), AskConfirm, 24f);
        }

        void BuildStory()
        {
            storyBox = ClubUI.Rect("Historia", detail, new Vector2(0f, -198f), new Vector2(830f, 366f));
            ClubUI.Fill(storyBox, new Color(0.045f, 0.032f, 0.026f, 1f), null, true);
            PremiumUI.Layer(storyBox, "Filete", "frame_thin", PremiumUI.Brass);
            var who = ClubUI.Text(storyBox, "O BARMAN CONTA", 18f, new Vector2(0f, 154f), new Vector2(780f, 28f), TextAlignmentOptions.Center, PremiumUI.Brass, ClubUI.LabelFont);
            who.characterSpacing = 6f;
            storyText = ClubUI.Text(storyBox, "", 23f, new Vector2(0f, 6f), new Vector2(770f, 248f), TextAlignmentOptions.TopLeft, PremiumUI.Cream);
            storyText.enableAutoSizing = true; storyText.fontSizeMin = 16f; storyText.fontSizeMax = 23f;
            storyCount = ClubUI.Text(storyBox, "", 17f, new Vector2(-300f, -152f), new Vector2(160f, 30f), TextAlignmentOptions.Left, PremiumUI.Muted);
            ClubUI.Button(storyBox, "CONTINUAR", new Vector2(150f, -148f), new Vector2(220f, 46f), NextStoryLine, 20f);
            ClubUI.Button(storyBox, "VOLTAR", new Vector2(312f, -148f), new Vector2(150f, 46f), StopStory, 20f);
            storyBox.gameObject.SetActive(false);
        }

        void BuildWarning()
        {
            warning = ClubUI.Rect("Aviso", root, Vector2.zero, new Vector2(2600f, 1600f));
            ClubUI.Fill(warning, new Color(0f, 0f, 0f, 0.82f), null, true);
            var box = ClubUI.Rect("Caixa", warning, Vector2.zero, new Vector2(900f, 420f));
            PremiumUI.Plate(box, 1f);
            var t = ClubUI.Text(box, Warning, 30f, new Vector2(0f, 72f), new Vector2(800f, 180f), TextAlignmentOptions.Center, PremiumUI.Cream, ClubUI.LabelFont);
            t.lineSpacing = 8f;
            warnLevel = ClubUI.Text(box, "", 22f, new Vector2(0f, -58f), new Vector2(800f, 60f), TextAlignmentOptions.Center, PremiumUI.Garnet);
            ClubUI.Button(box, "CANCELAR", new Vector2(-200f, -148f), new Vector2(320f, 60f), () => warning.gameObject.SetActive(false), 23f);
            ClubUI.Button(box, "CONFIRMAR", new Vector2(200f, -148f), new Vector2(320f, 60f), Confirm, 23f);
            warning.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ imagens das bebidas
        /// <summary>Fotografa o copo de cada receita num "estúdio" fora do salão (uma vez por bebida).</summary>
        RenderTexture Picture(Drink d)
        {
            RenderTexture rt;
            if (pictures.TryGetValue(d.id, out rt) && rt != null) return rt;
            rt = new RenderTexture(384, 512, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Foto_" + d.id };
            var studio = new GameObject("Estudio").transform; studio.position = new Vector3(0f, -40f, 0f);
            var glass = ClubProps.MakeGlass(d.glass); glass.root.transform.SetParent(studio, false);
            glass.SetLiquid(d.glass == GlassType.Wine ? 0.55f : 0.84f, d.liquid);
            if (d.ice)
                for (int i = 0; i < 5; i++)
                {
                    var c = ClubProps.IceCube(); c.transform.SetParent(glass.root.transform, false);
                    float a = i * 2.4f;
                    c.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.012f, glass.SurfaceY - 0.012f - i * 0.011f, Mathf.Sin(a) * 0.012f);
                    c.transform.localRotation = Quaternion.Euler(i * 29f, i * 53f, i * 17f);
                }
            ClubProps.Decorate(glass, d.garnish);
            // chão e fundo do estúdio
            ClubProps.Prim(studio, PrimitiveType.Cube, "Balcao", ClubProps.Solid("#3A2012", 0.7f), new Vector3(0f, -0.026f, 0f), new Vector3(1.4f, 0.05f, 0.8f));
            ClubProps.Prim(studio, PrimitiveType.Cube, "Fundo", ClubProps.Solid("#1A120E", 0.15f), new Vector3(0f, 0.2f, -0.45f), new Vector3(1.4f, 1f, 0.05f));
            var key = new GameObject("Luz").AddComponent<Light>(); key.transform.SetParent(studio, false); key.transform.localPosition = new Vector3(0.25f, 0.32f, 0.22f);
            key.type = LightType.Point; key.color = new Color(1f, 0.86f, 0.66f); key.intensity = 0.62f; key.range = 1.4f;
            var fill = new GameObject("Contraluz").AddComponent<Light>(); fill.transform.SetParent(studio, false); fill.transform.localPosition = new Vector3(-0.24f, 0.2f, -0.16f);
            fill.type = LightType.Point; fill.color = new Color(1f, 0.75f, 0.45f); fill.intensity = 0.4f; fill.range = 1f;
            var cam = new GameObject("Camera").AddComponent<Camera>(); cam.enabled = false;
            cam.transform.SetParent(studio, false);
            float h = d.glass == GlassType.Highball || d.glass == GlassType.Hurricane || d.glass == GlassType.Wine || d.glass == GlassType.Balloon ? 0.23f : 0.19f;
            cam.transform.localPosition = new Vector3(0f, h * 0.5f + 0.13f, 0.52f);
            cam.transform.LookAt(studio.position + Vector3.up * (h * 0.47f));
            cam.fieldOfView = 2f * Mathf.Atan(h * 0.66f / 0.54f) * Mathf.Rad2Deg;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 3f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.07f, 0.05f, 0.04f);
            cam.targetTexture = rt; cam.aspect = 0.75f;
            var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
            else cam.Render();
            cam.targetTexture = null;
            DestroyImmediate(studio.gameObject);
            pictures[d.id] = rt;
            return rt;
        }

        // ------------------------------------------------------------------ uso
        public void Open()
        {
            if (barman == null || barman.Busy) return;
            if (canvas == null) Build();
            page = 0; flipping = false;
            pages[1].SetAsLastSibling(); pages[0].SetSiblingIndex(pages[1].GetSiblingIndex());
            pages[0].localScale = pages[1].localScale = Vector3.one;
            ShowPage(0);
            warning.gameObject.SetActive(false); StopStory();
            Select(DrinkData.All[0]);
            ClubUI.Open(canvas.gameObject);
            var lombada = root.Find("Lombada"); if (lombada != null) lombada.SetSiblingIndex(pages[0].GetSiblingIndex() + 2);
            warning.SetAsLastSibling();
        }

        public void Close()
        {
            StopStory();
            if (canvas != null) ClubUI.Close(canvas.gameObject);
        }

        void ShowPage(int p)
        {
            page = p;
            pages[p].gameObject.SetActive(true); pages[1 - p].gameObject.SetActive(false);
            pageNumber.text = "PÁGINA " + (p + 1) + " DE 2";
            prev.interactable = p == 1; next.interactable = p == 0;
            prev.GetComponentInChildren<TextMeshProUGUI>().alpha = p == 1 ? 1f : 0.35f;
            next.GetComponentInChildren<TextMeshProUGUI>().alpha = p == 0 ? 1f : 0.35f;
        }

        public void Turn(int to)
        {
            if (flipping || to == page || to < 0 || to > 1) return;
            StopStory();
            StartCoroutine(Flip(to));
        }

        /// <summary>A página de cima gira em torno da lombada e mostra a outra por baixo.</summary>
        IEnumerator Flip(int to)
        {
            flipping = true;
            var sheet = pages[0];   // a folha que vira é sempre a primeira
            var under = pages[1];
            under.gameObject.SetActive(true); sheet.gameObject.SetActive(true);
            under.localScale = Vector3.one;
            sheet.SetSiblingIndex(under.GetSiblingIndex() + 1);
            if (flipShade == null) { flipShade = PremiumUI.Layer(sheet, "Sombra_Virada", "fade", Color.clear, 0f, false); }
            flipShade.transform.SetAsLastSibling();
            AudioManager.Click();
            const float dur = 0.65f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                float open = to == 1 ? 1f - k : k; // 1 = folha deitada sobre o livro
                float x = Mathf.Cos((1f - open) * Mathf.PI * 0.5f);
                sheet.localScale = new Vector3(Mathf.Max(0.001f, x), 1f + Mathf.Sin((1f - open) * Mathf.PI) * 0.025f, 1f);
                flipShade.color = new Color(0f, 0f, 0f, (1f - open) * 0.8f);
                yield return null;
            }
            sheet.localScale = Vector3.one; flipShade.color = Color.clear;
            ShowPage(to);
            flipping = false;
        }

        public void Select(Drink d)
        {
            selected = d; StopStory();
            dImage.texture = Picture(d);
            dName.text = d.name.ToUpperInvariant();
            dAbv.text = d.AbvRounded + "% DE ÁLCOOL (APROX.)";
            dInfo.text = "<color=#CCA663>ORIGEM</color>\n" + d.origin + "\n<size=85%>" + d.era + "</size>\n\n<color=#CCA663>SABOR</color>\n" + d.flavor
                + "\n\n<color=#CCA663>EFEITO</color>\n" + d.EffectText;
            dText.text = d.description + "\n\n<color=#CCA663>INGREDIENTES</color>\n" + d.IngredientText + "\n\n<size=75%><color=#C2B094>Fonte da história: " + d.source + "</color></size>";
            StartCoroutine(Appear());
        }

        IEnumerator Appear()
        {
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { detailGroup.alpha = Mathf.Lerp(0.25f, 1f, t / 0.3f); yield return null; }
            detailGroup.alpha = 1f;
        }

        // ------------------------------------------------------------------ história
        public void TellStory()
        {
            if (selected == null) return;
            storyLine = 0; storyBox.gameObject.SetActive(true); storyBox.SetAsLastSibling();
            ShowLine();
        }

        void ShowLine()
        {
            if (typing != null) StopCoroutine(typing);
            storyCount.text = (storyLine + 1) + " de " + selected.story.Length;
            typing = StartCoroutine(Type(selected.story[storyLine]));
        }

        IEnumerator Type(string line)
        {
            storyText.text = line; storyText.maxVisibleCharacters = 0;
            barman.Talking = true;
            float shown = 0f;
            while (shown < line.Length) { shown += Time.unscaledDeltaTime * 55f; storyText.maxVisibleCharacters = (int)shown; yield return null; }
            storyText.maxVisibleCharacters = 99999;
            yield return new WaitForSecondsRealtime(0.8f);
            barman.Talking = false; typing = null;
        }

        public void NextStoryLine()
        {
            if (selected == null) return;
            // primeiro clique durante a digitação só completa a fala
            if (typing != null && storyText.maxVisibleCharacters < selected.story[storyLine].Length)
            { StopCoroutine(typing); typing = null; storyText.maxVisibleCharacters = 99999; barman.Talking = false; return; }
            if (storyLine + 1 >= selected.story.Length) { StopStory(); return; }
            storyLine++; ShowLine();
        }

        public void StopStory()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            if (barman != null) barman.Talking = false;
            if (storyBox != null) storyBox.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ pedido
        public void AskConfirm()
        {
            if (selected == null || barman.Busy || ready != null) return;
            float i = DrunkSystem.IntensityFor(selected.Abv);
            var ds = DrunkSystem.Instance;
            warnLevel.text = selected.name + " — " + selected.AbvRounded + "% de álcool — balanço " + DrunkSystem.LevelName(i) + " por 2 minutos"
                + (ds != null && ds.Active ? "\nSoma com o que você já bebeu." : "");
            warning.gameObject.SetActive(true); warning.SetAsLastSibling();
        }

        public void Confirm()
        {
            if (selected == null || barman.Busy) return;
            preparing = selected;
            warning.gameObject.SetActive(false);
            Close();
            StartCoroutine(PrepareShow(preparing));
        }

        IEnumerator PrepareShow(Drink d)
        {
            if (captionCanvas == null)
            {
                captionCanvas = ClubUI.NewCanvas("Legenda_Do_Preparo", 30, transform);
                var box = ClubUI.Rect("Caixa", captionCanvas.transform, new Vector2(0f, 92f), new Vector2(760f, 74f), new Vector2(0.5f, 0f));
                PremiumUI.Layer(box, "Penumbra", "fade", new Color(0.03f, 0.02f, 0.015f, 0.85f), 0f, false);
                caption = ClubUI.Text(box, "", 28f, new Vector2(0f, 12f), new Vector2(740f, 36f), TextAlignmentOptions.Center, PremiumUI.BrassLight, ClubUI.LabelFont);
                captionHint = ClubUI.Text(box, "ENTER  voltar a andar (o preparo continua)", 17f, new Vector2(0f, -22f), new Vector2(740f, 24f), TextAlignmentOptions.Center, PremiumUI.Muted);
            }
            captionCanvas.gameObject.SetActive(true);
            StartCamera();
            StartCoroutine(barman.Prepare(d));
            yield return null;
            while (barman.Busy)
            {
                caption.text = barman.Caption;
                if (cine)
                {
                    var kb = Keyboard.current;
                    var turns = TurnManager.Instance;
                    if (turns != null && turns.Phase == TurnPhase.MatchOver) StopCamera();
                    else if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) StopCamera();
                    else Frame();
                }
                yield return null;
            }
            ready = d;
            if (cine) { yield return new WaitForSeconds(0.6f); StopCamera(); }
            captionCanvas.gameObject.SetActive(false);
            var hud = GameHud.Instance;
            if (hud != null) hud.ShowDialogue("BARMAN", d.name + " na mão. Saúde!", 4f);
        }

        void StartCamera()
        {
            var cd = CameraDirector.Instance; var pc = PlayerController.Instance;
            if (cd == null || pc == null) return;
            cine = true; ClubUI.Open(captionCanvas.gameObject);
            captionHint.text = "ENTER  voltar a andar (o preparo continua)";
            if (GameHud.Instance != null) GameHud.Instance.SetVisible(false);
            cd.BeginCinematic(); Frame();
            hidden.Clear();
            foreach (var r in pc.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        }

        void Frame()
        {
            var cd = CameraDirector.Instance; if (cd == null) return;
            float x = barman.BodyX;
            var pos = new Vector3(x * 0.6f - 0.36f, 1.66f, -2.72f);
            var at = new Vector3(x * 0.85f - 0.14f, 1.22f, -4.0f);
            cd.SetCinematicPose(pos, Quaternion.LookRotation(at - pos), 50f);
        }

        void StopCamera()
        {
            if (!cine) return;
            cine = false;
            if (GameHud.Instance != null) GameHud.Instance.SetVisible(true);
            var cd = CameraDirector.Instance; if (cd != null) cd.EndCinematic();
            foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            // a legenda continua aparecendo, mas o jogador volta a andar
            captionHint.text = "";
            ClubUI.Close(captionCanvas.gameObject);
            captionCanvas.gameObject.SetActive(barman.Busy);
        }

        // ------------------------------------------------------------------ beber
        IEnumerator Drink()
        {
            var d = ready; ready = null;
            var glass = barman.Served; var cam = Camera.main;
            var tm = TurnManager.Instance;
            drinker = tm != null && !tm.VsComputer ? tm.CurrentPlayer : 0;
            if (glass != null && glass.root != null && cam != null)
            {
                var t = glass.root.transform; Vector3 from = t.position; float level = glass.Level;
                for (float s = 0f; s < 1f; s += Time.deltaTime / 0.8f)
                {
                    Vector3 to = cam.transform.position + cam.transform.forward * 0.34f - cam.transform.up * 0.16f + cam.transform.right * 0.06f;
                    t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, s));
                    yield return null;
                }
                for (float s = 0f; s < 1f; s += Time.deltaTime / 1.5f)
                {
                    float k = Mathf.Sin(s * Mathf.PI);
                    t.position = cam.transform.position + cam.transform.forward * Mathf.Lerp(0.34f, 0.24f, k) - cam.transform.up * Mathf.Lerp(0.16f, 0.1f, k);
                    t.rotation = Quaternion.AngleAxis(-55f * k, cam.transform.right);
                    glass.SetLiquid(level * (1f - s), d.liquid);
                    yield return null;
                }
            }
            barman.Clean();
            var ds = DrunkSystem.Instance; if (ds != null) ds.Drink(d.Abv, drinker);
        }
    }
}
