
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public static class Stage2
{
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(30); } return c(); }
    public static async Task<string> ToFerdinandoTurn()
    {
        var g = Rancho.BilliardGame.Instance; var kb = Keyboard.current; var sb = new StringBuilder(); var cue = g.cue;
        Rancho.RanchoCharacter pl = null, fe = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) { if (c.playerIndex == 0) pl = c; else fe = c; }
        int shots = 0; cue.ShotFired += () => shots++;
        bool ready = await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && cue.InputEnabled, 25000);
        sb.AppendLine("pronto: " + ready);
        await Task.Delay(800);
        float p = 0.6f;
        var shoot = typeof(Rancho.CueController).GetMethod("Shoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        sb.AppendLine("Shoot encontrado: " + (shoot != null) + " (teclado simulado nao funciona sem foco no Editor)");
        shoot.Invoke(cue, new object[] { p });
        await WaitFor(() => shots > 0, 4000);
        sb.AppendLine("tacada do jogador: Power=" + p.ToString("F2") + " tiros=" + shots + " Current=" + g.Current + " Phase=" + g.Phase);
        bool fturn = await WaitFor(() => g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming && fe.InPosition, 45000);
        sb.AppendLine("vez do Ferdinando alcancada: " + fturn);
        await Task.Delay(500);
        var rig = Object.FindAnyObjectByType<Rancho.GameCameraRig>();
        sb.AppendLine("mode=" + rig.mode + " IsOverview=" + rig.IsOverview + " cam=" + rig.transform.position + " Ferdinando pos=" + fe.transform.position + " UsingCue=" + fe.UsingCue + " hide=" + fe.hideBodyInAimView);
        Time.timeScale = 0f;
        sb.AppendLine("timeScale=0 (congelado para captura; restaurar depois)");
        return sb.ToString();
    }
    public static string Unfreeze() { Time.timeScale = 1f; return "timeScale=1"; }
}