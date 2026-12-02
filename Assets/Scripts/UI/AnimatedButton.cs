using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TacoTorto.Core;

namespace TacoTorto.UI
{
    /// <summary>
    /// Feedback visual e sonoro para botões: escala, leve inclinação "torta" no hover,
    /// brilho dourado, pulso ao clicar. Funciona junto de um UnityEngine.UI.Button.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class AnimatedButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [Header("Visual")]
        [SerializeField] RectTransform visual;
        [SerializeField] Image frame;
        [SerializeField] Image glow;
        [SerializeField] TMP_Text label;

        [Header("Cores")]
        [SerializeField] Color frameNormal = new Color(0.55f, 0.42f, 0.2f, 1f);
        [SerializeField] Color frameHover = new Color(0.95f, 0.8f, 0.45f, 1f);
        [SerializeField] Color labelNormal = new Color(0.93f, 0.88f, 0.76f, 1f);
        [SerializeField] Color labelHover = new Color(1f, 0.95f, 0.8f, 1f);

        [Header("Movimento")]
        [SerializeField] float hoverScale = 1.045f;
        [SerializeField] float pressScale = 0.965f;
        [SerializeField] float tiltDegrees = 1.4f;
        [SerializeField] float hoverShift = 10f;

        [Header("Comportamento")]
        [TextArea] public string hint;
        [SerializeField] bool isBackButton;

        public static event Action<AnimatedButton> HoverStarted;
        public static event Action<AnimatedButton> HoverEnded;

        Button button;
        bool hovering, pressing;
        float punch;
        float tiltSign = 1f;
        Vector2 homePos;
        float currentScale = 1f, currentRot, currentGlow, currentShift;
        Color currentFrame, currentLabel;
        // Variação por botão + inclinação 3D (eixos X/Y) com retorno lento
        float varScale = 1f, varTilt = 1f, varShift = 1f, tiltXSign = 1f;
        float currentRotX, currentRotY;

        static float Hash01(int n)
        {
            unchecked
            {
                uint x = (uint)n * 747796405u + 2891336453u;
                x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
                x = (x >> 22) ^ x;
                return (x & 0xFFFFFF) / (float)0x1000000;
            }
        }


        public Button Button => button != null ? button : (button = GetComponent<Button>());

void Awake()
        {
            button = GetComponent<Button>();
            if (visual == null) visual = (RectTransform)transform;
            homePos = visual.anchoredPosition;
            currentFrame = frameNormal;
            currentLabel = labelNormal;
            button.onClick.AddListener(OnClicked);

            int h = Mathf.Abs(name.GetHashCode());
            varScale = 0.85f + 0.3f * Hash01(h + 1);
            varTilt = 0.75f + 0.5f * Hash01(h + 2);
            varShift = 0.8f + 0.4f * Hash01(h + 3);
            tiltXSign = Hash01(h + 4) < 0.5f ? -1f : 1f;

            if (visual.GetComponent<LetterBreathing>() == null) visual.gameObject.AddComponent<LetterBreathing>();
            ApplyImmediate();
        }

        void OnEnable() { ApplyImmediate(); }

        void OnClicked()
        {
            if (isBackButton) AudioManager.Back(); else AudioManager.Click();
            punch = 1f;
        }

void ApplyImmediate()
        {
            if (visual == null) return;
            currentScale = 1f; currentRot = 0f; currentGlow = 0f; currentShift = 0f; punch = 0f;
            currentRotX = 0f; currentRotY = 0f;
            visual.localScale = Vector3.one;
            visual.localRotation = Quaternion.identity;
            if (frame) frame.color = frameNormal;
            if (label) label.color = labelNormal;
            if (glow) { var c = glow.color; c.a = 0f; glow.color = c; }
        }

void Update()
        {
            if (visual == null) return;
            bool interactable = button.interactable;
            bool active = (hovering || pressing) && interactable;

            float scaleBoost = (hoverScale - 1f) * varScale;
            float targetScale = !interactable ? 1f : pressing ? pressScale : hovering ? 1f + scaleBoost : 1f;
            float targetRot = active && !pressing ? tiltDegrees * varTilt * tiltSign : 0f;
            float targetRotX = active && !pressing ? 2.4f * varTilt * tiltXSign : 0f;
            float targetRotY = active && !pressing ? -3.2f * varTilt * tiltSign : 0f;
            float targetGlow = active ? (pressing ? 1f : 0.75f) : 0f;
            float targetShift = active ? hoverShift * varShift : 0f;

            float dt = Time.unscaledDeltaTime;
            // Entrada rápida e responsiva; retorno lento e suave.
            float k = 1f - Mathf.Exp(-(active ? 13f : 4.5f) * dt);
            punch = Mathf.MoveTowards(punch, 0f, dt * 3.2f);
            float punchScale = Mathf.Sin(punch * Mathf.PI) * 0.06f;

            currentScale = Mathf.Lerp(currentScale, targetScale, k);
            currentRot = Mathf.Lerp(currentRot, targetRot, k);
            currentRotX = Mathf.Lerp(currentRotX, targetRotX, k);
            currentRotY = Mathf.Lerp(currentRotY, targetRotY, k);
            currentGlow = Mathf.Lerp(currentGlow, targetGlow, k);
            currentShift = Mathf.Lerp(currentShift, targetShift, k);

            visual.localScale = Vector3.one * (currentScale + punchScale);
            visual.localRotation = Quaternion.Euler(currentRotX, currentRotY, currentRot);
            visual.anchoredPosition = homePos + new Vector2(currentShift, 0f);

            Color fTarget = active ? frameHover : frameNormal;
            Color lTarget = active ? labelHover : labelNormal;
            if (!interactable) { fTarget = frameNormal * 0.55f; lTarget = labelNormal * 0.6f; fTarget.a = lTarget.a = 1f; }
            currentFrame = Color.Lerp(currentFrame, fTarget, k);
            currentLabel = Color.Lerp(currentLabel, lTarget, k);
            if (frame) frame.color = currentFrame;
            if (label) label.color = currentLabel;
            if (glow)
            {
                var c = glow.color;
                c.a = currentGlow * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f)) + punch * 0.6f;
                glow.color = c;
            }
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!button.interactable) return;
            hovering = true;
            tiltSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            AudioManager.Hover();
            HoverStarted?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovering = false; pressing = false;
            HoverEnded?.Invoke(this);
        }

        public void OnPointerDown(PointerEventData e) { pressing = true; }
        public void OnPointerUp(PointerEventData e) { pressing = false; }

        public void OnSelect(BaseEventData e)
        {
            if (!button.interactable) return;
            hovering = true;
            HoverStarted?.Invoke(this);
        }

        public void OnDeselect(BaseEventData e)
        {
            hovering = false;
            HoverEnded?.Invoke(this);
        }

        void OnDisable() { hovering = false; pressing = false; }
    }
}
