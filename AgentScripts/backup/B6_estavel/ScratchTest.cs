
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class ScratchTest
{
    static Rancho.BilliardGame g;
    static T G<T>(string n)
    {
        var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        var fi = typeof(Rancho.BilliardGame).GetField(n, bf); if (fi != null) return (T)fi.GetValue(g);
        return (T)typeof(Rancho.BilliardGame).GetProperty(n, bf).GetValue(g);
    }
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(30); } return c(); }
    static float Rest(Rancho.RanchoCharacter c) { return Vector3.Distance(new Vector3(c.transform.position.x,0,c.transform.position.z), new Vector3(c.restSpot.position.x,0,c.restSpot.position.z)); }
    public static async Task<string> Run()
    {
        g = Rancho.BilliardGame.Instance; var sb = new StringBuilder();
        Rancho.RanchoCharacter pl = null, fe = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) { if (c.playerIndex == 0) pl = c; else fe = c; }
        sb.AppendLine("antes do reinicio: Phase=" + g.Phase + " placar=" + g.Scores[0] + "x" + g.Scores[1]);
        var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        float t0 = Time.realtimeSinceStartup;
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", bf).Invoke(g, null);   // mesma funcao que a tecla R chama no GameOver
        bool ready = await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && g.cue.InputEnabled && pl.InPosition, 30000);
        sb.AppendLine("reinicio: pronto=" + ready + " em " + (Time.realtimeSinceStartup - t0).ToString("F1") + "s | placar=" + g.Scores[0] + "x" + g.Scores[1] + " | bolas vivas=" + CountAlive() + "/4 | Ferdinando no repouso a " + (Rest(fe)*100f).ToString("F0") + "cm");
        // falta: mira a bola branca numa cacapa com caminho livre
        g.Scores[0] = 1;   // so no teste, para poder ver o -1
        Vector3 c0 = g.cueBall.Position; float R = G<float>("R"); var balls = G<System.Collections.Generic.List<Rancho.DungBall>>("allBalls");
        Rancho.Pocket best = null; float bestClear = -1f;
        foreach (var p in g.pockets)
        {
            Vector3 a = c0, b = p.transform.position; a.y = 0; b.y = 0; float minD = 99f;
            foreach (var ob in g.objectBalls) { if (ob.Pocketed) continue; Vector3 q = ob.Position; q.y = 0; float tt = Mathf.Clamp01(Vector3.Dot(q - a, b - a) / (b - a).sqrMagnitude); minD = Mathf.Min(minD, Vector3.Distance(q, a + (b - a) * tt)); }
            if (minD > bestClear) { bestClear = minD; best = p; }
        }
        Vector3 dir = best.transform.position - c0; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        sb.AppendLine("mira na cacapa " + best.name + " yaw=" + yaw.ToString("F1") + " folga das outras bolas=" + (bestClear*100f).ToString("F0") + "cm (R=" + (R*100f).ToString("F1") + "cm)");
        g.cue.SetYaw(yaw); await Task.Delay(200);
        g.cue.Shoot(0.9f);
        await WaitFor(() => g.Phase == Rancho.BilliardGame.State.Resolving, 40000);
        sb.AppendLine("resolvendo: placar J=" + g.Scores[0] + " (esperado 0 se a falta foi aplicada) | msg='" + G<string>("message") + "' | bolaBranca.Pocketed=" + g.cueBall.Pocketed + " pos=" + g.cueBall.Position.ToString("F2") + " vez=" + g.Current);
        await WaitFor(() => g.Phase == Rancho.BilliardGame.State.Aiming, 10000);
        sb.AppendLine("proximo turno: Phase=" + g.Phase + " vez=" + (g.Current == 0 ? "Jogador" : "Ferdinando") + " | bolaBranca.Pocketed=" + g.cueBall.Pocketed + " pos=" + g.cueBall.Position.ToString("F2") + " y=" + g.cueBall.Position.y.ToString("F3") + " (BallY=" + G<float>("BallY").ToString("F3") + ")");
        await WaitFor(() => g.Current == 1 && fe.InPosition, 15000);
        sb.AppendLine("Ferdinando em posicao=" + fe.InPosition + " | Jogador no repouso a " + (Rest(pl)*100f).ToString("F0") + "cm");
        return sb.ToString();
    }
    static int CountAlive() { int n = 0; foreach (var b in G<System.Collections.Generic.List<Rancho.DungBall>>("allBalls")) if (!b.Pocketed) n++; return n; }
}