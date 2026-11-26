using System.Collections;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Liga os EVENTOS REAIS do jogo (turno, tacada, caçapa, falta, erro, vitória, derrota, tempo de espera) às expressões
    /// dos personagens. Nada aqui é aleatório: cada reação corresponde a um acontecimento da partida.
    /// Índice 0 = Jogador, 1 = Zé do Taco (quando a partida é contra o computador).
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class ExpressionDirector : MonoBehaviour
    {
        public static ExpressionDirector Instance { get; private set; }

        public CharacterExpressionController player;
        public CharacterExpressionController ze;
        [Tooltip("Segundos de vez do jogador sem agir até ele mostrar tédio/impaciência.")]
        public float playerBoredAfter = 14f;
        public bool captions = true;
        public bool playerCaptions = true;

        TurnManager tm;
        OpponentTaunts taunts;
        bool subscribed, matchOverActive;
        int shooter = -1;
        bool scored, fouled;
        float waited;
        bool boredShown;
        float lastScoreReact = -10f, lastCaption = -10f;

        static readonly string[] ZeHit = { "Até a bola me obedece!", "Isso aí é arte, rapaz.", "Anota aí no caderninho!", "Fácil, fácil... de novo." };
        static readonly string[] ZeMiss = { "A mesa tá torta!", "Foi o giz, o giz tá velho.", "Quase! Quase conta, né?", "Essa bola me traiu!" };
        static readonly string[] ZeFoul = { "Eita! Esse taco tem vida própria!", "Ninguém viu, tá? Ninguém viu." };
        static readonly string[] ZeSurprised = { "Sorte de principiante!", "Foi o vento, só pode.", "Humpf... acontece." };
        static readonly string[] ZeSmug = { "Hehe... assim eu gosto.", "Ih, quase, hein?" };
        static readonly string[] ZeLost = { "Revanche! Eu exijo revanche!", "Foi sorte... muita sorte!", "O taco estava torto, juro!" };
        static readonly string[] ZeWon = { "Haha! Perdeu, perdeu!", "Mais uma pro Zé!", "Volta quando crescer!" };
        static readonly string[] PlHit = { "Boa tacada!", "É isso!", "Isso!" };
        static readonly string[] PlMiss = { "Ahh... quase.", "Essa doeu." };
        static readonly string[] PlFoul = { "Ops.", "Eita." };

        void Awake() { Instance = this; }

        void Start()
        {
            Resolve();
            tm = TurnManager.Instance;
            taunts = OpponentTaunts.Instance;
            Subscribe();
            // estado inicial (a primeira vez já foi sinalizada antes de este script assinar os eventos)
            if (tm != null) ApplyTurnBases(tm.CurrentPlayer);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unsubscribe();
        }

        void Resolve()
        {
            var all = Object.FindObjectsByType<CharacterExpressionController>(FindObjectsSortMode.None);
            foreach (var c in all)
            {
                if (c.isOpponent) { if (ze == null) ze = c; }
                else if (player == null) player = c;
            }
        }

        void Subscribe()
        {
            if (subscribed || tm == null) return;
            subscribed = true;
            tm.TurnStarted += OnTurnStarted;
            tm.ShotTaken += OnShotTaken;
            tm.BallScored += OnBallScored;
            tm.FoulCommitted += OnFoul;
            tm.RoundWon += OnRoundWon;
            tm.MatchWon += OnMatchWon;
            if (taunts != null) taunts.BeatFired += OnImpatience;
        }

        void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            if (tm != null)
            {
                tm.TurnStarted -= OnTurnStarted;
                tm.ShotTaken -= OnShotTaken;
                tm.BallScored -= OnBallScored;
                tm.FoulCommitted -= OnFoul;
                tm.RoundWon -= OnRoundWon;
                tm.MatchWon -= OnMatchWon;
            }
            if (taunts != null) taunts.BeatFired -= OnImpatience;
        }

        CharacterExpressionController C(int idx)
        {
            if (idx == 0) return player;
            return (tm != null && tm.VsComputer) ? ze : null;
        }

        string Name(int idx) { return tm != null ? tm.PlayerName(idx) : (idx == 0 ? "VOCÊ" : "ZÉ DO TACO"); }

        void ApplyTurnBases(int current)
        {
            var cur = C(current); var oth = C(1 - current);
            if (cur != null) cur.SetBase(ExpressionMood.Focused);      // na própria vez: concentrado
            if (oth != null) oth.SetBase(ExpressionMood.Neutral);      // esperando: relaxado, olhando o jogo
        }

        // ------------------------------------------------------------------ espera do jogador
        void Update()
        {
            if (tm == null || player == null) return;
            if (!tm.IsHumanTurn || tm.CurrentPlayer != 0) { waited = 0f; return; }
            var shots = ShotController.Instance;
            if (shots != null && (shots.Charging || shots.Shooting)) { waited = 0f; return; }
            waited += Time.deltaTime;
            if (!boredShown && waited >= playerBoredAfter)
            {
                boredShown = true;
                player.SetBase(ExpressionMood.Bored);
            }
        }

        // ------------------------------------------------------------------ eventos
        void OnTurnStarted(int p)
        {
            // a vez passou sem ponto e sem falta: o jogador anterior errou a tacada
            if (shooter >= 0 && !scored && !fouled && p != shooter) ReactMiss(shooter, null);
            shooter = -1; scored = false; fouled = false;
            waited = 0f; boredShown = false;

            if (matchOverActive)
            {
                // revanche: limpa as reações de fim de partida
                matchOverActive = false;
                if (player != null) player.ClearHold();
                if (ze != null) ze.ClearHold();
            }
            ApplyTurnBases(p);
        }

        void OnShotTaken()
        {
            shooter = tm.CurrentPlayer; scored = false; fouled = false;
            waited = 0f; boredShown = false;
            var s = C(shooter); var o = C(1 - shooter);
            if (s != null) s.SetBase(ExpressionMood.Focused);
            if (o != null) o.SetBase(ExpressionMood.Focused);          // quem espera acompanha a bola com atenção
        }

        void OnBallScored(int p, BallController ball)
        {
            scored = true;
            if (Time.time - lastScoreReact < 0.6f) return;             // várias bolas na mesma tacada: uma reação só
            lastScoreReact = Time.time;
            ReactGood(p);
        }

        void OnFoul(int p, string reason)
        {
            fouled = true;
            ReactMiss(p, reason);
        }

        void OnRoundWon(int winner)
        {
            var w = C(winner); var l = C(1 - winner);
            if (w != null) { w.SetMood(ExpressionMood.Happy, 3.5f); w.Celebrate(); }
            if (l != null) l.SetMood(ExpressionMood.Frustrated, 3.5f);
        }

        void OnMatchWon(int winner)
        {
            matchOverActive = true;
            var w = C(winner); var l = C(1 - winner);
            if (w != null) { w.SetBase(ExpressionMood.Happy); w.SetMood(ExpressionMood.Happy, 600f); w.Celebrate(2.4f); }
            if (l != null) { l.SetBase(ExpressionMood.Defeated); l.SetMood(ExpressionMood.Defeated, 600f); }

            if (tm.VsComputer)
            {
                if (winner == 1) Say(tm.PlayerName(1), Pick(ZeWon), 1.2f);
                else Say(tm.PlayerName(1), Pick(ZeLost), 1.2f);
            }
        }

        void OnImpatience(int stage, int variation)
        {
            // o Zé perde a paciência por causa da demora do jogador
            if (ze == null) return;
            ze.SetBase(stage >= 2 ? ExpressionMood.Angry : ExpressionMood.Impatient);
            ze.SetMood(stage >= 1 ? ExpressionMood.Angry : ExpressionMood.Impatient, 2.4f);
        }

        // ------------------------------------------------------------------ reações
        void ReactGood(int p)
        {
            var s = C(p); var o = C(1 - p);
            if (s != null)
            {
                if (s.isOpponent) { s.SetMood(ExpressionMood.Smug, 3.0f); s.Celebrate(); }
                else s.SetMood(ExpressionMood.Happy, 2.6f);
            }
            if (o != null) o.React(ExpressionMood.Surprised, 0.8f, ExpressionMood.Frustrated, 2.0f);
            if (o != null && !o.isOpponent) o.Flinch();

            if (tm != null && tm.VsComputer)
            {
                if (p == 1) Say(Name(1), Pick(ZeHit), 0.6f);
                else
                {
                    if (playerCaptions) Say(Name(0), Pick(PlHit), 0.3f);
                    Say(Name(1), Pick(ZeSurprised), 2.4f);
                }
            }
        }

        void ReactMiss(int p, string foulReason)
        {
            bool foul = foulReason != null;
            var s = C(p); var o = C(1 - p);
            if (s != null)
            {
                if (foul) s.React(ExpressionMood.Surprised, 0.9f, ExpressionMood.Frustrated, 2.0f);
                else s.SetMood(ExpressionMood.Frustrated, 2.4f);
                s.ShakeHead();
            }
            if (o != null) o.SetMood(ExpressionMood.Smug, 2.2f);

            if (tm != null && tm.VsComputer)
            {
                if (p == 1) Say(Name(1), Pick(foul ? ZeFoul : ZeMiss), 0.5f);
                else
                {
                    if (playerCaptions) Say(Name(0), Pick(foul ? PlFoul : PlMiss), 0.3f);
                    Say(Name(1), Pick(ZeSmug), 2.4f);
                }
            }
        }

        // ------------------------------------------------------------------ legendas curtas
        static string Pick(string[] pool) { return pool[Random.Range(0, pool.Length)]; }

        void Say(string who, string line, float delay)
        {
            if (!captions) return;
            StartCoroutine(SayRoutine(who, line, delay));
        }

        IEnumerator SayRoutine(string who, string line, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var hud = GameHud.Instance;
            if (hud == null) yield break;
            lastCaption = Time.time;
            hud.ShowDialogue(who, line, 2.2f);
        }
    }
}
