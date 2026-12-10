
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class Diag2
{
    public static async Task<string> Run(int[] seeds)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; float R = Rancho.DungBall.Radius;
        var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var tg = typeof(Rancho.BilliardGame);
        var inside = tg.GetMethod("InsidePlayfield", bf); var blocked = tg.GetMethod("Blocked", bf); var shotPower = tg.GetMethod("ShotPower", bf);
        float hx = g.felt.lossyScale.x * 0.5f, hz = g.felt.lossyScale.z * 0.5f; float by = g.felt.position.y + g.felt.lossyScale.y * 0.5f + R + 0.0005f;
        var sb = new StringBuilder();
        sb.AppendLine("seed | escolha da IA: alvo/cacapa cut dCG dBP score | ShotPower(dCG,dBP,cut)");
        foreach (int seed in seeds)
        {
            var rnd = new System.Random(seed); var pos = new List<Vector3>();
            for (int i = 0; i < 4; i++) for (int tries = 0; tries < 200; tries++)
            {
                float x = g.felt.position.x + (float)(rnd.NextDouble() * 2 - 1) * (hx - 0.18f); float z = g.felt.position.z + (float)(rnd.NextDouble() * 2 - 1) * (hz - 0.18f);
                var p = new Vector3(x, by, z); bool ok = true; foreach (var q in pos) if ((q - p).magnitude < 0.16f) ok = false; if (ok) { pos.Add(p); break; }
            }
            cb.Respawn(pos[0]); for (int i = 0; i < g.objectBalls.Length; i++) g.objectBalls[i].Respawn(pos[i + 1]); await Task.Delay(100);
            Vector3 c = cb.Position; float bestScore = float.MaxValue; int bi = -1, bp = -1; float bCut = 0, bDCG = 0, bDBP = 0; float bpenalty = 0;
            for (int bIdx = 0; bIdx < g.objectBalls.Length; bIdx++)
            {
                var b = g.objectBalls[bIdx]; if (b.Pocketed) continue;
                for (int pIdx = 0; pIdx < g.pockets.Length; pIdx++)
                {
                    var p = g.pockets[pIdx];
                    Vector3 bpv = p.transform.position - b.Position; bpv.y = 0; float dBP = bpv.magnitude; if (dBP < 0.01f) continue; Vector3 uBP = bpv / dBP;
                    Vector3 ghost = b.Position - uBP * (2f * R); Vector3 cg = ghost - c; cg.y = 0; float dCG = cg.magnitude; if (dCG < 0.02f) continue; Vector3 uCG = cg / dCG;
                    float cut = Vector3.Angle(uCG, uBP); if (cut > 70f) continue;
                    if (!(bool)inside.Invoke(g, new object[] { ghost })) continue;
                    float penalty = 0f;
                    if ((bool)blocked.Invoke(g, new object[] { c, ghost, cb, b })) penalty += 100f;
                    if ((bool)blocked.Invoke(g, new object[] { b.Position, p.transform.position, b, null })) penalty += 100f;
                    float score = cut * 0.8f + (dCG + dBP) * 15f + penalty;
                    if (score < bestScore) { bestScore = score; bi = bIdx; bp = pIdx; bCut = cut; bDCG = dCG; bDBP = dBP; bpenalty = penalty; }
                }
            }
            float pw = bi >= 0 ? (float)shotPower.Invoke(g, new object[] { bDCG, bDBP, bCut }) : -1f;
            sb.AppendLine(seed + " | B" + bi + "/P" + bp + " cut=" + bCut.ToString("F0") + " dCG=" + bDCG.ToString("F2") + " dBP=" + bDBP.ToString("F2") + " score=" + bestScore.ToString("F0") + (bpenalty > 0 ? " (BLOQUEADA, penalidade " + bpenalty + ")" : "") + " | power=" + pw.ToString("F2") + " v0=" + (pw * g.cue.maxSpeed).ToString("F2"));
        }
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", bf).Invoke(g, null);
        return sb.ToString();
    }
}
