using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public class PhysRecB : MonoBehaviour
{
    public Rigidbody rb; public List<float[]> d = new List<float[]>();
    void FixedUpdate() { d.Add(new float[] { Time.fixedTime, rb.position.x, rb.position.y, rb.position.z, rb.linearVelocity.x, rb.linearVelocity.z, rb.angularVelocity.magnitude }); }
}
public static class PhysA2Check
{
    static float y0;
    static float Sp(float[] s) { return Mathf.Sqrt(s[4] * s[4] + s[5] * s[5]); }
    static void Place(Rancho.DungBall b, float x, float z, float vx, float vz)
    {
        b.gameObject.SetActive(true);
        var rb = b.Body; rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.position = new Vector3(x, y0, z); b.transform.position = new Vector3(x, y0, z); b.transform.rotation = Quaternion.identity; rb.rotation = Quaternion.identity;
        rb.linearVelocity = new Vector3(vx, 0f, vz);
    }
    static void Park(Rancho.DungBall b, float x) { Place(b, x, 5f, 0, 0); b.Body.isKinematic = true; }
    static async Task WaitStop(List<Rancho.DungBall> balls, float maxSec)
    {
        float tmax = Time.realtimeSinceStartup + maxSec; await Task.Delay(300);
        while (Time.realtimeSinceStartup < tmax) { bool mv = false; foreach (var b in balls) if (b.Body.linearVelocity.sqrMagnitude > 1e-8f) mv = true; if (!mv) break; await Task.Delay(50); }
    }
    public static async Task<string> Run()
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; var obj = g.objectBalls; var sb = new StringBuilder();
        y0 = cb.transform.position.y; float R = Rancho.DungBall.Radius;
        var all = new List<Rancho.DungBall>(); all.Add(cb); all.AddRange(obj);
        var recs = new List<PhysRecB>(); foreach (var b in all) { var r = b.gameObject.AddComponent<PhysRecB>(); r.rb = b.Body; recs.Add(r); }
        sb.AppendLine("fixedDt=" + Time.fixedDeltaTime + " rollingDecel=" + cb.rollingDecel + " linDamp=" + cb.Body.linearDamping + " angDamp=" + cb.Body.angularDamping + " maxAngVel=" + cb.Body.maxAngularVelocity);

