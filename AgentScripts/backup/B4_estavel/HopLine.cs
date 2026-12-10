
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public class HopRec2 : MonoBehaviour
{
    public Rigidbody rb; public float yMax = -9, tHop; public float t0; public bool first = true; public float yFirst;
    void FixedUpdate() { var p = rb.position; if (p.y > yMax) { yMax = p.y; tHop = Time.fixedTime - t0; } }
}
public static class HopLine
{
    public static async Task<string> Run(float cap, float[] speeds, float[] zs)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; var sb = new StringBuilder();
        var all = new List<Rancho.DungBall>(); all.Add(cb); all.AddRange(g.objectBalls);
        float[] old = new float[all.Count]; for (int i = 0; i < all.Count; i++) old[i] = all[i].Body.maxAngularVelocity;
        if (cap > 0f) foreach (var b in all) b.Body.maxAngularVelocity = cap;
        sb.AppendLine("##### cap=" + cb.Body.maxAngularVelocity.ToString("F0") + " (salto em mm, tacada reta +x a partir de x=-1.1)");
        var rec = cb.gameObject.AddComponent<HopRec2>(); rec.rb = cb.Body; float y0 = cb.transform.position.y;
        foreach (float z in zs)
        {
            var line = new StringBuilder("  z=" + z.ToString("F2") + ": ");
            foreach (float v0 in speeds)
            {
                for (int i = 0; i < g.objectBalls.Length; i++) { var ob = g.objectBalls[i]; ob.gameObject.SetActive(true); ob.Body.isKinematic = true; ob.transform.position = new Vector3(3f + i, y0, 5f); ob.Body.position = ob.transform.position; }
                cb.gameObject.SetActive(true); cb.Body.isKinematic = false; cb.Body.linearVelocity = Vector3.zero; cb.Body.angularVelocity = Vector3.zero;
                cb.Body.position = new Vector3(-1.1f, y0, z); cb.transform.position = cb.Body.position; cb.Body.rotation = Quaternion.identity; cb.transform.rotation = Quaternion.identity;
                rec.yMax = -9; rec.t0 = Time.fixedTime; cb.Body.linearVelocity = new Vector3(v0, 0f, 0f);
                float tmax = Time.realtimeSinceStartup + 14f; await Task.Delay(300);
                while (Time.realtimeSinceStartup < tmax && cb.Body.linearVelocity.sqrMagnitude > 0.0001f && !cb.Pocketed && cb.gameObject.activeSelf) await Task.Delay(50);
                line.Append("v" + v0.ToString("F1") + "=" + ((rec.yMax - y0) * 1000f).ToString("F1") + "  ");
            }
            sb.AppendLine(line.ToString());
        }
        Object.Destroy(rec);
        for (int i = 0; i < all.Count; i++) all[i].Body.maxAngularVelocity = old[i];
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(g, null);
        return sb.ToString();
    }
}