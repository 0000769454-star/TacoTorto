
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public static class AimTap
{
    public static async Task<string> Run(int holdMs, bool shift)
    {
        var g = Rancho.BilliardGame.Instance;
        var kb = Keyboard.current;
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>(FindObjectsSortMode.None)) if (c.playerIndex == 0) p = c;
        var sb = new StringBuilder();
        float y0 = g.cue.Yaw;
        sb.AppendLine("inicio yaw=" + y0.ToString("F2") + " inPos=" + p.InPosition);
        if (shift) InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D, Key.LeftShift)); else InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
        await Task.Delay(holdMs);
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        float yRel = g.cue.Yaw;
        sb.AppendLine("solto apos "+holdMs+"ms: yaw="+yRel.ToString("F2")+" (+"+Mathf.DeltaAngle(y0,yRel).ToString("F2")+")");
        float prev = yRel; int stuck = 0;
        for (int i = 1; i <= 12; i++)
        {
            await Task.Delay(100);
            float y = g.cue.Yaw;
            sb.AppendLine("+"+(i*100)+"ms yaw="+y.ToString("F2")+" dv/100ms="+Mathf.DeltaAngle(prev,y).ToString("F3")+" inPos="+p.InPosition+" input="+g.cue.InputEnabled);
            prev = y;
        }
        sb.AppendLine("total=" + Mathf.DeltaAngle(y0, g.cue.Yaw).ToString("F2"));
        return sb.ToString();
    }
}