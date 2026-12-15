
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Rancho;
public static class AnimalTest2
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder(); var farm = GameObject.Find("Fazenda").transform;
        var walker = Object.FindAnyObjectByType<PlayerWalker>(); var cc = walker.GetComponent<CharacterController>();
        Cow pick = null; foreach (var c in farm.GetComponentsInChildren<Cow>()) if (c.CanMilk) { pick = c; break; }
        if (pick == null) { await Task.Delay(1000); foreach (var c in farm.GetComponentsInChildren<Cow>()) if (c.CanMilk) { pick = c; break; } }
        if (pick == null) return "nenhuma vaca pronta para ordenha";
        var life = pick.GetComponent<AnimalLife>(); var fa = pick.GetComponent<FarmAnimal>();
        // espera a vaca parar e nao pastar, com o jogador longe
        cc.enabled = false; walker.transform.position = pick.transform.position + new Vector3(30f, 0f, 0f); cc.enabled = true;
        float tw = Time.time; while (Time.time - tw < 25f) { await Task.Delay(100); if (!life.Grazing && fa.head != null) { Vector3 a = pick.transform.position; await Task.Delay(300); if (Vector3.Distance(a, pick.transform.position) < 0.005f) break; } }
        cc.enabled = false; walker.transform.position = pick.transform.position + pick.transform.right * 2.6f; cc.enabled = true;
        await Task.Delay(2500);
        float yawR = Mathf.DeltaAngle(0f, fa.head.localEulerAngles.y);
        sb.AppendLine(pick.name + ": jogador a 2,6 m a DIREITA -> yaw da cabeca=" + yawR.ToString("F1") + " graus");
        cc.enabled = false; walker.transform.position = pick.transform.position - pick.transform.right * 2.6f; cc.enabled = true;
        await Task.Delay(2500);
        sb.AppendLine("  jogador a 2,6 m a ESQUERDA -> yaw=" + Mathf.DeltaAngle(0f, fa.head.localEulerAngles.y).ToString("F1") + " graus");
        bool ok = pick.StartMilking(walker.transform.position); await Task.Delay(400); bool holdDuring = fa.hold; float prog = pick.Progress;
        int milkBefore = Object.FindObjectsByType<Pickup>().Length; await Task.Delay(2400);
        int milkAfter = Object.FindObjectsByType<Pickup>().Length;
        sb.AppendLine("ordenha: iniciou=" + ok + " hold durante=" + holdDuring + " progresso(0,4s)=" + prog.ToString("F2") + " terminou=" + (!pick.Milking) + " hold depois=" + fa.hold + " pickups " + milkBefore + "->" + milkAfter);
        return sb.ToString();
    }
}
