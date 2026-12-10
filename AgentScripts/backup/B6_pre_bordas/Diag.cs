
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class DiagWatch : MonoBehaviour
{
    public Rancho.BilliardGame g;
    public Rancho.DungBall firstHit; public Vector3 firstHitV0, firstHitP0; public float cueSpeedAtHit; public Vector3 cueDirAtHit;
    public float firstHitDist; public List<Rancho.DungBall> potted = new List<Rancho.DungBall>(); public bool scratch;
    public float stillTime, elapsed; public int ballsMovedFirst;
    float lastCueSp; Vector3 lastCueV; Vector3 lastPos;
    void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime;
        var all = new List<Rancho.DungBall>(); all.Add(g.cueBall); all.AddRange(g.objectBalls);
        bool moving = false;
        foreach (var b in all)
        {
            if (b.Pocketed) continue;
            if (b.Body.linearVelocity.sqrMagnitude > 0.0004f) moving = true;
            foreach (var p in g.pockets) if (p.Contains(b.Position)) { if (b == g.cueBall) scratch = true; else potted.Add(b); b.Pocket(); break; }
        }
        if (firstHit == null)
        {
            foreach (var b in g.objectBalls) if (!b.Pocketed && b.Body.linearVelocity.sqrMagnitude > 0.0025f)
            { firstHit = b; firstHitV0 = b.Body.linearVelocity; firstHitP0 = b.Position; cueSpeedAtHit = lastCueSp; cueDirAtHit = lastCueV; lastPos = b.Position; break; }
        }
        else if (!firstHit.Pocketed) { var p = firstHit.Position; firstHitDist += new Vector3(p.x - lastPos.x, 0, p.z - lastPos.z).magnitude; lastPos = p; }
        lastCueSp = g.cueBall.Body.linearVelocity.magnitude; lastCueV = g.cueBall.Body.linearVelocity;
        stillTime = moving ? 0f : stillTime + Time.fixedDeltaTime;
    }
}

public static class Diag
{
    static void Sim(float v0, float k, float a, out float stop)
    {
        float v = v0, w = 0f, x = 0f; bool sl = true;
        for (int i = 0; i < 3000 && v > 0.035f; i++) { float vp = v; if (sl) { v -= 2.9f * 0.01f; w += 2.5f * 2.9f * 0.01f; if (w >= v) { w = v; sl = false; } } v -= (k * v + a) * 0.01f; if (v < 0) v = 0; x += 0.5f * (vp + v) * 0.01f; }
        stop = x;
    }
    public static async Task<string> Run(int[] seeds)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; float R = Rancho.DungBall.Radius;
        var choose = typeof(Rancho.BilliardGame).GetMethod("ChooseShot", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        float oldErr = g.aimErrorDegrees; g.aimErrorDegrees = 0f; float oldScale = Time.timeScale; Time.timeScale = 3f;
        float hx = g.felt.lossyScale.x * 0.5f, hz = g.felt.lossyScale.z * 0.5f; float by = g.felt.position.y + g.felt.lossyScale.y * 0.5f + R + 0.0005f;
        var sb = new StringBuilder(); float k = cb.Body.linearDamping, a = cb.rollingDecel;
        sb.AppendLine("seed | power v0 | cut(graus) vAlvo(real) | modelo: stopDist(vAlvo) vs dBP | percorreu | resultado | posicoes do alvo/cacapas");
        foreach (int seed in seeds)
        {
            var rnd = new System.Random(seed); var pos = new List<Vector3>();
            for (int i = 0; i < 4; i++) for (int tries = 0; tries < 200; tries++)
            {
                float x = g.felt.position.x + (float)(rnd.NextDouble() * 2 - 1) * (hx - 0.18f); float z = g.felt.position.z + (float)(rnd.NextDouble() * 2 - 1) * (hz - 0.18f);
                var p = new Vector3(x, by, z); bool ok = true; foreach (var q in pos) if ((q - p).magnitude < 0.16f) ok = false; if (ok) { pos.Add(p); break; }
            }
            cb.Respawn(pos[0]); for (int i = 0; i < g.objectBalls.Length; i++) g.objectBalls[i].Respawn(pos[i + 1]); await Task.Delay(120);
            Random.InitState(seed * 7 + 3); var args = new object[] { 0f, 0f }; choose.Invoke(g, args);
            float yaw = (float)args[0], power = (float)args[1]; float v0 = Mathf.Max(0.3f, power * g.cue.maxSpeed);
            var w = cb.gameObject.AddComponent<DiagWatch>(); w.g = g;
            Vector3 dir = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad)); var c0 = cb.Position;
            cb.Body.linearVelocity = dir * v0;
            float tm = Time.realtimeSinceStartup + 30f; await Task.Delay(300);
            while (Time.realtimeSinceStartup < tm && w.stillTime < 0.5f && w.elapsed < 14f) await Task.Delay(40);
            string line = seed + " | " + power.ToString("F2") + " " + v0.ToString("F2") + " | ";
            if (w.firstHit == null) line += "sem contato";
            else
            {
                Vector3 vd = new Vector3(w.firstHitV0.x, 0, w.firstHitV0.z); float vo = vd.magnitude; vd.Normalize();
                float cut = Vector3.Angle(dir, vd); float st; Sim(vo, k, a, out st);
                Rancho.Pocket best = null; float bestAng = 999, dBP = 0; foreach (var p in g.pockets) { Vector3 d = p.transform.position - w.firstHitP0; d.y = 0; float ang = Vector3.Angle(vd, d); if (ang < bestAng) { bestAng = ang; best = p; dBP = d.magnitude; } }
                bool pt = w.potted.Contains(w.firstHit);
                line += cut.ToString("F0") + " " + vo.ToString("F2") + " | " + st.ToString("F2") + " vs " + dBP.ToString("F2") + " (ang p/ cacapa " + bestAng.ToString("F0") + ") | " + w.firstHitDist.ToString("F2") + " | " + (pt ? "ENCACAPOU" : "nao") + (w.scratch ? " FALTA" : "") + " | tacada branca->alvo dist=" + (w.firstHitP0 - c0).magnitude.ToString("F2") + " cue speed no contato=" + w.cueSpeedAtHit.ToString("F2") + " bolas encacapadas=" + w.potted.Count;
            }
            sb.AppendLine(line); Object.Destroy(w);
        }
        Time.timeScale = oldScale; g.aimErrorDegrees = oldErr;
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(g, null);
        File.WriteAllText("AgentScripts/diag_curta.txt", sb.ToString());
        return sb.ToString();
    }
}
