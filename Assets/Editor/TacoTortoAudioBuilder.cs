using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TacoTorto.Core;

/// <summary>Sintetiza os efeitos e a música da partida (WAV), importa e liga ao GameAudio da cena Game.</summary>
public static class TacoTortoAudioBuilder
{
    const int SR = 44100;
    const string SfxDir = "Assets/Audio/SFX", MusicDir = "Assets/Audio/Music";
    static System.Random rnd;

    static float Noise() { return (float)(rnd.NextDouble() * 2.0 - 1.0); }
    static float[] Buf(float seconds) { return new float[Mathf.CeilToInt(seconds * SR)]; }
    static float Tau(float t, float tau) { return Mathf.Exp(-t / tau); }

    [MenuItem("Taco Torto/4 - Gerar audio da partida")]
    public static void Build()
    {
        rnd = new System.Random(4242);
        if (!AssetDatabase.IsValidFolder("Assets/Audio")) AssetDatabase.CreateFolder("Assets", "Audio");
        if (!AssetDatabase.IsValidFolder(SfxDir)) AssetDatabase.CreateFolder("Assets/Audio", "SFX");
        if (!AssetDatabase.IsValidFolder(MusicDir)) AssetDatabase.CreateFolder("Assets/Audio", "Music");

        Save(SfxDir, "sfx_cue_hit", CueHit(), 0.9f);
        for (int i = 0; i < 3; i++) Save(SfxDir, "sfx_ball_hit_" + i, BallHit(i), 0.8f);
        Save(SfxDir, "sfx_pocket", Pocket(), 0.85f);
        for (int i = 0; i < 3; i++) Save(SfxDir, "sfx_step_" + i, Step(i), 0.7f);
        Save(SfxDir, "sfx_pencil_pickup", Pickup(), 0.8f);
        Save(SfxDir, "sfx_win", Win(), 0.85f);
        Save(SfxDir, "sfx_lose", Lose(), 0.8f);
        Save(MusicDir, "music_game_ambient", Music(), 0.6f);
        AssetDatabase.Refresh();
        Wire();
    }

