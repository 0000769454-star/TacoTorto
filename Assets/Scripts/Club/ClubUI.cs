using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TacoTorto.Game;
using TacoTorto.UI;

namespace TacoTorto.Club
{
    /// <summary>
    /// Base das telas do clube (cardápio, conversa, jukebox, manual): cria canvases e controles no estilo do jogo
    /// e controla quais janelas estão abertas (o jogador para e o cursor fica livre enquanto houver uma).
    /// </summary>
    public static class ClubUI
    {
        static readonly List<GameObject> modals = new List<GameObject>();
        static int closedFrame = -1;

        public static bool AnyOpen { get { modals.RemoveAll(m => m == null); return modals.Count > 0; } }
        /// <summary>O ESC deste quadro pertence a uma janela do clube (a pausa não deve abrir).</summary>
        public static bool BlocksEscape { get { return AnyOpen || closedFrame == Time.frameCount; } }

        public static TMP_FontAsset TitleFont { get { return PremiumUI.Title != null ? PremiumUI.Title : BodyFont; } }
        public static TMP_FontAsset BodyFont { get { return GameHud.Instance != null ? GameHud.Instance.BodyFont : TMP_Settings.defaultFontAsset; } }
        public static TMP_FontAsset LabelFont { get { return GameHud.Instance != null ? GameHud.Instance.LabelFont : TMP_Settings.defaultFontAsset; } }

        public static void Open(GameObject modal)
        {
            if (!modals.Contains(modal)) modals.Add(modal);
            modal.SetActive(true);
            var pc = PlayerController.Instance; if (pc != null) pc.UiOpen = true;
        }

        public static void Close(GameObject modal)
        {
            modals.Remove(modal);
            if (modal != null) modal.SetActive(false);
            closedFrame = Time.frameCount;
            var pc = PlayerController.Instance; if (pc != null && !AnyOpen) pc.UiOpen = false;
        }

        public static void Reset() { modals.Clear(); }

        public static Canvas NewCanvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null && Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return c;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size, Vector2? anchor = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            Vector2 a = anchor ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = rt.anchorMax = rt.pivot = a;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Fill(RectTransform rt, Color color, string sprite = null, bool raycast = false)
        {
            var im = rt.gameObject.AddComponent<Image>();
            if (sprite != null) { im.sprite = PremiumUI.Sprite(sprite); if (im.sprite != null && im.sprite.border.sqrMagnitude > 0f) im.type = Image.Type.Sliced; }
            im.color = color; im.raycastTarget = raycast;
            return im;
        }

        /// <summary>Fundo escurecido de tela inteira (bloqueia cliques no jogo).</summary>
        public static RectTransform Shade(Canvas c, float alpha = 0.72f)
        {
            var rt = Rect("Escurecer", c.transform, Vector2.zero, new Vector2(2600f, 1600f));
            Fill(rt, new Color(0.02f, 0.014f, 0.01f, alpha), null, true);
            return rt;
        }

        public static TextMeshProUGUI Text(Transform parent, string content, float size, Vector2 pos, Vector2 box,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, Color? color = null, TMP_FontAsset font = null, Vector2? anchor = null)
        {
            var rt = Rect("Texto", parent, pos, box, anchor);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var f = font != null ? font : BodyFont; if (f != null) t.font = f;
            t.fontSize = size; t.alignment = align; t.color = color ?? PremiumUI.Cream;
            t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false; t.text = content;
            return t;
        }

        public static TextMeshProUGUI Title(Transform parent, string content, float size, Vector2 pos, Vector2 box, Vector2? anchor = null)
        {
            var t = Text(parent, content, size, pos, box, TextAlignmentOptions.Center, null, TitleFont, anchor);
            PremiumUI.StyleTitle(t);
            return t;
        }

        public static Button Button(Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, float fontSize = 22f, Vector2? anchor = null)
        {
            var rt = Rect("Botao_" + label, parent, pos, size, anchor);
            var b = rt.gameObject.AddComponent<Button>(); PremiumUI.StyleButton(rt, b);
            var t = Text(rt, label, fontSize, Vector2.zero, size, TextAlignmentOptions.Center, null, LabelFont, new Vector2(0.5f, 0.5f));
            t.characterSpacing = 4f;
            b.onClick.AddListener(() => TacoTorto.Core.AudioManager.Click());
            b.onClick.AddListener(onClick);
            return b;
        }
    }
}
