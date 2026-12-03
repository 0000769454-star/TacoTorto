
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public static class ShotRepro
{
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(30); } return c(); }
    public static async Task<string> Run(int tapMs)
    {
        var g = Rancho.BilliardGame.Instance; var kb = Keyboard.current; var sb = new StringBuilder();
        Rancho.RanchoCharacter p = null; foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        var w = p.GetComponent<Rancho.PlayerWalker>();
        int shots = 0; g.cue.ShotFired += () => shots++;
        bool ready = await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && g.cue.InputEnabled, 20000);
        sb.AppendLine("pronto p/ mirar: " + ready + " Walking=" + w.Walking);

        // TESTE 1: Espaco segurado enquanto o corpo ainda nao esta em posicao (Tab -> segura Espaco -> Tab de volta)
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Tab)); await Task.Delay(120);
        InputSystem.QueueStateEvent(kb, new KeyboardState()); await Task.Delay(200);
        sb.AppendLine("T1 apos Tab: Walking=" + w.Walking + " inputEn=" + g.cue.InputEnabled);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); await Task.Delay(150);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space, Key.Tab)); await Task.Delay(120);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); // solta so o Tab; Espaco continua segurado
        bool enabled = await WaitFor(() => g.cue.InputEnabled, 20000);
        sb.AppendLine("T1 InputEnabled voltou com Espaco ainda segurado: " + enabled + " Power=" + g.cue.Power.ToString("F2") + " Walking=" + w.Walking);
        await Task.Delay(500);
        sb.AppendLine("T1 apos 500ms segurando: Power=" + g.cue.Power.ToString("F2") + " (charging sem o jogador ter apertado dentro da mira)");
        InputSystem.QueueStateEvent(kb, new KeyboardState()); await Task.Delay(300);
        sb.AppendLine("T1 RESULTADO: tiros=" + shots + " Phase=" + g.Phase + " cue=" + g.cue.State);
        return sb.ToString();
    }
}