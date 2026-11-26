using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// O corpo do Zé do Taco: ele existe na mesa, fica de olho no jogo, se impacienta quando o jogador demora
    /// e, na vez dele, "pensa" de 3 a 7 segundos: examina as bolas de ângulos diferentes, vai até a posição da
    /// tacada, se curva sobre a mesa, faz a ponte, ajusta a pegada e treina o golpe antes de o OpponentAI disparar.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ZeController : MonoBehaviour
    {
        public static ZeController Instance { get; private set; }

        [SerializeField] StylizedHumanoid body;
        [SerializeField] Vector3 idleSpot = new Vector3(1.9f, 0f, -1.35f);
        [SerializeField] float walkSpeed = 1.45f;

        public bool Busy { get; private set; }
        /// <summary>Parado e livre (sem pensar, sem esbarrão, sem postura de tacada): as reações de corpo podem usar os braços.</summary>
        public bool Free { get { return !Busy && !bumping && pose == Pose.Idle; } }
        /// <summary>Interrompe a animação de impaciência em andamento (usada pelas reações de expressão).</summary>
        public void CancelIdleBeat()
        {
            if (idleBeat != null) { StopCoroutine(idleBeat); idleBeat = null; }
            if (body != null) { body.tapRight = 0f; body.ReleaseHand(0); body.ReleaseHand(1); }
        }

        enum Pose { Idle, Inspect, Stance }
        Pose pose = Pose.Idle;

        // alvo de olhar / gestos
        Vector3 gazePoint;
        bool hasGaze;
        float gazeTimer;
        Coroutine idleBeat;
        Coroutine routine;
        float yaw;
        float breath;

        // postura de tacada
        bool handsOn;
        Vector3 curDir = Vector3.right;
        Vector3 curBall;
        float curBridge = 0.3f, curGrip = 0.3f;
        bool chin; // mão direita no queixo
        float lastBumpTime = -10f;
        bool bumping;

        void Awake()
        {
            Instance = this;
            if (body == null) body = GetComponentInChildren<StylizedHumanoid>();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            transform.position = idleSpot;
            Vector3 c = -idleSpot; c.y = 0f;
            yaw = Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var taunts = OpponentTaunts.Instance;
            if (taunts != null) taunts.BeatFired += OnImpatience;
            var tm = TurnManager.Instance;
            if (tm != null) tm.MatchWon += OnMatchWon;
        }

        void OnMatchWon(int winner)
        {
            if (routine != null) StopCoroutine(routine);
            routine = null; Busy = false; handsOn = false;
            body.ReleaseHand(0); body.ReleaseHand(1);
            body.bend = 0f; pose = Pose.Idle;
        }

        // ------------------------------------------------------------------ idle
        void Update()
        {
            breath += Time.deltaTime;
            if (pose != Pose.Idle || Busy || bumping) return;

            // olhar: alterna entre mesa, jogador e o resto do salão
            gazeTimer -= Time.deltaTime;
            if (gazeTimer <= 0f)
            {
                gazeTimer = Random.Range(2.5f, 6f);
                var pc = PlayerController.Instance;
                var tm = TurnManager.Instance;
                float r = Random.value;
                if (r < 0.45f && tm != null && MatchManager.Instance != null) gazePoint = MatchManager.Instance.CueBall.Body.position;
                else if (r < 0.85f && pc != null) gazePoint = pc.EyePosition;
                else gazePoint = new Vector3(Random.Range(-3f, 3f), 1.6f, Random.Range(1f, 3.4f));
                hasGaze = true;
            }
            // gira o corpo devagar em direção ao que olha
            Vector3 d = gazePoint - transform.position; d.y = 0f;
            if (hasGaze && d.sqrMagnitude > 0.05f)
            {
                float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                yaw = Mathf.MoveTowardsAngle(yaw, want, 40f * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        void LateUpdate()
        {
            if (body == null) return;
            body.hasLook = hasGaze || pose != Pose.Idle;
            if (pose == Pose.Idle && hasGaze) body.lookPoint = gazePoint;
            body.headRoll = Mathf.Sin(breath * 0.4f) * 2f;

            if (handsOn && pose == Pose.Stance)
            {
                var cue = ShotController.Instance != null ? ShotController.Instance.Cue : null;
                if (cue != null) ShotStance.Hands(body, cue.CueTransform, curBall, curDir, curBridge, curGrip, true, true);
            }
            else if (chin && body.head != null)
            {
                Vector3 p = body.head.TransformPoint(new Vector3(0.03f, 0.0f, 0.12f));
                body.SetHand(1, p, Vector3.up, 0.6f, 0.4f, transform.right * 0.8f - Vector3.up * 0.3f);
            }
        }

        // reação à impaciência (OpponentTaunts): variações de linguagem corporal
        void OnImpatience(int stage, int variation)
        {
            if (Busy || pose != Pose.Idle) return;
            if (idleBeat != null) StopCoroutine(idleBeat);
            idleBeat = StartCoroutine(ImpatienceBeat(stage, variation));
        }

        IEnumerator ImpatienceBeat(int stage, int variation)
        {
            var pc = PlayerController.Instance;
            if (pc != null) { gazePoint = pc.EyePosition; hasGaze = true; gazeTimer = 4f; }

            if (stage == 0 || variation % 3 == 0)
            {
                // bate o pé direito
                float t = 0f;
                while (t < 2.4f) { t += Time.deltaTime; body.tapRight = Mathf.Max(0f, Mathf.Sin(t * 14f)) * 16f; yield return null; }
                body.tapRight = 0f;
            }
            else if (variation % 3 == 1)
            {
                // braços cruzados e cabeça de lado
                float t = 0f;
                while (t < 3.2f)
                {
                    t += Time.deltaTime;
                    Vector3 lp = transform.TransformPoint(new Vector3(0.08f, 1.18f, 0.25f));
                    Vector3 rp = transform.TransformPoint(new Vector3(-0.08f, 1.22f, 0.27f));
                    body.SetHand(0, lp, transform.forward, 0.72f, 0.25f, -transform.right * 0.45f - Vector3.up * 0.6f);
                    body.SetHand(1, rp, transform.forward, 0.72f, 0.25f, transform.right * 0.45f - Vector3.up * 0.6f);
                    body.headRoll = 9f;
                    body.tapRight = stage >= 2 ? Mathf.Max(0f, Mathf.Sin(t * 12f)) * 14f : 0f;
                    yield return null;
                }
                body.tapRight = 0f;
                body.ReleaseHand(0); body.ReleaseHand(1);
            }
            else
            {
                // olha o relógio de pulso e suspira
                float t = 0f;
                while (t < 3f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.5f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 2.4f) / 0.5f)));
                    if (body.head != null) body.lookPoint = Vector3.Lerp(gazePoint, transform.TransformPoint(new Vector3(-0.2f, 1.2f, 0.3f)), k);
                    Vector3 wp = transform.TransformPoint(new Vector3(-0.12f, 1.28f, 0.28f));
                    if (k > 0.01f) body.SetHand(0, wp, Vector3.up, 0.5f, 0.2f, -transform.right * 0.7f - Vector3.up * 0.2f); else body.ReleaseHand(0);
                    body.bend = Mathf.Sin(Mathf.Clamp01(t / 3f) * Mathf.PI) * 9f;
                    yield return null;
                }
                body.bend = 0f; body.ReleaseHand(0);
            }
            idleBeat = null;
        }

        // ------------------------------------------------------------------ esbarrão
        /// <summary>Chamado quando o jogador esbarra no Zé: ele recua, se irrita e solta a fala (com cooldown).</summary>
        public void OnBumped(PlayerController player)
        {
            if (Busy || bumping || body == null) return;
            if (Time.time - lastBumpTime < 5.5f) return;
            lastBumpTime = Time.time;

            if (idleBeat != null) { StopCoroutine(idleBeat); idleBeat = null; }
            body.tapRight = 0f; body.ReleaseHand(0); body.ReleaseHand(1); chin = false;

            if (player != null)
            {
                Vector3 away = player.transform.position - transform.position; away.y = 0f;
                player.ApplyBumpReaction(away, 0.7f);
            }
            StartCoroutine(BumpReactionRoutine(player));
        }

        IEnumerator BumpReactionRoutine(PlayerController player)
        {
            bumping = true;
            var expr = GetComponent<CharacterExpressionController>();
            if (expr != null) expr.SetMood(ExpressionMood.Angry, 2.8f);
            if (GameHud.Instance != null)
                GameHud.Instance.ShowDialogue("ZÉ DO TACO", "Ei, seu merda! Você não tá me vendo aqui?", 2.6f);
            GameAudioController.PlayZeBump(transform.position);

            Vector3 fromPlayer = transform.position - (player != null ? player.transform.position : Vector3.zero);
            fromPlayer.y = 0f;
            Vector3 stepBackDir = fromPlayer.sqrMagnitude > 0.001f ? fromPlayer.normalized : -transform.forward;
            // garante que não recue para dentro da mesa
            Vector3 startPos = transform.position;
            Vector3 backTarget = startPos + stepBackDir * 0.20f;
            if (Mathf.Abs(backTarget.x) < 1.65f && Mathf.Abs(backTarget.z) < 0.98f)
                backTarget = startPos;

            float startYaw = yaw;
            Vector3 toPlayer = -stepBackDir;
            float wantYaw = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;

            float t = 0f;
            const float total = 2.6f;
            while (t < total)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / total);
                if (u < 0.22f)
                {
                    float k = Mathf.SmoothStep(0f, 1f, u / 0.22f);
                    transform.position = Vector3.Lerp(startPos, backTarget, k);
                }
                yaw = Mathf.LerpAngle(startYaw, wantYaw, 1f - Mathf.Exp(-9f * Time.deltaTime));
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (player != null) { gazePoint = player.EyePosition; hasGaze = true; }
                body.bend = Mathf.Sin(Mathf.Min(1f, u * 1.4f) * Mathf.PI) * -6f; // peito erguido de indignação
                body.headRoll = Mathf.Sin(t * 7f) * 5f;

                // gesto irritado com a mão direita e esquerda na cintura
                if (u > 0.1f && u < 0.88f)
                {
                    Vector3 hipL = transform.TransformPoint(new Vector3(-0.22f, 1.02f, 0.04f));
                    Vector3 gestureR = transform.TransformPoint(new Vector3(0.24f + Mathf.Sin(t * 9f) * 0.05f, 1.32f, 0.36f));
                    body.SetHand(0, hipL, -transform.right, 0.7f, 0.3f, -transform.right * 0.9f - transform.forward * 0.3f);
                    body.SetHand(1, gestureR, transform.right * 0.5f + Vector3.up * 0.8f, 0.35f, 0.4f, transform.right * 0.7f - Vector3.up * 0.3f);
                }
                else
                {
                    body.ReleaseHand(0); body.ReleaseHand(1);
                }
                yield return null;
            }

            body.bend = 0f; body.headRoll = 0f;
            body.ReleaseHand(0); body.ReleaseHand(1);
            bumping = false;
            gazeTimer = 1.0f;
        }

        // ------------------------------------------------------------------ vez do Zé
        /// <summary>Pensa por "total" segundos (examina, caminha, se posiciona e treina). Termina com o Zé pronto para atirar.</summary>
        public IEnumerator ThinkAndSetup(float total, Vector3 dir, float power)
        {
            var mm = MatchManager.Instance; var shots = ShotController.Instance;
            if (mm == null || shots == null || body == null) { yield return new WaitForSeconds(total); yield break; }

            if (idleBeat != null) { StopCoroutine(idleBeat); idleBeat = null; }
            body.tapRight = 0f; body.ReleaseHand(0); body.ReleaseHand(1); body.headRoll = 0f;
            Busy = true;
            var cue = shots.Cue;
            cue.Hide();
            float startTime = Time.time;

            // ---------- 1) examina as bolas (≈ 40 % do tempo) ----------
            pose = Pose.Inspect;
            float tInspect = total * 0.40f;
            var targets = new List<Vector3>();
            foreach (var b in mm.ColoredBalls) if (b != null && b.IsOnTable) targets.Add(b.Body.position);
            targets.Add(mm.CueBall.Body.position);

            // vai a um segundo ponto de observação, do outro lado da mesa
            Vector3 vantage = new Vector3(transform.position.x * -0.2f + 0.4f, 0f, transform.position.z > 0f ? -1.55f : 1.55f);
            float t1 = tInspect * 0.5f;
            yield return Observe(targets, t1, 14f, true);
            yield return WalkTo(vantage, walkSpeed);
            float left = Mathf.Max(0.4f, tInspect - (Time.time - startTime));
            yield return Observe(targets, left, 24f, false);

            // ---------- 2) vai para a posição da tacada ----------
            Vector3 ball = mm.CueBall.Body.position;
            Vector3 hips = ShotStance.Hips(ball, dir, out float bridge);
            curBridge = bridge; curGrip = 0.42f; curBall = ball; curDir = dir;
            chin = false; body.ReleaseHand(1);
            yield return WalkTo(hips, walkSpeed * 1.1f);
            transform.position = new Vector3(hips.x, 0f, hips.z);

            // gira de frente para a direção da tacada e se curva sobre a mesa
            float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float startYaw = yaw, startBend = body.bend, t = 0f;
            pose = Pose.Stance; body.freezeWalk = true; body.hasLook = true;
            cue.Show(); handsOn = false;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 0.9f);
                yaw = Mathf.LerpAngle(startYaw, targetYaw, k);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                body.bend = Mathf.Lerp(startBend, ShotStance.Bend, k);
                body.lookPoint = ball + dir * 0.6f;
                cue.Pose(ball, dir, 0.03f);
                curGrip = Mathf.Lerp(0.42f, 0.34f, k);
                if (k > 0.3f) handsOn = true;
                yield return null;
            }

            // ---------- 3) mira, ajusta e treina até completar o tempo ----------
            float remaining = Mathf.Max(0.9f, total - (Time.time - startTime));
            Vector3 firstTarget = targets.Count > 0 ? (targets[0] - ball) : dir; firstTarget.y = 0f;
            float a0 = Mathf.Atan2(firstTarget.z, firstTarget.x) * Mathf.Rad2Deg;
            float a1 = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
            t = 0f;
            while (t < remaining)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / remaining);
                // varre a mira da primeira bola até a direção escolhida, com pequenos ajustes
                float sweep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.55f, u));
                float jitter = Mathf.Sin(t * 5f) * (1f - sweep) * 2.5f + Mathf.Sin(t * 11f) * 0.25f * (1f - u);
                float a = Mathf.LerpAngle(a0, a1, sweep) + jitter;
                Vector3 d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0f, Mathf.Sin(a * Mathf.Deg2Rad));
                curDir = d;
                yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-10f * Time.deltaTime));
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                Vector3 h = ShotStance.Hips(ball, d, out float br);
                transform.position = Vector3.Lerp(transform.position, new Vector3(h.x, 0f, h.z), 1f - Mathf.Exp(-9f * Time.deltaTime));
                curBridge = Mathf.Lerp(curBridge, br, 1f - Mathf.Exp(-8f * Time.deltaTime));
                // dois treinos de tacada proporcionais à força escolhida, na parte final
                float stroke = u < 0.5f ? 0f : Mathf.Abs(Mathf.Sin((u - 0.5f) / 0.5f * Mathf.PI * 2f)) * (0.06f + power * 0.12f);
                cue.Pose(ball, d, 0.03f + stroke);
                body.lookPoint = ball + d * 0.5f;
                yield return null;
            }
            curDir = dir; cue.Pose(ball, dir, 0.03f + power * 0.1f);
        }

        /// <summary>Chamado logo depois de o taco disparar: segura a pose, relaxa e volta ao canto.</summary>
        public void AfterShot()
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(AfterShotRoutine());
        }

        IEnumerator AfterShotRoutine()
        {
            yield return new WaitForSeconds(1.1f);
            handsOn = false;
            body.ReleaseHand(0); body.ReleaseHand(1);
            float from = body.bend, t = 0f;
            while (t < 0.7f) { t += Time.deltaTime; body.bend = Mathf.Lerp(from, 0f, Mathf.SmoothStep(0f, 1f, t / 0.7f)); yield return null; }
            body.bend = 0f; body.freezeWalk = false;
            pose = Pose.Inspect;
            yield return WalkTo(idleSpot, walkSpeed);
            Vector3 c = -idleSpot; c.y = 0f;
            float want = Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg, tt = 0f, y0 = yaw;
            while (tt < 0.6f) { tt += Time.deltaTime; yaw = Mathf.LerpAngle(y0, want, tt / 0.6f); transform.rotation = Quaternion.Euler(0f, yaw, 0f); yield return null; }
            pose = Pose.Idle; Busy = false; hasGaze = false; gazeTimer = 0.5f;
            routine = null;
        }

        // ------------------------------------------------------------------ auxiliares
        IEnumerator Observe(List<Vector3> targets, float seconds, float lean, bool chinGesture)
        {
            float t = 0f; int idx = 0; float nextLook = 0f;
            Vector3 look = targets.Count > 0 ? targets[0] : Vector3.zero;
            float startBend = body.bend;
            chin = chinGesture;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (t >= nextLook && targets.Count > 0) { look = targets[idx % targets.Count]; idx++; nextLook = t + Random.Range(0.6f, 1.2f); }
                Vector3 p = look + Vector3.up * 0.03f;
                body.lookPoint = Vector3.Lerp(body.lookPoint, p, 1f - Mathf.Exp(-6f * Time.deltaTime));
                Vector3 d = look - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.05f) { yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 70f * Time.deltaTime); transform.rotation = Quaternion.Euler(0f, yaw, 0f); }
                body.bend = Mathf.Lerp(body.bend, lean + Mathf.Sin(t * 1.3f) * 2f, 1f - Mathf.Exp(-3f * Time.deltaTime));
                body.tapRight = (!chinGesture && t > seconds * 0.5f) ? Mathf.Max(0f, Mathf.Sin(t * 10f)) * 8f : 0f;
                yield return null;
            }
            body.tapRight = 0f; chin = false;
            body.ReleaseHand(1);
        }

        IEnumerator WalkTo(Vector3 target, float speed)
        {
            target.y = 0f;
            var path = TableRing.Path(transform.position, target);
            body.freezeWalk = false;
            foreach (var wp in path)
            {
                while (true)
                {
                    Vector3 to = wp - transform.position; to.y = 0f;
                    if (to.magnitude < 0.05f) break;
                    float dt = Time.deltaTime;
                    transform.position += to.normalized * Mathf.Min(speed * dt, to.magnitude);
                    yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 260f * dt);
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    body.bend = Mathf.MoveTowards(body.bend, 0f, 40f * dt);
                    body.lookPoint = Vector3.Lerp(body.lookPoint, MatchManager.Instance != null ? MatchManager.Instance.CueBall.Body.position : target, 0.1f);
                    yield return null;
                }
            }
        }
    }
}
