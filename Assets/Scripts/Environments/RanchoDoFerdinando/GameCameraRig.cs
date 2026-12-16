using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Camera de jogo. Por padrao (fixedTableCamera) fica FIXA, centralizada na mesa,
    /// sem seguir a bola nem a direcao do taco. Desmarque fixedTableCamera para voltar
    /// ao comportamento antigo (mira atras da bola branca, tecla C alterna a visao elevada).
    /// </summary>
    public class GameCameraRig : MonoBehaviour
    {
        public enum Mode { Aim, Overview }

        public Mode mode = Mode.Aim;
        public CueController cue;
        public Transform felt;

        [Header("Camera fixa")]
        [Tooltip("Mantem a camera parada e centralizada na mesa (ignora mira e tecla C).")]
        public bool fixedTableCamera = true;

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

        [Header("Camera de exploracao (1a pessoa)")]
        [Tooltip("Definido pelo PlayerWalker: verdadeiro = camera nos olhos do jogador.")]
        public bool walkFirstPerson;
        [Tooltip("Altura dos olhos acima dos pes do jogador.")]
        public float eyeHeight = 1.62f;
        [Tooltip("Quanto a camera avanca na direcao do olhar (evita ver por dentro da cabeca).")]
        public float eyeForward = 0.1f;

        float walkEnterTime = -10f;
        bool prevWalking, prevFirstPerson;

        /// <summary>Verdadeiro quando a camera esta na visao elevada (camera fixa, modo Overview, tecla C ou sem bola).</summary>
        public bool IsOverview => fixedTableCamera || mode == Mode.Overview || manualOverview || cue == null || cue.Target == null;
        /// <summary>Verdadeiro quando a camera de exploracao esta ativa.</summary>
        public bool IsExploring => walkTarget != null;


        public void SetMode(Mode m)
        {
            mode = m;
        }

        void Update()
        {
            if (fixedTableCamera) return;
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame) manualOverview = !manualOverview;
        }

        public void Snap()
        {
            ComputeTarget(out Vector3 pos, out Quaternion rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        void Start()
        {
            // Camera fixa: ja nasce centralizada na mesa, sem deslizar de outra posicao.
            if (fixedTableCamera && walkTarget == null) Snap();
        }

        void LateUpdate()
        {
            ComputeTarget(out Vector3 pos, out Quaternion rot);

            // Marca o inicio de uma transicao (entrou em exploracao ou trocou 1a/3a pessoa).
            bool walkingNow = walkTarget != null;
            if ((walkingNow && !prevWalking) || walkFirstPerson != prevFirstPerson) walkEnterTime = Time.time;
            prevWalking = walkingNow;
            prevFirstPerson = walkFirstPerson;

            // Camera fixa na mesa: posicao e rotacao exatas, sem deriva.
            if (fixedTableCamera && walkTarget == null)
            {
                transform.SetPositionAndRotation(pos, rot);
                return;
            }

            // 1a pessoa: depois de uma transicao curta, a camera cola nos olhos, sem atraso.
            if (walkingNow && walkFirstPerson && Time.time - walkEnterTime > 0.4f)
            {
                transform.SetPositionAndRotation(pos, rot);
                return;
            }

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

                // 1a pessoa: camera nos olhos, olhando na direcao do mouse (sem orbita nem colisao).
                if (walkFirstPerson)
                {
                    pos = walkTarget.position + Vector3.up * eyeHeight + Quaternion.Euler(0f, walkYaw, 0f) * Vector3.forward * eyeForward;
                    rot = orbit;
                    return;
                }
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
