using UnityEngine;
using UnityEngine.InputSystem;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Câmera da partida. Terceira pessoa atrás do jogador (mouse orbita; ao mirar, segue a direção da mira)
    /// e câmera superior sobre a mesa (tecla C). A troca é uma mistura suave e não interrompe a partida.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class GameCameraRig : MonoBehaviour
    {
        public enum Mode { Third, Top }
        public Mode mode = Mode.Third;
        public float Yaw => yaw;

        Camera cam;
        // distâncias da 3ª pessoa: 20% mais perto que as originais (3,4 m livre e 2,5 m mirando)
        const float ThirdDist = 2.72f, AimDist = 2.0f;
        float yaw, pitch = 20f, curDist = ThirdDist, blend, blendVel;
        Vector3 smPivot;
        bool init;
        const float ThirdFov = 60f, TopFov = 50f;
        static readonly int EnvMask = (1 << 0) | (1 << BoardTable.LayerFurniture) | (1 << BoardTable.LayerTable);

        readonly System.Collections.Generic.List<Renderer> ceilingRenderers = new System.Collections.Generic.List<Renderer>();
        float ceilingTop = 3.3f;
        float ceilingBottom = 3.2f;          // face de baixo do teto
        const float CeilingMargin = 0.3f;    // folga: a câmera de 3ª pessoa nunca passa daqui
        bool ceilingHidden;
        readonly System.Collections.Generic.List<Renderer> lampRenderers = new System.Collections.Generic.List<Renderer>();

        void Awake()
        {
            cam = GetComponent<Camera>();
            CollectCeiling();
            var luzes = GameObject.Find("Luzes");
            if (luzes != null)
                foreach (var r in luzes.GetComponentsInChildren<Renderer>(true)) lampRenderers.Add(r);
        }

        void LateUpdate()
        {
            var m = MatchController.Instance;
            if (m == null || m.paused || m.board == null) return;
            var actor = m.ControlledActor;
            if (actor == null) return;

            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var ms = Mouse.current;

            if (kb != null && kb.cKey.wasPressedThisFrame && m.phase != MatchPhase.GameOver)
                ToggleView();

            Vector3 pivotTarget = actor.transform.position + Vector3.up * (actor.Height * 0.8f);
            if (!init)
            {
                Vector3 toTable = m.board.Center - actor.transform.position; toTable.y = 0f;
                yaw = Mathf.Atan2(toTable.x, toTable.z) * Mathf.Rad2Deg;
                smPivot = pivotTarget;
                init = true;
            }
            smPivot = Vector3.Lerp(smPivot, pivotTarget, 1f - Mathf.Exp(-12f * dt));

            bool aiming = m.phase == MatchPhase.Aiming && m.IsHumanTurn;
            float wantDist = ThirdDist;
            if (aiming)
            {
                float ay = Mathf.Atan2(m.cue.AimDir.x, m.cue.AimDir.z) * Mathf.Rad2Deg;
                yaw = Mathf.LerpAngle(yaw, ay, 1f - Mathf.Exp(-9f * dt));
                pitch = Mathf.Lerp(pitch, 24f, 1f - Mathf.Exp(-6f * dt));
                wantDist = AimDist;
            }
            else if (mode == Mode.Third && ms != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 d = ms.delta.ReadValue();
                yaw += d.x * 0.12f;
                pitch = Mathf.Clamp(pitch - d.y * 0.1f, 6f, 55f);
            }
            curDist = Mathf.Lerp(curDist, wantDist, 1f - Mathf.Exp(-5f * dt));

            // posição de 3ª pessoa, com colisão simples contra paredes/mobília
            Quaternion rotThird = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backDir = -(rotThird * Vector3.forward);
            Vector3 posThird = smPivot + backDir * curDist;
            if (Physics.SphereCast(smPivot, 0.18f, backDir, out RaycastHit hit, curDist, EnvMask, QueryTriggerInteraction.Ignore))
                posThird = smPivot + backDir * Mathf.Max(0.6f, hit.distance - 0.1f);

            // limite: a câmera não pode subir até o teto; encurta o recuo para manter o enquadramento
            float maxY = ceilingBottom - CeilingMargin;
            if (posThird.y > maxY)
            {
                float k = backDir.y > 0.01f ? Mathf.Max(0.6f, (maxY - smPivot.y) / backDir.y) : 0.6f;
                posThird = smPivot + backDir * Mathf.Min(k, (posThird - smPivot).magnitude);
                posThird.y = Mathf.Min(posThird.y, maxY);
            }

            // posição superior: bem em cima da mesa, olhando reto para baixo, enquadrando o quadro inteiro + tênis
            float halfW = m.board.halfX + m.board.frameWidth + 0.45f;
            float halfD = m.board.halfZ + m.board.frameWidth + 0.45f;
            float tanV = Mathf.Tan(TopFov * 0.5f * Mathf.Deg2Rad);
            float height = Mathf.Max(halfD, halfW / Mathf.Max(cam.aspect, 0.5f)) / tanV;
            Vector3 posTop = new Vector3(m.board.Center.x, Mathf.Max(m.board.surfaceY + height, ceilingTop + 0.15f), m.board.Center.z);   // nunca dentro da laje do teto
            Quaternion rotTop = Quaternion.Euler(90f, 0f, 0f);

            blend = Mathf.SmoothDamp(blend, mode == Mode.Top ? 1f : 0f, ref blendVel, 0.45f, Mathf.Infinity, dt);
            float e = blend * blend * (3f - 2f * blend);
            transform.position = Vector3.Lerp(posThird, posTop, e);
            transform.rotation = Quaternion.Slerp(rotThird, rotTop, e);
            cam.fieldOfView = Mathf.Lerp(ThirdFov, TopFov, e);
            // na visão superior o teto some: só projeta sombra (a iluminação da sala continua igual); ao voltar, reaparece
            SetCeilingHidden(mode == Mode.Top || e > 0.12f);   // na visão superior o teto some (só projeta sombra)
            foreach (var lr in lampRenderers) if (lr != null) lr.enabled = e <= 0.35f;
        }
    

/// <summary>Escolhe a visão direto (usado pela partida: câmera de cima a cada turno de tacada).</summary>
        public void SetMode(Mode m) { mode = m; }

/// <summary>Tecla C: alterna entre terceira pessoa e visão superior (a mesma chamada serve para ir e voltar).</summary>
        public void ToggleView()
        {
            mode = mode == Mode.Third ? Mode.Top : Mode.Third;
        }

/// <summary>Vira a câmera de terceira pessoa do jogador atual na direção de um ponto (ex.: mesa dos lápis).</summary>
        public void LookToward(Vector3 from, Vector3 target)
        {
            Vector3 d = target - from; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = 22f;
            if (!init) { smPivot = from + Vector3.up * 1.2f; init = true; }
        }



void CollectCeiling()
        {
            ceilingRenderers.Clear();
            ceilingTop = 3.3f;
            float bottom = float.MaxValue;
            // todo renderer do objeto "Teto" (e filhos), mesmo que haja mais de um
            foreach (var tr in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr.name != "Teto") continue;
                foreach (var r in tr.GetComponentsInChildren<Renderer>(true))
                    if (!ceilingRenderers.Contains(r)) { ceilingRenderers.Add(r); ceilingTop = Mathf.Max(ceilingTop, r.bounds.max.y); bottom = Mathf.Min(bottom, r.bounds.min.y); }
            }
            if (bottom < float.MaxValue) ceilingBottom = bottom;
        }

        void SetCeilingHidden(bool hide)
        {
            if (ceilingRenderers.Count > 0 && ceilingRenderers[0] == null) CollectCeiling();
            if (hide == ceilingHidden) return;
            ceilingHidden = hide;
            var mode2 = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var r in ceilingRenderers) if (r != null) r.shadowCastingMode = mode2;
        }

        void OnDisable() { SetCeilingHidden(false); }
}
}
