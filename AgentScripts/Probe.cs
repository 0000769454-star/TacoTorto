
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public class ProbeRec : MonoBehaviour
{
    public Rigidbody rb; public bool noSpin, fix; public float yMax, preY; public int hits; public Vector3 vPre, vPost, nrm, last;
    void FixedUpdate() { var p = rb.position; if (p.y > yMax) yMax = p.y; preY = p.y; last = rb.linearVelocity; if (noSpin && hits == 0) rb.angularVelocity = Vector3.zero; }
    void OnCollisionEnter(Collision c)
    {
        var n = c.GetContact(0).normal; if (c.rigidbody != null || Mathf.Abs(n.y) > 0.5f) return;
        var v = rb.linearVelocity;
        if (hits == 0) { vPre = last; vPost = v; nrm = n; } hits++;
        if (fix && v.y > 0f) { rb.linearVelocity = new Vector3(v.x, 0f, v.z); var p = rb.position; if (p.y > preY) { p.y = preY; rb.position = p; } }
    }
}
public static class Probe
{
    public static async Task<string> Run(string mode)
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; var sb = new StringBuilder("## " + mode + "\n");
        var cush = new List<Collider>(); foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude)) if (c.name.StartsWith("Borda_")) cush.Add(c);
        var mat = cush[0].sharedMaterial; float df = mat.dynamicFriction, sf = mat.staticFriction; var comb = mat.frictionCombine; var co = cush[0].contactOffset;
        var bm = cb.GetComponent<Collider>().sharedMaterial; float bdf = bm.dynamicFriction, bsf = bm.staticFriction;
        var rec = cb.gameObject.AddComponent<ProbeRec>(); rec.rb = cb.Body; float y0 = cb.transform.position.y;
        try
        {
            if (mode == "atrito0") foreach (var c in cush) { var m = c.material; m.dynamicFriction = 0; m.staticFriction = 0; m.frictionCombine = PhysicsMaterialCombine.Multiply; }
            if (mode == "co2mm") foreach (var c in cush) c.contactOffset = 0.002f;
            rec.noSpin = mode == "semspin"; rec.fix = mode == "fix";
            Time.timeScale = 2f;
            var cases = new List<float[]>();
            foreach (var v in new float[] { 2.5f, 3.5f, 4.5f, 5.5f }) cases.Add(new float[] { -1.1f, 0f, 0f, v });
            cases.Add(new float[] { 0f, 0f, 45f, 2f }); cases.Add(new float[] { 0f, 0f, 45f, 5.5f });
            foreach (var k in cases)
            {
                for (int i = 0; i < g.objectBalls.Length; i++) { var ob = g.objectBalls[i]; ob.gameObject.SetActive(true); ob.Body.isKinematic = true; ob.transform.position = new Vector3(3f + i, y0, 5f); ob.Body.position = ob.transform.position; }
                cb.gameObject.SetActive(true); cb.Body.isKinematic = false; cb.Body.linearVelocity = Vector3.zero; cb.Body.angularVelocity = Vector3.zero;
                var start = new Vector3(k[0], y0, k[1]); cb.Body.position = start; cb.transform.position = start; cb.Body.rotation = Quaternion.identity; cb.transform.rotation = Quaternion.identity;
                await Task.Delay(100);
                rec.yMax = y0; rec.hits = 0; float a = k[2] * Mathf.Deg2Rad; float t0 = Time.time;
                cb.Body.linearVelocity = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * k[3];
                await Task.Delay(200);
                float tmax = Time.realtimeSinceStartup + 10f;
                while (Time.realtimeSinceStartup < tmax && cb.Body.linearVelocity.sqrMagnitude > 0.0001f && !cb.Pocketed) await Task.Delay(30);
                var n = rec.nrm; var tin = rec.vPre - Vector3.Dot(rec.vPre, n) * n; var tout = rec.vPost - Vector3.Dot(rec.vPost, n) * n; tin.y = 0; tout.y = 0;
                float vn = Mathf.Abs(Vector3.Dot(rec.vPre, n)); float e = vn > 0 ? Mathf.Abs(Vector3.Dot(rec.vPost, n)) / vn : 0;
                sb.AppendLine($"ang={k[2]} v0={k[3]}: salto={(rec.yMax - y0) * 1000f:F1}mm vy_pos={rec.vPost.y:F3} vn_in={vn:F2} e={e:F3} tang={(tin.magnitude > 0.05f ? tout.magnitude / tin.magnitude : 0):F3} fim=({cb.Body.position.x:F3};{cb.Body.position.z:F3}) y={cb.Body.position.y - y0:F4} t={Time.time - t0:F2}s hits={rec.hits}");
            }
        }
        finally
        {
            Time.timeScale = 1f; Object.Destroy(rec);
            if (mode == "atrito0") foreach (var c in cush) c.sharedMaterial = mat;
            if (mode == "co2mm") foreach (var c in cush) c.contactOffset = co;
        }
        return sb.ToString();
    }
}
