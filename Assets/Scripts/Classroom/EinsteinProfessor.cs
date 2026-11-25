using System.Collections;
using UnityEngine;

namespace TacoTorto.Classroom
{
    /// <summary>
    /// Personagem Albert Einstein como professor de sala de aula.
    /// Posicionado junto ao quadro-negro, segurando uma régua de madeira.
    /// Reage expressivamente com aprovação, surpresa e reprovação.
    /// </summary>
    public class EinsteinProfessor : MonoBehaviour
    {
        [Header("Partes do Corpo")]
        public Transform head;          // Cabeça com cabeleira e bigode
        public Transform rulerHand;     // Mão segurando a grande régua de madeira
        public Transform leftArm;
        public Transform bodyRoot;

        Vector3 initialRootPos;
        Quaternion initialHeadRot;
        Quaternion initialRulerRot;

        enum EinsteinState { Idle, Observing, Approving, Disapproving }
        EinsteinState currentState = EinsteinState.Idle;

        void Awake()
        {
            if (bodyRoot != null) initialRootPos = bodyRoot.localPosition;
            if (head != null) initialHeadRot = head.localRotation;
            if (rulerHand != null) initialRulerRot = rulerHand.localRotation;
        }

        void Update()
        {
            float t = Time.time;

            if (currentState == EinsteinState.Idle)
            {
                // Respiração suave de professor ponderando teoremas
                if (bodyRoot != null)
                {
                    bodyRoot.localPosition = initialRootPos + new Vector3(0, Mathf.Sin(t * 1.5f) * 0.006f, 0);
                }
                if (head != null)
                {
                    head.localRotation = initialHeadRot * Quaternion.Euler(Mathf.Sin(t * 1.2f) * 3f, Mathf.Cos(t * 0.8f) * 6f, 0);
                }
            }
            else if (currentState == EinsteinState.Observing)
            {
                // Inclinado para frente, acompanhando a mesa
                if (head != null)
                {
                    head.localRotation = initialHeadRot * Quaternion.Euler(14f, -15f + Mathf.Sin(t * 3f) * 4f, 0);
                }
                if (rulerHand != null)
                {
                    rulerHand.localRotation = initialRulerRot * Quaternion.Euler(15f, 0, 0);
                }
            }
        }

        public void PlayNeutralIdle()
        {
            StopAllCoroutines();
            currentState = EinsteinState.Idle;
            ResetPoses();
        }

        public void PlayObserving()
        {
            StopAllCoroutines();
            currentState = EinsteinState.Observing;
        }

        public void PlayApproval(string text)
        {
            StopAllCoroutines();
            currentState = EinsteinState.Approving;
            StartCoroutine(ApprovalRoutine(text));
        }

        public void PlayDisapproval(string text)
        {
            StopAllCoroutines();
            currentState = EinsteinState.Disapproving;
            StartCoroutine(DisapprovalRoutine(text));
        }

        IEnumerator ApprovalRoutine(string text)
        {
            ClassroomGameManager.Instance?.classroomUI?.ShowDialogue("Prof. Einstein: \"" + text + "\"", 3f);

            float elapsed = 0f;
            float duration = 2.0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                // Assente a cabeça vigorosamente com entusiasmo ("Ja, wunderbar!")
                if (head != null)
                {
                    head.localRotation = initialHeadRot * Quaternion.Euler(-15f + Mathf.Sin(elapsed * 10f) * 12f, -12f, 0);
                }
                // Levanta a régua em nota 10
                if (rulerHand != null)
                {
                    rulerHand.localRotation = initialRulerRot * Quaternion.Euler(-75f, 0, 15f + Mathf.Sin(elapsed * 8f) * 10f);
                }

                yield return null;
            }

            ResetPoses();
            currentState = EinsteinState.Idle;
        }

        IEnumerator DisapprovalRoutine(string text)
        {
            ClassroomGameManager.Instance?.classroomUI?.ShowDialogue("Prof. Einstein: \"" + text + "\"", 2.6f);

            float elapsed = 0f;
            float duration = 1.8f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                // Balança a cabeça negativamente de um lado pro outro ("Nein, nein!")
                if (head != null)
                {
                    head.localRotation = initialHeadRot * Quaternion.Euler(8f, -12f + Mathf.Sin(elapsed * 9f) * 18f, 0);
                }
                // Abaixa a régua em sinal de reprovação
                if (rulerHand != null)
                {
                    rulerHand.localRotation = initialRulerRot * Quaternion.Euler(20f, 0, Mathf.Sin(elapsed * 6f) * 8f);
                }

                yield return null;
            }

            ResetPoses();
            currentState = EinsteinState.Idle;
        }

        void ResetPoses()
        {
            if (bodyRoot != null) bodyRoot.localPosition = initialRootPos;
            if (head != null) head.localRotation = initialHeadRot;
            if (rulerHand != null) rulerHand.localRotation = initialRulerRot;
        }
    }
}
