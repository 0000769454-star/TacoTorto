using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TacoTorto.Core;

namespace TacoTorto.Game
{
    public enum PlayerState { Roam, Cutscene, Aim }

    /// <summary>
    /// O jogador em primeira pessoa: anda devagar pelo salão (WASD, SHIFT = passinhos), olha com o mouse,
    /// câmera alta com balanço ao andar e passos. No início de cada vez dele roda uma mini cutscene:
    /// vai até a bola, inclina o corpo, faz a ponte com a mão esquerda, pega o taco com a direita e
    /// ajeita a pegada com duas tacadas de treino. Depois mira/taca (ShotController) e volta a andar.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [SerializeField] StylizedHumanoid body;
        [SerializeField] float eyeHeight = 1.66f;
        [SerializeField] float walkSpeed = 1.15f;
        [SerializeField] float creepSpeed = 0.5f;
        [SerializeField] float lookSensitivity = 0.11f;
        [SerializeField] AudioClip[] stepClips;
        [SerializeField] AudioSource stepSource;

        public PlayerState State { get; private set; } = PlayerState.Roam;
        /// <summary>true enquanto uma interface (jukebox) está aberta: trava andar/olhar e libera o cursor.</summary>
        public bool UiOpen { get; set; }
        public StylizedHumanoid Body => body;
        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;
        public Vector3 LookForward => Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;

        CharacterController cc;
        float yaw, pitch, bobPhase, moveSpeed, vy, bodyYaw;
        Vector3 fpPos; Quaternion fpRot = Quaternion.identity; bool fpInit;
        float bumpSlowTimer;
        float bumpCamShake;
        Renderer[] bodyRends;
        Renderer handsRend;   // mãos realistas: só aparecem durante a preparação/execução da tacada
        Vector3 vel, lastPos;
        int lastStep, lastClip = -1;
        Coroutine seq;
        TurnManager tm; ShotController shots; MatchManager mm;
        bool cursorLocked;
        bool camOverride; Vector3 camPos; Quaternion camRot; float camFov = 62f;
        float aimBridge = 0.2f, gripS = 0.30f;

        void Awake()
        {
            Instance = this;
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.25f; cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.25f; cc.skinWidth = 0.03f;
            yaw = transform.eulerAngles.y; bodyYaw = yaw;
            pitch = 24f;
            lastPos = transform.position;
            if (stepSource == null)
            {
                stepSource = gameObject.AddComponent<AudioSource>();
                stepSource.playOnAwake = false; stepSource.spatialBlend = 0f;
            }
        }

        void Start()
        {
            GameSettings.Load();
            tm = TurnManager.Instance; shots = ShotController.Instance; mm = MatchManager.Instance;
            if (body != null) { body.SetBodyVisible(true); bodyRends = body.GetComponentsInChildren<Renderer>(true); var hr = body.transform.Find("Modelo_Realista/Maos_Realistas"); if (hr != null) handsRend = hr.GetComponent<Renderer>(); }
            SetBodyShown(false);
            if (tm != null)
            {
                tm.TurnStarted += OnTurnStarted;
                tm.ShotTaken += OnShotTaken;
            }
            SetHint();
        }

        /// <summary>Chamado ao esbarrar no Zé do Taco: para/desacelera brevemente e faz leve ajuste na câmera.</summary>
        public void ApplyBumpReaction(Vector3 pushAwayDir, float slowSeconds = 0.65f)
        {
            bumpSlowTimer = Mathf.Max(bumpSlowTimer, slowSeconds);
            bumpCamShake = 1f;
            vel = Vector3.zero;
            if (cc != null && cc.enabled && pushAwayDir.sqrMagnitude > 0.001f)
            {
                pushAwayDir.y = 0f;
                cc.Move(pushAwayDir.normalized * 0.08f);
            }
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (State != PlayerState.Roam || UiOpen) return;
            var ze = hit.collider.GetComponentInParent<ZeController>();
            if (ze != null) ze.OnBumped(this);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (tm != null) { tm.TurnStarted -= OnTurnStarted; tm.ShotTaken -= OnShotTaken; }
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        // ---------------- entrada e movimento ----------------
        void Update()
        {
            bool paused = Time.timeScale <= 0f;
            bool over = tm != null && tm.Phase == TurnPhase.MatchOver;
            bool wantLock = !paused && !over && !UiOpen;
            if (wantLock != cursorLocked)
            {
                cursorLocked = wantLock;
                Cursor.lockState = wantLock ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !wantLock;
            }
            if (!wantLock) return;

            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.qKey.wasPressedThisFrame && !Jukebox.IsOpen) ToggleAim();
            if (kb.cKey.wasPressedThisFrame && !Jukebox.IsOpen) ToggleTopView();
            if (State == PlayerState.Roam)
            {
                UpdateRoam(Time.deltaTime, kb, Mouse.current);
            }
        }

