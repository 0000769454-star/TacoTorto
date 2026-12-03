
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
public static class ShotWatch
{
    public static async Task<string> Run(int totalMs)
    {
        var g = Rancho.BilliardGame.Instance; var kb = Keyboard.current; var mouse = Mouse.current;
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        var sb = new StringBuilder(); string last = ""; float t0 = Time.time; int shots = 0;
        g.cue.ShotFired += () => { shots++; sb.AppendLine("  >>> ShotFired t=" + (Time.time).ToString("F2") + " Current=" + g.Current + " human=" + g.cue.HumanControl + " Power=" + g.cue.Power.ToString("F2") + " space=" + kb.spaceKey.isPressed + " LMB=" + mouse.leftButton.isPressed); };
        float end = Time.time + totalMs / 1000f; int guard = 0;
        while (Time.time < end && guard++ < 4000)
        {
            string s = "Cur=" + g.Current + " Phase=" + g.Phase + " cue=" + g.cue.State + " human=" + g.cue.HumanControl + " inputEn=" + g.cue.InputEnabled + " inPos(p0)=" + p.InPosition + " space=" + kb.spaceKey.isPressed + " LMB=" + mouse.leftButton.isPressed + " RMB=" + mouse.rightButton.isPressed + " Pw>0=" + (g.cue.Power > 0.001f);
            if (s != last) { sb.AppendLine("t=" + Time.time.ToString("F2") + " " + s + " Power=" + g.cue.Power.ToString("F2")); last = s; }
            await Task.Delay(20);
        }
        sb.AppendLine("fim. tiros observados=" + shots);
        return sb.ToString();
    }
}