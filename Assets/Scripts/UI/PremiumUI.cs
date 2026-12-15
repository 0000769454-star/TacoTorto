using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TacoTorto.UI
{
    /// <summary>
    /// Identidade visual do clube (nogueira, latão e creme) compartilhada por todas as telas.
    /// Só aparência: nenhum método daqui lê ou altera o estado do jogo.
    /// </summary>
    public static class PremiumUI
    {
        public static readonly Color Brass = new Color(0.80f, 0.65f, 0.39f, 1f);
        public static readonly Color BrassLight = new Color(0.95f, 0.84f, 0.61f, 1f);
        public static readonly Color BrassDim = new Color(0.80f, 0.65f, 0.39f, 0.35f);
        public static readonly Color Cream = new Color(0.95f, 0.91f, 0.83f, 1f);
        public static readonly Color Muted = new Color(0.76f, 0.69f, 0.58f, 1f);
        public static readonly Color Ink = new Color(0.055f, 0.042f, 0.034f, 1f);
        public static readonly Color Wood = new Color(0.62f, 0.55f, 0.50f, 1f);
        public static readonly Color WoodButton = new Color(1f, 0.88f, 0.76f, 1f);
        public static readonly Color Garnet = new Color(0.87f, 0.45f, 0.38f, 1f);

        const string Dir = "PremiumUI/";
        static TMP_FontAsset title;

        public static Sprite Sprite(string name) { return Resources.Load<Sprite>(Dir + name); }

        /// <summary>Capitulares clássicas (Cinzel, licença OFL) para títulos, placar e logotipo.</summary>
        public static TMP_FontAsset Title
        {
            get { if (title == null) title = Resources.Load<TMP_FontAsset>(Dir + "PR_Title SDF"); return title; }
        }

        public static Image Layer(RectTransform parent, string name, string sprite, Color color, float grow = 0f, bool sliced = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-grow, -grow); rt.offsetMax = new Vector2(grow, grow);
            var im = go.AddComponent<Image>();
            im.sprite = string.IsNullOrEmpty(sprite) ? null : Sprite(sprite);
            im.type = sliced && im.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            im.color = color; im.raycastTarget = false;
            return im;
        }

        /// <summary>Placa de nogueira com sombra suave e filete duplo de latão. Devolve o filete.</summary>
        public static Image Plate(RectTransform rt, float woodAlpha = 0.97f, bool shadow = true, string frame = "frame")
        {
            if (shadow) Layer(rt, "Sombra", "shadow", new Color(0f, 0f, 0f, 0.75f), 34f);
            var w = Wood; w.a = woodAlpha;
            var wood = Layer(rt, "Nogueira", "wood", w, 0f, false); wood.raycastTarget = true;
            return Layer(rt, "Filete", frame, Brass);
        }

        public static Image Rule(RectTransform parent, Vector2 anchor, Vector2 pos, float width)
        {
            var im = Layer(parent, "Friso", "rule", Brass, 0f, false);
            var rt = im.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(width, 14f);
            return im;
        }

        /// <summary>Título em capitulares com degradê discreto de latão.</summary>
        public static void StyleTitle(TMP_Text t, float spacing = 4f, bool metallic = true)
        {
            if (Title != null) { t.font = Title; }
            t.characterSpacing = spacing;
            if (!metallic) return;
            t.color = Color.white;
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(new Color(0.98f, 0.90f, 0.71f), new Color(0.98f, 0.90f, 0.71f),
                new Color(0.74f, 0.56f, 0.30f), new Color(0.74f, 0.56f, 0.30f));
        }

        /// <summary>Aparência de botão: nogueira clara, filete fino e realce de latão ao passar o mouse.</summary>
        public static void StyleButton(RectTransform rt, Button btn)
        {
            Layer(rt, "Nogueira", "wood", WoodButton, 0f, false).raycastTarget = true;
            Layer(rt, "Filete", "frame_thin", Brass);
            var hl = Layer(rt, "Realce", "sheen", BrassLight, 0f, false);
            btn.targetGraphic = hl;
            var cb = btn.colors;
            cb.normalColor = new Color(1f, 1f, 1f, 0f);
            cb.selectedColor = new Color(1f, 1f, 1f, 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.42f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.18f);
            cb.disabledColor = new Color(1f, 1f, 1f, 0f);
            cb.fadeDuration = 0.14f;
            btn.colors = cb;
        }
    }
}
