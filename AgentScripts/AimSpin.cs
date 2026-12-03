
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public static class AimSpin
{
    public static async Task<string> Run(int ms, bool dKey)
    {
        var g = Rancho.BilliardGame.Instance;
        var kb = Keyboard.current;
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        int flips = 0, disabledFrames = 0, samples = 0; bool last = p.InPosition;
        float maxLag = 0f, y0 = g.cue.Yaw, minV = 999f, maxV = 0f, prevY = y0; float prevT = Time.time;
        float maxDist = 0f;
        InputSystem.QueueStateEvent(kb, new KeyboardState(dKey ? Key.D : Key.A));
        int n = ms / 30;
        for (int i = 0; i < n; i++)
        {
            await Task.Delay(30);
            samples++;
            if (p.InPosition != last) { flips++; last = p.InPosition; }
            if (!g.cue.InputEnabled) disabledFrames++;
            float lag = Mathf.Abs(Mathf.DeltaAngle(p.transform.eulerAngles.y, g.cue.Yaw));
            if (lag > maxLag) maxLag = lag;
            Vector3 ball = g.cue.Target.Position; Vector3 d = p.transform.position - ball; d.y = 0;
            if (d.magnitude > maxDist) maxDist = d.magnitude;
            float dt = Time.time - prevT;
            if (dt > 0.001f) { float v = Mathf.Abs(Mathf.DeltaAngle(prevY, g.cue.Yaw)) / dt; if (i > 10) { if (v < minV) minV = v; if (v > maxV) maxV = v; } }
            prevY = g.cue.Yaw; prevT = Time.time;
        }
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        await Task.Delay(800);
        return "amostras=" + samples + " giro total=" + Mathf.DeltaAngle(y0, g.cue.Yaw).ToString("F1") + "deg (sinal) | flips InPosition=" + flips + " | frames com InputEnabled=false=" + disabledFrames + " | max defasagem corpo-mira=" + maxLag.ToString("F1") + "deg (holdYaw=30) | dist max corpo-bola=" + maxDist.ToString("F2") + "m | vel mira min/max=" + minV.ToString("F1") + "/" + maxV.ToString("F1") + " deg/s | final inPos=" + p.InPosition;
    }
}