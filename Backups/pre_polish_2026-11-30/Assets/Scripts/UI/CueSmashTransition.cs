using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TacoTorto.Core;

namespace TacoTorto.UI
{
    /// <summary>
    /// Transição de telas: um taco voa até o ponto do clique, racha a tela, tudo fica preto,
    /// a nova tela é aberta por baixo e o preto se dissolve. Cria o próprio Canvas em tempo de execução.
    /// </summary>
    public class CueSmashTransition : MonoBehaviour
    {
        class Crack { public RectTransform rt; public float len, delay, thick; }

        static CueSmashTransition instance;
        public static CueSmashTransition Instance
        {
            get { if (instance == null) instance = Create(); return instance; }
        }

        RectTransform root, content, crackRoot, cue;
        Image black, flash;
        readonly List<Crack> cracks = new List<Crack>();
        static readonly Vector2 C = new Vector2(0.5f, 0.5f);

        /// <summary>Multiplicador de velocidade (1 = normal). Útil para depurar a animação em câmera lenta.</summary>
        public static float Speed = 1f;
        static float Dt { get { return Time.unscaledDeltaTime * Speed; } }

        static CueSmashTransition Create()
        {
            var go = new GameObject("TransicaoTaco", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var cv = go.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 500;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            sc.matchWidthOrHeight = 0.5f;
            var t = go.AddComponent<CueSmashTransition>();
            t.Build();
            return t;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        // ------------------------------------------------------------------ construção

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        static Image NewImage(string name, Transform parent, Color color)
        {
            var r = NewRect(name, parent);
            var im = r.gameObject.AddComponent<Image>();
            im.color = color;
            im.raycastTarget = false;
            return im;
        }

        void Build()
        {
            root = (RectTransform)transform;
            content = NewRect("Conteudo", root);
            Stretch(content);
            crackRoot = NewRect("Rachaduras", content);
            crackRoot.anchorMin = C; crackRoot.anchorMax = C; crackRoot.pivot = C; crackRoot.sizeDelta = Vector2.zero;
            BuildCracks();
            BuildCue();
            flash = NewImage("Flash", root, new Color(1f, 0.96f, 0.85f, 0f));
            Stretch(flash.rectTransform);
            black = NewImage("Preto", root, new Color(0f, 0f, 0f, 0f));
            Stretch(black.rectTransform);
            content.gameObject.SetActive(false);
        }

        void AddCrack(Transform parent, Vector2 pos, float angle, float len, float delay, float thick)
        {
            var r = NewRect("Rachadura", parent);
            r.anchorMin = C; r.anchorMax = C; r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = pos;
            r.localRotation = Quaternion.Euler(0f, 0f, angle);
            r.sizeDelta = new Vector2(0f, thick + 4f);
            var shadow = r.gameObject.AddComponent<Image>();
            shadow.color = new Color(0f, 0f, 0f, 0.55f);
            shadow.raycastTarget = false;
            var core = NewRect("Nucleo", r);
            core.anchorMin = Vector2.zero; core.anchorMax = Vector2.one;
            core.offsetMin = new Vector2(0f, 2f); core.offsetMax = new Vector2(0f, -2f);
            var ci = core.gameObject.AddComponent<Image>();
            ci.color = new Color(1f, 1f, 1f, 0.92f);
            ci.raycastTarget = false;
            cracks.Add(new Crack { rt = r, len = len, delay = delay, thick = thick + 4f });
        }

        void BuildCracks()
        {
            var rnd = new System.Random(7);
            const int mains = 14;
            for (int i = 0; i < mains; i++)
            {
                float ang = i * (360f / mains) + (float)(rnd.NextDouble() * 24.0 - 12.0);
                float len = 550f + (float)rnd.NextDouble() * 750f;
                float delay = (float)rnd.NextDouble() * 0.03f;
                float thick = 3f + (float)rnd.NextDouble() * 2f;
                AddCrack(crackRoot, Vector2.zero, ang, len, delay, thick);
                foreach (float f in new[] { 0.35f, 0.65f })
                {
                    float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                    float bang = ang + side * (25f + (float)rnd.NextDouble() * 15f);
                    float blen = 120f + (float)rnd.NextDouble() * 240f;
                    float rad = ang * Mathf.Deg2Rad;
                    Vector2 p = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (len * f);
                    AddCrack(crackRoot, p, bang, blen, delay + f * 0.18f, 2f);
                }
            }
        }

        void Part(float xRight, float len, float width, Color c)
        {
            var r = NewRect("Parte", cue);
            r.anchorMin = C; r.anchorMax = C; r.pivot = new Vector2(1f, 0.5f);
            r.anchoredPosition = new Vector2(xRight, 0f);
            r.sizeDelta = new Vector2(len, width);
            var im = r.gameObject.AddComponent<Image>();
            im.color = c;
            im.raycastTarget = false;
        }

        void BuildCue()
        {
            cue = NewRect("Taco", content);
            cue.anchorMin = C; cue.anchorMax = C; cue.pivot = C; cue.sizeDelta = Vector2.zero;
            var gold = new Color(0.9f, 0.7f, 0.25f);
            Part(0f, 14f, 18f, new Color(0.28f, 0.5f, 0.85f));
            Part(-14f, 40f, 18f, new Color(0.93f, 0.91f, 0.85f));
            Part(-54f, 520f, 20f, new Color(0.85f, 0.68f, 0.42f));
            Part(-574f, 10f, 30f, gold);
            Part(-584f, 380f, 28f, new Color(0.22f, 0.11f, 0.07f));
            Part(-964f, 10f, 34f, gold);
            Part(-974f, 300f, 36f, new Color(0.15f, 0.08f, 0.05f));
        }

        // ------------------------------------------------------------------ execução

        Vector2 ImpactPoint()
        {
            var kb = Keyboard.current;
            var ms = Mouse.current;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            if (ms != null && !esc)
            {
                Vector2 sp = ms.position.ReadValue();
                Vector2 lp;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out lp) && root.rect.Contains(lp)) return lp;
            }
            return Vector2.zero;
        }

