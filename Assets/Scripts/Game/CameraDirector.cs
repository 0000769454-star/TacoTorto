using UnityEngine;
using UnityEngine.InputSystem;

namespace TacoTorto.Game
{
    public enum CameraMode { Cinematic, Aim, Overview, Player, Orbit }

    /// <summary>
    /// Controla a Main Camera. Cinematic: câmera lateral baixa que acompanha a ação e muda de
    /// lado a cada tacada. Aim: primeira pessoa atrás da branca, alinhada à mira. A troca entre
    /// os modos usa uma transição suave (posição, rotação e FOV).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraDirector : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] float transitionTime = 1.0f;

        public static CameraDirector Instance { get; private set; }
        public CameraMode Mode { get; private set; } = CameraMode.Cinematic;
        /// <summary>Câmera elevada ao redor da mesa (tecla C): mouse gira, roda do mouse ajusta a distância.</summary>
        public bool OrbitActive => orbitOn;
        bool orbitOn;
        float oYaw, oPitch = 50f, oDist = 3.4f, tYaw, tPitch = 50f, tDist = 3.4f;

        Vector3 fromPos; Quaternion fromRot; float fromFov;
        float blend = 1f;
        int side = 1;
        MatchManager mm;
        ShotController shots;
        Vector3 smoothLook = new Vector3(0f, 0.85f, 0f);
        Vector3 smoothVel;

        static readonly Vector3 Center = new Vector3(0f, 0.85f, 0f);

        void Awake()
        {
            Instance = this;
            if (cam == null) cam = Camera.main;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            mm = MatchManager.Instance;
            shots = ShotController.Instance;
            var tm = TurnManager.Instance;
            if (tm != null)
            {
                tm.TurnStarted += OnTurnStarted;
                tm.ShotTaken += OnShotTaken;
                tm.MatchWon += _ => SetMode(CameraMode.Overview);
            }
            CaptureFrom();
            SetMode(CameraMode.Cinematic);
        }

void Update()
        {
            var pc = PlayerController.Instance; var kb = Keyboard.current; var ms = Mouse.current;
            if (pc == null || kb == null) return;
            if (pc.State != PlayerState.Roam || pc.UiOpen || Time.timeScale == 0f) { orbitOn = false; return; }
            if (kb.cKey.wasPressedThisFrame)
            {
                orbitOn = !orbitOn;
                if (orbitOn) { tYaw = oYaw = pc.transform.eulerAngles.y; tPitch = oPitch = 50f; tDist = oDist = 3.4f; }
            }
            if (orbitOn && ms != null)
            {
                Vector2 d = ms.delta.ReadValue();
                tYaw += d.x * 0.14f;
                tPitch = Mathf.Clamp(tPitch - d.y * 0.14f, 14f, 82f);
                float sc = ms.scroll.ReadValue().y;
                if (Mathf.Abs(sc) > 0.01f) tDist = Mathf.Clamp(tDist - Mathf.Sign(sc) * 0.35f, 1.8f, 5.2f);
            }
            float k = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            oYaw = Mathf.LerpAngle(oYaw, tYaw, k); oPitch = Mathf.Lerp(oPitch, tPitch, k); oDist = Mathf.Lerp(oDist, tDist, k);
        }

        void EvaluateOrbit(out Vector3 pos, out Quaternion rot, out float fov)
        {
            Quaternion q = Quaternion.Euler(oPitch, oYaw, 0f);
            Vector3 p = Center + q * Vector3.back * oDist;
            p.x = Mathf.Clamp(p.x, -5.0f, 4.6f); p.z = Mathf.Clamp(p.z, -4.8f, 3.2f); p.y = Mathf.Clamp(p.y, 0.7f, 3.0f);
            pos = p;
            rot = Quaternion.LookRotation(Center - p, Vector3.up);
            fov = 52f;
        }

        void OnTurnStarted(int player)
        {
            if (PlayerController.Instance != null) return; // o jogador controla a própria câmera
            SetMode(TurnManager.Instance.IsCpuTurn ? CameraMode.Cinematic : CameraMode.Aim);
        }

void OnShotTaken()
        {
            if (PlayerController.Instance != null) return;
            side = -side;
            SetMode(CameraMode.Cinematic);
        }