        // ---- S) estabilidade em repouso: rack + branca, 3 s
        {
            float footX = g.felt.position.x + g.felt.lossyScale.x * 0.25f, headX = g.felt.position.x - g.felt.lossyScale.x * 0.25f, cz = g.felt.position.z; float dd = 2f * R + 0.002f;
            Place(cb, headX, cz, 0, 0); Place(obj[0], footX, cz, 0, 0); Place(obj[1], footX + dd * 0.866f, cz + dd * 0.5f, 0, 0); Place(obj[2], footX + dd * 0.866f, cz - dd * 0.5f, 0, 0);
            await Task.Delay(500); foreach (var r in recs) r.d.Clear(); await Task.Delay(3000);
            float maxV = 0, maxDrift = 0, maxW = 0;
            for (int i = 0; i < recs.Count; i++) { var d = recs[i].d; if (d.Count == 0) continue; foreach (var s in d) { maxV = Mathf.Max(maxV, Sp(s)); maxW = Mathf.Max(maxW, s[6]); } var a = d[0]; var z = d[d.Count - 1]; maxDrift = Mathf.Max(maxDrift, Mathf.Sqrt(Mathf.Pow(z[1] - a[1], 2) + Mathf.Pow(z[3] - a[3], 2))); }
            sb.AppendLine("S repouso 3s (rack+branca): vmax=" + maxV.ToString("F5") + " m/s, omega max=" + maxW.ToString("F4") + " rad/s, deriva max=" + (maxDrift * 1000f).ToString("F3") + " mm, amostras=" + recs[0].d.Count);
        }
        // ---- T) toque suave: branca a 0.30 m da bola alvo
        foreach (float v0 in new[] { 0.5f, 0.8f, 1.2f })
        {
            Park(obj[1], 3.5f); Park(obj[2], 4.5f); Place(obj[0], 0f, 0f, 0, 0); Place(cb, -0.30f, 0f, v0, 0f);
            await Task.Delay(100); foreach (var r in recs) r.d.Clear();
            await WaitStop(new List<Rancho.DungBall> { cb, obj[0] }, 12f);
            var dc = recs[0].d; var dt = recs[1].d; float tStart = dc[0][0];
            float tgtMax = 0, tgtX0 = dt[0][1], tgtX1 = dt[dt.Count - 1][1]; foreach (var s in dt) tgtMax = Mathf.Max(tgtMax, Sp(s));
            float cueAfter = 0; bool hit = tgtMax > 0.02f; float tHit = -1; foreach (var s in dt) if (Sp(s) > 0.02f) { tHit = s[0]; break; }
            if (hit) foreach (var s in dc) if (s[0] >= tHit + 0.03f) { cueAfter = Sp(s); break; }
            float tStopC = dc[dc.Count - 1][0] - tStart, tStopT = dt[dt.Count - 1][0] - tStart;
            sb.AppendLine("T toque v0=" + v0.ToString("F1") + ": contato=" + (hit ? "sim" : "NAO") + " | alvo vmax=" + tgtMax.ToString("F2") + " desloca=" + (tgtX1 - tgtX0).ToString("F2") + "m | branca apos=" + cueAfter.ToString("F2") + " | tudo parado em " + Mathf.Max(tStopC, tStopT).ToString("F2") + "s | parou de verdade=" + (!cb.IsMoving && !obj[0].IsMoving));
        }
        // ---- M) tacada maxima 5.5 m/s contra a tabela direita (z=0.10)
        {
            Park(obj[0], 3.5f); Park(obj[1], 4.5f); Park(obj[2], 5.5f); Place(cb, -1.0f, 0.10f, 5.5f, 0f);
            await Task.Delay(50); foreach (var r in recs) r.d.Clear();
            await WaitStop(new List<Rancho.DungBall> { cb }, 20f);
            var d = recs[0].d; float t0 = d[0][0]; float maxW = 0, wAt = 0, maxX = -9, minX = 9, maxZ = -9, minZ = 9, minY = 9, maxY = -9, path = 0; int bounces = 0; float prevVx = d[0][4], prevVz = d[0][5];
            for (int i = 0; i < d.Count; i++) { var s = d[i]; if (s[6] > maxW) { maxW = s[6]; wAt = Sp(s); } maxX = Mathf.Max(maxX, s[1]); minX = Mathf.Min(minX, s[1]); maxZ = Mathf.Max(maxZ, s[3]); minZ = Mathf.Min(minZ, s[3]); minY = Mathf.Min(minY, s[2]); maxY = Mathf.Max(maxY, s[2]); if (i > 0) path += Mathf.Sqrt(Mathf.Pow(s[1] - d[i - 1][1], 2) + Mathf.Pow(s[3] - d[i - 1][3], 2)); if (prevVx * s[4] < 0 && Mathf.Abs(prevVx) > 0.1f) bounces++; if (prevVz * s[5] < 0 && Mathf.Abs(prevVz) > 0.1f) bounces++; prevVx = s[4]; prevVz = s[5]; }
            float tEnd = d[d.Count - 1][0] - t0; float v1 = -1, v2 = -1; foreach (var s in d) { if (v1 < 0 && s[0] - t0 >= 1f) v1 = Sp(s); if (v2 < 0 && s[0] - t0 >= 2f) v2 = Sp(s); }
            sb.AppendLine("M tacada 5.5 m/s: para em " + tEnd.ToString("F2") + "s, caminho " + path.ToString("F2") + "m, quicadas=" + bounces + " | x[" + minX.ToString("F2") + "," + maxX.ToString("F2") + "] z[" + minZ.ToString("F2") + "," + maxZ.ToString("F2") + "] (limite util x+-1.24, z+-0.61) | y[" + minY.ToString("F4") + "," + maxY.ToString("F4") + "] (y repouso " + y0.ToString("F4") + ") | omega max=" + maxW.ToString("F1") + " rad/s a v=" + wAt.ToString("F2") + " m/s (rolar puro exigiria " + (wAt / R).ToString("F0") + ") | v(1s)=" + v1.ToString("F2") + " v(2s)=" + v2.ToString("F2"));
        }
        foreach (var r in recs) Object.Destroy(r);
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(g, null);
        sb.AppendLine("(jogo reiniciado ao fim: placar " + g.Scores[0] + "x" + g.Scores[1] + ")");
        return sb.ToString();
    }
}
