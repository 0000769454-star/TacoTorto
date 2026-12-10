
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public class HopRec : MonoBehaviour
{
    public Rigidbody rb; public float yMax = -9, yMin = 9, wMax, maxAbsX, maxAbsZ; public int n;
    void FixedUpdate() { var p = rb.position; if (p.y > yMax) yMax = p.y; if (p.y < yMin) yMin = p.y; var w = rb.angularVelocity; if (w.magnitude > wMax) wMax = w.magnitude; if (Mathf.Abs(p.x) > maxAbsX) maxAbsX = Mathf.Abs(p.x); if (Mathf.Abs(p.z) > maxAbsZ) maxAbsZ = Mathf.Abs(p.z); n++; }
}
public static class HopStress
{
    public static async Task<string> Run(float cap, int shots, float speed)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; var sb = new StringBuilder();
        var all = new List<Rancho.DungBall>(); all.Add(cb); all.AddRange(g.objectBalls);
        float[] old = new float[all.Count]; for (int i = 0; i < all.Count; i++) old[i] = all[i].Body.maxAngularVelocity;
        if (cap > 0f) foreach (var b in all) b.Body.maxAngularVelocity = cap;
        sb.AppendLine("##### cap=" + cb.Body.maxAngularVelocity.ToString("F0") + " v0=" + speed + " shots=" + shots);
        var rec = cb.gameObject.AddComponent<HopRec>(); rec.rb = cb.Body;
        var rnd = new System.Random(1234); float y0 = cb.transform.position.y; float hopMax = 0, hopSum = 0; int ok = 0, pocketed = 0, out_ = 0; float wAll = 0;
        for (int s = 0; s < shots; s++)
        {
            float x = (float)(rnd.NextDouble() * 1.4 - 0.7), z = (float)(rnd.NextDouble() * 0.5 - 0.25), ang = (float)(rnd.NextDouble() * 2 * Mathf.PI);
            for (int i = 0; i < g.objectBalls.Length; i++) { var ob = g.objectBalls[i]; ob.gameObject.SetActive(true); ob.Body.isKinematic = true; ob.transform.position = new Vector3(3f + i, y0, 5f); ob.Body.position = ob.transform.position; }
            cb.gameObject.SetActive(true); cb.Body.isKinematic = false; cb.Body.linearVelocity = Vector3.zero; cb.Body.angularVelocity = Vector3.zero;
            cb.Body.position = new Vector3(x, y0, z); cb.transform.position = cb.Body.position; cb.Body.rotation = Quaternion.identity; cb.transform.rotation = Quaternion.identity;
            rec.yMax = -9; rec.yMin = 9; rec.wMax = 0; rec.maxAbsX = 0; rec.maxAbsZ = 0;
            cb.Body.linearVelocity = new Vector3(Mathf.Cos(ang) * speed, 0f, Mathf.Sin(ang) * speed);
            float tmax = Time.realtimeSinceStartup + 14f; await Task.Delay(300);
            while (Time.realtimeSinceStartup < tmax && cb.Body.linearVelocity.sqrMagnitude > 0.0001f && !cb.Pocketed && cb.gameObject.activeSelf) await Task.Delay(50);
            if (cb.Pocketed || !cb.gameObject.activeSelf) { pocketed++; sb.AppendLine("  #" + s + " encacapou/inativa (ignorado)"); continue; }
            float hop = (rec.yMax - y0) * 1000f; bool outside = rec.maxAbsX > 1.45f || rec.maxAbsZ > 0.85f || rec.yMax - y0 > 0.04f; if (outside) out_++;
            ok++; hopSum += hop; if (hop > hopMax) hopMax = hop; if (rec.wMax > wAll) wAll = rec.wMax;
            sb.AppendLine("  #" + s + " ang=" + (ang * Mathf.Rad2Deg).ToString("F0") + " salto=" + hop.ToString("F1") + "mm omega max=" + rec.wMax.ToString("F0") + " |x|max=" + rec.maxAbsX.ToString("F2") + " |z|max=" + rec.maxAbsZ.ToString("F2") + (outside ? "  <<< FORA/ALTO" : ""));
        }
        sb.AppendLine("RESUMO cap=" + cap + ": validas=" + ok + " encacapadas=" + pocketed + " fora/alto=" + out_ + " | salto medio=" + (ok > 0 ? hopSum / ok : 0f).ToString("F1") + "mm, maximo=" + hopMax.ToString("F1") + "mm | omega max geral=" + wAll.ToString("F0") + " rad/s");
        Object.Destroy(rec);
        for (int i = 0; i < all.Count; i++) all[i].Body.maxAngularVelocity = old[i];
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(g, null);
        return sb.ToString();
    }
}