
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class HandErr
{
    public static async Task<string> Run(float[] offsets, int settleMs)
    {
        var g = Rancho.BilliardGame.Instance;
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        float old = p.cueSideOffset; var sb = new StringBuilder();
        foreach (var off in offsets)
        {
            p.cueSideOffset = off;
            await Task.Delay(settleMs);
            var cr = g.cue.cueRoot; Vector3 tip = cr.position; Vector3 cf = cr.forward;
            Vector3 hr = p.handR.position;
            float t = Vector3.Dot(hr - tip, cf);
            float rErr = Vector3.Distance(hr, tip + cf * t);
            float topY = p.felt != null ? p.felt.position.y + p.felt.lossyScale.y * 0.5f : g.cue.Target.Position.y - 0.04f;
            Vector3 bp = g.cue.Target.Position;
            Vector3 bridge = new Vector3(bp.x, topY + 0.04f, bp.z) - g.cue.Dir * 0.30f;
            float lErr = Vector3.Distance(p.handL.position, bridge);
            float reach = (p.upperArmLength + p.foreArmLength) * p.transform.lossyScale.y;
            float lReachNeeded = Vector3.Distance(p.shoulderL.position, bridge);
            float rReachNeeded = Vector3.Distance(p.shoulderR.position, tip + cf * t);
            sb.AppendLine("offset=" + off.ToString("F2") + " inPos=" + p.InPosition + " | mao D a " + (rErr*100f).ToString("F1") + "cm do eixo do taco (alcance necessario " + rReachNeeded.ToString("F2") + "/" + reach.ToString("F2") + ") | mao E a " + (lErr*100f).ToString("F1") + "cm da ponte (alcance necessario " + lReachNeeded.ToString("F2") + "/" + reach.ToString("F2") + ")");
        }
        p.cueSideOffset = old;
        return sb.ToString();
    }
}