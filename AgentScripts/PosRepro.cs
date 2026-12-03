
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class PosRepro
{
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(30); } return c(); }
    public static async Task<string> Run(int recordMs)
    {
        var g = Rancho.BilliardGame.Instance; var sb = new StringBuilder();
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        var w = p.GetComponent<Rancho.PlayerWalker>();
        sb.AppendLine("focused=" + Application.isFocused + " runInBg=" + Application.runInBackground);
        bool ready = await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && g.cue.InputEnabled, 30000);
        sb.AppendLine("pronto p/ mirar: " + ready + " InPosition=" + p.InPosition);
        if (!ready) return sb.ToString();
        await WaitFor(() => p.InPosition, 15000);
        g.cue.Shoot(0.6f);
        sb.AppendLine("tacada do jogador dada. Score=" + string.Join("/", g.Scores));
        bool ferd = await WaitFor(() => g.Current == 1, 60000);
        sb.AppendLine("vez do Ferdinando: " + ferd);
        bool back = await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming, 120000);
        sb.AppendLine("vez voltou ao jogador: " + back + " Score=" + string.Join("/", g.Scores));
        if (!back) return sb.ToString();
        float t0 = Time.realtimeSinceStartup; float lastLog = -1; string prev = null; int rows = 0;
        sb.AppendLine("t(s) | Walking UsingCue Resting InPosition InputEn Phase | pos | yaw | speed");
        while ((Time.realtimeSinceStartup - t0) * 1000f < recordMs)
        {
            string key = w.Walking + "|" + p.UsingCue + "|" + p.Resting + "|" + p.InPosition + "|" + g.cue.InputEnabled + "|" + g.Phase + "|" + g.Current;
            float t = Time.realtimeSinceStartup - t0;
            if (key != prev || t - lastLog >= 1f)
            {
                var pos = p.transform.position;
                sb.AppendLine(t.ToString("F2") + " | " + key + " | (" + pos.x.ToString("F2") + "," + pos.z.ToString("F2") + ") | " + p.transform.eulerAngles.y.ToString("F1") + " | " + p.Speed.ToString("F2"));
                prev = key; lastLog = t; rows++;
            }
            await Task.Delay(50);
        }
        return sb.ToString();
    }
}