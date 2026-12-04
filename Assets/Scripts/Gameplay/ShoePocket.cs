using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Tênis escolar que funciona como caçapa. O trigger só avisa que a bolinha está perto:
    /// ela cai de verdade apenas se o CENTRO dela passar dentro do buraco (raio captureRadius).
    /// Bolinhas rápidas precisam acertar mais no meio e passam por cima se vierem de raspão.
    /// Sem sucção: depois de cair, a bolinha só leva o impulso que já tinha. O tênis balança ao receber.
    /// </summary>
    public class ShoePocket : MonoBehaviour
    {
        public Transform mouth;
        /// <summary>Raio do buraco (m) para bolinhas devagar; diminui até FastRadius conforme a velocidade.</summary>
        public float captureRadius = 0.075f;
        public int index;

        const float FastRadius = 0.05f, SlowSpeed = 1.5f, FastSpeed = 4.5f;

        public static event Action<PaperBall, ShoePocket> BallCaptured;

        Transform shoe;
        Vector3 shoeScale;
        Coroutine wobble;

        void Awake()
        {
            if (transform.parent != null)
            {
                shoe = transform.parent.Find("Tenis_" + name.Substring(name.IndexOf('_') + 1));
                if (shoe != null) shoeScale = shoe.localScale;
            }
        }

        void OnTriggerStay(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;
            PaperBall b = rb.GetComponent<PaperBall>();
            if (b == null || b.Pocketed) return;

            Vector3 d = b.transform.position - mouth.position;
            d.y = 0f;
            Vector3 v = rb.linearVelocity;
            v.y = 0f;
            float r = Mathf.Lerp(captureRadius, Mathf.Min(captureRadius, FastRadius), Mathf.InverseLerp(SlowSpeed, FastSpeed, v.magnitude));
            if (d.sqrMagnitude > r * r) return;

            b.CaptureInto(mouth);
            PlayWobble();
            ClassroomAmbience.ShoeThump(mouth.position);
            BallCaptured?.Invoke(b, this);
        }

        void PlayWobble()
        {
            if (shoe == null) return;
            if (wobble != null) { StopCoroutine(wobble); shoe.localScale = shoeScale; }
            wobble = StartCoroutine(WobbleRoutine());
        }

        IEnumerator WobbleRoutine()
        {
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Mathf.Exp(-6f * t) * Mathf.Sin(t * 26f);
                shoe.localScale = new Vector3(shoeScale.x * (1f + 0.08f * k), shoeScale.y * (1f - 0.18f * k), shoeScale.z * (1f + 0.08f * k));
                yield return null;
            }
            shoe.localScale = shoeScale;
            wobble = null;
        }
    }
}
