
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class AiMatch
{
    public static async Task<string> Run(int matches, int maxGameSeconds)
    {
        var g = Rancho.BilliardGame.Instance; var tg = typeof(Rancho.BilliardGame); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var setCur = tg.GetProperty("Current").GetSetMethod(true); var begin = tg.GetMethod("BeginTurn", bf); var reset = tg.GetMethod("ResetGame", bf);
        float oldScale = Time.timeScale; Time.timeScale = 2f;
        var sb = new StringBuilder(); int totShots = 0, totPots = 0, totFouls = 0, totSkips = 0, finished = 0;
        for (int m = 0; m < matches; m++)
        {
            int shots = 0, pots = 0, fouls = 0, skips = 0; int lastScore = 0;
            System.Action onShot = () => shots++; g.cue.ShotFired += onShot;
            reset.Invoke(g, null); await Task.Delay(1200);
            if (g.Current != 1) { setCur.Invoke(g, new object[] { 1 }); begin.Invoke(g, null); }
            float t0 = Time.realtimeSinceStartup; float limit = maxGameSeconds / 2f;
            while (g.Phase != Rancho.BilliardGame.State.GameOver && Time.realtimeSinceStartup - t0 < limit)
            {
                await Task.Delay(100);
                if (g.Scores[1] > lastScore) pots += g.Scores[1] - lastScore;
                if (g.Scores[1] < lastScore) fouls += lastScore - g.Scores[1];
                lastScore = g.Scores[1];
                if (g.Phase == Rancho.BilliardGame.State.Aiming && g.Current == 0) { skips++; setCur.Invoke(g, new object[] { 1 }); begin.Invoke(g, null); }
            }
            g.cue.ShotFired -= onShot;
            bool done = g.Phase == Rancho.BilliardGame.State.GameOver; if (done) finished++;
            int alive = 0; foreach (var b in g.objectBalls) if (!b.Pocketed) alive++;
            sb.AppendLine("partida " + (m + 1) + ": " + (done ? "mesa limpa" : "NAO terminou (bolas restantes=" + alive + ")") + " em " + ((Time.realtimeSinceStartup - t0) * 2f).ToString("F0") + "s de jogo | tacadas=" + shots + " | placar final Ferdinando=" + g.Scores[1] + " | bolas encacapadas=" + (3 - alive) + " | faltas(-1)=" + fouls + " | vezes devolvidas ao Ferdinando=" + skips);
            totShots += shots; totPots += (3 - alive); totFouls += fouls; totSkips += skips;
        }
        Time.timeScale = oldScale; reset.Invoke(g, null);
        sb.AppendLine("TOTAL: " + finished + "/" + matches + " partidas terminadas | " + totShots + " tacadas para " + totPots + " bolas (" + (totPots > 0 ? ((float)totShots / totPots).ToString("F2") : "-") + " tacadas por bola) | faltas=" + totFouls);
        return sb.ToString();
    }
}
