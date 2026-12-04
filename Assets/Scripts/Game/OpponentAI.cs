using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TacoTorto.Core;

namespace TacoTorto.Game
{
    /// <summary>
    /// Jogador controlado pelo computador. Para cada colorida e cada caçapa calcula a posição da
    /// "bola fantasma", descarta caminhos bloqueados e cortes impossíveis, escolhe a melhor opção e
    /// aplica um erro de pontaria conforme a dificuldade.
    /// </summary>
    public class OpponentAI : MonoBehaviour
    {
        public static OpponentAI Instance { get; private set; }

        public bool Thinking { get; private set; }

        MatchManager mm;
        ShotController shots;
        Coroutine routine;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            mm = MatchManager.Instance;
            shots = ShotController.Instance;
            if (TurnManager.Instance != null) TurnManager.Instance.TurnStarted += OnTurnStarted;
        }

        void OnTurnStarted(int player)
        {
            if (routine != null) StopCoroutine(routine);
            Thinking = false;
            if (TurnManager.Instance.IsCpuTurn) routine = StartCoroutine(ZeController.Instance != null ? PlayTurnZe() : PlayTurn());
        }

        IEnumerator PlayTurn()
        {
            Thinking = true;
            // pausa "pensando" (a câmera cinematográfica mostra a mesa)
            yield return new WaitForSeconds(Random.Range(1.4f, 2.4f));
            while (mm.AnyBallMoving() || Time.timeScale == 0f) yield return null;
            yield return PowerUpManager.AiTurnRoutine();
            while (mm.AnyBallMoving() || Time.timeScale == 0f || PowerUpManager.Busy) yield return null;

            Vector3 dir; float power;
            ChooseShot(out dir, out power);

            // gira a mira suavemente até a direção escolhida e mostra o taco
            Vector3 current = (mm.ColoredBalls[0].Body.position - mm.CueBall.Body.position); current.y = 0f;
            float a0 = Mathf.Atan2(current.z, current.x);
            float a1 = Mathf.Atan2(dir.z, dir.x);
            float t = 0f, dur = 0.9f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float a = Mathf.LerpAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, t / dur)) * Mathf.Deg2Rad;
                shots.ShowCueForAI(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), power * 0.4f);
                yield return null;
            }
            yield return new WaitForSeconds(Random.Range(0.35f, 0.8f));

            Thinking = false;
            shots.ExecuteShot(dir, power);
        }

        /// <summary>Vez do Zé com corpo: pensa de 3 a 7 s examinando a mesa, se posiciona, treina e então taca.</summary>
        IEnumerator PlayTurnZe()
        {
            Thinking = true;
            while (mm.AnyBallMoving() || Time.timeScale == 0f) yield return null;
            yield return PowerUpManager.AiTurnRoutine();
            while (mm.AnyBallMoving() || Time.timeScale == 0f || PowerUpManager.Busy) yield return null;
            Vector3 dir; float power;
            ChooseShot(out dir, out power);
            float total = Random.Range(3f, 7f);
            yield return ZeController.Instance.ThinkAndSetup(total, dir, power);
            Thinking = false;
            shots.ExecuteShot(dir, power);
            ZeController.Instance.AfterShot();
        }

        void ChooseShot(out Vector3 dir, out float power)
        {
            Vector3 cue = mm.CueBall.Body.position;
            var options = new List<Option>();
            float r = TableLayout.BallRadius;

            foreach (var target in mm.ColoredBalls)
            {
                if (target == null || !target.IsOnTable) continue;
                Vector3 tp = target.Body.position;
                foreach (var pk in TableGeometry.Pockets)
                {
                    // alvo real: ponto da BOCA da caçapa com maior folga em relação às pontas das borrachas (não o centro visual)
                    Vector2 tgt; float clr;
                    if (!TableGeometry.PocketTarget(new Vector2(tp.x, tp.z), pk, out tgt, out clr)) continue;
                    Vector3 pocket = new Vector3(tgt.x, tp.y, tgt.y);
                    Vector3 n = pocket - tp; n.y = 0f;
                    float tpDist = n.magnitude; n /= tpDist;
                    Vector3 ghost = tp - n * (2f * r);
                    if (Mathf.Abs(ghost.x) > TableLayout.HalfX - r || Mathf.Abs(ghost.z) > TableLayout.HalfZ - r) continue; // a branca não chega lá
                    Vector3 aim = ghost - cue; aim.y = 0f;
                    float cueDist = aim.magnitude; aim /= cueDist;
                    float cut = Vector3.Dot(aim, n);
                    if (cut < 0.3f) continue;
                    if (!Clear(cue, ghost, target, r)) continue;
                    if (!Clear(tp, pocket, target, r * 0.9f, true)) continue;
                    float score = cut * 2f - (cueDist + tpDist) * 0.35f + Mathf.Min(clr, 0.06f) * 6f + PowerUpManager.OrbBonus(cue, ghost, tp, pocket);
                    options.Add(new Option { dir = aim, total = cueDist + tpDist, score = score });
                }
            }

            if (options.Count > 0)
            {
                options.Sort((x, y) => y.score.CompareTo(x.score));
                int pick = 0;
                if (MatchSetup.Difficulty == Difficulty.Easy) pick = Random.Range(0, Mathf.Min(3, options.Count));
                else if (MatchSetup.Difficulty == Difficulty.Medium && Random.value < 0.3f) pick = Mathf.Min(1, options.Count - 1);
                var o = options[pick];
                float sigma = MatchSetup.Difficulty == Difficulty.Easy ? 3.2f : MatchSetup.Difficulty == Difficulty.Medium ? 1.3f : 0.35f;
                sigma *= PowerUpManager.CpuSigmaMultiplier();
                dir = Quaternion.AngleAxis(Gaussian() * sigma, Vector3.up) * o.dir;
                float speed = Mathf.Clamp(1.4f + 1.25f * o.total, 1.8f, 6.0f);
                power = SpeedToPower(speed) + Random.Range(-0.04f, 0.04f);
            }
            else
            {
                // sem tacada de caçapa: acerta a colorida mais próxima com força média (evita falta)
                BallController best = null; float bd = float.MaxValue;
                foreach (var b in mm.ColoredBalls)
                {
                    if (b == null || !b.IsOnTable) continue;
                    float d = (b.Body.position - cue).sqrMagnitude;
                    if (d < bd) { bd = d; best = b; }
                }
                Vector3 v = best != null ? best.Body.position - cue : Vector3.right; v.y = 0f;
                dir = v.normalized;
                power = 0.4f;
            }
            power = Mathf.Clamp(power, 0.2f, 1f);
        }

        struct Option { public Vector3 dir; public float total; public float score; }

        float SpeedToPower(float speed) { return Mathf.InverseLerp(0.4f, mm.MaxShotSpeed, speed); }

        /// <summary>Verifica se o segmento a→b está livre de outras bolas (ignora a alvo e a branca).</summary>
        bool Clear(Vector3 a, Vector3 b, BallController ignore, float r, bool ignoreCue = false)
        {
            Vector3 ab = b - a; ab.y = 0f;
            float len = ab.magnitude; if (len < 0.0001f) return true;
            Vector3 d = ab / len;
            var others = new List<BallController>(mm.ColoredBalls);
            if (!ignoreCue) { /* a branca é a própria origem: não conta */ }
            foreach (var o in others)
            {
                if (o == null || o == ignore || !o.IsOnTable) continue;
                Vector3 p = o.Body.position - a; p.y = 0f;
                float proj = Vector3.Dot(p, d);
                if (proj < 0f || proj > len) continue;
                float side = (p - d * proj).magnitude;
                if (side < r * 2f + 0.004f) return false;
            }
            return true;
        }

        static float Gaussian()
        {
            float u1 = Mathf.Max(0.0001f, Random.value), u2 = Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        }
    }
}
