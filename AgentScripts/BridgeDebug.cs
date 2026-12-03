
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class BridgeDebug
{
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(20); } return c(); }
    static string Compute(Rancho.RanchoCharacter p, Rancho.CueController cue)
    {
        var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        float k = (float)typeof(Rancho.RanchoCharacter).GetProperty("K", bf).GetValue(p);
        float ik = (float)typeof(Rancho.RanchoCharacter).GetField("ikW", bf).GetValue(p);
        var cr = cue.cueRoot; Vector3 tip = cr.position; Vector3 cf = cr.forward; Vector3 dir = cue.Dir; Vector3 bp = cue.Target.Position;
        float topY = p.felt != null ? p.felt.position.y + p.felt.lossyScale.y * 0.5f : bp.y - 0.04f;
        float sp = Vector3.Dot(p.shoulderR.position - tip, -cf);
        float sR = Mathf.Clamp(sp - 0.22f * k, 0.45f, 1.40f);
        float tipToBall = Mathf.Max(0f, Vector3.Dot(bp - tip, dir));
        float reachL = (p.upperArmLength + p.foreArmLength) * k * 0.97f;
        float gapMax = Mathf.Max(0.30f, tipToBall + sR - 0.30f);
        Vector3 onFelt = new Vector3(bp.x, topY + 0.04f, bp.z);
        float gap = 0.30f; bool ok = false;
        for (float g = 0.30f; g <= gapMax + 1e-4f; g += 0.02f) { gap = g; if (Vector3.Distance(p.shoulderL.position, onFelt - dir * g) <= reachL) { ok = true; break; } }
        Vector3 target = onFelt - dir * gap;
        float minD = 99f; float minG = 0f;
        for (float g = 0.10f; g <= 2.5f; g += 0.02f) { float d = Vector3.Distance(p.shoulderL.position, onFelt - dir * g); if (d < minD) { minD = d; minG = g; } }
        return "ikW=" + ik.ToString("F2") + " torsoX=" + p.torso.eulerAngles.x.ToString("F0") + " | ombroE=" + p.shoulderL.position.ToString("F2") + " feltroY=" + topY.ToString("F2") + " bola=" + bp.ToString("F2") + " | gapEscolhido=" + gap.ToString("F2") + " (alcancou=" + ok + ", gapMax=" + gapMax.ToString("F2") + ") dist ombro->alvo=" + Vector3.Distance(p.shoulderL.position, target).ToString("F2") + " alcance97%=" + reachL.ToString("F2") + " | melhor ponto possivel na linha: gap=" + minG.ToString("F2") + " dist=" + minD.ToString("F2") + " | maoE=" + p.handL.position.ToString("F2") + " dist mao->alvo=" + Vector3.Distance(p.handL.position, target).ToString("F2");
    }
    public static async Task<string> Run()
    {
        var g = Rancho.BilliardGame.Instance; var cue = g.cue; var sb = new StringBuilder();
        Rancho.RanchoCharacter pl = null, fe = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) { if (c.playerIndex == 0) pl = c; else fe = c; }
        await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && cue.InputEnabled && pl.InPosition, 30000);
        await Task.Delay(1000);
        sb.AppendLine("JOGADOR   " + Compute(pl, cue));
        cue.Shoot(0.6f);
        await WaitFor(() => g.Current == 1, 60000);
        await WaitFor(() => g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming && fe.UsingCue, 45000);
        string last = "sem amostra"; int n = 0;
        while (g.Current == 1 && fe.UsingCue && cue.State.ToString() == "Aiming") { last = Compute(fe, cue); n++; await Task.Delay(50); }
        sb.AppendLine("FERDINANDO (amostras=" + n + ") " + last);
        return sb.ToString();
    }
}