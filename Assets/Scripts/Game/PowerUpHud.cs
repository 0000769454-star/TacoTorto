using System.Collections;
using TMPro;
using TacoTorto.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TacoTorto.Game
{
    /// <summary>
    /// Interface dos power-ups: ícone circular no canto inferior esquerdo (não cobre a mesa nem a mira), faixa da Quarta Bola,
    /// notificações discretas e as "pálpebras" da animação de cegueira. Tudo montado em código; os ícones são desenhados em textura.
    /// </summary>
    public class PowerUpHud : MonoBehaviour
    {
        static readonly Color Cream = PremiumUI.Cream;
        static readonly Color Gold = PremiumUI.Brass;

        public static Color ColorOf(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.FourthBall: return new Color(0.36f, 0.78f, 0.60f);  // esmeralda
                case PowerUpType.Blindness: return new Color(0.85f, 0.38f, 0.45f); // granada
                default: return new Color(0.93f, 0.68f, 0.32f);                         // âmbar
            }
        }

        public static string NameOf(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.FourthBall: return "QUARTA BOLA";
                case PowerUpType.Blindness: return "CEGUEIRA";
                default: return "TACADA INVERTIDA";
            }
        }

        Canvas canvas, lidCanvas;
        RectTransform slot, ringPulse, lidTop, lidBottom;
        Image slotBg, slotRing, iconImg, pulseImg;
        CanvasGroup slotGroup, badgeGroup, toastGroup, lidGroup;
        TMP_Text nameLabel, keyLabel, badgeText, toastText;
        Sprite[] icons = new Sprite[3];
        Sprite sprCircle, sprRing, sprLid, sprLidFlip;
        TMP_FontAsset fontDisplay, fontBody, fontLabel;

        bool hasPower; PowerUpType shown;
        float popT = 1f, useT = 1f, pulseT = 1f;
        Coroutine toastRoutine;
        const float LidH = 720f;

        public static PowerUpHud Create(TMP_FontAsset display, TMP_FontAsset body, TMP_FontAsset label = null)
        {
            var go = new GameObject("PowerUpHud");
            var h = go.AddComponent<PowerUpHud>();
            h.fontDisplay = display; h.fontBody = body; h.fontLabel = label != null ? label : body;
            h.Build();
            return h;
        }

        // ------------------------------------------------------------ API
        /// <summary>Mostra (com animação) ou apaga o poder guardado pelo jogador humano.</summary>
        public void SetPower(PowerUpType? p, bool animateReceive)
        {
            if (p.HasValue)
            {
                shown = p.Value; hasPower = true;
                iconImg.sprite = icons[(int)shown];
                var c = ColorOf(shown);
                iconImg.color = Color.Lerp(c, Color.white, 0.25f); slotRing.color = c; pulseImg.color = c;
                nameLabel.text = NameOf(shown); nameLabel.color = c;
                if (animateReceive) { popT = 0f; pulseT = 0f; }
                else popT = 1f;
                useT = 1f;
            }
            else if (hasPower)
            {
                hasPower = false; useT = 0f; // animação de uso; depois o ícone some
            }
        }

        public void SetBadge(bool on, string text)
        {
            if (on && badgeText.text != text) badgeText.text = text;
            badgeGroup.alpha = Mathf.MoveTowards(badgeGroup.alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        }

        public void SetHudVisible(bool v) { canvas.enabled = v; }

        public void Toast(string text, float seconds = 3.2f)
        {
            toastText.text = text;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(seconds));
        }

        IEnumerator ToastRoutine(float hold)
        {
            float t = 0f;
            while (t < 0.3f) { t += Time.unscaledDeltaTime; toastGroup.alpha = t / 0.3f; yield return null; }
            toastGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(hold);
            t = 0f;
            while (t < 0.5f) { t += Time.unscaledDeltaTime; toastGroup.alpha = 1f - t / 0.5f; yield return null; }
            toastGroup.alpha = 0f;
        }

        // ------------------------------------------------------------ pálpebras (cegueira)
        static float EaseInOut(float x) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x)); }

        void SetLids(float closed) // 0 = abertas, 1 = fechadas
        {
            float y = Mathf.Lerp(LidH + 30f, 0f, closed);
            lidTop.anchoredPosition = new Vector2(0f, y);
            lidBottom.anchoredPosition = new Vector2(0f, -y);
            lidGroup.alpha = closed > 0.001f ? 1f : 0f;
        }

        IEnumerator LidTo(float from, float to, float dur)
        {
            float t = 0f;
            while (t < dur) { t += Time.unscaledDeltaTime; SetLids(Mathf.Lerp(from, to, EaseInOut(t / dur))); yield return null; }
            SetLids(to);
        }

        /// <summary>Fecha as pálpebras com um "batimento": quase fecha, reabre um pouco e fecha de vez.</summary>
        public IEnumerator BlindClose()
        {
            yield return LidTo(0f, 0.55f, 0.35f);
            yield return LidTo(0.55f, 0.3f, 0.22f);
            yield return LidTo(0.3f, 1f, 0.3f);
            yield return new WaitForSecondsRealtime(0.12f);
        }

        /// <summary>Abre devagar, revelando a visão sem cenário (ou a volta ao normal).</summary>
        public IEnumerator BlindOpen(float dur)
        {
            yield return LidTo(1f, 0f, dur);
        }

        public IEnumerator QuickClose() { yield return LidTo(0f, 1f, 0.45f); yield return new WaitForSecondsRealtime(0.08f); }

        // ------------------------------------------------------------ atualização
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (popT < 1f) popT = Mathf.Min(1f, popT + dt / 0.55f);
            if (pulseT < 1f) pulseT = Mathf.Min(1f, pulseT + dt / 0.8f);
            if (useT < 1f) useT = Mathf.Min(1f, useT + dt / 0.45f);

            float scale = 1f, alpha;
            if (hasPower)
            {
                float back = 1f + 2.2f * Mathf.Pow(popT - 1f, 3f) + 1.2f * Mathf.Pow(popT - 1f, 2f); // overshoot
                scale = popT < 1f ? Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(popT)) * Mathf.Max(0.2f, back) : 1f + Mathf.Sin(Time.unscaledTime * 2.4f) * 0.03f;
                alpha = Mathf.Clamp01(popT * 3f);
            }
            else if (useT < 1f) { scale = 1f + useT * 0.7f; alpha = 1f - useT; }
            else { alpha = 0f; }
            slotGroup.alpha = alpha;
            slot.localScale = Vector3.one * scale;

            // anel que se expande ao receber/usar
            float pt = hasPower ? pulseT : useT;
            ringPulse.localScale = Vector3.one * (1f + pt * 0.9f);
            var pc = pulseImg.color; pc.a = (1f - pt) * ((hasPower ? pulseT : useT) < 1f ? 0.9f : 0f);
            pulseImg.color = pc;
            keyLabel.alpha = hasPower ? 1f : 0f;
        }

        // ------------------------------------------------------------ construção
        void Build()
        {
            sprCircle = MakeCircle(128, 0f);
            sprRing = MakeCircle(128, 0.88f);
            sprLid = MakeLid(false); sprLidFlip = MakeLid(true);
            icons[0] = MakeIcon(0); icons[1] = MakeIcon(1); icons[2] = MakeIcon(2);

            // ---- HUD principal
            canvas = NewCanvas("Canvas", 15);
            var root = (RectTransform)canvas.transform;

            slot = Rect("Slot", root, new Vector2(0, 0), new Vector2(140, 190), new Vector2(124, 124));
            slotGroup = slot.gameObject.AddComponent<CanvasGroup>(); slotGroup.alpha = 0f; slotGroup.blocksRaycasts = false; slotGroup.interactable = false;
            Img(slot, "Sombra", PremiumUI.Sprite("shadow"), new Color(0f, 0f, 0f, 0.7f), Vector2.zero, new Vector2(190, 190));
            slotBg = Img(slot, "Fundo", sprCircle, new Color(0.10f, 0.066f, 0.048f, 0.97f), Vector2.zero, new Vector2(122, 122));
            iconImg = Img(slot, "Icone", icons[0], Color.white, Vector2.zero, new Vector2(82, 82));
            Img(slot, "AroLatao", PremiumUI.Sprite("ring"), PremiumUI.Brass, Vector2.zero, new Vector2(136, 136));
            slotRing = Img(slot, "Aro", PremiumUI.Sprite("ring"), Gold, Vector2.zero, new Vector2(108, 108));
            ringPulse = Rect("Pulso", slot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124, 124));
            pulseImg = ringPulse.gameObject.AddComponent<Image>(); pulseImg.sprite = sprRing; pulseImg.color = new Color(1, 1, 1, 0); pulseImg.raycastTarget = false;
            nameLabel = Label("Nome", slot, 20, true, new Vector2(62, -136), new Vector2(300, 26), TextAlignmentOptions.Center);
            keyLabel = Label("Tecla", slot, 18, false, new Vector2(62, -164), new Vector2(300, 24), TextAlignmentOptions.Center);
            keyLabel.text = "[ESPAÇO]"; keyLabel.color = Cream;

            var bd = Rect("Faixa", root, new Vector2(0.5f, 1), new Vector2(0, -128), new Vector2(980, 44));
            badgeGroup = bd.gameObject.AddComponent<CanvasGroup>(); badgeGroup.alpha = 0f; badgeGroup.blocksRaycasts = false;
            Img(bd, "Fundo", PremiumUI.Sprite("fade"), new Color(0.03f, 0.02f, 0.015f, 0.85f), Vector2.zero, new Vector2(980, 44), true);
            badgeText = Label("Texto", bd, 22, true, Vector2.zero, new Vector2(980, 44), TextAlignmentOptions.Center, true);
            badgeText.color = ColorOf(PowerUpType.FourthBall);

            var ts = Rect("Aviso", root, new Vector2(0.5f, 0), new Vector2(0, 156), new Vector2(900, 40));
            toastGroup = ts.gameObject.AddComponent<CanvasGroup>(); toastGroup.alpha = 0f; toastGroup.blocksRaycasts = false;
            Img(ts, "Fundo", PremiumUI.Sprite("fade"), new Color(0.03f, 0.02f, 0.015f, 0.8f), Vector2.zero, new Vector2(900, 40), true);
            toastText = Label("Texto", ts, 20, false, Vector2.zero, new Vector2(900, 40), TextAlignmentOptions.Center, true);
            toastText.color = new Color(0.85f, 0.8f, 0.7f);

            // ---- pálpebras: canvas acima do HUD
            lidCanvas = NewCanvas("Palpebras", 90);
            var lr = (RectTransform)lidCanvas.transform;
            lidGroup = lr.gameObject.AddComponent<CanvasGroup>(); lidGroup.alpha = 0f; lidGroup.blocksRaycasts = false; lidGroup.interactable = false;
            lidTop = Lid(lr, "Superior", true);
            lidBottom = Lid(lr, "Inferior", false);
            SetLids(0f);
        }

        Canvas NewCanvas(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f); sc.matchWidthOrHeight = 0.5f;
            return c;
        }

        RectTransform Lid(RectTransform parent, string name, bool top)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, top ? 1f : 0f), Vector2.zero, new Vector2(2600, LidH));
            rt.anchorMin = new Vector2(0.5f, top ? 1f : 0f); rt.anchorMax = rt.anchorMin;
            var im = rt.gameObject.AddComponent<Image>(); im.sprite = top ? sprLid : sprLidFlip; im.color = Color.black; im.raycastTarget = false;
            return rt;
        }

        static RectTransform Rect(string name, RectTransform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor == new Vector2(0, 0) ? new Vector2(0, 0) : new Vector2(anchor.x, anchor.y);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static Image Img(RectTransform parent, string name, Sprite spr, Color col, Vector2 pos, Vector2 size, bool stretch = false)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), pos, size);
            if (stretch) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = spr; im.color = col; im.raycastTarget = false;
            return im;
        }

        TMP_Text Label(string name, RectTransform parent, float size, bool display, Vector2 pos, Vector2 box, TextAlignmentOptions al, bool stretch = false)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), pos, box);
            if (stretch) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
            else { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = new Vector2(0f, pos.y); }
            var tx = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var f = display ? fontLabel : fontBody;   // 'display' aqui significa rótulo (semi-negrito)
            if (f != null) tx.font = f;
            tx.characterSpacing = display ? 3.5f : 1f;
            tx.fontSize = size; tx.alignment = al; tx.raycastTarget = false; tx.color = Cream;
            tx.textWrappingMode = TextWrappingModes.NoWrap;
            return tx;
        }

        // ------------------------------------------------------------ texturas procedurais
        static Sprite ToSprite(Texture2D t)
        {
            t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp; t.Apply();
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeCircle(int n, float inner)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float c = (n - 1) * 0.5f, R = n * 0.5f - 1.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / R;
                    float a = Mathf.Clamp01((1f - d) * R * 0.9f);
                    if (inner > 0f) a *= Mathf.Clamp01((d - inner) * R * 0.9f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            return ToSprite(t);
        }

        static Sprite MakeLid(bool flip)
        {
            // opaco até 70% e depois um degradê suave: a borda da pálpebra
            var t = new Texture2D(4, 256, TextureFormat.RGBA32, false);
            for (int y = 0; y < 256; y++)
            {
                float v = (flip ? 255 - y : y) / 255f; // v=0 é a borda macia
                float a = Mathf.Clamp01((v - 0.0f) / 0.30f);
                a = a * a * (3f - 2f * a);
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return ToSprite(t);
        }

        // ---- ícones brancos desenhados com segmentos e círculos (SDF simples)
        static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax, aby = by - ay;
            float t = Mathf.Clamp01(((px - ax) * abx + (py - ay) * aby) / Mathf.Max(1e-6f, abx * abx + aby * aby));
            float dx = px - (ax + abx * t), dy = py - (ay + aby * t);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        public static Sprite MakeIcon(int kind)
        {
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new float[N * N];
            System.Action<float, float, float, float, float> line = (ax, ay, bx, by, w) =>
            {
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                    {
                        float d = SegDist(x / (float)N, y / (float)N, ax, ay, bx, by);
                        float a = Mathf.Clamp01((w - d) * N * 0.7f);
                        px[y * N + x] = Mathf.Max(px[y * N + x], a);
                    }
            };
            System.Action<float, float, float, float, bool> ring = (cx, cy, r, w, filled) =>
            {
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                    {
                        float dx = x / (float)N - cx, dy = y / (float)N - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = filled ? Mathf.Clamp01((r - d) * N * 0.7f) : Mathf.Clamp01((w - Mathf.Abs(d - r)) * N * 0.7f);
                        px[y * N + x] = Mathf.Max(px[y * N + x], a);
                    }
            };
            if (kind == 0)
            {   // bola com o número 4
                ring(0.5f, 0.5f, 0.42f, 0.04f, false);
                line(0.58f, 0.24f, 0.58f, 0.76f, 0.035f);
                line(0.58f, 0.76f, 0.30f, 0.40f, 0.035f);
                line(0.30f, 0.40f, 0.74f, 0.40f, 0.035f);
            }
            else if (kind == 1)
            {   // olho riscado
                int seg = 28;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i / (float)seg, a1 = (i + 1) / (float)seg;
                    float x0 = Mathf.Lerp(0.1f, 0.9f, a0), x1 = Mathf.Lerp(0.1f, 0.9f, a1);
                    float h0 = Mathf.Sin(a0 * Mathf.PI) * 0.26f, h1 = Mathf.Sin(a1 * Mathf.PI) * 0.26f;
                    line(x0, 0.5f + h0, x1, 0.5f + h1, 0.03f);
                    line(x0, 0.5f - h0, x1, 0.5f - h1, 0.03f);
                }
                ring(0.5f, 0.5f, 0.13f, 0.03f, true);
                line(0.18f, 0.2f, 0.82f, 0.8f, 0.04f);
            }
            else
            {   // duas setas em sentidos opostos (direção invertida)
                line(0.15f, 0.64f, 0.82f, 0.64f, 0.035f); line(0.82f, 0.64f, 0.64f, 0.80f, 0.035f); line(0.82f, 0.64f, 0.64f, 0.48f, 0.035f);
                line(0.85f, 0.36f, 0.18f, 0.36f, 0.035f); line(0.18f, 0.36f, 0.36f, 0.52f, 0.035f); line(0.18f, 0.36f, 0.36f, 0.20f, 0.035f);
            }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(px[y * N + x])));
            return ToSprite(t);
        }
    }
}
