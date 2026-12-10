
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class Diag3Watch : MonoBehaviour
{
    public Rancho.BilliardGame g; public Rancho.DungBall target; public bool hit; public Vector3 cuePosAtHit, tgtPosAtHit, cueVPre, cueVPost, tgtVPost; public float t; public int steps;
    Vector3 prevCueV; float prevDist = 99f;
    void FixedUpdate()
    {
        if (hit) { steps++; if (steps == 3) { cueVPost = g.cueBall.Body.linearVelocity; tgtVPost = target.Body.linearVelocity; } return; }
        float d = (g.cueBall.Position - target.Position).magnitude;
        if (d <= 2f * Rancho.DungBall.Radius + 0.004f) { hit = true; cuePosAtHit = g.cueBall.Position; tgtPosAtHit = target.Position; cueVPre = prevCueV; }
        prevCueV = g.cueBall.Body.linearVelocity; t += Time.fixedDeltaTime;
    }
}

public static class Diag3
{
    public static async Task<string> Run(int[] seeds)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; float R = Rancho.DungBall.Radius;
        var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var tg = typeof(Rancho.BilliardGame);
        var inside = tg.GetMethod("InsidePlayfield", bf); var blocked = tg.GetMethod("Blocked", bf); var choose = tg.GetMethod("ChooseShot", bf);
        float oldErr = g.aimErrorDegrees; g.aimErrorDegrees = 0f; float oldScale = Time.timeScale; Time.timeScale = 3f;
        float hx = g.felt.lossyScale.x * 0.5f, hz = g.felt.lossyScale.z * 0.5f; float by = g.felt.position.y + g.felt.lossyScale.y * 0.5f + R + 0.0005f;
        var sb = new StringBuilder();
        foreach (int seed in seeds)
        {
            var rnd = new System.Random(seed); var pos = new List<Vector3>();
            for (int i = 0; i < 4; i++) for (int tries = 0; tries < 200; tries++)
            {
                float x = g.felt.position.x + (float)(rnd.NextDouble() * 2 - 1) * (hx - 0.18f); float z = g.felt.position.z + (float)(rnd.NextDouble() * 2 - 1) * (hz - 0.18f);
                var p = new Vector3(x, by, z); bool ok = true; foreach (var q in pos) if ((q - p).magnitude < 0.16f) ok = false; if (ok) { pos.Add(p); break; }
            }
            cb.Respawn(pos[0]); for (int i = 0; i < g.objectBalls.Length; i++) g.objectBalls[i].Respawn(pos[i + 1]); await Task.Delay(100);
            // plano (copia da busca)
            Vector3 c = cb.Position; float bestScore = float.MaxValue; int bi = -1, bp = -1; Vector3 bGhost = Vector3.zero, bUBP = Vector3.zero, bUCG = Vector3.zero; float bCut = 0;
            for (int bIdx = 0; bIdx < g.objectBalls.Length; bIdx++) { var b = g.objectBalls[bIdx];
                for (int pIdx = 0; pIdx < g.pockets.Length; pIdx++) { var p = g.pockets[pIdx];
                    Vector3 bpv = p.transform.position - b.Position; bpv.y = 0; float dBP = bpv.magnitude; if (dBP < 0.01f) continue; Vector3 uBP = bpv / dBP;
                    Vector3 ghost = b.Position - uBP * (2f * R); Vector3 cg = ghost - c; cg.y = 0; float dCG = cg.magnitude; if (dCG < 0.02f) continue; Vector3 uCG = cg / dCG;
                    float cut = Vector3.Angle(uCG, uBP); if (cut > 70f) continue; if (!(bool)inside.Invoke(g, new object[] { ghost })) continue;
                    float pen = 0f; if ((bool)blocked.Invoke(g, new object[] { c, ghost, cb, b })) pen += 100f; if ((bool)blocked.Invoke(g, new object[] { b.Position, p.transform.position, b, null })) pen += 100f;
                    float score = cut * 0.8f + (dCG + dBP) * 15f + pen; if (score < bestScore) { bestScore = score; bi = bIdx; bp = pIdx; bGhost = ghost; bUBP = uBP; bUCG = uCG; bCut = cut; } } }
            Random.InitState(seed * 7 + 3); var args = new object[] { 0f, 0f }; choose.Invoke(g, args);
            float yaw = (float)args[0], power = (float)args[1]; float v0 = Mathf.Max(0.3f, power * g.cue.maxSpeed);
            Vector3 dir = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
            var tgtBall = g.objectBalls[bi]; var w = cb.gameObject.AddComponent<Diag3Watch>(); w.g = g; w.target = tgtBall;
            cb.Body.linearVelocity = dir * v0; await Task.Delay(900);
            string s = seed + " | plano B" + bi + "/P" + bp + " cutPlan=" + bCut.ToString("F1") + " | angulo(dir, uCG)=" + Vector3.Angle(dir, bUCG).ToString("F1") + " (0 = mirou no fantasma)";
            if (w.hit)
            {
                Vector3 normal = (w.tgtPosAtHit - w.cuePosAtHit); normal.y = 0; normal.Normalize();
                Vector3 vt = new Vector3(w.tgtVPost.x, 0, w.tgtVPost.z); Vector3 vcp = new Vector3(w.cueVPre.x, 0, w.cueVPre.z);
                s += " | CONTATO no alvo planejado: sim | corte geometrico real=" + Vector3.Angle(vcp, normal).ToString("F1") + " | v_pre=" + vcp.magnitude.ToString("F2") + " | alvo apos 3 passos: |v|=" + vt.magnitude.ToString("F2") + " dir vs uBP=" + Vector3.Angle(vt, bUBP).ToString("F1") + " graus | ghost-vs-posicao-no-contato=" + ((w.cuePosAtHit - bGhost).magnitude * 100f).ToString("F1") + " cm";
            }
            else s += " | CONTATO no alvo planejado: NAO (passou " + ((w.t)).ToString("F2") + "s)";
            sb.AppendLine(s); Object.Destroy(w);
            await Task.Delay(4500);
        }
        Time.timeScale = oldScale; g.aimErrorDegrees = oldErr;
        tg.GetMethod("ResetGame", bf).Invoke(g, null);
        return sb.ToString();
    }
}
