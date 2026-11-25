using System.Collections;
using UnityEngine;

namespace TacoTorto.Classroom
{
    /// <summary>
    /// Personagem Menino Maluquinho com a tradicional panela na cabeça.
    /// Animações procedurais e expressivas de mira, comemoração e frustração.
    /// </summary>
    public class MaluquinhoCharacter : MonoBehaviour
    {
        [Header("Partes do Corpo para Animação")]
        public Transform panela;       // Panela de metal na cabeça
        public Transform head;         // Cabeça
        public Transform rightArm;     // Braço da tacada
        public Transform leftArm;      // Braço de apoio
        public Transform bodyRoot;     // Raiz do corpo para saltos

        Vector3 initialRootPos;
        Quaternion initialHeadRot;
        Quaternion initialPanelaRot;
        Vector3 initialPanelaPos;

        enum AnimState { Idle, Aiming, Celebrate, Frustrated }
        AnimState currentState = AnimState.Aiming;

        void Awake()
        {
            if (bodyRoot != null) initialRootPos = bodyRoot.localPosition;
            if (head != null) initialHeadRot = head.localRotation;
            if (panela != null)
            {
                initialPanelaRot = panela.localRotation;
                initialPanelaPos = panela.localPosition;
            }
        }

        void Update()
        {
            float t = Time.time;

            if (currentState == AnimState.Aiming)
            {
                // Respiração focada e leve balanço do corpo na ponta dos pés
                if (bodyRoot != null)
                {
                    bodyRoot.localPosition = initialRootPos + new Vector3(0, Mathf.Sin(t * 3f) * 0.008f, 0);
                }
                // Olhar compenetrado na bolinha
                if (head != null)
                {
                    head.localRotation = initialHeadRot * Quaternion.Euler(6f + Mathf.Sin(t * 2f) * 1.5f, -8f, 0);
                }
                // Panela balança sutilmente
                if (panela != null)
                {
                    panela.localRotation = initialPanelaRot * Quaternion.Euler(0, 0, Mathf.Sin(t * 4f) * 3f);
                }
            }
            else if (currentState == AnimState.Idle)
            {
                if (bodyRoot != null)
                {
                    bodyRoot.localPosition = initialRootPos + new Vector3(0, Mathf.Sin(t * 1.8f) * 0.012f, 0);
                }
            }
        }

        public void PlayAimIdle()
        {
            StopAllCoroutines();
            currentState = AnimState.Aiming;
            ResetPoses();
        }

        public void PlayShoot()
        {
            StopAllCoroutines();
            StartCoroutine(ShootReaction());
        }

        public void PlayCelebrate()
        {
            StopAllCoroutines();
            currentState = AnimState.Celebrate;
            StartCoroutine(CelebrateJumps(false));
        }

        public void PlayVictory()
        {
            StopAllCoroutines();
            currentState = AnimState.Celebrate;
            StartCoroutine(CelebrateJumps(true));
        }

        public void PlayFrustration()
        {
            StopAllCoroutines();
            currentState = AnimState.Frustrated;
            StartCoroutine(FrustrationPose());
        }

        IEnumerator ShootReaction()
        {
            // Movimento dinâmico de impulso com o braço
            float elapsed = 0f;
            while (elapsed < 0.25f)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / 0.25f;
                if (bodyRoot != null) bodyRoot.localPosition = initialRootPos + Vector3.forward * (Mathf.Sin(progress * Mathf.PI) * 0.04f);
                yield return null;
            }
            currentState = AnimState.Idle;
        }

        IEnumerator CelebrateJumps(bool isVictory)
        {
            int jumps = isVictory ? 5 : 3;
            for (int j = 0; j < jumps; j++)
            {
                float elapsed = 0f;
                float jumpTime = 0.38f;
                while (elapsed < jumpTime)
                {
                    elapsed += Time.deltaTime;
                    float progress = elapsed / jumpTime;
                    float yOffset = Mathf.Sin(progress * Mathf.PI) * 0.16f;

                    if (bodyRoot != null) bodyRoot.localPosition = initialRootPos + new Vector3(0, yOffset, 0);
                    // A panela levanta voo e roda engraçado!
                    if (panela != null)
                    {
                        panela.localPosition = initialPanelaPos + new Vector3(0, yOffset * 0.6f, 0);
                        panela.localRotation = initialPanelaRot * Quaternion.Euler(0, Mathf.Sin(progress * Mathf.PI * 2f) * 20f, yOffset * 40f);
                    }
                    // Braços para o alto
                    if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-140f, 0, 20f);
                    if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-140f, 0, -20f);

                    yield return null;
                }
            }
            ResetPoses();
            currentState = AnimState.Aiming;
        }

        IEnumerator FrustrationPose()
        {
            float elapsed = 0f;
            float duration = 1.4f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                // Encolhe os ombros e cabeça murcha
                if (head != null) head.localRotation = initialHeadRot * Quaternion.Euler(18f, Mathf.Sin(elapsed * 6f) * 10f, 0);
                // Panela cai um pouquinho de lado
                if (panela != null) panela.localRotation = initialPanelaRot * Quaternion.Euler(12f, 0, 15f);

                yield return null;
            }
            ResetPoses();
            currentState = AnimState.Aiming;
        }

        void ResetPoses()
        {
            if (bodyRoot != null) bodyRoot.localPosition = initialRootPos;
            if (head != null) head.localRotation = initialHeadRot;
            if (panela != null)
            {
                panela.localRotation = initialPanelaRot;
                panela.localPosition = initialPanelaPos;
            }
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(30f, -20f, 0);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(20f, 15f, 0);
        }
    }
}
