
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public class PhysRecA : MonoBehaviour
{
    public Rigidbody rb; public List<float[]> d = new List<float[]>();
    void FixedUpdate() { d.Add(new float[] { Time.fixedTime, rb.position.x, rb.position.z, rb.linearVelocity.x, rb.linearVelocity.z, rb.angularVelocity.magnitude }); }
}
public static class PhysA
{
    static float Sp(float[] s) { return Mathf.Sqrt(s[3] * s[3] + s[4] * s[4]); }
    static void Place(Rancho.DungBall b, float x, float z, float vx, float vz)
    {
        var y = b.transform.position.y; b.gameObject.SetActive(true);
        var rb = b.Body; rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.position = new Vector3(x, y, z); b.transform.position = new Vector3(x, y, z); b.transform.rotation = Quaternion.identity; rb.rotation = Quaternion.identity;
        rb.linearVelocity = new Vector3(vx, 0f, vz);
    }
    public static async Task<string> Run(float decel, float damp)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; var sb = new StringBuilder();
        var all = new List<Rancho.DungBall>(); all.Add(cb); all.AddRange(g.objectBalls);
        foreach (var b in all) { b.rollingDecel = decel; b.Body.linearDamping = damp; }
        sb.AppendLine("rollingDecel=" + decel + " linearDamping=" + damp);
        var rc = cb.gameObject.AddComponent<PhysRecA>(); rc.rb = cb.Body;
        foreach (float v0 in new[] { 1.0f, 2.0f, 3.0f })
        {
            for (int i = 0; i < g.objectBalls.Length; i++) { Place(g.objectBalls[i], 3f + i, 5f, 0, 0); g.objectBalls[i].Body.isKinematic = true; }
            rc.d.Clear(); Place(cb, -1.1f, 0f, v0, 0f);
            float tmax = Time.realtimeSinceStartup + 25f; await Task.Delay(300);
            while (Time.realtimeSinceStartup < tmax && cb.Body.linearVelocity.sqrMagnitude > 0.0001f) await Task.Delay(50);
            var d = rc.d; float t0 = d[0][0]; float tEnd = d[d.Count - 1][0];
            float dist = 0; for (int i = 1; i < d.Count; i++) dist += Mathf.Sqrt(Mathf.Pow(d[i][1] - d[i - 1][1], 2) + Mathf.Pow(d[i][2] - d[i - 1][2], 2));
            float v05 = -1, v1 = -1, v2 = -1; foreach (var s in d) { if (v05 < 0 && s[0] - t0 >= 0.5f) v05 = Sp(s); if (v1 < 0 && s[0] - t0 >= 1.0f) v1 = Sp(s); if (v2 < 0 && s[0] - t0 >= 2.0f) v2 = Sp(s); }
            // tempo gasto abaixo de 0.3 m/s (fase de 'rastejar')
            float tLow = 0; for (int i = 1; i < d.Count; i++) if (Sp(d[i]) < 0.3f && Sp(d[i]) > 0.001f) tLow += d[i][0] - d[i - 1][0];
            sb.AppendLine("v0=" + v0.ToString("F1") + ": para em " + (tEnd - t0).ToString("F2") + "s, caminho " + dist.ToString("F2") + "m | v(0.5s)=" + v05.ToString("F2") + " v(1s)=" + v1.ToString("F2") + " v(2s)=" + v2.ToString("F2") + " | tempo <0.3m/s=" + tLow.ToString("F2") + "s");
        }
        Object.Destroy(rc);
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(g, null);
        return sb.ToString();
    }
}