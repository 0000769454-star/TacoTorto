using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>Bolinha de papel: o "ball" do jogo. Física via Rigidbody + SphereCollider.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PaperBall : MonoBehaviour
    {
        public const float Radius = 0.055f;
        public const float MaxSpeed = 6.5f;

        public bool isCue;
        public string label = "Bolinha";

        public Rigidbody Body { get; private set; }
        public bool Pocketed { get; private set; }

        SphereCollider col;
        Vector3 baseScale;
        static int nextSerial;
        int serial;

        void Awake()
        {
            serial = nextSerial++;
            Body = GetComponent<Rigidbody>();
            col = GetComponent<SphereCollider>();
            baseScale = transform.localScale;
            Body.mass = 0.06f;
            Body.linearDamping = 1.0f;
            Body.angularDamping = 1.2f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.maxAngularVelocity = 60f;
            Body.maxDepenetrationVelocity = 3f;
        }

        public bool IsMoving => !Pocketed && Body.linearVelocity.sqrMagnitude > 0.0016f;

        void FixedUpdate()
        {
            if (Pocketed) return;
            Vector3 v = Body.linearVelocity;
            float sp = v.magnitude;
            if (sp > MaxSpeed) Body.linearVelocity = v * (MaxSpeed / sp);
            else if (sp < 0.035f && Body.angularVelocity.sqrMagnitude < 0.6f)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
        }

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v < 0.15f) return;
            // entre duas bolinhas só uma toca o som
            if (c.rigidbody != null)
            {
                var other = c.rigidbody.GetComponent<PaperBall>();
                if (other != null && other.serial < serial) return;
            }
            ClassroomAmbience.PaperHit(transform.position, Mathf.Clamp01(v / 3f));
        }

        /// <summary>Entra no tênis: encolhe até a boca do tênis e some.</summary>
        public void CaptureInto(Transform mouth)
        {
            if (Pocketed) return;
            Pocketed = true;
            StartCoroutine(CaptureRoutine(mouth));
        }

        IEnumerator CaptureRoutine(Transform mouth)
        {
            col.enabled = false;
            Body.interpolation = RigidbodyInterpolation.None;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Vector3 a = transform.position;
            Vector3 b = mouth.position + Vector3.down * 0.03f;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.28f)
            {
                float k = t * t * (3f - 2f * t);
                transform.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.05f;
                transform.localScale = baseScale * (1f - 0.75f * k);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        /// <summary>Saiu do mundo: some sem animação.</summary>
        public void MarkLost()
        {
            Pocketed = true;
            Body.linearVelocity = Vector3.zero;
            gameObject.SetActive(false);
        }

public void Respawn(Vector3 pos)
        {
            StopAllCoroutines();
            gameObject.SetActive(true);
            Pocketed = false;
            col.enabled = true;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.None;
            transform.localScale = baseScale;
            Quaternion rot = UnityEngine.Random.rotation;
            transform.SetPositionAndRotation(pos, rot);
            // O Rigidbody guardava a pose antiga (boca do tênis): sem isto a bolinha era
            // devolvida para lá e engolida de novo logo após o rearme.
            Body.position = pos;
            Body.rotation = rot;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            Body.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }
}
