using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TacoTorto.Core;

namespace TacoTorto.Game
{
    public enum PowerUpType { FourthBall = 0, Blindness = 1, InvertedShot = 2 }

    /// <summary>
    /// Sistema de power-ups do Bolinho. Bolas neon aparecem na mesa; qualquer bola válida que encosta numa delas concede um poder
    /// aleatório ao jogador da vez (a tacada conta normalmente, sem jogada extra). Cada jogador guarda UM poder e o ativa com ESPAÇO
    /// no início da própria vez. A IA usa o mesmo sistema (AiTurnRoutine) e as mesmas regras.
    ///   - Quarta Bola: cinemática; a bola cai, quica e entra na partida; enquanto existir, cada tacada tem 50% de sair invertida.
    ///   - Cegueira: o adversário joga a próxima tacada vendo só taco e bolas (animação de pálpebras).
    ///   - Tacada Invertida: a próxima tacada do adversário tem o desvio da mira espelhado. Ele só recebe um aviso genérico.
    /// O componente é criado sozinho ao carregar uma cena com MatchManager (nenhuma cena precisa ser editada).
    /// </summary>
    public class PowerUpManager : MonoBehaviour
    {
        public static PowerUpManager Instance { get; private set; }
        /// <summary>true durante a cinemática de um poder (nenhuma tacada, mira ou ação da IA acontece).</summary>
        public static bool Busy { get { return Instance != null && Instance.busy; } }
        public static bool BlindActive { get { return Instance != null && Instance.blindActive; } }
        public static bool HideAim { get { return Busy || BlindActive; } }

        // ---------------- configuração ----------------
        const float SpawnChance = 0.55f;          // chance de surgir uma bola neon a cada vez, se não houver nenhuma
        const int MinTurnsBetweenSpawns = 2;
        const int MaxOrbs = 1;
        const int InvertedShots = 1;              // quantas tacadas do alvo saem invertidas
        const float BlindMaxSeconds = 40f;        // teto de segurança da cegueira (ela termina antes, na tacada)
        const float FourthBallInvertChance = 0.5f;
        const float OrbTriggerRadius = 0.05f;
        const int BlindLayer = 30;                // camada livre usada só enquanto a cegueira está ativa

        public event Action<int, PowerUpType> Received;   // jogador, poder obtido
        public event Action<int> HeldChanged;             // jogador
        public bool FourthBallActive { get { return mm != null && mm.HasExtraBall; } }

        TurnManager tm; MatchManager mm; ShotController shots; PlayerController pc; PowerUpHud hud;
        readonly PowerUpType?[] held = new PowerUpType?[2];
        readonly int[] invertLeft = new int[2];
        readonly int[] blindLeft = new int[2];
        readonly List<PowerOrb> orbs = new List<PowerOrb>();
        int turnsSinceSpawn;
        bool busy, blindActive;
        float busySince = -1f;
        float blindEnd;
        Coroutine blindRoutine;
        Material orbMaterial;
        PhysicsMaterial bouncy;

        public PowerUpType? Held(int player) { return player >= 0 && player < 2 ? held[player] : null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            if (UnityEngine.Object.FindAnyObjectByType<MatchManager>() == null) return;
            new GameObject("PowerUps").AddComponent<PowerUpManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            tm = TurnManager.Instance; mm = MatchManager.Instance; shots = ShotController.Instance; pc = PlayerController.Instance;
            var gh = GameHud.Instance;
            hud = PowerUpHud.Create(gh != null ? gh.DisplayFont : null, gh != null ? gh.BodyFont : null, gh != null ? gh.LabelFont : null);
            hud.transform.SetParent(transform, false);
            bouncy = new PhysicsMaterial("TT_Quicante") { bounciness = 0.55f, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.2f, staticFriction = 0.2f, frictionCombine = PhysicsMaterialCombine.Minimum };
            if (tm == null || mm == null) { enabled = false; return; }
            tm.TurnStarted += OnTurnStarted;
            tm.RoundStarted += OnRoundStarted;
            tm.ShotTaken += OnShotTaken;
            tm.MatchWon += OnMatchWon;
        }

