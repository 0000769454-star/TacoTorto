using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Camera de jogo: segue a mira atras da bola branca (Aim) ou mostra a mesa
    /// de cima (Overview). A tecla C alterna manualmente a camera elevada.
    /// </summary>
    public class GameCameraRig : MonoBehaviour
    {
        public enum Mode { Aim, Overview }

        public Mode mode = Mode.Aim;
        public CueController cue;
        public Transform felt;

        [Header("Camera de mira")]
        public float aimBack = 0.95f;
        public float aimHeight = 0.5f;
        public float aimLookAhead = 0.8f;

        [Header("Camera elevada")]
        public float overviewHeight = 2.1f;
        public float overviewBack = 0.6f;

        [Header("Suavizacao")]
        public float smooth = 5f;

        bool manualOverview;

        [Header("Camera de exploracao (3a pessoa)")]
        [Tooltip("Definido pelo PlayerWalker enquanto o jogador anda. Null = desligado.")]
        public Transform walkTarget;
        [HideInInspector] public float walkYaw;
        [HideInInspector] public float walkPitch = 14f;
        public float walkDistance = 3.0f;
        public float walkHeight = 1.9f;
        public float walkLookHeight = 1.15f;
        public float walkCollisionRadius = 0.25f;
        [Tooltip("Suavizacao da posicao da camera.")]
        public float walkSmooth = 7f;
        [Tooltip("Suavizacao da rotacao (alto = camera responde rapido ao mouse).")]
        public float walkLookSmooth = 30f;

        /// <summary>Verdadeiro quando a camera esta na visao elevada (modo Overview, tecla C ou sem bola).</summary>
        public bool IsOverview => mode == Mode.Overview || manualOverview || cue == null || cue.Target == null;
        /// <summary>Verdadeiro quando a camera de exploracao esta ativa.</summary>
        public bool IsExploring => walkTarget != null;


        public void SetMode(Mode m)
        {
            mode = m;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame) manualOverview = !manualOverview;
        }

        public void Snap()
        {
            ComputeTarget(out Vector3 pos, out Quaternion rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        void LateUpdate()
        {
            ComputeTarget(out Vector3 pos, out Quaternion rot);
            float s = walkTarget != null ? walkSmooth : smooth;
            float sr = walkTarget != null ? walkLookSmooth : smooth;
            float k = 1f - Mathf.Exp(-s * Time.deltaTime);
            float kr = 1f - Mathf.Exp(-sr * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, pos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, kr);
        }

        void ComputeTarget(out Vector3 pos, out Quaternion rot)
        {
            Vector3 look;

            if (walkTarget != null)
            {
                // Exploracao: 3a pessoa orbitando o jogador (yaw + pitch controlados pelo mouse),
                // sem atravessar paredes/arvores.
                Quaternion orbit = Quaternion.Euler(walkPitch, walkYaw, 0f);
                Vector3 pivot = walkTarget.position + Vector3.up * walkLookHeight;
                Vector3 desired = pivot - orbit * Vector3.forward * walkDistance;
                Vector3 toCam = desired - pivot;
                float dist = toCam.magnitude;
                pos = desired;
                if (dist > 0.01f)
                {
                    var hits = Physics.SphereCastAll(pivot, walkCollisionRadius, toCam / dist, dist, ~0, QueryTriggerInteraction.Ignore);
                    float best = dist;
                    for (int i = 0; i < hits.Length; i++)
                    {
                        var h = hits[i];
                        if (h.collider.transform.IsChildOf(walkTarget) || h.collider.attachedRigidbody != null) continue;
                        if (h.distance < best) best = Mathf.Max(0.3f, h.distance);
                    }
                    pos = pivot + toCam / dist * best;
                }
                rot = orbit;
                return;
            }

            bool overview = IsOverview;

            if (!overview)
            {
                Vector3 d = cue.Dir;
                Vector3 bp = cue.Target.Position;
                pos = bp - d * aimBack + Vector3.up * aimHeight;
                look = bp + d * aimLookAhead;
            }
            else
            {
                Vector3 c = felt != null ? felt.position : Vector3.zero;
                pos = c + new Vector3(0f, overviewHeight, -overviewBack);
                look = c;
            }

            Vector3 fwd = look - pos;
            rot = fwd.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(fwd, Vector3.up) : Quaternion.identity;
        }
    }
}
