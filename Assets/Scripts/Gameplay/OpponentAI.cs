using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TacoTorto.Core;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// IA do rival. Antes da partida vai sozinha buscar o lápis na mesa do professor. Espera a vez, escolhe a melhor combinação bolinha+tênis (bolinha-fantasma, corte, caminho livre),
    /// calcula direção e força, caminha até a posição, mira, carrega a força e executa a tacada pelo mesmo PencilCue do jogador.
    /// A dificuldade (MatchSetup.Difficulty) controla o erro de direção e de força.
    /// </summary>
    public class OpponentAI : MonoBehaviour
    {
        Coroutine run;

        public void Begin()
        {
            Stop();
            run = StartCoroutine(Turn());
        }

        public void Stop()
        {
            if (run != null) StopCoroutine(run);
            run = null;
        }

/// <summary>Caminha até a mesa do professor, pega o próprio lápis e sai da frente.</summary>
        public void BeginFetch()
        {
            Stop();
            run = StartCoroutine(Fetch());
        }

        IEnumerator Fetch()
        {
            var m = MatchController.Instance;
            var a = m.playerTwo;
            Vector3 home = a.transform.position;
            yield return new WaitForSeconds(1.2f);
            yield return Walk(m, a, m.station.StandPoint(1));
            float giveUp = Time.time + 4f;
            while (m.phase == MatchPhase.Pickup && !a.HasPencil)
            {
                if (!m.station.Taking(1) && !m.TryPickPencil(1))
                {
                    if (Time.time > giveUp) a.Warp(m.station.StandPoint(1), a.transform.rotation);
                    else a.StepToward(m.station.StandPoint(1), 2f, Time.deltaTime);
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            yield return Walk(m, a, new Vector3(home.x, 0f, home.z));
            a.FaceDir(-a.transform.position, 1000f);
            run = null;
        }


        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static float Gauss() { float u1 = 1f - Random.value, u2 = Random.value; return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return (a + ab * t - p).magnitude;
        }

        IEnumerator Turn()
        {
            var m = MatchController.Instance;
            var b = m.board;
            var cue = m.cue;
            var a = m.playerTwo;

            yield return new WaitForSeconds(1.1f);
            while (b.AnyMoving()) yield return null;

            ChooseShot(m, out Vector3 dir, out float speed);

            Vector3 stand = CartoonActor.CueStand(b.StandSpot(b.cueBall.transform.position, dir, 0.40f), dir);
            yield return Walk(m, a, stand);

            Vector3 startDir = Quaternion.AngleAxis(Random.Range(-40f, 40f), Vector3.up) * dir;
            m.EnterAim();
            cue.Show(b.cueBall, startDir);
            a.SetCueStance(true);

            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                cue.SetAim(Vector3.Slerp(startDir, dir, Smooth(t)));
                a.StepToward(CartoonActor.CueStand(b.StandSpot(b.cueBall.transform.position, cue.AimDir, 0.40f), cue.AimDir), 4f, Time.deltaTime);
                a.FaceDir(cue.AimDir, 12f);
                yield return null;
            }
            cue.SetAim(dir);

            float target = PencilCue.SpeedToPower(speed);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
            {
                cue.SetPower(target * Smooth(t));
                a.FaceDir(cue.AimDir, 12f);
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            cue.Strike();
            run = null;
        }

        IEnumerator Walk(MatchController m, CartoonActor a, Vector3 target)
        {
            var path = PlanPath(m.board, a.transform.position, target);
            float giveUp = Time.time + 9f;
            foreach (var p in path)
            {
                while (a.StepToward(p, 2.6f, Time.deltaTime) > 0.08f)
                {
                    if (Time.time > giveUp) { a.Warp(new Vector3(target.x, 0f, target.z), a.transform.rotation); yield break; }
                    yield return null;
                }
            }
        }

        static bool Crosses(Vector3 a, Vector3 b, float ex, float ez)
        {
            for (int i = 0; i <= 30; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / 30f);
                if (Mathf.Abs(p.x) < ex && Mathf.Abs(p.z) < ez) return true;
            }
            return false;
        }

        static List<Vector3> PlanPath(BoardTable b, Vector3 from, Vector3 to)
        {
            float ex = b.halfX + b.frameWidth + 0.28f, ez = b.halfZ + b.frameWidth + 0.28f;
            float cx = ex + 0.35f, cz = ez + 0.35f;
            from.y = 0f; to.y = 0f;
            var direct = new List<Vector3> { to };
            if (!Crosses(from, to, ex, ez)) return direct;

            Vector3[] c = { new Vector3(-cx, 0, -cz), new Vector3(cx, 0, -cz), new Vector3(cx, 0, cz), new Vector3(-cx, 0, cz) };
            float best = float.MaxValue;
            List<Vector3> bestP = null;
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                if (!Crosses(from, c[i], ex, ez) && !Crosses(c[i], to, ex, ez))
                {
                    float len = (from - c[i]).magnitude + (c[i] - to).magnitude;
                    if (len < best) { best = len; bestP = new List<Vector3> { c[i], to }; }
                }
                if (!Crosses(from, c[i], ex, ez) && !Crosses(c[j], to, ex, ez))
                {
                    float len = (from - c[i]).magnitude + (c[i] - c[j]).magnitude + (c[j] - to).magnitude;
                    if (len < best) { best = len; bestP = new List<Vector3> { c[i], c[j], to }; }
                }
            }
            return bestP ?? direct;
        }

        static bool Blocked(Vector3 a, Vector3 b, float radius, List<PaperBall> balls, PaperBall ignoreA, PaperBall ignoreB)
        {
            foreach (var o in balls)
            {
                if (o == ignoreA || o == ignoreB) continue;
                if (SegDist(Flat(o.transform.position), a, b) < radius) return true;
            }
            return false;
        }

        void ChooseShot(MatchController m, out Vector3 dir, out float speed)
        {
            var b = m.board;
            float R = PaperBall.Radius;
            Vector3 c = Flat(b.cueBall.transform.position);
            var balls = new List<PaperBall>(b.ActiveBalls());

            float best = float.MinValue;
            bool found = false;
            Vector3 bestDir = Vector3.right;
            float bestD1 = 0.6f, bestD2 = 0.6f, bestCos = 1f;

            foreach (var ob in balls)
            {
                if (ob == b.cueBall) continue;
                Vector3 o = Flat(ob.transform.position);
                foreach (var p in b.pockets)
                {
                    Vector3 pm = Flat(p.mouth.position);
                    Vector3 toP = pm - o;
                    float d2 = toP.magnitude;
                    if (d2 < 0.05f) continue;
                    Vector3 pd = toP / d2;
                    Vector3 ghost = o - pd * (2f * R);
                    Vector3 toG = ghost - c;
                    float d1 = toG.magnitude;
                    if (d1 < 0.05f) continue;
                    Vector3 sd = toG / d1;
                    float cos = Vector3.Dot(sd, pd);
                    if (cos < 0.35f) continue;
                    if (Blocked(c, ghost, R * 2.05f, balls, b.cueBall, ob)) continue;
                    if (Blocked(o, pm, R * 2.05f, balls, ob, null)) continue;

                    float sc = cos - (d1 + d2) * 0.35f;
                    if (sc > best) { best = sc; found = true; bestDir = sd; bestD1 = d1; bestD2 = d2; bestCos = cos; }
                }
            }

            if (!found)
            {
                // sem jogada limpa: bate no jogo mais próximo, com força média
                float nearest = float.MaxValue;
                foreach (var ob in balls)
                {
                    if (ob == b.cueBall) continue;
                    Vector3 d = Flat(ob.transform.position) - c;
                    if (d.magnitude < nearest) { nearest = d.magnitude; bestDir = d; }
                }
                bestDir.Normalize();
                speed = 2.4f;
            }
            else
            {
                // recalibrado para o atrito real das bolinhas (PaperBall.StopDistance): a alvo precisa rolar d2+0,45 até parar;
                // a branca precisa chegar ao impacto com essa velocidade dividida pelo corte, depois de rolar d1.
                float vTarget = PaperBall.SpeedForStopDistance(bestD2 + 0.45f);
                float vImpact = vTarget / Mathf.Max(bestCos, 0.35f);
                speed = PaperBall.SpeedForStopDistance(PaperBall.StopDistance(vImpact) + bestD1) * 1.1f + 0.1f;
            }
            speed = Mathf.Clamp(speed, 0.9f, 5.4f);

            float angErr, powErr;
            switch (MatchSetup.Difficulty)
            {
                case Difficulty.Easy: angErr = 3.5f; powErr = 0.18f; break;
                case Difficulty.Hard: angErr = 0.5f; powErr = 0.04f; break;
                default: angErr = 1.4f; powErr = 0.09f; break;
            }
            dir = Quaternion.AngleAxis(Gauss() * angErr, Vector3.up) * bestDir;
            speed = Mathf.Clamp(speed * (1f + Gauss() * powErr), 0.9f, 5.4f);
        }
    }
}