        void OnDestroy()
        {
            if (tm != null) { tm.TurnStarted -= OnTurnStarted; tm.RoundStarted -= OnRoundStarted; tm.ShotTaken -= OnShotTaken; tm.MatchWon -= OnMatchWon; }
            if (blindActive) ApplyBlindState(false);
            if (Instance == this) Instance = null;
        }

        // ---------------- eventos da partida ----------------
        void OnRoundStarted()
        {
            ClearOrbs();
            if (tm.Round == 1) // partida nova (início ou revanche): ninguém começa com poder ou efeito
            {
                held[0] = held[1] = null; invertLeft[0] = invertLeft[1] = 0; blindLeft[0] = blindLeft[1] = 0;
                if (hud != null) hud.SetPower(null, false);
            }
            turnsSinceSpawn = 0;
        }

        void OnMatchWon(int winner) { ClearOrbs(); if (blindActive) EndBlindNow(); }

        void OnTurnStarted(int player)
        {
            if (blindActive && !(blindLeft[player] > 0 && !tm.IsCpuTurn)) EndBlindNow();
            turnsSinceSpawn++;
            TrySpawnOrb();

            if (!tm.IsCpuTurn)
            {
                if (!tm.VsComputer && hud != null) hud.SetPower(held[player], false);
                if (invertLeft[player] > 0 && hud != null) { hud.Toast("Você foi afetado por um poder desconhecido…"); AudioManager.Notify(); }
                if (blindLeft[player] > 0) StartCoroutine(BlindWhenAiming(player));
            }
        }

        void OnShotTaken()
        {
            if (blindActive) EndBlindNow(consume: true);
        }

        // ---------------- entrada ----------------
        void Update()
        {
            if (blindActive && Time.time > blindEnd) EndBlindNow(consume: true);
            // rede de segurança: nenhuma animação de poder dura tanto; se o bloqueio ficou preso, libera o jogo
            if (!busy) busySince = -1f;
            else if (busySince < 0f) busySince = Time.time;
            else if (Time.time - busySince > 25f)
            {
                Debug.LogWarning("[PowerUpManager] bloqueio de poder preso por 25 s: liberando.");
                busy = false; busySince = -1f;
                var cdr = CameraDirector.Instance; if (cdr != null && cdr.Cinematic) cdr.EndCinematic();
                if (blindActive) ApplyBlindState(false);
            }
            if (hud != null)
            {
                hud.SetBadge(FourthBallActive && !blindActive, "BOLA 4 EM JOGO   •   CADA TACADA:  50% NORMAL   /   50% INVERTIDA");
            }

            var kb = Keyboard.current;
            if (kb == null || !kb.spaceKey.wasPressedThisFrame) return;
            if (!CanHumanUse()) return;
            StartCoroutine(UsePower(tm.CurrentPlayer));
        }

        bool CanHumanUse()
        {
            if (tm == null || busy || blindActive || tm.IsCpuTurn || !tm.IsHumanTurn || Time.timeScale <= 0f) return false;
            if (!held[tm.CurrentPlayer].HasValue) return false;
            if (shots != null && (shots.Charging || shots.Shooting)) return false;
            if (Jukebox.IsOpen) return false;
            if (pc != null && (pc.UiOpen || pc.State == PlayerState.Cutscene)) return false;
            if (mm.ShotInProgress || mm.AnyBallMoving()) return false;
            if (held[tm.CurrentPlayer].Value == PowerUpType.FourthBall && mm.HasExtraBall)
            {
                if (hud != null) hud.Toast("Já existe uma quarta bola na mesa.");
                return false;
            }
            return true;
        }

        // ---------------- uso dos poderes ----------------
        IEnumerator UsePower(int p)
        {
            if (!held[p].HasValue || busy) yield break;
            var type = held[p].Value;
            held[p] = null;
            if (p == 0 || !tm.VsComputer) { if (hud != null) hud.SetPower(null, false); }
            HeldChanged?.Invoke(p);
            AudioManager.PowerUpActivate();
            var gh = GameHud.Instance;
            bool mine = !tm.IsCpuTurn;

            switch (type)
            {
                case PowerUpType.FourthBall:
                    if (gh != null) gh.Banner("QUARTA BOLA!\n50% tacada normal  •  50% tacada invertida", PowerUpHud.ColorOf(type), 3.2f);
                    yield return FourthBallRoutine();
                    break;
                case PowerUpType.Blindness:
                    blindLeft[1 - p]++;
                    if (mine && gh != null) gh.Banner("CEGUEIRA lançada no adversário", PowerUpHud.ColorOf(type), 2.2f);
                    break;
                case PowerUpType.InvertedShot:
                    invertLeft[1 - p] += InvertedShots;
                    if (mine && gh != null) gh.Banner("TACADA INVERTIDA lançada no adversário", PowerUpHud.ColorOf(type), 2.2f);
                    break;
            }
        }

