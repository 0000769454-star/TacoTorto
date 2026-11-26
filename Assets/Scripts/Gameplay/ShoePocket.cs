using System;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Tênis escolar que funciona como caçapa. O trigger fica na boca do tênis;
    /// quando o centro da bolinha entra no raio de captura ela é engolida.
    /// </summary>
    public class ShoePocket : MonoBehaviour
    {
        public Transform mouth;
        public float captureRadius = 0.12f;
        public int index;

        public static event Action<PaperBall, ShoePocket> BallCaptured;

        void OnTriggerStay(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;
            PaperBall b = rb.GetComponent<PaperBall>();
            if (b == null || b.Pocketed) return;

            Vector3 d = b.transform.position - mouth.position;
            d.y = 0f;
            if (d.sqrMagnitude > captureRadius * captureRadius) return;

            b.CaptureInto(mouth);
            ClassroomAmbience.ShoeThump(mouth.position);
            BallCaptured?.Invoke(b, this);
        }
    }
}