        public void SetMode(CameraMode m)
        {
            if (cam == null) return;
            if (m == Mode && blend >= 1f) return;
            CaptureFrom();
            Mode = m;
            blend = 0f;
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
            var tm = TurnManager.Instance;
            bool over = tm != null && tm.Phase == TurnPhase.MatchOver;
            if (pc != null)
            {
                CameraMode want = over ? CameraMode.Overview : (pc.State == PlayerState.Aim ? CameraMode.Aim : (orbitOn && pc.State == PlayerState.Roam ? CameraMode.Orbit : CameraMode.Player));
                if (want != Mode) SetMode(want);
            }

            Vector3 pos; Quaternion rot; float fov;
            Evaluate(out pos, out rot, out fov);

            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + Time.unscaledDeltaTime / transitionTime);
                float k = Mathf.SmoothStep(0f, 1f, blend);
                pos = Vector3.Lerp(fromPos, pos, k);
                rot = Quaternion.Slerp(fromRot, rot, k);
                fov = Mathf.Lerp(fromFov, fov, k);
            }
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
        }

void Evaluate(out Vector3 pos, out Quaternion rot, out float fov)
        {
            switch (Mode)
            {
                case CameraMode.Player:
                    if (PlayerController.Instance != null) PlayerController.Instance.GetViewPose(out pos, out rot, out fov);
                    else { EvaluateCinematic(out pos, out rot, out fov); }
                    break;
                case CameraMode.Aim:
                    EvaluateAim(out pos, out rot, out fov);
                    break;
                case CameraMode.Orbit:
                    EvaluateOrbit(out pos, out rot, out fov);
                    break;
                case CameraMode.Overview:
                    pos = new Vector3(0f, 2.05f, -1.9f);
                    rot = Quaternion.LookRotation(Center - pos, Vector3.up);
                    fov = 40f;
                    break;
                default:
                    EvaluateCinematic(out pos, out rot, out fov);
                    break;
            }
        }

void EvaluateAim(out Vector3 pos, out Quaternion rot, out float fov)
        {
            Vector3 ball = mm != null && mm.CueBall != null ? mm.CueBall.Body.position : Center;
            Vector3 dir = shots != null ? shots.AimDirection : Vector3.right;
            AimPose(ball, dir, shots != null ? shots.Power01 : 0f, out pos, out rot, out fov);
        }

        /// <summary>Pose da câmera de mira (primeira pessoa atrás da branca). Usada também pela cutscene.</summary>
        public static void AimPose(Vector3 ball, Vector3 dir, float power01, out Vector3 pos, out Quaternion rot, out float fov)
        {
            dir.y = 0f; dir.Normalize();
            float back = 0.62f + power01 * 0.06f;
            pos = ball - dir * back + Vector3.up * 0.33f;
            Vector3 look = ball + dir * 0.9f; look.y = ball.y - 0.03f;
            rot = Quaternion.LookRotation(look - pos, Vector3.up);
            fov = 52f;
        }

        void EvaluateCinematic(out Vector3 pos, out Quaternion rot, out float fov)
        {
            float t = Time.time;
            // câmera lateral baixa: alterna o lado da mesa a cada tacada, com leve deriva lenta
            float sway = Mathf.Sin(t * 0.18f) * 0.35f;
            pos = new Vector3(sway - 0.2f * side, 1.42f, -side * 2.35f);
            if (side > 0) pos.z = -2.35f; else pos.z = 2.35f;

            Vector3 focus = Center;
            if (mm != null)
            {
                Vector3 sum = Vector3.zero; int n = 0;
                if (mm.CueBall != null && mm.CueBall.IsMoving) { sum += mm.CueBall.Body.position; n++; }
                foreach (var b in mm.ColoredBalls) if (b != null && b.IsMoving) { sum += b.Body.position; n++; }
                if (n > 0) focus = Vector3.Lerp(Center, sum / n, 0.55f);
            }
            smoothLook = Vector3.SmoothDamp(smoothLook, focus, ref smoothVel, 0.35f);
            rot = Quaternion.LookRotation(smoothLook - pos, Vector3.up);
            fov = 38f;
        }
    }
}
