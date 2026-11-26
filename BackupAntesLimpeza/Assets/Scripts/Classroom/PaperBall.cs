using System;
using UnityEngine;

namespace TacoTorto.Classroom
{
    public enum PaperBallType
    {
        CueBall,     // Bolinha de papel branca (tacada)
        TargetOne,   // Bolinha de papel pautada azul
        TargetTwo    // Bolinha de papel quadriculada/amarela
    }

    [RequireComponent(typeof(Rigidbody))]
    public class PaperBall : MonoBehaviour
    {
        [Header("Tipo de Bolinha")]
        public PaperBallType ballType;

        [Header("Física")]
        public float radius = 0.038f; // Bolinha de papel amassada
        public bool isPocketed { get; private set; }

        Rigidbody rb;
        Vector3 initialPosition;
        float lastCollisionSoundTime;

        public Rigidbody Rigidbody => rb;
        public bool IsMoving => rb != null && !isPocketed && rb.linearVelocity.sqrMagnitude > 0.0009f;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = 0.045f; // Leve como papel amassado
            rb.linearDamping = 0.65f; // Atrito de rolamento no feltro escolar
            rb.angularDamping = 0.55f;
            rb.maxAngularVelocity = 40f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            initialPosition = transform.position;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (isPocketed) return;

            // Evitar spam de som
            if (Time.time - lastCollisionSoundTime < 0.08f) return;

            float impactForce = collision.relativeVelocity.magnitude;
            if (impactForce > 0.15f)
            {
                lastCollisionSoundTime = Time.time;
                float vol = Mathf.Clamp01(impactForce / 3.0f);
                ClassroomAudioManager.Instance?.PlayPaperCollide(vol);
            }
        }

        public void PocketInShoe(Vector3 shoeCenter, Action onComplete)
        {
            if (isPocketed) return;
            isPocketed = true;

            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            ClassroomAudioManager.Instance?.PlayShoePocket();

            StartCoroutine(AnimatePocket(shoeCenter, onComplete));
        }

        System.Collections.IEnumerator AnimatePocket(Vector3 shoeCenter, Action onComplete)
        {
            Vector3 startPos = transform.position;
            Vector3 targetPos = shoeCenter + Vector3.down * 0.04f;
            Vector3 startScale = transform.localScale;

            float duration = 0.35f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.position = Vector3.Lerp(startPos, targetPos, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.02f);
                transform.localScale = Vector3.Lerp(startScale, startScale * 0.6f, t);
                yield return null;
            }

            gameObject.SetActive(false);
            onComplete?.Invoke();
        }

        public void RespawnCueBall(Vector3 spawnPos)
        {
            gameObject.SetActive(true);
            transform.position = spawnPos;
            transform.localScale = Vector3.one * (radius * 2f);
            isPocketed = false;
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        public void ResetToInitial()
        {
            gameObject.SetActive(true);
            transform.position = initialPosition;
            transform.localScale = Vector3.one * (radius * 2f);
            isPocketed = false;
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
