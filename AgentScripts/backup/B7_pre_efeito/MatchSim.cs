
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class MatchSim
{
    static Rancho.RanchoCharacter pl, fe; static Rancho.BilliardGame g; static StringBuilder sb; static float t0;
    
    static T G<T>(string n)
    {
        var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        var fi = typeof(Rancho.BilliardGame).GetField(n, bf); if (fi != null) return (T)fi.GetValue(g);
        var pi = typeof(Rancho.BilliardGame).GetProperty(n, bf); return (T)pi.GetValue(g);
    }
    static System.Collections.Generic.List<Rancho.DungBall> AllBalls() { return G<System.Collections.Generic.List<Rancho.DungBall>>("allBalls"); }
    static float Rest(Rancho.RanchoCharacter c) { return Vector3.Distance(new Vector3(c.transform.position.x,0,c.transform.position.z), new Vector3(c.restSpot.position.x,0,c.restSpot.position.z)); }
    static string Balls()
    {
        var s = new StringBuilder();
        foreach (var b in AllBalls()) s.Append(b.name + (b.Pocketed ? "[X]" : "(" + b.Position.x.ToString("F2") + "," + b.Position.z.ToString("F2") + ")") + " ");
        return s.ToString();
    }
    static void Check(string ctx)
    {
        foreach (var b in AllBalls())
        {
            if (b.Pocketed) continue;
            Vector3 d = b.Position - g.felt.position;
            if (Mathf.Abs(d.x) > G<float>("HalfX") + 0.05f || Mathf.Abs(d.z) > G<float>("HalfZ") + 0.05f || b.Position.y < G<float>("BallY") - 0.05f)
                sb.AppendLine("  !! ANOMALIA (" + ctx + "): bola " + b.name + " fora da mesa em " + b.Position.ToString("F2"));
        }
    }
    public static async Task<string> Run(int maxSeconds)
    {
        g = Rancho.BilliardGame.Instance; sb = new StringBuilder(); t0 = Time.realtimeSinceStartup;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) { if (c.playerIndex == 0) pl = c; else fe = c; }
        var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        var choose = typeof(Rancho.BilliardGame).GetMethod("ChooseShot", bf);
        sb.AppendLine("inicio: Phase=" + g.Phase + " Current=" + g.Current + " Scores=" + g.Scores[0] + "x" + g.Scores[1] + " | " + Balls());
        var lastPhase = g.Phase; int lastCur = g.Current; float phaseT = Time.realtimeSinceStartup; int shots = 0; int turn = 0;
        bool shotThisTurn = false; bool sampledOther = false;
        while (Time.realtimeSinceStartup - t0 < maxSeconds)
        {
            float now = Time.realtimeSinceStartup;
            if (g.Phase != lastPhase || g.Current != lastCur)
            {
                float dur = now - phaseT;
                if (g.Phase == Rancho.BilliardGame.State.Aiming) { turn++; shotThisTurn = false; sampledOther = false; }
                sb.AppendLine(((now - t0)).ToString("F1") + "s | turno#" + turn + " " + lastPhase + "(" + dur.ToString("F1") + "s) -> " + g.Phase + " vez=" + (g.Current == 0 ? "Jogador" : "Ferdinando") + " placar=" + g.Scores[0] + "x" + g.Scores[1] + " | " + Balls());
                Check("mudanca de fase");
                lastPhase = g.Phase; lastCur = g.Current; phaseT = now;
            }
            if (g.Phase == Rancho.BilliardGame.State.GameOver) break;
            if (now - phaseT > 45f) { sb.AppendLine("  !! TRAVADO: fase " + g.Phase + " ha mais de 45 s (vez=" + g.Current + ")"); phaseT = now + 1000f; }
            var active = g.Current == 0 ? pl : fe; var other = g.Current == 0 ? fe : pl;
            if (g.Phase == Rancho.BilliardGame.State.Aiming && active.InPosition && !sampledOther) { sampledOther = true; sb.AppendLine("  em posicao: " + (g.Current == 0 ? "Jogador" : "Ferdinando") + " | outro no ponto de espera a " + (Rest(other) * 100f).ToString("F0") + "cm"); }
            if (g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && !shotThisTurn && g.cue.InputEnabled && pl.InPosition)
            {
                shotThisTurn = true;
                await Task.Delay(700);
                if (g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming)
                {
                    var a = new object[] { 0f, 0f }; choose.Invoke(g, a);
                    g.cue.SetYaw((float)a[0]); await Task.Delay(150);
                    sb.AppendLine("  Jogador taca: yaw=" + ((float)a[0]).ToString("F1") + " power=" + ((float)a[1]).ToString("F2"));
                    g.cue.Shoot((float)a[1]); shots++;
                }
            }
            await Task.Delay(40);
        }
        sb.AppendLine("fim da execucao em " + (Time.realtimeSinceStartup - t0).ToString("F0") + "s: Phase=" + g.Phase + " placar=" + g.Scores[0] + "x" + g.Scores[1] + " winnerText='" + G<string>("winnerText") + "' tacadasDoJogador=" + shots);
        sb.AppendLine("repouso: Jogador " + (Rest(pl) * 100f).ToString("F0") + "cm, Ferdinando " + (Rest(fe) * 100f).ToString("F0") + "cm | UsingCue J/F=" + pl.UsingCue + "/" + fe.UsingCue + " Resting J/F=" + pl.Resting + "/" + fe.Resting);
        return sb.ToString();
    }
}