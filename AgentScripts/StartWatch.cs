
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class StartWatch
{
    public static async Task<string> Run(int ms)
    {
        var g = Rancho.BilliardGame.Instance; var cue = g.cue; var sb = new StringBuilder();
        Rancho.RanchoCharacter pl = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) pl = c;
        var w = pl.GetComponent<Rancho.PlayerWalker>();
        float t0 = Time.realtimeSinceStartup; string prev = null; float lastLog = -9;
        while ((Time.realtimeSinceStartup - t0) * 1000f < ms)
        {
            float t = Time.realtimeSinceStartup - t0;
            string key = g.Phase + "|cur" + g.Current + "|walk" + w.Walking + "|cue" + pl.UsingCue + "|rest" + pl.Resting + "|inPos" + pl.InPosition + "|inEn" + cue.InputEnabled + "|cueState" + cue.State;
            if (key != prev || t - lastLog > 2f)
            {
                var p = pl.transform.position; var bp = cue.Target != null ? cue.Target.Position : Vector3.zero;
                sb.AppendLine(t.ToString("F2") + " | " + key + " | corpo(" + p.x.ToString("F2") + "," + p.z.ToString("F2") + ") bola(" + bp.x.ToString("F2") + "," + bp.z.ToString("F2") + ") yaw=" + cue.Yaw.ToString("F1"));
                prev = key; lastLog = t;
            }
            await Task.Delay(50);
        }
        return sb.ToString();
    }
}