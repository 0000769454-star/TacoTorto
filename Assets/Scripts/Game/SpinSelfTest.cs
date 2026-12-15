using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Teste do efeito na bola branca (ferramenta de desenvolvimento, como o PhysicsSelfTest: não entra na partida sozinho).
    /// Adicione ao objeto "Jogo" em Play. Mede, com a física real:
    ///   avanço / retorno / parada depois de um choque cheio, desvio lateral na tabela, tacada neutra e repouso.
    /// Resultado em SpinSelfTest.Report / Done / Failures.
    /// </summary>
    public class SpinSelfTest : MonoBehaviour
    {
        public static string Report = "rodando...";
        public static bool Done;
        public static int Failures;

        MatchManager mm;
        readonly StringBuilder log = new StringBuilder();
        readonly Dictionary<string, float> val = new Dictionary<string, float>();

        void Start()
        {
            Done = false; Failures = 0; Report = "rodando...";
            mm = MatchManager.Instance;
            var ai = GetComponent<OpponentAI>(); if (ai != null) ai.enabled = false;
            StartCoroutine(Run());
        }

        static string F(float v) { return v.ToString("F3", CultureInfo.InvariantCulture); }

        IEnumerator Prepare(Vector3 cue, Vector3? target)
        {
            float g = 0f; while ((mm.ShotInProgress || mm.AnyBallMoving()) && g < 30f) { g += Time.deltaTime; yield return null; }
            for (int i = 0; i < mm.ColoredBalls.Count; i++)
            {
                var b = mm.ColoredBalls[i]; if (b == null) continue;
                if (i == 0 && target.HasValue) b.PlaceAt(target.Value); else b.gameObject.SetActive(false);
            }
            mm.CueBall.PlaceAt(cue);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
        }

        /// <summary>Choque cheio: quanto a branca anda (na direção da tacada) depois de tocar a bola alvo.</summary>
        IEnumerator Full(string key, float power, float spinY)
        {
            Vector3 t = new Vector3(0.1f, TableLayout.BallY, 0f);
            yield return Prepare(new Vector3(-0.5f, TableLayout.BallY, 0f), t);
            mm.Shoot(Vector3.right, power, new Vector2(0f, spinY));
            var b = mm.CueBall.Body; float hitX = float.NaN, hitT = -1f, end = 0f, time = 0f, minX = 9f, maxX = -9f;
            while (time < 14f)
            {
                yield return new WaitForFixedUpdate(); time += Time.fixedDeltaTime;
                if (float.IsNaN(hitX)) { if (mm.ColoredBalls[0].Body.linearVelocity.magnitude > 0.05f) { hitX = b.position.x; hitT = time; } }
                else if (hitT >= 0f && time - hitT > 0.2f) { var o = mm.ColoredBalls[0]; o.PlaceAt(o.transform.position); o.gameObject.SetActive(false); hitT = -1f; } // a bola alvo não pode voltar da tabela e bater de novo na branca
                else { minX = Mathf.Min(minX, b.position.x); maxX = Mathf.Max(maxX, b.position.x); if (!mm.CueBall.IsMoving || !mm.CueBall.IsOnTable) break; if (time > 1.6f && Mathf.Abs(b.position.x) > 1.1f) break; }
                end = b.position.x;
            }
            float adv = maxX - hitX, back = hitX - minX; float r = back > adv ? -back : adv;
            val[key] = r; log.AppendLine("  choque cheio  força " + F(power) + "  ponto y=" + F(spinY) + "  ->  branca anda " + F(r) + " m");
        }

        /// <summary>Tacada perpendicular à tabela: ângulo de saída em graus (positivo = direita de quem taca).</summary>
        IEnumerator Cushion(string key, float power, float spinX)
        {
            yield return Prepare(new Vector3(0.45f, TableLayout.BallY, -0.25f), null);
            mm.Shoot(Vector3.forward, power, new Vector2(spinX, 0f));
            var b = mm.CueBall.Body; float time = 0f; bool hit = false; Vector3 v = Vector3.zero;
            while (time < 6f)
            {
                yield return new WaitForFixedUpdate(); time += Time.fixedDeltaTime;
                if (b.linearVelocity.z < -0.05f) { hit = true; v = b.linearVelocity; break; }
            }
            float a = hit ? Mathf.Atan2(v.x, -v.z) * Mathf.Rad2Deg : 999f;
            val[key] = a; log.AppendLine("  tabela        força " + F(power) + "  ponto x=" + F(spinX) + "  ->  sai a " + F(a) + " graus, " + F(v.magnitude) + " m/s");
        }

        void Check(string name, bool ok) { if (!ok) Failures++; log.AppendLine((ok ? "PASSOU  " : "FALHOU  ") + name); }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(0.5f);
            foreach (float p in new[] { 0.3f, 0.6f })
            {
                yield return Full("n" + p, p, 0f); yield return Full("f" + p, p, 0.85f); yield return Full("d" + p, p, -0.85f); yield return Full("h" + p, p, -0.4f);
                yield return Cushion("c" + p, p, 0f); yield return Cushion("r" + p, p, 0.85f); yield return Cushion("l" + p, p, -0.85f);
                Check("frente anda mais que o neutro (força " + F(p) + ")", val["f" + p] > val["n" + p] + 0.04f);
                Check("puxada faz a branca voltar (força " + F(p) + ")", val["d" + p] < -0.10f);
                Check("puxada parcial fica entre as duas (força " + F(p) + ")", val["h" + p] < val["n" + p] && val["h" + p] > val["d" + p]);
                Check("lateral direita abre para a direita (força " + F(p) + ")", val["r" + p] > val["c" + p] + 4f);
                Check("lateral esquerda abre para a esquerda (força " + F(p) + ")", val["l" + p] < val["c" + p] - 4f);
                Check("laterais simétricas (força " + F(p) + ")", Mathf.Abs(val["r" + p] + val["l" + p] - 2f * val["c" + p]) < 3f);
            }
            // repouso: com efeito lateral puro a mesa precisa parar
            yield return Prepare(new Vector3(0f, TableLayout.BallY, 0.1f), null);
            mm.Shoot(Vector3.right, 0.05f, new Vector2(0.85f, 0f));
            float s = 0f; while (mm.ShotInProgress && s < 25f) { s += Time.deltaTime; yield return null; }
            Check("a mesa para depois de uma tacada fraca com efeito (" + F(s) + " s)", s < 24f);
            Report = "TESTE DE EFEITO  falhas=" + Failures + "\n" + log; Done = true; Debug.Log("[SpinSelfTest]\n" + Report);
        }
    }
}
