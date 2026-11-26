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
        /// <summary>Ponto de impacto na bola branca (-1..1): x = efeito lateral, y = top/draw.</summary>
        public Vector2 SpinOffset { get; private set; }
        public Vector3 AimDirection => new Vector3(Mathf.Cos(aimAngle), 0f, Mathf.Sin(aimAngle));
        public CueStick Cue => cueStick;
        public bool Shooting => shooting;

        float aimAngle;
        LineRenderer line, targetLine, ghostRing, pocketRing;
        MatchManager mm;
        bool shooting;
        bool hasAngle;
        bool turnStarted;

        void Awake()
        {
            Instance = this;
            if (cueStick == null) cueStick = GetComponent<CueStick>();
            line = MakeLine("MiraLinha", 0.026f, 2, false);
            targetLine = MakeLine("MiraAlvo", 0.020f, 2, false);
            ghostRing = MakeLine("MiraBolaFantasma", 0.014f, 28, true);
            pocketRing = MakeLine("MiraCacapa", 0.016f, 40, true);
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

        /// <summary>
        /// Linha de mira em coordenadas de MUNDO, deitada sobre o feltro: o objeto gira 90° e o alinhamento é 'TransformZ',
        /// então a fita fica paralela à mesa e segue a perspectiva da câmera (nada de linha de UI em coordenadas de tela).
        /// </summary>
        LineRenderer MakeLine(string n, float width, int points, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = points;
            lr.startWidth = lr.endWidth = width;
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            lr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (aimMaterial != null) lr.sharedMaterial = aimMaterial;
            return lr;
        }

        void SetLinesVisible(bool v) { line.enabled = v; targetLine.enabled = v; ghostRing.enabled = v; pocketRing.enabled = v; }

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
            SpinOffset = Vector2.zero;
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

            // ---- setas do teclado: ponto de impacto na bola (efeito lateral e top/draw), R centraliza ----
            if (kb != null && !Charging)
            {
                float sx = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
                float sy = (kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f);
                if (sx != 0f || sy != 0f)
                {
                    Vector2 sp = SpinOffset + new Vector2(sx, sy) * Time.deltaTime * 1.4f;
                    if (sp.magnitude > 0.85f) sp = sp.normalized * 0.85f;
                    SpinOffset = sp;
                }
                if (kb.rKey.wasPressedThisFrame) SpinOffset = Vector2.zero;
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
            Vector2 usedSpin = SpinOffset;
            StartCoroutine(cueStick.Strike(ballPos, dir, pull, 0.04f, () =>
            {
                if (!mm.Shoot(dir, power01, usedSpin)) Debug.LogWarning("[ShotController] Tacada recusada.");
                Power01 = 0f;
                SpinOffset = Vector2.zero;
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

        const float LineY = TableLayout.FeltY + 0.004f;

        static Vector3 OnFelt(Vector3 p) { return new Vector3(p.x, LineY, p.z); }

        /// <summary>Primeiro obstáculo (borda ou bola) ao andar com uma bola de raio r de 'origin' na direção 'dir'.</summary>
        float CastBall(Vector3 origin, Vector3 dir, float r, float maxDist, Rigidbody ignoreA, Rigidbody ignoreB, out BallController hitBall)
        {
            hitBall = null; float nearest = float.MaxValue;
            var hits = Physics.SphereCastAll(origin, r * 0.95f, dir, maxDist, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var rb = h.collider.attachedRigidbody;
                if (rb != null && (rb == ignoreA || rb == ignoreB)) continue;
                var surf = h.collider.GetComponent<TableSurface>();
                if (surf != null && surf.kind == TableSurfaceKind.Felt) continue;
                var ball = h.collider.GetComponentInParent<BallController>();
                if (ball == null && surf == null) continue;
                if (h.distance <= 0f) continue;
                if (h.distance < nearest) { nearest = h.distance; hitBall = ball; }
            }
            return nearest < float.MaxValue ? nearest : maxDist;
        }

        static void Circle(LineRenderer lr, Vector3 center, float radius)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                lr.SetPosition(i, OnFelt(center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius));
            }
        }

        void Refresh()
        {
            if (mm == null || !mm.CueBall.IsOnTable) { SetLinesVisible(false); return; }
            Vector3 origin = mm.CueBall.Body.position;
            Vector3 dir = AimDirection;
            float r = TableLayout.BallRadius;

            BallController hitBall;
            float dist = CastBall(origin, dir, r, 3.5f, mm.CueBall.Body, null, out hitBall);
            Vector3 end = origin + dir * dist;

            line.SetPosition(0, OnFelt(origin + dir * (r + 0.004f)));
            line.SetPosition(1, OnFelt(end));
            line.enabled = true;

            if (hitBall != null)
            {
                // bola fantasma (onde a branca fica no instante do choque) e a direção que a bola alvo vai tomar
                Circle(ghostRing, end, r); ghostRing.enabled = true;
                Vector3 hp = hitBall.Body.position;
                Vector3 n = hp - end; n.y = 0f; n.Normalize();
                BallController second;
                float tl = CastBall(hp, n, r, 2.5f, hitBall.Body, mm.CueBall.Body, out second);
                PocketInfo pk;
                bool goesIn = TableGeometry.WillEnterPocket(new Vector2(hp.x, hp.z), new Vector2(n.x, n.z), out pk);
                Vector3 tEnd = hp + n * tl;
                if (goesIn)
                {
                    Vector3 pc = new Vector3(pk.center.x, hp.y, pk.center.y);
                    tEnd = hp + n * Mathf.Min(tl + 0.2f, Vector3.Distance(hp, pc));
                    Circle(pocketRing, pc, pk.capture); pocketRing.enabled = true;
                }
                else pocketRing.enabled = false;
                targetLine.SetPosition(0, OnFelt(hp + n * (r + 0.004f)));
                targetLine.SetPosition(1, OnFelt(tEnd));
                targetLine.enabled = true;
            }
            else
            {
                targetLine.enabled = false; ghostRing.enabled = false;
                PocketInfo pk;
                if (TableGeometry.WillEnterPocket(new Vector2(origin.x, origin.z), new Vector2(dir.x, dir.z), out pk))
                { Circle(pocketRing, new Vector3(pk.center.x, origin.y, pk.center.y), pk.capture); pocketRing.enabled = true; }
                else pocketRing.enabled = false;
            }
        }
    }
}
