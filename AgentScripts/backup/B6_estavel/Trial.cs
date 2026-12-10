
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class TrialWatch : MonoBehaviour
{
    public Rancho.BilliardGame g;
    public Rancho.DungBall firstHit; public float firstHitDist; public Vector3 firstHitV0; public Vector3 firstHitP0;
    public List<Rancho.DungBall> potted = new List<Rancho.DungBall>();
    public bool scratch; public float stillTime; public float elapsed;
    Vector3 lastPos;
    void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime;
        var all = new List<Rancho.DungBall>(); all.Add(g.cueBall); all.AddRange(g.objectBalls);
        bool moving = false;
        foreach (var b in all)
        {
            if (b.Pocketed) continue;
            if (b.Body.linearVelocity.sqrMagnitude > 0.0004f) moving = true;
            foreach (var p in g.pockets)
                if (p.Contains(b.Position)) { if (b == g.cueBall) scratch = true; else potted.Add(b); b.Pocket(); break; }
        }
        if (firstHit == null)
        {
            foreach (var b in g.objectBalls) if (!b.Pocketed && b.Body.linearVelocity.sqrMagnitude > 0.0025f) { firstHit = b; firstHitV0 = b.Body.linearVelocity; firstHitP0 = b.Position; lastPos = b.Position; break; }
        }
        else if (!firstHit.Pocketed) { var p = firstHit.Position; firstHitDist += new Vector3(p.x - lastPos.x, 0, p.z - lastPos.z).magnitude; lastPos = p; }
        stillTime = moving ? 0f : stillTime + Time.fixedDeltaTime;
    }
}

public static class Trial
{
    public static async Task<string> Run(int n, int seed0, string tag)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; float R = Rancho.DungBall.Radius;
        var choose = typeof(Rancho.BilliardGame).GetMethod("ChooseShot", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        float oldErr = g.aimErrorDegrees; g.aimErrorDegrees = 0f;
        float oldScale = Time.timeScale; Time.timeScale = 3f;
        float hx = g.felt.lossyScale.x * 0.5f, hz = g.felt.lossyScale.z * 0.5f;
        float by = g.felt.position.y + g.felt.lossyScale.y * 0.5f + R + 0.0005f;
        var sb = new StringBuilder(); var lines = new StringBuilder();
        int potShots = 0, scratches = 0, shortCount = 0, hitCount = 0, totalPotted = 0; float sumRatio = 0; int nRatio = 0;
        lines.AppendLine("seed yaw power v0 | alvo ratio(dist/dBP) potted scratch");
        for (int t = 0; t < n; t++)
        {
            int seed = seed0 + t; var rnd = new System.Random(seed);
            var pos = new List<Vector3>();
            for (int i = 0; i < 4; i++)
            {
                for (int tries = 0; tries < 200; tries++)
                {
                    float x = g.felt.position.x + (float)(rnd.NextDouble() * 2 - 1) * (hx - 0.18f);
                    float z = g.felt.position.z + (float)(rnd.NextDouble() * 2 - 1) * (hz - 0.18f);
                    var p = new Vector3(x, by, z); bool ok = true;
                    foreach (var q in pos) if ((q - p).magnitude < 0.16f) ok = false;
                    if (ok) { pos.Add(p); break; }
                }
            }
            cb.Respawn(pos[0]); for (int i = 0; i < g.objectBalls.Length; i++) g.objectBalls[i].Respawn(pos[i + 1]);
            await Task.Delay(120);
            Random.InitState(seed * 7 + 3);
            var args = new object[] { 0f, 0f }; choose.Invoke(g, args);
            float yaw = (float)args[0], power = (float)args[1];
            float v0 = Mathf.Max(0.3f, power * g.cue.maxSpeed);
            var w = cb.gameObject.AddComponent<TrialWatch>(); w.g = g;
            Vector3 dir = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
            cb.Body.linearVelocity = dir * v0;
            float tm = Time.realtimeSinceStartup + 30f; await Task.Delay(300);
            while (Time.realtimeSinceStartup < tm && w.stillTime < 0.5f && w.elapsed < 14f) await Task.Delay(40);
            string tgt = "-"; float ratio = -1; string note = "";
            if (w.firstHit != null)
            {
                hitCount++;
                int bi = System.Array.IndexOf(g.objectBalls, w.firstHit);
                tgt = "B" + bi;
                Vector3 vd = new Vector3(w.firstHitV0.x, 0, w.firstHitV0.z).normalized;
                Rancho.Pocket best = null; float bestAng = 999f; float dBP = 1f;
                foreach (var p in g.pockets)
                {
                    Vector3 d = p.transform.position - w.firstHitP0; d.y = 0;
                    float ang = Vector3.Angle(vd, d);
                    if (ang < bestAng) { bestAng = ang; best = p; dBP = d.magnitude; }
                }
                bool pottedIt = w.potted.Contains(w.firstHit);
                ratio = (pottedIt ? w.firstHitDist : w.firstHitDist) / dBP;
                if (!pottedIt && bestAng < 12f && ratio < 1.0f) { shortCount++; note = " CURTA(ang=" + bestAng.ToString("F0") + ")"; }
                if (!pottedIt) { sumRatio += ratio; nRatio++; }
            }
            if (w.potted.Count > 0) potShots++;
            totalPotted += w.potted.Count; if (w.scratch) scratches++;
            lines.AppendLine(seed + " " + yaw.ToString("F1") + " " + power.ToString("F2") + " " + v0.ToString("F2") + " | " + tgt + " " + ratio.ToString("F2") + " " + w.potted.Count + " " + (w.scratch ? "FALTA" : "-") + note);
            Object.Destroy(w);
        }
        Time.timeScale = oldScale; g.aimErrorDegrees = oldErr;
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(g, null);
        sb.AppendLine("TAG=" + tag + " n=" + n + " seeds=" + seed0 + ".." + (seed0 + n - 1));
        sb.AppendLine("tacadas com bola encacapada: " + potShots + "/" + n + " | bolas encacapadas: " + totalPotted + " | faltas (branca na cacapa): " + scratches);
        sb.AppendLine("bola-alvo parou CURTA (alinhada <12 graus e percorreu < distancia da cacapa): " + shortCount + "/" + hitCount);
        File.WriteAllText("AgentScripts/trial_" + tag + ".txt", sb.ToString() + lines.ToString());
        return sb.ToString() + lines.ToString();
    }
}
