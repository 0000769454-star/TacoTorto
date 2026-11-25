using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TacoTorto.Game
{
    /// <summary>
    /// Mira, força e execução das tacadas.
    /// Controles do jogador (mouse):
    ///   - SEGURAR o botão direito: entra no modo de mira e gira a direção com o mouse (SHIFT = ajuste fino).
    ///     Ao soltar, a direção escolhida fica guardada.
    ///   - SEGURAR o botão esquerdo: a força sobe de forma contínua (de minPower a 1). Ao soltar, a tacada é executada.
    /// A IA usa ExecuteShot / Fire. Nada disso responde durante cutscenes, no turno do adversário,
    /// com bolas em movimento ou com a interface da jukebox aberta.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class ShotController : MonoBehaviour
    {
        public static ShotController Instance { get; private set; }

        [SerializeField] CueStick cueStick;
        [SerializeField] Material aimMaterial;
        [SerializeField] float mouseDegPerPixel = 0.12f;
        [SerializeField] float fineFactor = 0.25f;
        [Tooltip("Tempo (s) segurando o botão esquerdo até a força máxima.")]
        [SerializeField] float secondsToMaxPower = 1.8f;
        [SerializeField, Range(0.02f, 0.3f)] float minPower = 0.06f;
        [SerializeField] float maxPull = 0.28f;

        public bool Aiming { get; private set; }
        public bool Charging { get; private set; }
        /// <summary>true enquanto o botão direito está sendo segurado (modo de mira ativo).</summary>
        public bool AimHeld { get; private set; }
        public float Power01 { get; private set; }
        public float MinPower => minPower;
        public Vector3 AimDirection => new Vector3(Mathf.Cos(aimAngle), 0f, Mathf.Sin(aimAngle));
        public CueStick Cue => cueStick;
        public bool Shooting => shooting;

        float aimAngle;
        LineRenderer line, targetLine;
        MatchManager mm;
        bool shooting;
        bool hasAngle;
        bool turnStarted;

        void Awake()
        {
            Instance = this;
            if (cueStick == null) cueStick = GetComponent<CueStick>();
            line = MakeLine("MiraLinha", 0.008f);
            targetLine = MakeLine("MiraAlvo", 0.006f);
            SetLinesVisible(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            mm = MatchManager.Instance;
            var tm = TurnManager.Instance;
            if (tm != null)
            {
                tm.TurnStarted += OnTurnStarted;
                tm.MatchWon += _ => { Aiming = false; Charging = false; AimHeld = false; SetLinesVisible(false); cueStick.Hide(); };
            }
            StartCoroutine(LateInit());
        }

        // o TurnManager pode ter iniciado a primeira vez antes de nos inscrevermos
        IEnumerator LateInit()
        {
            yield return null; yield return null;
            var tm = TurnManager.Instance;
            if (!turnStarted && tm != null && tm.Phase == TurnPhase.Waiting) OnTurnStarted(tm.CurrentPlayer);
        }

        LineRenderer MakeLine(string n, float width)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = lr.endWidth = width;
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.View;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (aimMaterial != null) lr.sharedMaterial = aimMaterial;
            return lr;
        }

        void SetLinesVisible(bool v) { line.enabled = v; targetLine.enabled = v; }

        void OnTurnStarted(int player)
        {
            turnStarted = true;
            var tm = TurnManager.Instance;
            Charging = false; AimHeld = false; Power01 = 0f; shooting = false; hasAngle = false;
            Aiming = false; SetLinesVisible(false);
            if (tm.IsCpuTurn) return;
            cueStick.Hide();
            var pc = PlayerController.Instance;
            if (pc != null) pc.BeginShotSequence(BeginAiming);
            else BeginAiming();
        }

        /// <summary>Direção inicial da mira (bola colorida mais próxima); mantém o ângulo já escolhido.</summary>
        public Vector3 PrepareAim()
        {
            if (!hasAngle) { aimAngle = AngleToNearestBall(); hasAngle = true; }
            return AimDirection;
        }

        public void BeginAiming()
        {
            var tm = TurnManager.Instance;
            if (tm == null || !tm.IsHumanTurn) return;
            PrepareAim();
            Aiming = true; shooting = false; Charging = false; AimHeld = false; Power01 = 0f;
            cueStick.Show();
            Refresh();
        }

        /// <summary>Sai da mira (o jogador foi andar); a mira volta com BeginShotSequence.</summary>
        public void SuspendAiming()
        {
            Aiming = false; Charging = false; AimHeld = false; Power01 = 0f;
            SetLinesVisible(false);
            if (!shooting) cueStick.Hide();
        }

        float AngleToNearestBall()
        {
            Vector3 c = mm.CueBall.Body.position;
            float best = float.MaxValue; Vector3 d = Vector3.right;
            foreach (var b in mm.ColoredBalls)
            {
                if (b == null || !b.IsOnTable) continue;
                Vector3 v = b.Body.position - c; v.y = 0f;
                if (v.sqrMagnitude < best) { best = v.sqrMagnitude; d = v; }
            }
            return Mathf.Atan2(d.z, d.x);
        }

        /// <summary>Usado pela IA: define a direção de mira (em radianos pela direção).</summary>
        public void SetAimDirection(Vector3 dir) { aimAngle = Mathf.Atan2(dir.z, dir.x); }

        /// <summary>O jogador pode mirar/tacar agora? (turno dele, mesa parada, sem cutscene nem interface aberta)</summary>
        public bool CanPlayerAct
        {
            get
            {
                if (!Aiming || shooting || mm == null || !mm.CueBall.IsOnTable) return false;
                if (Time.timeScale == 0f) return false;
                var tm = TurnManager.Instance;
                if (tm == null || !tm.IsHumanTurn || tm.Phase != TurnPhase.Waiting) return false;
                if (mm.ShotInProgress || mm.AnyBallMoving()) return false;
                var pc = PlayerController.Instance;
                if (pc != null && (pc.UiOpen || pc.State != PlayerState.Aim)) return false;
                return true;
            }
        }

        void Update()
        {
            if (!CanPlayerAct)
            {
                // perdeu a permissão no meio do carregamento (pausa, jukebox...): cancela sem atirar
                if (Charging) { Charging = false; Power01 = 0f; }
                AimHeld = false;
                return;
            }

            var ms = Mouse.current; var kb = Keyboard.current;
            if (ms == null) return;
            bool fine = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);

            // ---- botão direito (segurar): mira ----
            AimHeld = ms.rightButton.isPressed;
            if (AimHeld)
            {
                float dx = ms.delta.ReadValue().x;
                float k = mouseDegPerPixel * (fine ? fineFactor : 1f) * (Charging ? 0.35f : 1f);
                aimAngle -= dx * k * Mathf.Deg2Rad;
            }

            // ---- botão esquerdo (segurar): força crescente; soltar: tacada ----
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!Charging && ms.leftButton.wasPressedThisFrame && !overUi)
            {
                Charging = true; Power01 = minPower;
            }
            if (Charging)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) { Charging = false; Power01 = 0f; }
                else if (ms.leftButton.isPressed)
                    Power01 = Mathf.Min(1f, Power01 + Time.deltaTime / Mathf.Max(0.2f, secondsToMaxPower));
                else
                {
                    float p = Mathf.Clamp(Power01, minPower, 1f);
                    Charging = false;
                    Fire(AimDirection, p);
                }
            }

            Refresh();
        }

        void LateUpdate()
        {
            if (Aiming && !shooting && cueStick != null && mm != null && mm.CueBall.IsOnTable)
                cueStick.Pose(mm.CueBall.Body.position, AimDirection, 0.03f + Power01 * maxPull);
        }

        /// <summary>Executa a tacada com animação do taco (humano ou IA).</summary>
        public void Fire(Vector3 dir, float power01)
        {
            if (shooting || mm == null) return;
            shooting = true; Charging = false; Aiming = false; AimHeld = false;
            SetLinesVisible(false);
            dir.y = 0f; dir.Normalize();
            float pull = 0.03f + power01 * maxPull;
            Vector3 ballPos = mm.CueBall.Body.position;
            StartCoroutine(cueStick.Strike(ballPos, dir, pull, 0.04f, () =>
            {
                if (!mm.Shoot(dir, power01)) Debug.LogWarning("[ShotController] Tacada recusada.");
                Power01 = 0f;
            }));
        }

        /// <summary>Versão da IA: o taco se posiciona e atira sem input.</summary>
        public void ExecuteShot(Vector3 dir, float power01) { Fire(dir, power01); }

        public void ShowCueForAI(Vector3 dir, float power01)
        {
            if (mm == null || cueStick == null) return;
            cueStick.Show();
            cueStick.Pose(mm.CueBall.Body.position, dir, 0.03f + power01 * maxPull);
        }

        void Refresh()
        {
            if (mm == null || !mm.CueBall.IsOnTable) { SetLinesVisible(false); return; }
            Vector3 origin = mm.CueBall.Body.position;
            Vector3 dir = AimDirection;
            float r = TableLayout.BallRadius;
            float maxDist = 3.5f;
            float dist = maxDist; BallController hitBall = null;

            var hits = Physics.SphereCastAll(origin, r * 0.95f, dir, maxDist, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.collider.attachedRigidbody != null && h.collider.attachedRigidbody == mm.CueBall.Body) continue;
                var surf = h.collider.GetComponent<TableSurface>();
                if (surf != null && surf.kind == TableSurfaceKind.Felt) continue;
                var ball = h.collider.GetComponentInParent<BallController>();
                if (ball == null && surf == null) continue;
                if (h.distance < nearest) { nearest = h.distance; hitBall = ball; }
            }
            if (nearest < float.MaxValue) dist = nearest;

            Vector3 end = origin + dir * dist;
            line.SetPosition(0, origin + dir * (r + 0.005f));
            line.SetPosition(1, end);
            line.enabled = true;

            if (hitBall != null)
            {
                Vector3 n = hitBall.Body.position - end; n.y = 0f; n.Normalize();
                targetLine.SetPosition(0, hitBall.Body.position);
                targetLine.SetPosition(1, hitBall.Body.position + n * 0.35f);
                targetLine.enabled = true;
            }
            else targetLine.enabled = false;
        }
    }
}
