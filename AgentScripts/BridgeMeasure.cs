
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class BridgeMeasure
{
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(30); } return c(); }
    static string Sample(Rancho.RanchoCharacter p, Rancho.CueController cue)
    {
        Vector3 bp = cue.Target.Position; Vector3 dir = cue.Dir;
        float topY = p.felt != null ? p.felt.position.y + p.felt.lossyScale.y * 0.5f : bp.y - 0.04f;
        Vector3 h = p.handL.position;
        Vector3 rel = h - bp;
        float along = Vector3.Dot(rel, dir);               // negativo = atras da bola
        Vector3 perpV = rel - dir * along; perpV.y = 0f;
        float perp = perpV.magnitude;
        float dy = h.y - (topY + 0.04f);
        float reach = (p.upperArmLength + p.foreArmLength) * p.transform.lossyScale.y;
        float shoulderToHand = Vector3.Distance(p.shoulderL.position, h);
        float elbowBend = Vector3.Distance(p.shoulderL.position, p.elbowL.position);
        return "bola=(" + bp.x.ToString("F2") + "," + bp.z.ToString("F2") + ") corpo=(" + p.transform.position.x.ToString("F2") + "," + p.transform.position.z.ToString("F2") + ") | maoE: atras da bola " + (-along*100f).ToString("F0") + "cm, fora do eixo " + (perp*100f).ToString("F1") + "cm, altura sobre feltro+4cm " + (dy*100f).ToString("F1") + "cm | ombro->mao " + shoulderToHand.ToString("F2") + "m (alcance " + reach.ToString("F2") + ") | inPos=" + p.InPosition + " using=" + p.UsingCue + " rest=" + p.Resting + " foco=" + Application.isFocused;
    }
    public static async Task<string> Run()
    {
        var g = Rancho.BilliardGame.Instance; var cue = g.cue; var sb = new StringBuilder();
        Rancho.RanchoCharacter pl = null, fe = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) { if (c.playerIndex == 0) pl = c; else fe = c; }
        await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && cue.InputEnabled && pl.InPosition, 30000);
        await Task.Delay(1200);
        sb.AppendLine("JOGADOR  " + Sample(pl, cue));
        cue.Shoot(0.6f);
        await WaitFor(() => g.Current == 1, 60000);
        await WaitFor(() => g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming && fe.InPosition && fe.UsingCue, 45000);
        string last = "sem amostra";
        float end = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < end && g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming)
        { if (fe.InPosition && fe.UsingCue) last = Sample(fe, cue); await Task.Delay(50); }
        sb.AppendLine("FERDINANDO " + last);
        return sb.ToString();
    }
}