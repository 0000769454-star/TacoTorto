using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>Resultado da previsão de uma tacada (tudo em coordenadas de mundo; y = altura do centro da bola).</summary>
    public class ShotPath
    {
        /// <summary>Trajeto do CENTRO da bola branca: começa na posição dela e vai até o 1º choque, refletindo nas bordas.</summary>
        public readonly List<Vector3> cue = new List<Vector3>(8);
        /// <summary>true = a linha terminou por alcance/comprimento (some suavemente); false = terminou em choque ou caçapa.</summary>
        public bool cueFades;
        public int bounces;
        public float cueLength;
        public float radius;

        public bool hitsBall;
        public BallController hitBall;
        /// <summary>Centro da bola branca no instante do choque com a bola alvo.</summary>
        public Vector3 ghost;
        /// <summary>Trajeto previsto da bola alvo (a partir do centro dela) e da branca depois do choque.</summary>
        public readonly List<Vector3> objectPath = new List<Vector3>(4);
        public readonly List<Vector3> deflectPath = new List<Vector3>(4);

        public PocketInfo cuePocket, objectPocket;

        public void Clear()
        {
            cue.Clear(); objectPath.Clear(); deflectPath.Clear();
            cueFades = false; bounces = 0; cueLength = 0f; radius = TableLayout.BallRadius;
            hitsBall = false; hitBall = null; cuePocket = null; objectPocket = null;
        }
    }

    /// <summary>
    /// Previsão da tacada usando os MESMOS parâmetros da física real:
    ///  - velocidade inicial = a mesma do MatchManager.Shoot (0,4 .. maxShotSpeed pela força);
    ///  - perda de velocidade = amortecimento linear + desaceleração de rolamento do BallController (simulados passo a passo);
    ///  - raio real da bola, colliders reais (bordas, fundos de caçapa, bolas) via SphereCast;
    ///  - reflexão na borda com a restituição real (PhysicsMaterial da tabela x da bola);
    ///  - choque bola x bola de massas iguais com a restituição real;
    ///  - captura em caçapa com o mesmo critério do BallController.
    /// </summary>
    public static class ShotPrediction
    {
        static readonly List<float> profDist = new List<float>(512);
        static readonly List<float> profSpeed = new List<float>(512);
        static readonly List<float> profRoll = new List<float>(512);
        // atrito de deslizamento bola x feltro (média dos materiais 0,2 e 0,3) x gravidade, e desvio na tabela por efeito lateral (medido no SpinSelfTest)
        const float SlideAccel = 2.45f, SideKick = 0.317f;
        static readonly RaycastHit[] hitBuf = new RaycastHit[32];

        // ------------------------------------------------------------------ velocidade x distância

        /// <summary>Simula a mesma desaceleração do BallController: distância percorrida e velocidade a cada passo de física.</summary>
        static void Profile(BallController b, float v0, float maxDist) => Profile(b, v0, v0, maxDist);

        /// <summary>roll0 = velocidade da superfície da bola (rotação x raio) na direção do movimento; v0 = rolamento natural.</summary>
        static void Profile(BallController b, float v0, float roll0, float maxDist)
        {
            profDist.Clear(); profSpeed.Clear(); profRoll.Clear();
            float dt = Time.fixedDeltaTime;
            float k = b.LinearDamping, a = b.RollingDeceleration, stop = b.StopSpeed;
            float s = 0f, v = v0, w = roll0;
            profDist.Add(0f); profSpeed.Add(v); profRoll.Add(w);
            for (int i = 0; i < 6000 && v >= stop && s < maxDist; i++)
            {
                s += v * dt;
                v *= Mathf.Max(0f, 1f - k * dt);
                v = Mathf.Max(0f, v - a * dt);
                // enquanto patina, o atrito leva velocidade e rotação uma à outra (é o que faz a seguidinha e a puxadinha)
                float slip = w - v;
                if (Mathf.Abs(slip) > 0.03f) { float dv = Mathf.Sign(slip) * Mathf.Min(SlideAccel * dt, Mathf.Abs(slip) / 3.5f); v += dv; w -= 2.5f * dv; }
                else w = v;
                profDist.Add(s); profSpeed.Add(v); profRoll.Add(w);
            }
        }

        static float SpeedAt(float dist) => At(profSpeed, dist);

        static float At(List<float> values, float dist)
        {
            int n = profDist.Count;
            if (dist <= 0f) return values[0];
            for (int i = 1; i < n; i++)
            {
                if (profDist[i] >= dist)
                {
                    float span = Mathf.Max(1e-6f, profDist[i] - profDist[i - 1]);
                    return Mathf.Lerp(values[i - 1], values[i], (dist - profDist[i - 1]) / span);
                }
            }
            return values[n - 1];
        }

        /// <summary>Distância total que uma bola lançada com v0 percorre até parar (limitada a maxDist).</summary>
        public static float Range(BallController b, float v0, float maxDist)
        {
            Profile(b, v0, maxDist);
            return Mathf.Min(maxDist, profDist[profDist.Count - 1]);
        }

        // ------------------------------------------------------------------ restituição (mesma regra de combinação do PhysX)

        static int CombinePriority(PhysicsMaterialCombine c)
        {
            switch (c)
            {
                case PhysicsMaterialCombine.Maximum: return 3;
                case PhysicsMaterialCombine.Multiply: return 2;
                case PhysicsMaterialCombine.Minimum: return 1;
                default: return 0;
            }
        }

        public static float CombinedBounce(PhysicsMaterial a, PhysicsMaterial b)
        {
            float ba = a != null ? a.bounciness : 0f, bb = b != null ? b.bounciness : 0f;
            var ca = a != null ? a.bounceCombine : PhysicsMaterialCombine.Average;
            var cb = b != null ? b.bounceCombine : PhysicsMaterialCombine.Average;
            var c = CombinePriority(ca) >= CombinePriority(cb) ? ca : cb;
            switch (c)
            {
                case PhysicsMaterialCombine.Maximum: return Mathf.Max(ba, bb);
                case PhysicsMaterialCombine.Multiply: return ba * bb;
                case PhysicsMaterialCombine.Minimum: return Mathf.Min(ba, bb);
                default: return (ba + bb) * 0.5f;
            }
        }

        // ------------------------------------------------------------------ obstáculos

        /// <summary>
        /// Primeiro obstáculo (borda ou bola) ao andar com uma esfera de raio r de 'origin' na direção 'dir'.
        /// Devolve a distância (ou float.MaxValue); preenche bola atingida, normal horizontal e collider.
        /// </summary>
        static float Cast(Vector3 origin, Vector3 dir, float r, float maxDist, Rigidbody ignoreA, Rigidbody ignoreB,
                          out BallController ball, out Vector3 normal, out Collider col)
        {
            ball = null; normal = Vector3.zero; col = null;
            float nearest = float.MaxValue;
            int n = Physics.SphereCastNonAlloc(origin, r * 0.99f, dir, hitBuf, maxDist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = hitBuf[i];
                if (h.distance <= 0.0001f) continue;
                var rb = h.collider.attachedRigidbody;
                if (rb != null && (rb == ignoreA || rb == ignoreB)) continue;
                var surf = h.collider.GetComponent<TableSurface>();
                if (surf != null && surf.kind == TableSurfaceKind.Felt) continue;
                var b = h.collider.GetComponentInParent<BallController>();
                if (b == null && surf == null) continue;
                if (b != null && !b.IsOnTable) continue;
                if (h.distance < nearest)
                {
                    nearest = h.distance; ball = b; col = h.collider;
                    normal = h.normal; normal.y = 0f;
                    if (normal.sqrMagnitude < 1e-6f) normal = -dir;
                    normal.Normalize();
                }
            }
            return nearest;
        }

        /// <summary>Distância até o centro da bola entrar numa caçapa (mesmo critério do BallController) ou float.MaxValue.</summary>
        static float PocketDistance(Vector3 origin, Vector3 dir, float maxDist, out PocketInfo pocket)
        {
            pocket = null;
            for (float t = 0f; t <= maxDist; t += 0.004f)
            {
                Vector3 p = origin + dir * t;
                bool beyond = Mathf.Abs(p.x) > TableLayout.HalfX + 0.012f || Mathf.Abs(p.z) > TableLayout.HalfZ + 0.012f;
                if (!beyond) continue;
                Vector2 xz = new Vector2(p.x, p.z);
                if (!TableGeometry.NearMouth(xz, 0f)) continue;
                float best = float.MaxValue;
                foreach (var pk in TableGeometry.Pockets)
                {
                    float d = Vector2.Distance(xz, pk.center);
                    if (d < best) { best = d; pocket = pk; }
                }
                return t;
            }
            return float.MaxValue;
        }

        // ------------------------------------------------------------------ previsão

        /// <summary>
        /// Calcula o trajeto previsto. maxLen = comprimento máximo (m) da linha da branca; objLen/defLen = comprimento máximo dos
        /// traços da bola alvo e da branca depois do choque. power01 define a velocidade (e portanto o alcance físico).
        /// </summary>
        public static void Predict(MatchManager mm, Vector3 origin, Vector3 dir, float power01, float maxLen, int maxBounces,
                                   float objLen, float defLen, ShotPath res, Vector2 spin = default)
        {
            res.Clear();
            var cueBall = mm.CueBall;
            if (cueBall == null) return;
            float R = cueBall.WorldRadius;
            res.radius = R;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;
            dir.Normalize();

            float v = Mathf.Lerp(0.4f, mm.MaxShotSpeed, Mathf.Clamp01(power01));
            float sy = Mathf.Clamp(spin.y, -1f, 1f), side = Mathf.Clamp(spin.x, -1f, 1f);
            float roll = v * (1f + sy * (sy >= 0f ? BallController.FollowGain : BallController.DrawGain));
            float budget = maxLen;
            Vector3 pos = origin;
            var cueMat = cueBall.GetComponent<Collider>() != null ? cueBall.GetComponent<Collider>().sharedMaterial : null;
            res.cue.Add(pos);

            for (int leg = 0; leg <= maxBounces && budget > 0.005f; leg++)
            {
                Profile(cueBall, v, roll, budget);
                float range = Mathf.Min(budget, profDist[profDist.Count - 1]);
                float castLen = Mathf.Min(range, budget);

                BallController hitBall; Vector3 n; Collider hitCol;
                float hd = Cast(pos, dir, R, castLen, cueBall.Body, null, out hitBall, out n, out hitCol);
                float endDist = Mathf.Min(hd, castLen);

                PocketInfo pk;
                float pd = PocketDistance(pos, dir, endDist, out pk);
                if (pd < float.MaxValue)
                {
                    res.cue.Add(pos + dir * pd);
                    res.cueLength += pd;
                    res.cuePocket = pk;
                    return;
                }

                if (hd >= castLen)
                {
                    // nada no caminho: a linha termina por alcance (ou onde a bola pararia) e some suavemente
                    res.cue.Add(pos + dir * castLen);
                    res.cueLength += castLen;
                    res.cueFades = true;
                    return;
                }

                float vHit = SpeedAt(hd), rollHit = At(profRoll, hd);
                Vector3 hitPos = pos + dir * hd;
                res.cue.Add(hitPos);
                res.cueLength += hd;
                budget -= hd;

                if (hitBall != null)
                {
                    PredictBallHit(mm, cueBall, hitBall, hitPos, dir, vHit, rollHit, objLen, defLen, res);
                    return;
                }

                if (leg >= maxBounces) return;   // a linha termina no ponto de contato com a borda
                // borda: reflexão com a restituição real (a componente normal perde energia, a tangente permanece)
                float e = CombinedBounce(cueMat, hitCol != null ? hitCol.sharedMaterial : null);
                Vector3 vel = dir * vHit;
                Vector3 vn = Vector3.Dot(vel, n) * n;
                Vector3 nv = (vel - vn) - vn * e;
                nv.y = 0f;
                // efeito lateral: empurra a saída para o lado do ponto de impacto (direita/esquerda de quem taca)
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                Vector3 tang = right - Vector3.Dot(right, n) * n;
                if (tang.sqrMagnitude > 1e-4f) nv += tang.normalized * (side * SideKick * vn.magnitude * e);
                side *= 0.5f;
                if (nv.magnitude < cueBall.StopSpeed) { res.cueFades = false; return; }
                v = nv.magnitude;
                roll = At(profRoll, hd) * Vector3.Dot(dir, nv / v); // a rotação não muda de eixo na borda
                dir = nv / v;
                pos = hitPos + n * 0.001f;
                res.bounces++;
            }
            // acabou o número de rebatidas permitido: a última perna já foi acrescentada como ponto; a linha some ali
            res.cueFades = true;
        }

        static void PredictBallHit(MatchManager mm, BallController cueBall, BallController target, Vector3 ghost, Vector3 dir, float vHit, float rollHit,
                                   float objLen, float defLen, ShotPath res)
        {
            float R = res.radius;
            res.hitsBall = true; res.hitBall = target; res.ghost = ghost;

            Vector3 tp = target.Body.position;
            Vector3 n = tp - ghost; n.y = 0f;
            if (n.sqrMagnitude < 1e-8f) n = dir;
            n.Normalize();

            var cc = cueBall.GetComponent<Collider>(); var tc = target.GetComponent<Collider>();
            float e = CombinedBounce(cc != null ? cc.sharedMaterial : null, tc != null ? tc.sharedMaterial : null);

            Vector3 vel = dir * vHit;
            float u = Mathf.Max(0f, Vector3.Dot(vel, n));
            Vector3 objVel = n * (u * (1f + e) * 0.5f);
            Vector3 cueVel = vel - n * u + n * (u * (1f - e) * 0.5f);

            // depois do choque a branca ainda gira: o rolamento final é 5/7 da velocidade + 2/7 da rotação que sobrou
            cueVel = cueVel * (5f / 7f) + dir * (rollHit * (2f / 7f));

            Trace(target, tp, objVel, objLen, cueBall.Body, target.Body, res.objectPath, out res.objectPocket);
            Trace(cueBall, ghost, cueVel, defLen, target.Body, cueBall.Body, res.deflectPath, out PocketInfo ignored);
        }

        /// <summary>Trajeto curto de uma bola com a velocidade dada: até parar, até o limite, até um obstáculo ou até a caçapa.</summary>
        static void Trace(BallController ball, Vector3 start, Vector3 vel, float maxLen, Rigidbody ignoreA, Rigidbody ignoreB,
                          List<Vector3> outPts, out PocketInfo pocket)
        {
            pocket = null;
            outPts.Clear();
            float speed = vel.magnitude;
            if (speed < ball.StopSpeed * 2f) return;
            Vector3 d = vel / speed;
            float R = ball.WorldRadius;
            float range = Range(ball, speed, maxLen);
            if (range < 0.02f) return;

            BallController other; Vector3 n; Collider col;
            float hd = Cast(start, d, R, range, ignoreA, ignoreB, out other, out n, out col);
            float end = Mathf.Min(hd, range);
            float pd = PocketDistance(start, d, end, out pocket);
            if (pd < float.MaxValue) end = pd;
            outPts.Add(start);
            outPts.Add(start + d * end);
        }
    }
}
