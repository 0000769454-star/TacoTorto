
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Rancho;
public static class AnimalTest3
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder(); var walker = Object.FindAnyObjectByType<PlayerWalker>(); var cc = walker.GetComponent<CharacterController>();
        foreach (var name in new[] { "Vaca_2", "Vaca_3" })
        {
            var cow = GameObject.Find(name); var fa = cow.GetComponent<FarmAnimal>(); float maxR = 0f, maxL = 0f; int still = 0, n = 0; float t0 = Time.time;
            while (Time.time - t0 < 10f)
            {
                var pos = cow.transform.position;
                float side = ((int)((Time.time - t0) / 5f) % 2 == 0) ? 1f : -1f;
                cc.enabled = false; walker.transform.position = pos + cow.transform.right * (3.0f * side); cc.enabled = true;
                await Task.Delay(50); n++;
                float yaw = Mathf.DeltaAngle(0f, fa.head.localEulerAngles.y); if (side > 0) maxR = Mathf.Max(maxR, yaw); else maxL = Mathf.Min(maxL, yaw);
                if (Vector3.Distance(pos, cow.transform.position) < 0.001f) still++;
            }
            sb.AppendLine(name + ": jogador a 3 m | yaw max a direita=" + maxR.ToString("F1") + " | yaw max a esquerda=" + maxL.ToString("F1") + " | amostras paradas=" + still + "/" + n);
        }
        return sb.ToString();
    }
}