        /// <summary>Roda a transição inteira; "midpoint" é chamado quando a tela está toda preta.</summary>
        public IEnumerator Play(Action midpoint)
        {
            Vector2 hit = ImpactPoint();
            content.gameObject.SetActive(true);
            black.raycastTarget = true;
            black.color = new Color(0f, 0f, 0f, 0f);
            flash.color = new Color(1f, 0.96f, 0.85f, 0f);
            foreach (var c in cracks) c.rt.sizeDelta = new Vector2(0f, c.thick);
            crackRoot.anchoredPosition = hit;
            content.anchoredPosition = Vector2.zero;

            float ang = 28f * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(-Mathf.Cos(ang), -Mathf.Sin(ang));
            cue.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            Vector2 start = hit - dir * 1500f;
            cue.anchoredPosition = start;

            AudioManager.Whoosh();
            float t = 0f, d = 0.30f;
            while (t < d)
            {
                t += Dt;
                float k = Mathf.Clamp01(t / d);
                cue.anchoredPosition = Vector2.Lerp(start, hit, k * k * k);
                yield return null;
            }
            cue.anchoredPosition = hit;

            // impacto
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(AudioManager.Instance.ballClickClip, 1f, 0.6f);
            float T = 0f;
            while (T < 0.62f)
            {
                T += Dt;
                flash.color = new Color(1f, 0.96f, 0.85f, 0.85f * Mathf.Clamp01(1f - T / 0.15f));
                foreach (var c in cracks)
                {
                    float k = Mathf.Clamp01((T - c.delay) / 0.2f);
                    float e = 1f - (1f - k) * (1f - k);
                    c.rt.sizeDelta = new Vector2(c.len * e, c.thick);
                }
                float sh = 14f * Mathf.Clamp01(1f - T / 0.4f);
                content.anchoredPosition = new Vector2(UnityEngine.Random.Range(-sh, sh), UnityEngine.Random.Range(-sh, sh));
                black.color = new Color(0f, 0f, 0f, Mathf.Clamp01((T - 0.30f) / 0.30f));
                yield return null;
            }
            black.color = Color.black;
            flash.color = new Color(1f, 0.96f, 0.85f, 0f);
            content.gameObject.SetActive(false);

            if (midpoint != null) midpoint();
            yield return new WaitForSecondsRealtime(0.30f);

            float f = 0f, fd = 0.45f;
            while (f < fd)
            {
                f += Dt;
                black.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(f / fd));
                yield return null;
            }
            black.color = new Color(0f, 0f, 0f, 0f);
            black.raycastTarget = false;
        }
    }
}
