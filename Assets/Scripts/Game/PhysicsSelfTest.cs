using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Bateria de testes de física (ferramenta de desenvolvimento, não faz parte do jogo): adicione ao objeto "Jogo" e entre em Play.
    /// Testa bordas, caçapas (com a geometria real), quinas, bola x bola, tacadas fortes/fracas e o repouso sobre o feltro.
    /// O resultado fica em PhysicsSelfTest.Report / Done.
    /// </summary>
    public class PhysicsSelfTest : MonoBehaviour
    {
        public static string Report = "rodando...";
        public static bool Done;
        public int randomShots = 40;
        public float timeScale = 5f;

        MatchManager mm;
        readonly StringBuilder log = new StringBuilder();
        readonly Dictionary<BallController, PocketController> pocketed = new Dictionary<BallController, PocketController>();

        // contadores globais
        int penCount, overlapCount, sunk, jumped, escaped, shotsDone;
        float maxPen, minPairDist = 9f, yMin = 99f, yMax = -99f;
        int restOutside, cornerFail, cornerTotal, sideTotal, sideFail;
        int bounceTotal;
        int failsafeStart;

        void Start()
        {
            mm = MatchManager.Instance;
            var ai = GetComponent<OpponentAI>(); if (ai != null) ai.enabled = false;
            BallController.BallPocketed += OnPocket;
            failsafeStart = BallController.FailsafeHits;
            StartCoroutine(Run());
        }

        void OnDestroy() { BallController.BallPocketed -= OnPocket; }

        void OnPocket(BallController b, PocketController pk) { pocketed[b] = pk; }

        List<BallController> All()
        {
            var l = new List<BallController>(); l.Add(mm.CueBall);
            foreach (var b in mm.ColoredBalls) if (b != null) l.Add(b);
            return l;
        }

        void FixedUpdate()
        {
            if (mm == null) return;
            var all = All();
            float r = TableLayout.BallRadius, mx = TableLayout.HalfX - r, mz = TableLayout.HalfZ - r;
            for (int i = 0; i < all.Count; i++)
            {
                var b = all[i];
                if (b == null || !b.gameObject.activeInHierarchy || !b.IsOnTable || b.Dropping) continue; // queda proposital da Quarta Bola não é salto
                Vector3 p = b.Body.position;
                var p2 = new Vector2(p.x, p.z);
                bool near = TableGeometry.NearMouth(p2, 0f);
                if (!near)
                {
                    float pen = Mathf.Max(Mathf.Abs(p.x) - mx, Mathf.Abs(p.z) - mz);
                    if (pen > 0.004f) { penCount++; if (pen > maxPen) maxPen = pen; }
                }
                bool inside = Mathf.Abs(p.x) < TableLayout.HalfX - 0.02f && Mathf.Abs(p.z) < TableLayout.HalfZ - 0.02f;
                if (inside)
                {
                    yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
                    if (p.y < TableLayout.BallY - 0.010f) sunk++;
                    if (p.y > TableLayout.BallY + 0.030f) jumped++;
                }
                if (Mathf.Abs(p.x) > TableLayout.HalfX + 0.14f || Mathf.Abs(p.z) > TableLayout.HalfZ + 0.14f) escaped++;
                for (int j = i + 1; j < all.Count; j++)
                {
                    var o = all[j];
                    if (o == null || !o.gameObject.activeInHierarchy || !o.IsOnTable) continue;
                    Vector3 q = o.Body.position;
                    float d = Vector2.Distance(p2, new Vector2(q.x, q.z));
                    if (d < minPairDist) minPairDist = d;
                    if (d < 2f * r - 0.006f) overlapCount++;
                }
            }
        }

        // ---------------- utilidades ----------------
        void Park(params BallController[] keep)
        {
            foreach (var b in All())
            {
                bool k = false; foreach (var x in keep) if (x == b) k = true;
                if (!k) { b.gameObject.SetActive(false); }
            }
        }

        IEnumerator Settle(float maxSeconds)
        {
            float still = 0f, t = 0f;
            while (t < maxSeconds)
            {
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                if (mm.AnyBallMoving()) still = 0f; else still += Time.fixedDeltaTime;
                if (still >= 0.25f) break;
            }
            if (t >= maxSeconds) log.AppendLine("  ! tempo esgotado: bola ainda se movendo");
        }

        // dispara uma tacada isolada com a branca; devolve (via campo) a caçapa que a engoliu, se houver
        PocketController lastPocket;

        IEnumerator ShootCue(Vector3 from, Vector3 dir, float power, string tag, params BallController[] others)
        {
            // espera a jogada anterior terminar
            float g = 0f; while ((mm.ShotInProgress || mm.AnyBallMoving()) && g < 30f) { g += Time.deltaTime; yield return null; }
            pocketed.Clear();
            var keep = new List<BallController>(others); keep.Add(mm.CueBall);
            Park(keep.ToArray());
            mm.CueBall.PlaceAt(new Vector3(from.x, TableLayout.BallY, from.z));
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            if (!mm.Shoot(dir, power)) { log.AppendLine("  ! tacada recusada em " + tag); yield break; }
            shotsDone++;
            yield return StartCoroutine(Settle(45f));
            lastPocket = null; pocketed.TryGetValue(mm.CueBall, out lastPocket);
            foreach (var b in All())
            {
                if (!b.gameObject.activeInHierarchy || !b.IsOnTable) continue;
                Vector3 p = b.Body.position;
                if (Mathf.Abs(p.x) > TableLayout.HalfX + 0.002f || Mathf.Abs(p.z) > TableLayout.HalfZ + 0.002f) { restOutside++; log.AppendLine("  ! parou DENTRO/ATRÁS da borda: " + tag + " em " + p); }
                if (b.Body.linearVelocity.sqrMagnitude > 0.0004f) log.AppendLine("  ! ainda com velocidade: " + tag);
                if (Mathf.Abs(p.y - TableLayout.BallY) > 0.004f && Mathf.Abs(p.x) < TableLayout.HalfX && Mathf.Abs(p.z) < TableLayout.HalfZ) log.AppendLine("  ! altura em repouso " + p.y.ToString("F4") + " (" + tag + ")");
            }
        }

        IEnumerator Run()
        {
            Time.timeScale = timeScale;
            yield return new WaitForSeconds(0.6f);
            var cue = mm.CueBall; var cb = new List<BallController>(mm.ColoredBalls);

            // ===== A) bordas: 4 bordas × ângulos × forças =====
            log.AppendLine("== A) BORDAS ==");
            Vector3 c0 = new Vector3(0.15f, 0f, 0.05f);
            Vector3[] wallPts = { new Vector3(0.65f, 0f, 0.635f), new Vector3(-0.65f, 0f, -0.635f), new Vector3(1.27f, 0f, 0.15f), new Vector3(-1.27f, 0f, -0.2f),
                                  new Vector3(0.45f, 0f, -0.635f), new Vector3(-0.5f, 0f, 0.635f) };
            float[] pw = { 0.1f, 0.5f, 1f };
            foreach (var wp in wallPts)
                foreach (var pwr in pw)
                {
                    Vector3 d = wp - c0; d.y = 0f;
                    yield return StartCoroutine(ShootCue(c0, d.normalized, pwr, "borda " + wp + " p=" + pwr));
                    bounceTotal++;
                    if (lastPocket != null) log.AppendLine("  (entrou numa caçapa " + lastPocket.name + " em " + wp + " p=" + pwr + ")");
                }

            // ===== B) caçapas: aponta para o alvo calculado pela geometria real =====
            log.AppendLine("== B) CAÇAPAS (mira por geometria) ==");
            float[] gx = { -0.9f, -0.35f, 0.15f, 0.6f, 0.95f };
            float[] gz = { -0.40f, 0f, 0.40f };
            foreach (var pk in TableGeometry.Pockets)
            {
                int ok = 0, tot = 0, wrong = 0;
                foreach (float x in gx)
                    foreach (float z in gz)
                    {
                        var from = new Vector2(x, z);
                        Vector2 tgt; float clr;
                        if (!TableGeometry.PocketTarget(from, pk, out tgt, out clr)) continue;
                        // bola longe demais da boca em linha torta já foi descartada pelo cálculo; testa os que passaram
                        Vector2 dv = (tgt - from).normalized;
                        foreach (float pwr in new[] { 0.25f, 0.8f })
                        {
                            yield return StartCoroutine(ShootCue(new Vector3(x, 0f, z), new Vector3(dv.x, 0f, dv.y), pwr, "cacapa " + pk.index + " de " + from + " p=" + pwr));
                            tot++;
                            if (lastPocket != null && lastPocket.transform.position.x * pk.center.x >= -0.001f && Vector2.Distance(new Vector2(lastPocket.transform.position.x, lastPocket.transform.position.z), pk.center) < 0.05f) ok++;
                            else { wrong++; log.AppendLine("  ! caçapa " + pk.index + " falhou de " + from + " p=" + pwr + " clr=" + clr.ToString("F3") + " pegou=" + (lastPocket != null ? lastPocket.name : "nenhuma")); }
                        }
                    }
                if (pk.isSide) { sideTotal += tot; sideFail += wrong; } else { cornerTotal += tot; cornerFail += wrong; }
                log.AppendLine("caçapa " + pk.index + (pk.isSide ? " (lateral)" : " (canto)") + " boca=" + pk.MouthWidth.ToString("F3") + ": " + ok + "/" + tot);
            }

            // ===== C) quinas e rasantes: não pode prender =====
            log.AppendLine("== C) QUINAS / RASANTES ==");
            foreach (var pk in TableGeometry.Pockets)
            {
                foreach (var kn in new[] { pk.knuckleA, pk.knuckleB })
                    foreach (float pwr in new[] { 0.1f, 0.4f, 1f })
                    {
                        Vector3 from = new Vector3(0.15f * Mathf.Sign(kn.x == 0 ? 1 : -kn.x) , 0f, 0f);
                        Vector3 d = new Vector3(kn.x - from.x, 0f, kn.y - from.z);
                        yield return StartCoroutine(ShootCue(from, d.normalized, pwr, "quina " + pk.index + " " + kn + " p=" + pwr));
                    }
            }
            foreach (float z in new[] { 0.60f, -0.60f })
                foreach (float pwr in new[] { 0.15f, 0.6f, 1f })
                {
                    yield return StartCoroutine(ShootCue(new Vector3(0.3f, 0f, z), Vector3.right, pwr, "rasante z=" + z + " p=" + pwr));
                    yield return StartCoroutine(ShootCue(new Vector3(-0.3f, 0f, z), Vector3.left, pwr, "rasante- z=" + z + " p=" + pwr));
                }
            foreach (float x in new[] { 1.22f, -1.22f })
                foreach (float pwr in new[] { 0.15f, 0.6f, 1f })
                {
                    yield return StartCoroutine(ShootCue(new Vector3(x, 0f, 0.0f), new Vector3(0f, 0f, 1f), pwr, "rasante lateral x=" + x + " p=" + pwr));
                }

            // ===== D) bola x bola, tacadas fortes =====
            log.AppendLine("== D) BOLA x BOLA ==");
            foreach (float pwr in new[] { 0.3f, 1f })
            {
                yield return StartCoroutine(ShootCue(new Vector3(-0.5f, 0f, 0f), Vector3.right, pwr, "bola-bola frontal p=" + pwr, SetPos(cb[0], 0.3f, 0f), SetPos(cb[1], 0.3f + 0.061f, 0.0f)));
                yield return StartCoroutine(ShootCue(new Vector3(-0.5f, 0f, 0f), new Vector3(1f, 0f, 0.15f).normalized, pwr, "bola-bola corte p=" + pwr, SetPos(cb[0], 0.3f, 0.06f), SetPos(cb[1], 0.5f, -0.2f), SetPos(cb[2], 0.1f, 0.3f)));
            }

            // ===== E) tacadas aleatórias com as 4 bolas =====
            log.AppendLine("== E) ALEATÓRIAS (4 bolas) ==");
            var rnd = new System.Random(11);
            for (int i = 0; i < randomShots; i++)
            {
                float g = 0f; while ((mm.ShotInProgress || mm.AnyBallMoving()) && g < 30f) { g += Time.deltaTime; yield return null; }
                foreach (var b in All()) if (!b.gameObject.activeInHierarchy || !b.IsOnTable) { b.PlaceAt(i % 2 == 0 ? TableLayout.ColoredSpots[Mathf.Min(2, All().IndexOf(b) % 3)] : TableLayout.CueSpot + new Vector3(0.1f * All().IndexOf(b), 0f, 0.1f)); }
                if (!mm.CueBall.IsOnTable) mm.CueBall.PlaceAt(TableLayout.CueSpot);
                pocketed.Clear();
                float ang = (float)(rnd.NextDouble() * Mathf.PI * 2.0);
                float pwr = i % 3 == 0 ? 1f : 0.1f + (float)rnd.NextDouble() * 0.9f;
                if (mm.Shoot(new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)), pwr)) { shotsDone++; yield return StartCoroutine(Settle(45f)); }
                foreach (var b in All())
                {
                    if (!b.gameObject.activeInHierarchy || !b.IsOnTable) continue;
                    Vector3 p = b.Body.position;
                    if (Mathf.Abs(p.x) > TableLayout.HalfX + 0.002f || Mathf.Abs(p.z) > TableLayout.HalfZ + 0.002f) { restOutside++; log.AppendLine("  ! aleatória " + i + ": parou fora da linha da borda em " + p); }
                }
                float g2 = 0f; while (mm.ShotInProgress && g2 < 10f) { g2 += Time.deltaTime; yield return null; }
            }

            Time.timeScale = 1f;
            var sb = new StringBuilder();
            sb.AppendLine("TESTE DE FÍSICA — tacadas=" + shotsDone);
            sb.AppendLine("atravessou borda (frames com penetração>4mm fora das bocas): " + penCount + "  máx=" + maxPen.ToString("F4") + " m");
            sb.AppendLine("bolas atravessando bolas (frames com sobreposição>6mm): " + overlapCount + "  distância mínima entre centros=" + minPairDist.ToString("F4") + " (2r=" + (2 * TableLayout.BallRadius).ToString("F3") + ")");
            sb.AppendLine("afundou no feltro: " + sunk + "   pulou: " + jumped + "   escapou da mesa: " + escaped);
            sb.AppendLine("altura da bola no feltro: yMin=" + yMin.ToString("F4") + " yMax=" + yMax.ToString("F4") + " (esperado " + TableLayout.BallY.ToString("F3") + ")");
            sb.AppendLine("pararam dentro/atrás da borda (presas): " + restOutside);
            sb.AppendLine("caçapas de canto: " + (cornerTotal - cornerFail) + "/" + cornerTotal + "   laterais: " + (sideTotal - sideFail) + "/" + sideTotal);
            sb.AppendLine("ativações da rede de segurança (tunelamento): " + (BallController.FailsafeHits - failsafeStart));
            sb.AppendLine("--- detalhes ---");
            sb.Append(log);
            Report = sb.ToString();
            Done = true;
            Debug.Log("[PhysicsSelfTest]\n" + Report);
        }

        BallController SetPos(BallController b, float x, float z)
        {
            b.gameObject.SetActive(true);
            b.PlaceAt(new Vector3(x, TableLayout.BallY, z));
            return b;
        }
    }
}
