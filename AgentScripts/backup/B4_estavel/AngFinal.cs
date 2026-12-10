
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class AngFinal
{
    const float R = Rancho.DungBall.Radius;
    static void Place(Rancho.DungBall b, float x, float z, float vx, float vz)
    {
        var y = b.transform.position.y; b.gameObject.SetActive(true);
        var rb = b.Body; rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.position = new Vector3(x, y, z); b.transform.position = new Vector3(x, y, z); b.transform.rotation = Quaternion.identity; rb.rotation = Quaternion.identity;
        rb.linearVelocity = new Vector3(vx, 0f, vz);
    }
    static string Full(AngRec rc, float v0, string tag)
    {
        var d = rc.d; float t0 = d[0][0]; float wMax = 0, wyMax = 0, yMin = 9, yMax = -9, dist = 0, tRoll = -1; int rails = 0; float prevVx = d[0][3], prevVz = d[0][4];
        for (int i = 0; i < d.Count; i++)
        {
            var s = d[i]; float v = Mathf.Sqrt(s[3]*s[3] + s[4]*s[4]); float wh = Mathf.Sqrt(s[5]*s[5] + s[7]*s[7]);
            if (wh > wMax) wMax = wh; if (Mathf.Abs(s[6]) > wyMax) wyMax = Mathf.Abs(s[6]); if (s[8] < yMin) yMin = s[8]; if (s[8] > yMax) yMax = s[8];
            if (i > 0) dist += Mathf.Sqrt(Mathf.Pow(s[1]-d[i-1][1],2) + Mathf.Pow(s[2]-d[i-1][2],2));
            float sx = s[3] + R*s[7], sz = s[4] - R*s[5]; float slip = Mathf.Sqrt(sx*sx+sz*sz);
            if (tRoll < 0 && v > 0.1f && slip < 0.05f*v) tRoll = s[0]-t0;
            if (i > 0 && (Mathf.Sign(s[3]) != Mathf.Sign(prevVx) || Mathf.Sign(s[4]) != Mathf.Sign(prevVz)) && Mathf.Abs(s[3]-prevVx) + Mathf.Abs(s[4]-prevVz) > 0.5f) rails++;
            prevVx = s[3]; prevVz = s[4];
        }
        return tag + " | 1a rolagem em " + (tRoll < 0 ? "NUNCA" : tRoll.ToString("F2") + "s") + " | para em " + (d[d.Count-1][0]-t0).ToString("F2") + "s, caminho " + dist.ToString("F2") + "m, " + rails + " bordas | omega_h max=" + wMax.ToString("F0") + " omega_y max=" + wyMax.ToString("F1") + " | y=" + (yMin*1000f).ToString("F1") + "..." + (yMax*1000f).ToString("F1") + "mm";
    }
    public static async Task<string> Run(float capOverride)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; var sb = new StringBuilder();
        var all = new List<Rancho.DungBall>(); all.Add(cb); all.AddRange(g.objectBalls);
        float[] old = new float[all.Count]; for (int i = 0; i < all.Count; i++) old[i] = all[i].Body.maxAngularVelocity;
        if (capOverride > 0f) foreach (var b in all) b.Body.maxAngularVelocity = capOverride;
        sb.AppendLine("##### maxAngularVelocity em uso: " + cb.Body.maxAngularVelocity.ToString("F1") + " (maxRollingSpeed=" + cb.maxRollingSpeed + ") rollingDecel=" + cb.rollingDecel + " linDamp=" + cb.Body.linearDamping + " angDamp=" + cb.Body.angularDamping);
        var rc = cb.gameObject.AddComponent<AngRec>(); rc.rb = cb.Body;
        foreach (float v0 in new[] { 0.5f, 1.0f, 2.0f, 3.5f })
        {
            for (int i = 0; i < g.objectBalls.Length; i++) { Place(g.objectBalls[i], 3f + i, 5f, 0, 0); g.objectBalls[i].Body.isKinematic = true; }
            rc.d.Clear(); Place(cb, -1.1f, 0f, v0, 0f);
            bool toStop = v0 <= 2.01f; float tmax = Time.realtimeSinceStartup + 12f; await Task.Delay(250);
            while (Time.realtimeSinceStartup < tmax) { var l = rc.d[rc.d.Count-1]; if (toStop ? cb.Body.linearVelocity.sqrMagnitude < 0.0001f : l[1] > 1.05f) break; await Task.Delay(25); }
            var last = rc.d[rc.d.Count-1]; float vEnd = Mathf.Sqrt(last[3]*last[3] + last[4]*last[4]);
            sb.AppendLine("LIVRE " + AngSweep.One(rc, v0, toStop) + (toStop ? "" : " | v ao fim da janela=" + vEnd.ToString("F2") + " m/s"));
        }
        // tacadas completas ate parar (com bordas), como no jogo
        var cases = new (string tag, float vx, float vz)[] { ("COMPLETA 3.0 m/s +x", 3.0f, 0f), ("COMPLETA 5.5 m/s +x", 5.5f, 0f), ("COMPLETA 5.5 m/s diagonal", 4.4f, 3.3f) };
        foreach (var c in cases)
        {
            for (int i = 0; i < g.objectBalls.Length; i++) { Place(g.objectBalls[i], 3f + i, 5f, 0, 0); g.objectBalls[i].Body.isKinematic = true; }
            rc.d.Clear(); Place(cb, -1.1f, 0f, c.vx, c.vz);
            float tmax = Time.realtimeSinceStartup + 20f; await Task.Delay(300);
            while (Time.realtimeSinceStartup < tmax && cb.Body.linearVelocity.sqrMagnitude > 0.0001f) await Task.Delay(50);
            sb.AppendLine(Full(rc, Mathf.Sqrt(c.vx*c.vx + c.vz*c.vz), c.tag));
        }
        Object.Destroy(rc);
        for (int i = 0; i < all.Count; i++) all[i].Body.maxAngularVelocity = old[i];
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(g, null);
        return sb.ToString();
    }
}