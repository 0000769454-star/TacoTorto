
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Rancho;
public static class AnimalTest
{
    static string Fmt(float v) { return v.ToString("F2"); }
    public static async Task<string> Run(int seconds)
    {
        var sb = new StringBuilder(); var farm = GameObject.Find("Fazenda").transform;
        var cows = new List<AnimalLife>(); var hens = new List<AnimalLife>();
        foreach (var a in farm.GetComponentsInChildren<AnimalLife>()) (a.species == AnimalLife.Species.Cow ? cows : hens).Add(a);
        var walker = Object.FindAnyObjectByType<PlayerWalker>(); var cc = walker.GetComponent<CharacterController>();
        // 1) comportamento natural, jogador longe
        var maxPitch = new float[cows.Count]; var maxKnee = new float[cows.Count]; var moved = new float[cows.Count]; var graze = new bool[cows.Count]; var last = new Vector3[cows.Count]; var voices = 0; var wasPlaying = new bool[cows.Count + hens.Count];
        for (int i = 0; i < cows.Count; i++) last[i] = cows[i].transform.position;
        float t0 = Time.time; int frames = 0; float dtSum = 0f;
        while (Time.time - t0 < seconds)
        {
            await Task.Delay(50); frames++;
            for (int i = 0; i < cows.Count; i++)
            {
                var c = cows[i]; var fa = c.GetComponent<FarmAnimal>();
                float pitch = Mathf.DeltaAngle(0f, fa.head.localEulerAngles.x); if (pitch > maxPitch[i]) maxPitch[i] = pitch; if (c.Grazing) graze[i] = true;
                foreach (var k in c.knees) { float kx = Mathf.DeltaAngle(0f, k.localEulerAngles.x); if (kx > maxKnee[i]) maxKnee[i] = kx; }
                moved[i] += Vector3.Distance(c.transform.position, last[i]); last[i] = c.transform.position;
            }
            int idx = 0; foreach (var a in cows) { var s = a.GetComponent<AudioSource>(); if (s != null && s.isPlaying && !wasPlaying[idx]) voices++; wasPlaying[idx] = s != null && s.isPlaying; idx++; }
            foreach (var a in hens) { var s = a.GetComponent<AudioSource>(); if (s != null && s.isPlaying && !wasPlaying[idx]) voices++; wasPlaying[idx] = s != null && s.isPlaying; idx++; }
        }
        sb.AppendLine("## natural " + seconds + "s (tempo de jogo)");
        for (int i = 0; i < cows.Count; i++) sb.AppendLine("  " + cows[i].name + ": andou " + Fmt(moved[i]) + " m | pastou=" + graze[i] + " | cabeca baixa max=" + Fmt(maxPitch[i]) + " graus | joelho max=" + Fmt(maxKnee[i]) + " graus");
        sb.AppendLine("  vozes tocadas (vacas+galinhas)=" + voices);
        // 2) galinha foge
        var hen = hens[0]; var hfa = hen.GetComponent<FarmAnimal>(); Vector3 hp = hen.transform.position;
        cc.enabled = false; walker.transform.position = hp + new Vector3(0.8f, 0f, 0f) ; cc.enabled = true;
        float d0 = Vector3.Distance(hp, walker.transform.position); await Task.Delay(100);
        bool fled = false; float maxWing = 0f; float t1 = Time.time; bool clucked = false;
        while (Time.time - t1 < 1.6f) { await Task.Delay(30); if (hen.Fleeing) fled = true; var w = hen.wings[0]; float wa = Mathf.Abs(Mathf.DeltaAngle(0f, w.localEulerAngles.z)); if (wa > maxWing) maxWing = wa; var s = hen.GetComponent<AudioSource>(); if (s != null && s.isPlaying) clucked = true; }
        Vector3 pl = walker.transform.position; sb.AppendLine("## galinha: dist inicial=" + Fmt(d0) + " m -> final=" + Fmt(Vector3.Distance(hen.transform.position, new Vector3(pl.x, hen.transform.position.y, pl.z))) + " m | fugiu=" + fled + " | asa max=" + Fmt(maxWing) + " graus | cacarejou=" + clucked + " | hold liberado=" + (!hfa.hold) + " | dentro da zona=" + (hen.transform.position.x >= hfa.zoneMin.x - .01f && hen.transform.position.x <= hfa.zoneMax.x + .01f && hen.transform.position.z >= hfa.zoneMin.y - .01f && hen.transform.position.z <= hfa.zoneMax.y + .01f));
        // 3) vaca observa e ordenha
        var cow = cows[0]; var cfa = cow.GetComponent<FarmAnimal>(); cfa.hold = false;
        cc.enabled = false; walker.transform.position = cow.transform.position + cow.transform.right * 2.6f; cc.enabled = true;
        await Task.Delay(2500);
        sb.AppendLine("## vaca observa: yaw da cabeca=" + Fmt(Mathf.DeltaAngle(0f, cfa.head.localEulerAngles.y)) + " graus (jogador a 2,6 m do lado direito)");
        var cowC = cow.GetComponent<Cow>(); bool started = cowC.StartMilking(walker.transform.position); await Task.Delay(300); bool holdDuring = cfa.hold; await Task.Delay(2200);
        sb.AppendLine("## ordenha: iniciou=" + started + " | hold durante=" + holdDuring + " | terminou=" + (!cowC.Milking) + " | hold depois=" + cfa.hold + " | tempo p/ proxima=" + Fmt(cowC.SecondsToReady) + " s");
        // 4) ovo
        int before = 0; foreach (var p in Pickup.OnGround) if (p.kind == Pickup.Kind.Egg) before++;
        hens[1].GetComponent<Chicken>().LayEgg(); await Task.Delay(200); int after = 0; foreach (var p in Pickup.OnGround) if (p.kind == Pickup.Kind.Egg) after++;
        sb.AppendLine("## ovo: antes=" + before + " depois=" + after);
        return sb.ToString();
    }
}