        void UpdateRoam(float dt, Keyboard kb, Mouse ms)
        {
            if (ms != null)
            {
                Vector2 d = ms.delta.ReadValue();
                yaw += d.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - d.y * lookSensitivity, -48f, 58f);
            }
            if (bumpSlowTimer > 0f)
            {
                bumpSlowTimer = Mathf.Max(0f, bumpSlowTimer - dt);
                vel = Vector3.MoveTowards(vel, Vector3.zero, 8f * dt);
                return;
            }
            float ix = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float iz = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            Vector3 wish = Quaternion.Euler(0f, yaw, 0f) * new Vector3(ix, 0f, iz);
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            float speed = (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) ? creepSpeed : walkSpeed;
            vel = Vector3.MoveTowards(vel, wish * speed, 5f * dt);
            vy = cc.isGrounded ? -1f : vy - 9.81f * dt;
            if (cc.enabled) cc.Move((vel + Vector3.up * vy) * dt);
            // Primeira pessoa: o corpo acompanha a direção do olhar
            bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, yaw, 600f * dt);
            transform.rotation = Quaternion.Euler(0f, bodyYaw, 0f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (State == PlayerState.Aim) UpdateAimBody(dt);
            bumpCamShake = Mathf.MoveTowards(bumpCamShake, 0f, dt * 2.5f);
            // a câmera de primeira pessoa acompanha o jogador andando e também a caminhada até a mesa (a de mira é do CameraDirector)
            if (State != PlayerState.Aim) UpdateFirstPersonCam(dt);

            Vector3 d = transform.position - lastPos; d.y = 0f;
            lastPos = transform.position;
            float inst = d.magnitude / dt;
            if (inst > 6f) inst = 0f; // teleporte
            moveSpeed = Mathf.Lerp(moveSpeed, inst, 1f - Mathf.Exp(-14f * dt));

            bool walking = State != PlayerState.Aim && moveSpeed > 0.08f;
            if (walking) bobPhase += moveSpeed * dt * 4.5f;
            int step = Mathf.FloorToInt(bobPhase / Mathf.PI);
            if (step != lastStep) { lastStep = step; if (walking) PlayStep(); }

            if (body != null)
            {
                body.freezeWalk = State == PlayerState.Aim;
                body.hasLook = State != PlayerState.Aim;
                body.lookPoint = EyePosition + LookForward * 4f;
                if (State == PlayerState.Roam) { body.bend = Mathf.MoveTowards(body.bend, 0f, 90f * dt); body.ReleaseHand(0); body.ReleaseHand(1); }
            }
        }

        void PlayStep()
        {
            if (stepClips == null || stepClips.Length == 0 || stepSource == null) return;
            int i = UnityEngine.Random.Range(0, stepClips.Length);
            if (stepClips.Length > 1 && i == lastClip) i = (i + 1) % stepClips.Length;
            lastClip = i;
            float v = Mathf.Lerp(0.3f, 0.75f, Mathf.Clamp01(moveSpeed / walkSpeed)) * GameSettings.Sfx;
            stepSource.pitch = UnityEngine.Random.Range(0.9f, 1.08f);
            stepSource.PlayOneShot(stepClips[i], v);
        }

        // ---------------- câmera ----------------
        public void GetViewPose(out Vector3 pos, out Quaternion rot, out float fov)
        {
            if (camOverride) { pos = camPos; rot = camRot; fov = camFov; return; }
            RoamPose(out pos, out rot, out fov);
        }

        void RoamPose(out Vector3 pos, out Quaternion rot, out float fov)
        {
            if (!fpInit) UpdateFirstPersonCam(0.02f);
            pos = fpPos; rot = fpRot; fov = 64f;
        }

        /// <summary>
        /// Câmera em primeira pessoa: na altura dos olhos, levemente à frente do rosto (nunca dentro da cabeça ou torso),
        /// com balanço suave ao andar e verificação contra paredes.
        /// </summary>
        void UpdateFirstPersonCam(float dt)
        {
            Vector3 flatFwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float bobY = Mathf.Sin(bobPhase * 2f) * 0.016f * Mathf.Clamp01(moveSpeed / walkSpeed);
            float bobX = Mathf.Cos(bobPhase) * 0.008f * Mathf.Clamp01(moveSpeed / walkSpeed);
            Vector3 headAnchor = transform.position + Vector3.up * (eyeHeight + bobY) + transform.right * bobX;
            float fwdDist = CameraDirector.ClipDistance(headAnchor, flatFwd, 0.11f, 0.12f, transform);
            Vector3 desired = headAnchor + flatFwd * Mathf.Min(0.09f, fwdDist);
            if (!fpInit) { fpPos = desired; fpInit = true; }
            else fpPos = Vector3.Lerp(fpPos, desired, 1f - Mathf.Exp(-24f * dt));

            float shakeRoll = Mathf.Sin(Time.time * 28f) * 1.4f * bumpCamShake;
            fpRot = Quaternion.Euler(pitch, yaw, shakeRoll);
        }

        /// <summary>Mãos em primeira pessoa desligadas a pedido (ficaram feias); mude para true para reativar.</summary>
        public const bool ShowHands = false;

        /// <summary>O corpo só aparece na tela quando está inclinado sobre a mesa (mãos e taco); andando, só projeta sombra.</summary>
        void SetBodyShown(bool shown)
        {
            if (bodyRends == null) return;
            var mode = shown ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            foreach (var r in bodyRends) if (r != null) r.shadowCastingMode = mode;
            if (handsRend != null) { handsRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; handsRend.enabled = ShowHands && shown; }
        }

        // ---------------- dicas ----------------
        void SetHint()
        {
            var hud = GameHud.Instance;
            if (hud == null) return;
            bool mine = tm != null && tm.IsHumanTurn;
            if (State == PlayerState.Aim)
                hud.SetHint("BOTÃO DIREITO  mirar    BOTÃO ESQUERDO  força e tacada    SETAS  efeito    SHIFT  ajuste fino    C  visão de cima    Q  andar    ESC  pausa", true);
            else if (State == PlayerState.Cutscene)
                hud.SetHint("", false);
            else
                hud.SetHint("WASD  andar    SHIFT  passinhos    MOUSE  olhar    " + (mine ? "Q  mirar    C  visão de cima    " : "") + "E  jukebox (perto dela)    ESC  pausa", true);
        }

        // ---------------- eventos de turno ----------------
        void OnTurnStarted(int p)
        {
            if (tm.IsCpuTurn)
            {
                if (State != PlayerState.Roam) ForceRoam();
                SetHint();
            }
        }

        void OnShotTaken()
        {
            if (State == PlayerState.Aim) StartSeq(AfterShot());
        }

        /// <summary>Tecla C: liga/desliga a visão de cima. Andando, também entra na mira (se for a vez do jogador).</summary>
        void ToggleTopView()
        {
            if (State == PlayerState.Cutscene) return;
            CameraDirector.TopViewWanted = !CameraDirector.TopViewWanted;
            if (CameraDirector.TopViewWanted && State == PlayerState.Roam) ToggleAim();
            SetHint();
        }

        void ToggleAim()
        {
            if (tm == null || !tm.IsHumanTurn || shots == null) return;
            if (State == PlayerState.Aim)
            {
                if (shots.Charging || shots.Shooting) return;
                StartSeq(LeaveAim());
            }
            else if (State == PlayerState.Roam) BeginShotSequence(shots.BeginAiming);
        }

        void StartSeq(IEnumerator r)
        {
            if (seq != null) StopCoroutine(seq);
            seq = StartCoroutine(r);
        }

        void ForceRoam()
        {
            if (seq != null) { StopCoroutine(seq); seq = null; }
            if (body != null) { body.bend = 0f; body.ReleaseHand(0); body.ReleaseHand(1); }
            EnterRoam();
        }

        void EnterRoam()
        {
            State = PlayerState.Roam;
            camOverride = false;
            SetBodyShown(false);
            yaw = transform.eulerAngles.y; bodyYaw = yaw; pitch = 24f;
            vel = Vector3.zero;
            cc.enabled = true;
            SetHint();
        }

        // ---------------- sequências ----------------
        public void BeginShotSequence(Action onReady) { StartSeq(ShotSequence(onReady)); }

        static float Smooth(float x) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x)); }

        IEnumerator ShotSequence(Action onReady)
        {
            if (shots == null) shots = ShotController.Instance;
            if (mm == null) mm = MatchManager.Instance;
            if (tm == null) tm = TurnManager.Instance;
            if (shots == null || mm == null || mm.CueBall == null || body == null) { onReady?.Invoke(); yield break; }

            var cue = shots.Cue;
            State = PlayerState.Cutscene;
            SetHint();
            camOverride = false;
            shots.SuspendAiming();
            cc.enabled = false; vel = Vector3.zero;
            bodyYaw = transform.eulerAngles.y;

            Vector3 dir = shots.PrepareAim();
            Vector3 ball = mm.CueBall.Body.position;
            Vector3 hips = ShotStance.Hips(ball, dir, out float bridge);
            aimBridge = bridge; gripS = 0.42f;

            // 1) caminha até a posição de tacada (contornando a mesa)
            var path = TableRing.Path(transform.position, hips);
            float len = 0f; Vector3 prev = transform.position;
            foreach (var wp in path) { len += Vector3.Distance(new Vector3(prev.x, 0, prev.z), new Vector3(wp.x, 0, wp.z)); prev = wp; }
            float speed = Mathf.Clamp(len / 3.2f, 1.25f, 2.2f);
            foreach (var wp in path)
            {
                while (true)
                {
                    Vector3 to = wp - transform.position; to.y = 0f;
                    if (to.magnitude < 0.05f) break;
                    float dt = Time.deltaTime;
                    transform.position += to.normalized * Mathf.Min(speed * dt, to.magnitude);
                    float walkYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    yaw = Mathf.MoveTowardsAngle(yaw, walkYaw, 120f * dt);
                    bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, walkYaw, 360f * dt);
                    pitch = Mathf.MoveTowards(pitch, 26f, 45f * dt);
                    transform.rotation = Quaternion.Euler(0f, bodyYaw, 0f);
                    yield return null;
                }
            }
            transform.position = new Vector3(hips.x, 0f, hips.z);

            // 2) gira de frente para a tacada
            float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float startYaw = yaw, startBody = bodyYaw, t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                yaw = Mathf.LerpAngle(startYaw, targetYaw, Smooth(t / 0.5f));
                bodyYaw = Mathf.LerpAngle(startBody, targetYaw, Smooth(t / 0.5f));
                pitch = Mathf.MoveTowards(pitch, 26f, 40f * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, bodyYaw, 0f);
                yield return null;
            }

            // 3) inclina o corpo, faz a ponte e pega o taco
            RoamPose(out Vector3 headPos, out Quaternion headRot, out float headFov);
            camOverride = true; camPos = headPos; camRot = headRot; camFov = headFov;
            cue.Show();
            SetBodyShown(true);
            body.freezeWalk = true;
            bool bridgeOn = false, gripOn = false;
            float dur = 1.6f; t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = t / dur;
                float k = Smooth(Mathf.InverseLerp(0.05f, 0.9f, u));
                body.bend = Mathf.Lerp(0f, ShotStance.Bend, k);
                CameraDirector.AimPose(ball, dir, 0f, out Vector3 ap, out Quaternion ar, out float af);
                camPos = Vector3.Lerp(headPos, ap, k); camRot = Quaternion.Slerp(headRot, ar, k); camFov = Mathf.Lerp(headFov, af, k);
                PoseCueBlend(cue, ball, dir, 0.03f, k);
                if (u > 0.30f) bridgeOn = true;
                if (u > 0.48f) gripOn = true;
                ShotStance.Hands(body, cue.CueTransform, ball, dir, aimBridge, gripS, bridgeOn, gripOn);
                yield return null;
            }

            // 4) ajeita a pegada e dá duas tacadas de treino
            float total = 1.9f; t = 0f;
            while (t < total)
            {
                t += Time.deltaTime;
                float u = t / total;
                gripS = Mathf.Lerp(0.42f, 0.30f, Smooth(Mathf.InverseLerp(0f, 0.3f, u)));
                float stroke = u < 0.4f ? 0f : Mathf.Abs(Mathf.Sin((u - 0.4f) / 0.6f * Mathf.PI * 2f));
                cue.Pose(ball, dir, 0.03f + stroke * 0.11f);
                ShotStance.Hands(body, cue.CueTransform, ball, dir, aimBridge, gripS, true, true);
                CameraDirector.AimPose(ball, dir, 0f, out camPos, out camRot, out camFov);
                yield return null;
            }

            gripS = 0.30f;
            cue.Pose(ball, dir, 0.03f);
            State = PlayerState.Aim;
            camOverride = false;
            seq = null;
            SetHint();
            onReady?.Invoke();
        }

        void PoseCueBlend(CueStick cue, Vector3 ball, Vector3 dir, float pull, float k)
        {
            cue.Pose(ball, dir, pull);
            var tr = cue.CueTransform;
            if (tr == null || k >= 1f) return;
            Vector3 carryPos = transform.position + transform.right * 0.28f + transform.forward * 0.12f + Vector3.up * 0.92f;
            Quaternion carryRot = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 0.9f + transform.forward * 0.4f).normalized);
            tr.position = Vector3.Lerp(carryPos, tr.position, k);
            tr.rotation = Quaternion.Slerp(carryRot, tr.rotation, k);
        }

        // durante a mira o corpo acompanha a direção escolhida
        void UpdateAimBody(float dt)
        {
            if (shots == null || mm == null || body == null || mm.CueBall == null || shots.Cue == null) return;
            Vector3 dir = shots.AimDirection;
            Vector3 ball = mm.CueBall.Body.position;
            Vector3 hips = ShotStance.Hips(ball, dir, out float bridge);
            aimBridge = Mathf.Lerp(aimBridge, bridge, 1f - Mathf.Exp(-10f * dt));
            transform.position = Vector3.Lerp(transform.position, hips, 1f - Mathf.Exp(-12f * dt));
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-14f * dt));
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            body.bend = ShotStance.Bend;
            ShotStance.Hands(body, shots.Cue.CueTransform, ball, dir, aimBridge, gripS, true, true);
        }

        IEnumerator AfterShot()
        {
            yield return new WaitForSeconds(1.1f);
            body.ReleaseHand(0); body.ReleaseHand(1);
            float from = body.bend, t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                body.bend = Mathf.Lerp(from, 0f, Smooth(t / 0.7f));
                yield return null;
            }
            body.bend = 0f; seq = null;
            EnterRoam();
        }

        IEnumerator LeaveAim()
        {
            shots.SuspendAiming();
            body.ReleaseHand(0); body.ReleaseHand(1);
            float from = body.bend, t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                body.bend = Mathf.Lerp(from, 0f, Smooth(t / 0.6f));
                yield return null;
            }
            body.bend = 0f; seq = null;
            EnterRoam();
        }
    }
}
