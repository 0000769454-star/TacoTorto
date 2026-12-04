using UnityEngine;

namespace TacoTorto.Game
{
    public enum CameraMode { Player, Aim, Top }

    /// <summary>
    /// Controla a Main Camera. O jogo é SOMENTE em primeira pessoa:
    ///  - Player: câmera nos olhos do jogador (andando e na caminhada até a mesa), pose vinda do PlayerController.
    ///  - Aim: câmera nos olhos do jogador inclinado sobre a mesa, olhando a bola branca na direção da mira.
    /// A troca entre os dois usa uma transição suave (posição, rotação e FOV).
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class CameraDirector : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] float transitionTime = 0.9f;

        public static CameraDirector Instance { get; private set; }
        public CameraMode Mode { get; private set; } = CameraMode.Player;

        /// <summary>Visão de cima (tecla C): câmera sobre a mesa, só o taco aparece (sem corpo e mãos) e os lustres somem.</summary>
        public static bool TopViewWanted;
        [SerializeField] float topFov = 62f;
        Renderer[] bodyRenderers; bool[] bodyWasEnabled; bool bodyHidden;

        Vector3 fromPos; Quaternion fromRot; float fromFov;
        float blend = 1f;
        Vector3 aimBall; bool aimBallValid;
        Vector3 viewDir = Vector3.right; bool viewDirValid;

        // cinemática (poder Quarta Bola): a pose vem de fora e a volta ao normal usa a mesma transição suave
        bool cine; Vector3 cinePos; Quaternion cineRot = Quaternion.identity; float cineFov = 58f;
        float shakeT, shakeDur = 1f, shakeAmp;
        public bool Cinematic => cine;

        public void BeginCinematic() { if (cam == null) return; CaptureFrom(); cine = true; blend = 0f; cinePos = fromPos; cineRot = fromRot; cineFov = fromFov; }
        public void SetCinematicPose(Vector3 p, Quaternion r, float fov) { cinePos = p; cineRot = r; cineFov = fov; }
        public void EndCinematic() { if (!cine) return; CaptureFrom(); cine = false; blend = 0f; }
        /// <summary>Tremor de câmera (impacto): amplitude em metros, decai até zero.</summary>
        public void Shake(float amplitude, float seconds) { shakeAmp = amplitude; shakeDur = Mathf.Max(0.05f, seconds); shakeT = shakeDur; }

        void Awake()
        {
            Instance = this;
            if (cam == null) cam = Camera.main;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (cam != null) cam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.06f);
            CaptureFrom();
        }

        public void SetMode(CameraMode m)
        {
            if (cam == null) return;
            if (m == Mode && blend >= 1f) return;
            CaptureFrom();
            Mode = m;
            blend = 0f;
            if (m == CameraMode.Aim) viewDirValid = false;
        }

        void CaptureFrom()
        {
            if (cam == null) return;
            fromPos = cam.transform.position;
            fromRot = cam.transform.rotation;
            fromFov = cam.fieldOfView;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            var pc = PlayerController.Instance;
            if (pc == null) return; // sem jogador não há primeira pessoa para mostrar

            if (!cine)
            {
                CameraMode want = pc.State == PlayerState.Aim ? (TopViewWanted ? CameraMode.Top : CameraMode.Aim) : CameraMode.Player;
                if (want != Mode) SetMode(want);
            }

            Vector3 pos; Quaternion rot; float fov;
            if (cine) { pos = cinePos; rot = cineRot; fov = cineFov; }
            else if (Mode == CameraMode.Top) EvaluateTop(out pos, out rot, out fov);
            else if (Mode == CameraMode.Aim) EvaluateAim(out pos, out rot, out fov);
            else pc.GetViewPose(out pos, out rot, out fov);

            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + Time.unscaledDeltaTime / Mathf.Max(0.05f, transitionTime));
                float k = Mathf.SmoothStep(0f, 1f, blend);
                pos = Vector3.Lerp(fromPos, pos, k);
                rot = Quaternion.Slerp(fromRot, rot, k);
                fov = Mathf.Lerp(fromFov, fov, k);
            }
            if (shakeT > 0f)
            {
                shakeT -= Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(shakeT / shakeDur); k *= k;
                float t = Time.unscaledTime * 38f;
                pos += new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, Mathf.PerlinNoise(t, 5.1f) - 0.5f) * 2f * shakeAmp * k;
                rot *= Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(2.2f, t) - 0.5f) * 6f * shakeAmp * 40f * k);
            }
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
            UpdateBodyVisibility(pc, Mode == CameraMode.Top && blend >= 0.3f);
        }

        // Visão de cima: câmera fixa sobre o centro da mesa olhando para baixo (eixo longo da mesa na horizontal da tela).
        void EvaluateTop(out Vector3 pos, out Quaternion rot, out float fov)
        {
            fov = topFov;
            float tanV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float aspect = cam != null ? Mathf.Max(1f, cam.aspect) : 1.78f;
            float h = Mathf.Max((TableLayout.HalfX + 0.45f) / (tanV * aspect), (TableLayout.HalfZ + 0.4f) / tanV);
            pos = new Vector3(0f, TableLayout.FeltY + Mathf.Max(1.2f, h), 0f);
            rot = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        }

        // Esconde o corpo e as mãos do jogador (o taco continua visível). Restaura ao sair da visão de cima.
        void UpdateBodyVisibility(PlayerController pc, bool hide)
        {
            if (hide)
            {
                if (bodyRenderers == null)
                {
                    var shots = ShotController.Instance;
                    Transform cueTr = shots != null && shots.Cue != null ? shots.Cue.CueTransform : null;
                    var all = pc.GetComponentsInChildren<Renderer>(true);
                    var keep = new System.Collections.Generic.List<Renderer>();
                    foreach (var r in all) { if (r == null) continue; if (cueTr != null && r.transform.IsChildOf(cueTr)) continue; keep.Add(r); }
                    bodyRenderers = keep.ToArray(); bodyWasEnabled = new bool[bodyRenderers.Length];
                }
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    var r = bodyRenderers[i]; if (r == null) continue;
                    if (!bodyHidden) bodyWasEnabled[i] = r.enabled;
                    r.enabled = false;
                }
                bodyHidden = true;
            }
            else if (bodyHidden)
            {
                for (int i = 0; i < bodyRenderers.Length; i++) if (bodyRenderers[i] != null) bodyRenderers[i].enabled = bodyWasEnabled[i];
                bodyHidden = false;
            }
        }

        void OnDisable() { var pc = PlayerController.Instance; if (bodyHidden && pc != null) UpdateBodyVisibility(pc, false); }

        void EvaluateAim(out Vector3 pos, out Quaternion rot, out float fov)
        {
            var mm = MatchManager.Instance; var shots = ShotController.Instance;
            // a câmera acompanha a bola branca só enquanto se mira; depois da tacada ela fica onde a bola estava
            if (mm != null && mm.CueBall != null && (!aimBallValid || (shots != null && shots.Aiming)))
            { aimBall = mm.CueBall.Body.position; aimBallValid = true; }
            if (!aimBallValid) aimBall = new Vector3(0f, TableLayout.BallY, 0f);

            Vector3 dir = shots != null ? shots.AimDirection : viewDir;
            if (!viewDirValid) { viewDir = dir; viewDirValid = true; }
            else viewDir = Vector3.Slerp(viewDir, dir, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            AimPose(aimBall, viewDir, shots != null ? shots.Power01 : 0f, out pos, out rot, out fov);
        }

        /// <summary>
        /// Pose da câmera de mira em primeira pessoa: nos olhos do jogador inclinado sobre a mesa (atrás da bola branca,
        /// logo acima do taco), olhando a bola e a linha da tacada. O taco e as mãos aparecem na parte de baixo da tela e a
        /// mesa continua visível. Usada também pela cutscene de preparação.
        /// </summary>
        public static float HandsPitch = 0f; // era 7° para enquadrar as mãos; sem mãos, volta ao enquadramento original

        public static void AimPose(Vector3 ball, Vector3 dir, float power01, out Vector3 pos, out Quaternion rot, out float fov)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.right;
            dir.Normalize();

            var pc = PlayerController.Instance;
            Vector3 eye;
            if (pc != null && pc.Body != null) eye = pc.Body.EyePosition;
            else eye = ball - dir * 0.7f + Vector3.up * 0.35f;

            // conforto: nunca baixo demais (dentro da mesa) nem alto demais (perde a bola de vista)
            eye.y = Mathf.Clamp(eye.y, TableLayout.FeltY + 0.26f, TableLayout.FeltY + 0.62f);
            pos = eye - dir * (power01 * 0.04f);

            Vector3 look = ball + dir * 0.50f; look.y = ball.y - 0.01f;
            // leve inclinação extra para baixo: traz a mão da ponte e o taco para dentro do quadro (mãos visíveis em 1ª pessoa)
            rot = Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(HandsPitch, 0f, 0f);
            fov = 58f;
        }

        /// <summary>
        /// Até onde a câmera pode ir de 'origin' na direção 'dir' (até maxDist) sem entrar em parede, mesa ou outro objeto sólido.
        /// Ignora o próprio jogador, bolas e gatilhos.
        /// </summary>
        public static float ClipDistance(Vector3 origin, Vector3 dir, float maxDist, float radius, Transform ignoreRoot)
        {
            float best = maxDist;
            var hits = Physics.SphereCastAll(origin, radius, dir, maxDist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.distance <= 0.0001f) continue; // já começa dentro (ex.: o próprio pivô): não conta
                if (ignoreRoot != null && h.collider.transform.IsChildOf(ignoreRoot)) continue;
                if (h.collider.GetComponentInParent<BallController>() != null) continue;
                if (h.distance < best) best = h.distance;
            }
            return best;
        }
    }
}