    // ---------- síntese ----------
    static float[] CueHit()
    {
        var b = Buf(0.2f); float ph = 0f, lp = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = (float)i / SR;
            ph += 2f * Mathf.PI * (90f + 120f * Mathf.Exp(-t * 40f)) / SR;
            float n = Noise(); lp += 0.35f * (n - lp);
            b[i] = Mathf.Sin(ph) * Tau(t, 0.05f) * 0.8f + (n - lp) * Tau(t, 0.004f) * 0.9f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * Tau(t, 0.012f) * 0.35f;
        }
        return b;
    }

    static float[] BallHit(int v)
    {
        float[] f = { 1400f, 1750f, 1250f };
        var b = Buf(0.13f); float lp = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = (float)i / SR;
            float n = Noise(); lp += 0.3f * (n - lp);
            b[i] = (n - lp) * Tau(t, 0.006f) * 0.8f
                 + Mathf.Sin(2f * Mathf.PI * f[v] * t) * Tau(t, 0.018f) * 0.6f
                 + Mathf.Sin(2f * Mathf.PI * f[v] * 2.3f * t) * Tau(t, 0.01f) * 0.25f;
        }
        return b;
    }

    static float[] Pocket()
    {
        var b = Buf(0.5f); float ph = 0f, lp = 0f, ph2 = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = (float)i / SR;
            ph += 2f * Mathf.PI * (70f + 70f * Mathf.Exp(-t * 12f)) / SR;
            float n = Noise(); lp += 0.12f * (n - lp);
            float t2 = Mathf.Max(0f, t - 0.02f);
            ph2 += 2f * Mathf.PI * (300f + 400f * Mathf.Min(1f, t2 / 0.1f)) / SR;
            b[i] = Mathf.Sin(ph) * Tau(t, 0.12f) * 0.9f + lp * Tau(t, 0.08f) * 1.2f + (t > 0.02f ? Mathf.Sin(ph2) * Tau(t2, 0.05f) * 0.3f : 0f);
        }
        return b;
    }

    static float[] Step(int v)
    {
        float[] f = { 95f, 110f, 125f };
        var b = Buf(0.15f); float lp = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = (float)i / SR;
            float n = Noise(); lp += 0.22f * (n - lp);
            b[i] = Mathf.Sin(2f * Mathf.PI * f[v] * t) * Tau(t, 0.035f) * 0.8f + lp * Tau(t, 0.025f) * 1.4f;
        }
        return b;
    }

    static float[] Pickup()
    {
        var b = Buf(0.4f); float ph = 0f, lp = 0f;
        for (int i = 0; i < b.Length; i++)
        {
            float t = (float)i / SR;
            float n = Noise(); lp += 0.3f * (n - lp);
            float s = (n - lp) * Tau(t, 0.005f) * 0.6f;
            if (t > 0.03f)
            {
                float t1 = t - 0.03f;
                ph += 2f * Mathf.PI * (500f + 600f * Mathf.Min(1f, t1 / 0.12f)) / SR;
                s += Mathf.Sin(ph) * Tau(t1, 0.1f) * 0.4f;
            }
            if (t > 0.14f) { float t2 = t - 0.14f; s += Mathf.Sin(2f * Mathf.PI * 700f * t2) * Tau(t2, 0.02f) * 0.5f; }
            if (t > 0.16f) { float t3 = t - 0.16f; s += Mathf.Sin(2f * Mathf.PI * 1760f * t3) * Tau(t3, 0.12f) * 0.25f; }
            b[i] = s;
        }
        return b;
    }

    static void Bell(float[] b, float start, float f, float amp, float tau)
    {
        for (int i = Mathf.FloorToInt(start * SR); i < b.Length; i++)
        {
            float t = (float)i / SR - start;
            float att = Mathf.Min(1f, t / 0.005f);
            b[i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * f * t) + 0.2f * Mathf.Sin(6f * Mathf.PI * f * t)) * att * Tau(t, tau) * amp;
            if (Tau(t, tau) < 0.002f) break;
        }
    }

    static void Clap(float[] b, float start, float amp)
    {
        float lp = 0f;
        for (int i = Mathf.FloorToInt(start * SR); i < b.Length && i < Mathf.FloorToInt(start * SR) + SR / 10; i++)
        {
            float t = (float)i / SR - start;
            float n = Noise(); lp += 0.5f * (n - lp);
            b[i] += (n - lp) * Tau(t, 0.015f) * amp;
        }
    }

    static float[] Win()
    {
        var b = Buf(1.7f);
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < notes.Length; i++) Bell(b, i * 0.12f, notes[i], 0.3f, 0.35f);
        for (float t = 0.5f; t < 1.4f; t += 0.07f + (float)rnd.NextDouble() * 0.05f) Clap(b, t, 0.3f);
        return b;
    }

    static float[] Lose()
    {
        var b = Buf(1.6f);
        float[] notes = { 392f, 370f, 349.23f, 329.63f };
        float[] starts = { 0f, 0.3f, 0.6f, 0.9f };
        float[] lens = { 0.28f, 0.28f, 0.28f, 0.65f };
        float lp = 0f;
        for (int n = 0; n < notes.Length; n++)
        {
            float ph = 0f;
            for (int i = Mathf.FloorToInt(starts[n] * SR); i < Mathf.FloorToInt((starts[n] + lens[n] + 0.1f) * SR) && i < b.Length; i++)
            {
                float t = (float)i / SR - starts[n];
                float slide = n == 3 ? 1f - 0.12f * Mathf.Clamp01((t - 0.15f) / 0.5f) : 1f;
                float vib = 1f + 0.012f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                ph += 2f * Mathf.PI * notes[n] * slide * vib / SR;
                float tone = 0f;
                for (int h = 1; h <= 5; h++) tone += Mathf.Sin(ph * h) / h;
                float env = Mathf.Min(1f, t / 0.02f) * (t < lens[n] ? 1f : Mathf.Max(0f, 1f - (t - lens[n]) / 0.1f));
                lp += 0.25f * (tone - lp);
                b[i] += lp * env * 0.5f;
            }
        }
        return b;
    }

    static void Add(float[] buf, int idx, float v) { int L = buf.Length; buf[((idx % L) + L) % L] += v; }

    static float[] Music()
    {
        const float bpm = 76f;
        float beat = 60f / bpm;
        int bars = 8;
        int L = Mathf.RoundToInt(bars * 4 * beat * SR);
        var b = new float[L];
        // Cmaj7 - Am7 - Dm7 - G7 (2 compassos cada)
        float[][] chords =
        {
            new[] { 261.63f, 329.63f, 392.00f, 493.88f },
            new[] { 220.00f, 261.63f, 329.63f, 392.00f },
            new[] { 293.66f, 349.23f, 440.00f, 523.25f },
            new[] { 196.00f, 246.94f, 293.66f, 349.23f },
        };
        float[] roots = { 65.41f, 55.00f, 73.42f, 49.00f };
        float chordLen = 2f * 4f * beat;

        for (int c = 0; c < 4; c++)
        {
            int start = Mathf.RoundToInt(c * chordLen * SR);
            int len = Mathf.RoundToInt((chordLen + 1.6f) * SR);
            foreach (float f in chords[c])
            {
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / SR;
                    float env = Mathf.SmoothStep(0f, 1f, t / 1.3f) * Mathf.SmoothStep(1f, 0f, (t - chordLen) / 1.6f);
                    float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.003f * t) + 0.2f * Mathf.Sin(4f * Mathf.PI * f * t);
                    Add(b, start + i, s * env * 0.035f);
                }
            }
            // baixo: tempos 1 e 3
            for (int bar = 0; bar < 2; bar++)
                for (int k = 0; k < 2; k++)
                {
                    int bs = start + Mathf.RoundToInt((bar * 4 + k * 2) * beat * SR);
                    int bl = Mathf.RoundToInt(1.8f * SR);
                    for (int i = 0; i < bl; i++)
                    {
                        float t = (float)i / SR;
                        float s = Mathf.Sin(2f * Mathf.PI * roots[c] * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * roots[c] * t);
                        Add(b, bs + i, s * Mathf.Min(1f, t / 0.01f) * Tau(t, 0.55f) * 0.16f);
                    }
                }
            // melodia: notas do acorde uma oitava acima, em colcheias, com pausas
            for (int e = 0; e < 16; e++)
            {
                if (rnd.NextDouble() > 0.38) continue;
                float f = chords[c][rnd.Next(0, 4)] * (rnd.NextDouble() > 0.5 ? 2f : 1f);
                int ms = start + Mathf.RoundToInt(e * beat * 0.5f * SR);
                int ml = Mathf.RoundToInt(1.4f * SR);
                for (int i = 0; i < ml; i++)
                {
                    float t = (float)i / SR;
                    float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t);
                    Add(b, ms + i, s * Mathf.Min(1f, t / 0.004f) * Tau(t, 0.32f) * 0.06f);
                }
            }
            // chimbal suave nos contratempos
            for (int e = 1; e < 16; e += 2)
            {
                int hs = start + Mathf.RoundToInt(e * beat * 0.5f * SR);
                float lp = 0f;
                for (int i = 0; i < SR / 20; i++)
                {
                    float t = (float)i / SR;
                    float n = Noise(); lp += 0.6f * (n - lp);
                    Add(b, hs + i, (n - lp) * Tau(t, 0.015f) * 0.03f);
                }
            }
        }
        // eco circular (sem emenda no loop)
        int d = Mathf.RoundToInt(beat * 0.75f * SR);
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < L; i++) b[i] += 0.32f * b[((i - d) % L + L) % L];
        return b;
    }

    // ---------- arquivo ----------
    static void Save(string dir, string name, float[] data, float peak)
    {
        float max = 1e-5f;
        foreach (float v in data) max = Mathf.Max(max, Mathf.Abs(v));
        float g = peak / max;
        int fade = Mathf.Min(data.Length / 4, Mathf.RoundToInt(0.003f * SR));
        bool loop = name.StartsWith("music");
        var pcm = new byte[data.Length * 2];
        for (int i = 0; i < data.Length; i++)
        {
            float v = data[i] * g;
            if (!loop) { if (i < fade) v *= (float)i / fade; int r = data.Length - 1 - i; if (r < fade) v *= (float)r / fade; }
            short s = (short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32767, 32767);
            pcm[i * 2] = (byte)(s & 0xff); pcm[i * 2 + 1] = (byte)((s >> 8) & 0xff);
        }
        using (var fs = new FileStream(dir + "/" + name + ".wav", FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + pcm.Length);
            w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(SR); w.Write(SR * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(pcm.Length); w.Write(pcm);
        }
    }

    static AudioClip Clip(string dir, string name)
    {
        string p = dir + "/" + name + ".wav";
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
    }

    /// <summary>Cria (ou reaproveita) o objeto GameAudio na cena Game e atribui os clipes.</summary>
    public static void Wire()
    {
        var go = GameObject.Find("GameAudio");
        if (go == null) go = new GameObject("GameAudio");
        var ga = go.GetComponent<GameAudio>();
        if (ga == null) ga = go.AddComponent<GameAudio>();
        ga.music = Clip(MusicDir, "music_game_ambient");
        ga.cueHit = Clip(SfxDir, "sfx_cue_hit");
        ga.ballHits = new[] { Clip(SfxDir, "sfx_ball_hit_0"), Clip(SfxDir, "sfx_ball_hit_1"), Clip(SfxDir, "sfx_ball_hit_2") };
        ga.pocket = Clip(SfxDir, "sfx_pocket");
        ga.steps = new[] { Clip(SfxDir, "sfx_step_0"), Clip(SfxDir, "sfx_step_1"), Clip(SfxDir, "sfx_step_2") };
        ga.pencilPickup = Clip(SfxDir, "sfx_pencil_pickup");
        ga.win = Clip(SfxDir, "sfx_win");
        ga.lose = Clip(SfxDir, "sfx_lose");
        EditorUtility.SetDirty(ga);
        EditorSceneManager.MarkSceneDirty(go.scene);
        EditorSceneManager.SaveScene(go.scene);
    }
}
