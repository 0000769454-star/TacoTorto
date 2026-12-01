using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Posiciona o taco da cena (Salao/Tacos/Taco_Mira) atrás da bola branca, com recuo
    /// proporcional à força e a animação de estocada que dispara a tacada no momento do contato.
    /// A malha do taco tem a origem na base (ponta em +Y, 1,46 m).
    /// </summary>
    public class CueStick : MonoBehaviour
    {
        public const float CueLength = 1.46f;
        const float TipGap = 0.012f;

        [SerializeField] Transform cue;
        [SerializeField] float elevationDegrees = 5f;

        public bool IsStriking { get; private set; }
        public Transform CueTransform => cue;
        public bool IsVisible { get; private set; }

        Renderer[] renderers;

        void Awake()
        {
            if (cue == null)
            {
                var go = GameObject.Find("Taco_Mira");
                if (go != null) cue = go.transform;
            }
            if (cue != null) renderers = cue.GetComponentsInChildren<Renderer>(true);
            Hide();
        }

        public void Show() { SetVisible(true); }
        public void Hide() { SetVisible(false); }

        void SetVisible(bool v)
        {
            IsVisible = v;
            if (renderers == null) return;
            foreach (var r in renderers) if (r != null) r.enabled = v;
        }

        /// <summary>pull = distância extra (m) que o taco está recuado da bola.</summary>
        public void Pose(Vector3 ballPos, Vector3 dir, float pull)
        {
            if (cue == null) return;
            dir.y = 0f; dir.Normalize();
            float e = elevationDegrees * Mathf.Deg2Rad;
            Vector3 dirT = (dir * Mathf.Cos(e) + Vector3.down * Mathf.Sin(e)).normalized;
            Vector3 tip = ballPos - dirT * (TableLayout.BallRadius + TipGap + pull);
            cue.position = tip - dirT * CueLength;
            cue.rotation = Quaternion.FromToRotation(Vector3.up, dirT);
        }

        /// <summary>Recua, estoca e chama onContact no instante da batida.</summary>
        public IEnumerator Strike(Vector3 ballPos, Vector3 dir, float startPull, float backSwing, Action onContact)
        {
            IsStriking = true;
            Show();

            // pequeno recuo extra (antecipação)
            float t = 0f, dur = 0.18f;
            float from = startPull, to = startPull + backSwing;
            while (t < dur)
            {
                t += Time.deltaTime;
                Pose(ballPos, dir, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / dur)));
                yield return null;
            }

            // estocada rápida
            t = 0f; dur = 0.09f; from = to;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                Pose(ballPos, dir, Mathf.Lerp(from, -0.02f, k * k));
                yield return null;
            }
            Pose(ballPos, dir, -0.02f);
            onContact?.Invoke();

            // acompanha o movimento e se afasta
            t = 0f; dur = 0.35f;
            while (t < dur)
            {
                t += Time.deltaTime;
                Pose(ballPos, dir, Mathf.Lerp(-0.02f, 0.25f, Mathf.SmoothStep(0f, 1f, t / dur)));
                yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            Hide();
            IsStriking = false;
        }
    }
}
