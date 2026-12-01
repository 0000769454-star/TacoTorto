using System.Collections;
using System.Text;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Ferramenta de teste (não faz parte do jogo): dispara tacadas aleatórias fortes e verifica se alguma bola
    /// afunda no feltro, pula demais ou escapa da mesa sem passar por uma caçapa.
    /// Adicione ao objeto "Jogo" durante o Play para rodar; o relatório fica em Report.
    /// </summary>
    public class BallPhysicsProbe : MonoBehaviour
    {
        public int shots = 80;
        public float timeScale = 4f;
        public static string Report = "ainda rodando";

        int done, sunk, jumped, escaped, pocketed, fouls;
        float minY = 99f, maxY = -99f;
        readonly StringBuilder log = new StringBuilder();
        MatchManager mm;

        void Start()
        {
            mm = MatchManager.Instance;
            var ai = GetComponent<OpponentAI>(); if (ai != null) ai.enabled = false;
            BallController.BallPocketed += (b, p) => pocketed++;
            StartCoroutine(Run());
        }

        void FixedUpdate()
        {
            if (mm == null) return;
            Check(mm.CueBall);
            foreach (var b in mm.ColoredBalls) Check(b);
        }

        void Check(BallController b)
        {
            if (b == null || !b.IsOnTable) return;
            Vector3 p = b.Body.position;
            bool inside = Mathf.Abs(p.x) < TableLayout.HalfX - 0.02f && Mathf.Abs(p.z) < TableLayout.HalfZ - 0.02f;
            if (inside)
            {
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                if (p.y < TableLayout.FeltY + 0.020f) { sunk++; log.AppendLine("AFUNDOU " + b.name + " y=" + p.y.ToString("F3") + " pos=" + p); }
                if (p.y > TableLayout.FeltY + 0.060f) { jumped++; log.AppendLine("PULOU " + b.name + " y=" + p.y.ToString("F3")); }
            }
            else if (Mathf.Abs(p.x) > TableLayout.HalfX + 0.10f || Mathf.Abs(p.z) > TableLayout.HalfZ + 0.10f)
            {
                escaped++; log.AppendLine("ESCAPOU " + b.name + " pos=" + p);
            }
        }

        IEnumerator Run()
        {
            Time.timeScale = timeScale;
            yield return new WaitForSeconds(0.5f);
            var rnd = new System.Random(7);
            while (done < shots)
            {
                float guard = 0f;
                while ((mm.AnyBallMoving() || mm.ShotInProgress || TurnManager.Instance.Phase != TurnPhase.Waiting) && guard < 60f)
                { guard += Time.deltaTime; yield return null; }
                if (!mm.CueBall.IsOnTable) { mm.CueBall.PlaceAt(TableLayout.CueSpot); }
                float ang = (float)(rnd.NextDouble() * Mathf.PI * 2.0);
                float pw = 0.55f + (float)rnd.NextDouble() * 0.45f;
                if (done % 3 == 0) pw = 1f;
                if (!mm.Shoot(new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)), pw)) { yield return null; continue; }
                done++;
                yield return null;
            }
            float g2 = 0f;
            while ((mm.AnyBallMoving() || mm.ShotInProgress) && g2 < 60f) { g2 += Time.deltaTime; yield return null; }
            Time.timeScale = 1f;
            Report = "tacadas=" + done + " encacapadas=" + pocketed + " afundou=" + sunk + " pulou=" + jumped + " escapou=" + escaped
                + " yMin=" + minY.ToString("F4") + " yMax=" + maxY.ToString("F4") + "\n" + log;
            Debug.Log("[BallPhysicsProbe] " + Report);
        }
    }
}