        // ---------------- IA ----------------
        public static IEnumerator AiTurnRoutine()
        {
            if (Instance == null) yield break;
            // roda no próprio gerente: se a corrotina da IA for interrompida, o poder (câmera/bloqueio) não fica pela metade
            yield return Instance.StartCoroutine(Instance.AiRoutine());
        }

        IEnumerator AiRoutine()
        {
            if (tm == null || !tm.IsCpuTurn || busy) yield break;
            int p = tm.CurrentPlayer;
            if (!held[p].HasValue) yield break;
            var t = held[p].Value;
            bool behind = tm.Scores[p] < tm.Scores[1 - p] || tm.RoundWins[p] < tm.RoundWins[1 - p];
            bool use;
            switch (t)
            {
                case PowerUpType.FourthBall: use = !mm.HasExtraBall && UnityEngine.Random.value < (behind ? 0.75f : 0.4f); break;
                case PowerUpType.Blindness: use = blindLeft[1 - p] == 0 && UnityEngine.Random.value < 0.7f; break;
                default: use = invertLeft[1 - p] == 0 && UnityEngine.Random.value < 0.7f; break;
            }
            if (!use) yield break;
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.6f, 1.4f));
            while (Time.timeScale <= 0f || mm.AnyBallMoving()) yield return null;
            yield return UsePower(p);
        }

        /// <summary>Quanto a mira do computador piora (cegueira): multiplica o erro angular.</summary>
        public static float CpuSigmaMultiplier()
        {
            var i = Instance;
            if (i == null || i.tm == null || !i.tm.IsCpuTurn) return 1f;
            return i.blindLeft[i.tm.CurrentPlayer] > 0 ? 4f : 1f;
        }

        /// <summary>Bônus de pontuação para tacadas da IA cujo caminho passa por uma bola neon.</summary>
        public static float OrbBonus(Vector3 cue, Vector3 ghost, Vector3 target, Vector3 pocket)
        {
            var i = Instance;
            if (i == null || i.orbs.Count == 0) return 0f;
            foreach (var o in i.orbs)
            {
                if (o == null || o.Collected) continue;
                Vector3 op = o.BasePos;
                if (SegDist(op, cue, ghost) < 0.05f || SegDist(op, target, pocket) < 0.05f) return 1.3f;
            }
            return 0f;
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            a.y = b.y = p.y = 0f;
            Vector3 ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return (p - (a + ab * t)).magnitude;
        }

        // ---------------- modificação da tacada ----------------
        /// <summary>
        /// Chamado a cada tacada (jogador ou IA). Devolve a direção efetiva. O sorteio da Quarta Bola é feito aqui, uma vez por tacada.
        /// </summary>
        public Vector3 ModifyShot(int shooter, Vector3 dir, Vector3 reference)
        {
            dir.y = 0f; dir.Normalize();
            Vector3 d = dir;
            if (shooter >= 0 && shooter < 2)
            {
                if (invertLeft[shooter] > 0)
                {
                    invertLeft[shooter]--;
                    d = Mirror(d, reference);
                }
                if (tm != null && tm.IsCpuTurn && blindLeft[shooter] > 0) blindLeft[shooter]--;
            }
            if (mm != null && mm.HasExtraBall && UnityEngine.Random.value < FourthBallInvertChance) d = -d;
            return d;
        }

        /// <summary>Espelha o desvio da mira em relação à direção de referência (no mundo 3D, em torno do eixo vertical).</summary>
        static Vector3 Mirror(Vector3 dir, Vector3 reference)
        {
            float a = Mathf.Atan2(dir.z, dir.x), r = Mathf.Atan2(reference.z, reference.x);
            float m = 2f * r - a;
            return new Vector3(Mathf.Cos(m), 0f, Mathf.Sin(m));
        }

        // ---------------- bolas neon ----------------
        Material OrbMaterial()
        {
            if (orbMaterial != null) return orbMaterial;
            Material src = null;
            if (mm.CueBall != null) { var r = mm.CueBall.GetComponentInChildren<Renderer>(); if (r != null) src = r.sharedMaterial; }
            orbMaterial = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            orbMaterial.name = "mat_powerup_neon";
            if (orbMaterial.HasProperty("_BaseMap")) orbMaterial.SetTexture("_BaseMap", null);
            if (orbMaterial.HasProperty("_Smoothness")) orbMaterial.SetFloat("_Smoothness", 0.95f);
            if (orbMaterial.HasProperty("_Metallic")) orbMaterial.SetFloat("_Metallic", 0f);
            orbMaterial.EnableKeyword("_EMISSION");
            orbMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return orbMaterial;
        }

        void TrySpawnOrb()
        {
            if (orbs.Count >= MaxOrbs || turnsSinceSpawn < MinTurnsBetweenSpawns || busy) return;
            if (UnityEngine.Random.value > SpawnChance) return;
            Vector3 pos;
            if (!FindFreeSpot(0.12f, 0.34f, out pos)) return;
            var go = new GameObject("BolaNeon");
            go.transform.position = pos;
            var orb = go.AddComponent<PowerOrb>();
            orb.Init(this, pos, OrbMaterial(), OrbTriggerRadius);
            orbs.Add(orb);
            turnsSinceSpawn = 0;
        }

        /// <summary>Procura um ponto na mesa longe de bolas, caçapas e bordas (alcançável por qualquer bola).</summary>
        bool FindFreeSpot(float ballClear, float pocketClear, out Vector3 spot)
        {
            spot = Vector3.zero;
            for (int i = 0; i < 60; i++)
            {
                float x = UnityEngine.Random.Range(-TableLayout.HalfX + 0.26f, TableLayout.HalfX - 0.26f);
                float z = UnityEngine.Random.Range(-TableLayout.HalfZ + 0.19f, TableLayout.HalfZ - 0.19f);
                var p = new Vector3(x, TableLayout.BallY, z);
                bool ok = true;
                foreach (var pk in TableLayout.PocketPositions)
                    if (Flat(pk, p) < pocketClear) { ok = false; break; }
                if (!ok) continue;
                if (mm.CueBall != null && mm.CueBall.IsOnTable && Flat(mm.CueBall.Body.position, p) < ballClear) continue;
                foreach (var b in mm.ColoredBalls) if (b != null && b.IsOnTable && Flat(b.Body.position, p) < ballClear) { ok = false; break; }
                if (!ok) continue;
                foreach (var o in orbs) if (o != null && Flat(o.BasePos, p) < 0.25f) { ok = false; break; }
                if (!ok) continue;
                spot = p; return true;
            }
            return false;
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

        void ClearOrbs()
        {
            foreach (var o in orbs) if (o != null) Destroy(o.gameObject);
            orbs.Clear();
        }

        /// <summary>Chamado pela bola neon quando uma bola válida encosta nela. Concede o poder ao jogador da vez.</summary>
        internal void OnOrbHit(PowerOrb orb, BallController ball)
        {
            if (orb.Collected || tm == null) return;
            if (tm.Phase != TurnPhase.ShotRunning) return; // só conta durante a tacada (a bola só tem a posição ocupada quando nada se move)
            orb.Collect();
            orbs.Remove(orb);
            int player = tm.CurrentPlayer;
            var type = (PowerUpType)UnityEngine.Random.Range(0, 3);
            held[player] = type;
            AudioManager.PowerUpCollect();
            bool humanOwner = !(tm.VsComputer && player == 1);
            if (humanOwner && hud != null) hud.SetPower(type, true);
            else if (GameHud.Instance != null) GameHud.Instance.Banner(tm.PlayerName(player) + " pegou um poder!", new Color(1f, 0.78f, 0.35f), 1.8f);
            Received?.Invoke(player, type);
            HeldChanged?.Invoke(player);
        }

        // ---------------- Quarta Bola (cinemática) ----------------
        IEnumerator FourthBallRoutine()
        {
            busy = true;
            var cd = CameraDirector.Instance;
            Vector3 spot;
            if (!FindFreeSpot(0.14f, 0.40f, out spot)) spot = new Vector3(0f, TableLayout.BallY, 0f);

            // protótipo: copia uma bola de jogo (física, collider e escala corretas)
            BallController proto = null;
            foreach (var b in mm.ColoredBalls) if (b != null && b.IsOnTable) { proto = b; break; }
            if (proto == null) proto = mm.CueBall;
            var go = Instantiate(proto.gameObject);
            go.name = "Bola4";
            go.SetActive(true);
            var ball = go.GetComponent<BallController>();
            ball.kind = BallKind.Colored; ball.number = 4;
            ball.Body.isKinematic = true;
            ball.PlaceAt(spot);
            ball.Body.isKinematic = true;
            Skin(go);

            float startY = TableLayout.FeltY + 0.95f;
            Vector3 hover = new Vector3(spot.x, startY, spot.z);
            ball.Body.position = hover; go.transform.position = hover;
            Vector3 fullScale = go.transform.localScale;
            go.transform.localScale = Vector3.zero;

            var glow = new GameObject("Brilho").AddComponent<Light>();
            glow.transform.SetParent(go.transform, false);
            glow.type = LightType.Point; glow.color = PowerUpHud.ColorOf(PowerUpType.FourthBall); glow.range = 1.6f; glow.intensity = 3f;

            // posição da câmera: do lado do jogador, sem atravessar paredes
            Vector3 playerPos = pc != null ? pc.transform.position : spot + Vector3.back;
            Vector3 toCam = playerPos - spot; toCam.y = 0f;
            if (toCam.sqrMagnitude < 0.05f) toCam = Vector3.back;
            toCam.Normalize();
            float dist = 1.15f;
            Vector3 camBase = spot; camBase.y = TableLayout.FeltY + 0.75f;
            dist = Mathf.Min(dist, CameraDirector.ClipDistance(camBase, toCam, dist, 0.15f, pc != null ? pc.transform : null));
            Vector3 camXZ = spot + toCam * Mathf.Max(0.45f, dist);

            if (cd != null) cd.BeginCinematic();
            Action<float, Vector3> pose = (fall, ballPos) =>
            {
                if (cd == null) return;
                float cy = Mathf.Lerp(TableLayout.FeltY + 0.78f, TableLayout.FeltY + 0.40f, fall);
                Vector3 cp = new Vector3(camXZ.x, cy, camXZ.z);
                Vector3 look = Vector3.Lerp(ballPos, new Vector3(spot.x, TableLayout.FeltY + 0.1f, spot.z), 0.12f);
                cd.SetCinematicPose(cp, Quaternion.LookRotation(look - cp, Vector3.up), Mathf.Lerp(50f, 44f, fall));
            };

            // 1) a bola surge brilhando acima da mesa enquanto a câmera se prepara
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.8f));
                go.transform.localScale = fullScale * Mathf.Min(1.15f, k * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)));
                hover.y = startY + Mathf.Sin(t * 6f) * 0.01f;
                ball.Body.position = hover; go.transform.position = hover;
                go.transform.Rotate(0f, 180f * Time.deltaTime, 0f);
                glow.intensity = 3f + Mathf.Sin(t * 14f);
                pose(0f, hover);
                yield return null;
            }
            go.transform.localScale = fullScale;

            // 2) queda livre com física: quica no feltro
            mm.AddExtraBall(ball);
            ball.BeginDrop(bouncy);
            bool impacted = false; float sinceImpact = 0f, quiet = 0f, total = 0f, prevVy = -0.1f;
            while (total < 7f)
            {
                total += Time.deltaTime;
                Vector3 bp = ball.Body.position;
                float vy = ball.Body.linearVelocity.y;
                float fall = Mathf.InverseLerp(startY, TableLayout.BallY, bp.y);
                pose(1f - Mathf.Clamp01(fall), bp);
                glow.intensity = Mathf.MoveTowards(glow.intensity, 0.6f, Time.deltaTime * 3f);

                bool touching = bp.y <= TableLayout.BallY + 0.012f;
                if (touching && prevVy < -0.6f)
                {
                    if (!impacted) { impacted = true; if (cd != null) cd.Shake(0.014f, 0.8f); AudioManager.Impact(); }
                    else AudioManager.BallClick(Mathf.Clamp01(-prevVy / 3f) * 0.6f);
                }
                prevVy = vy;
                if (impacted)
                {
                    sinceImpact += Time.deltaTime;
                    bool still = bp.y < TableLayout.BallY + 0.006f && Mathf.Abs(vy) < 0.12f;
                    quiet = still ? quiet + Time.deltaTime : 0f;
                    if (quiet > 0.25f || sinceImpact > 4.5f) break;
                }
                yield return null;
            }
            ball.EndDrop();
            Destroy(glow.gameObject);

            // 3) respiro e volta suave da câmera
            Vector3 fin = ball.Body.position;
            for (float w = 0f; w < 0.6f; w += Time.deltaTime) { pose(1f, fin); yield return null; }
            if (cd != null) cd.EndCinematic();
            yield return new WaitForSeconds(1.0f);
            busy = false;
            Changed();
        }

        void Changed() { HeldChanged?.Invoke(tm != null ? tm.CurrentPlayer : 0); }

        void Skin(GameObject ball)
        {
            var m = new Material(OrbMaterial());
            var c = PowerUpHud.ColorOf(PowerUpType.FourthBall);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(Color.white, c, 0.55f));
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.Lerp(Color.white, c, 0.55f));
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 0.9f);
            foreach (var r in ball.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
        }

        // ---------------- Cegueira ----------------
        IEnumerator BlindWhenAiming(int player)
        {
            float guard = 0f;
            while (guard < 25f && tm != null && tm.CurrentPlayer == player && blindLeft[player] > 0)
            {
                if (shots != null && shots.Aiming && pc != null && pc.State == PlayerState.Aim) break;
                guard += Time.deltaTime; yield return null;
            }
            if (tm == null || tm.CurrentPlayer != player || blindLeft[player] <= 0 || blindActive || tm.IsCpuTurn) yield break;
            yield return new WaitForSeconds(0.4f);
            if (blindRoutine != null) StopCoroutine(blindRoutine);
            blindRoutine = StartCoroutine(BlindStartRoutine());
        }

        IEnumerator BlindStartRoutine()
        {
            busy = true; // sem tacada durante a transição
            AudioManager.Blind();
            yield return hud.BlindClose();
            if (tm == null || tm.IsCpuTurn || tm.Phase != TurnPhase.Waiting) // a vez já passou enquanto a pálpebra fechava: não cega ninguém
            {
                yield return hud.BlindOpen(0.5f);
                busy = false; blindRoutine = null;
                yield break;
            }
            ApplyBlindState(true);
            blindEnd = Time.time + BlindMaxSeconds;
            yield return hud.BlindOpen(1.4f);
            busy = false;
            blindRoutine = null;
        }

        void EndBlindNow(bool consume = false)
        {
            if (!blindActive) return;
            if (consume && tm != null) { int p = tm.CurrentPlayer; if (blindLeft[p] > 0) blindLeft[p]--; }
            if (blindRoutine != null) { StopCoroutine(blindRoutine); busy = false; } // a transição de entrada foi cortada: libera a tacada
            blindRoutine = StartCoroutine(BlindEndRoutine());
        }

        IEnumerator BlindEndRoutine()
        {
            blindActive = false; // a mira volta a poder desenhar assim que a visão normal retornar
            yield return hud.QuickClose();
            ApplyBlindState(false);
            AudioManager.Notify();
            yield return hud.BlindOpen(0.8f);
            blindRoutine = null;
        }

        readonly Dictionary<Transform, int> savedLayers = new Dictionary<Transform, int>();
        int savedMask; CameraClearFlags savedFlags; Color savedBg; bool savedCamStored;

        /// <summary>Liga/desliga a visão de cegueira: a câmera só renderiza o taco e as bolas, sobre fundo preto, e o HUD some.</summary>
        void ApplyBlindState(bool on)
        {
            var cam = Camera.main;
            var gh = GameHud.Instance;
            if (on)
            {
                blindActive = true;
                if (cam != null)
                {
                    savedMask = cam.cullingMask; savedFlags = cam.clearFlags; savedBg = cam.backgroundColor; savedCamStored = true;
                    cam.cullingMask = 1 << BlindLayer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
                }
                savedLayers.Clear();
                if (mm.CueBall != null) SetLayerTree(mm.CueBall.transform);
                foreach (var b in mm.ColoredBalls) if (b != null) SetLayerTree(b.transform);
                if (shots != null && shots.Cue != null && shots.Cue.CueTransform != null) SetLayerTree(shots.Cue.CueTransform);
                if (gh != null) gh.SetBlindHud(true);
                if (hud != null) hud.SetHudVisible(false);
            }
            else
            {
                if (cam != null && savedCamStored) { cam.cullingMask = savedMask; cam.clearFlags = savedFlags; cam.backgroundColor = savedBg; }
                foreach (var kv in savedLayers) if (kv.Key != null) kv.Key.gameObject.layer = kv.Value;
                savedLayers.Clear();
                if (gh != null) gh.SetBlindHud(false);
                if (hud != null) hud.SetHudVisible(true);
                blindActive = false;
            }
        }

        void SetLayerTree(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!savedLayers.ContainsKey(t)) savedLayers[t] = t.gameObject.layer;
                t.gameObject.layer = BlindLayer;
            }
        }
    }

    /// <summary>Bola neon coletável: gatilho esférico + esfera emissiva animada. Qualquer BallController que encosta aciona o gerenciador.</summary>
    public class PowerOrb : MonoBehaviour
    {
        public bool Collected { get; private set; }
        public Vector3 BasePos { get; private set; }

        PowerUpManager owner; Material mat; Light lt; Transform visual;
        float born, seed; Color color = Color.white;

        public void Init(PowerUpManager o, Vector3 pos, Material baseMat, float triggerRadius)
        {
            owner = o; BasePos = pos; born = Time.time; seed = UnityEngine.Random.value;
            var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var col = gameObject.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = triggerRadius;

            var v = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual = v.transform; visual.SetParent(transform, false);
            var vc = v.GetComponent<Collider>(); if (vc != null) Destroy(vc);
            mat = new Material(baseMat);
            var r = v.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            visual.localScale = Vector3.zero;

            var lg = new GameObject("Luz");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = Vector3.up * 0.03f;
            lt = lg.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 0.7f; lt.intensity = 2.5f; lt.shadows = LightShadows.None;
            Paint(0f);
        }

        void Paint(float pulse)
        {
            color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.12f + seed, 1f), 0.8f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.Lerp(Color.black, color, 0.35f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.Lerp(Color.black, color, 0.35f));
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * (2.2f + pulse * 1.2f));
            if (lt != null) { lt.color = color; }
        }

        void Update()
        {
            if (Collected) return;
            float a = Time.time - born;
            float k = Mathf.Clamp01(a / 0.8f);
            float back = 1f + 2.4f * Mathf.Pow(k - 1f, 3f) + 1.4f * Mathf.Pow(k - 1f, 2f); // surge com leve estouro
            float pulse = Mathf.Sin(Time.time * 4f + seed * 6f);
            visual.localScale = Vector3.one * 0.06f * Mathf.Max(0f, back) * (1f + pulse * 0.04f);
            transform.position = BasePos + Vector3.up * (0.014f + Mathf.Sin(Time.time * 2.1f + seed * 6f) * 0.007f);
            visual.Rotate(0f, 70f * Time.deltaTime, 0f);
            if (lt != null) lt.intensity = Mathf.Lerp(6f, 2.2f, Mathf.Clamp01(a / 1.2f)) + pulse * 0.4f;
            Paint(pulse);
        }

        void OnTriggerEnter(Collider other)
        {
            if (Collected || owner == null) return;
            var b = other.GetComponentInParent<BallController>();
            if (b == null || !b.IsOnTable || b.Dropping) return;
            owner.OnOrbHit(this, b);
        }

        public void Collect()
        {
            if (Collected) return;
            Collected = true;
            var c = GetComponent<Collider>(); if (c != null) c.enabled = false; // não pode ser coletada duas vezes
            StartCoroutine(Burst());
        }

        IEnumerator Burst()
        {
            float t = 0f, dur = 0.4f; Vector3 s0 = visual.localScale;
            while (t < dur)
            {
                t += Time.deltaTime; float k = t / dur;
                visual.localScale = s0 * (1f + k * 2.2f);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * Mathf.Lerp(4f, 0f, k));
                if (lt != null) lt.intensity = Mathf.Lerp(8f, 0f, k);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
