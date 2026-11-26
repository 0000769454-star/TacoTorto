#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>Sintetiza efeitos sonoros e a música do menu (WAV 16 bits) sem assets externos.</summary>
    public static class TTAudioGen
    {
        const int Rate = 32000;

        public static void GenerateAll()
        {
            Save("Assets/Audio/SFX/sfx_hover.wav", Hover());
            Save("Assets/Audio/SFX/sfx_click.wav", Click(190f, 0.16f, 1f));
            Save("Assets/Audio/SFX/sfx_back.wav", Click(140f, 0.2f, 0.8f));
            Save("Assets/Audio/SFX/sfx_whoosh.wav", Whoosh());
            Save("Assets/Audio/SFX/sfx_ball_click.wav", BallClack());
            Save("Assets/Audio/Music/music_menu_lounge.wav", Music());
            AssetDatabase.SaveAssets();
        }

        public static AudioClip Load(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        // ---------- util ----------
        static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        static void Save(string path, float[] data)
        {
            float peak = 0f;
            for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float norm = peak > 0.98f ? 0.98f / peak : 1f;
            using (var fs = new FileStream(path, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                int bytes = data.Length * 2;
                bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + bytes);
                bw.Write(new[] { 'W', 'A', 'V', 'E' }); bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(Rate); bw.Write(Rate * 2); bw.Write((short)2); bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(bytes);
                for (int i = 0; i < data.Length; i++) bw.Write((short)(Mathf.Clamp(data[i] * norm, -1f, 1f) * 32767f));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        static System.Random rng = new System.Random(7);
        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        // ---------- efeitos ----------
        static float[] Hover()
        {
            var b = Buf(0.07f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 90f);
                lp += (Noise() - lp) * 0.35f;
                b[i] = (lp * 0.6f + Mathf.Sin(2f * Mathf.PI * 1250f * t) * 0.3f) * env * 0.5f;
            }
            return b;
        }

        // "toc" de madeira
        static float[] Click(float freq, float length, float gain)
        {
            var b = Buf(length);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float body = Mathf.Sin(2f * Mathf.PI * freq * t * (1f + 0.25f * Mathf.Exp(-t * 40f))) * Mathf.Exp(-t * 28f);
                float over = Mathf.Sin(2f * Mathf.PI * freq * 2.7f * t) * Mathf.Exp(-t * 60f) * 0.35f;
                lp += (Noise() - lp) * 0.2f;
                float knock = lp * Mathf.Exp(-t * 220f) * 0.8f;
                b[i] = (body + over + knock) * gain * 0.8f;
            }
            return b;
        }

        static float[] Whoosh()
        {
            var b = Buf(0.55f);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float k = t / 0.55f;
                float env = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                env *= env;
                float cutoff = Mathf.Lerp(0.03f, 0.35f, k);
                lp += (Noise() - lp) * cutoff;
                lp2 += (lp - lp2) * cutoff;
                b[i] = lp2 * env * 2.2f;
            }
            return b;
        }

        // choque seco de duas bolas
        static float[] BallClack()
        {
            var b = Buf(0.22f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float a = Mathf.Sin(2f * Mathf.PI * 2350f * t) * Mathf.Exp(-t * 55f);
                float c = Mathf.Sin(2f * Mathf.PI * 1180f * t) * Mathf.Exp(-t * 38f) * 0.6f;
                float d = Mathf.Sin(2f * Mathf.PI * 4700f * t) * Mathf.Exp(-t * 130f) * 0.3f;
                float n = Noise() * Mathf.Exp(-t * 700f) * 0.7f;
                b[i] = (a + c + d + n) * 0.7f;
            }
            return b;
        }

        // ---------- música: lounge/jazz tranquilo em loop ----------
        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static void Epiano(float[] buf, float start, float dur, int midi, float vel)
        {
            float f = Hz(midi);
            int s0 = Mathf.RoundToInt(start * Rate);
            int n = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx >= buf.Length) break;
                float t = i / (float)Rate;
                float att = Mathf.Min(1f, t / 0.006f);
                float rel = Mathf.Clamp01((dur - t) / 0.15f);
                float env = att * rel * Mathf.Exp(-t * 2.4f);
                float tine = Mathf.Sin(2f * Mathf.PI * f * 3f * t) * Mathf.Exp(-t * 16f) * 0.22f;
                float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.32f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) * Mathf.Exp(-t * 3f) + tine;
                v *= 1f + 0.05f * Mathf.Sin(2f * Mathf.PI * 4.6f * t);
                buf[idx] += v * env * vel * 0.16f;
            }
        }

        static void Bass(float[] buf, float start, float dur, int midi, float vel)
        {
            float f = Hz(midi);
            int s0 = Mathf.RoundToInt(start * Rate);
            int n = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx >= buf.Length) break;
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.015f) * Mathf.Clamp01((dur - t) / 0.08f) * Mathf.Exp(-t * 2.6f);
                float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
                buf[idx] += v * env * vel * 0.3f;
            }
        }

        static void Brush(float[] buf, float start, float dur, float vel)
        {
            int s0 = Mathf.RoundToInt(start * Rate);
            int n = Mathf.RoundToInt(dur * Rate);
            float hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx >= buf.Length) break;
                float t = i / (float)Rate;
                float x = Noise();
                hp = 0.92f * (hp + x - prev); prev = x;
                buf[idx] += hp * Mathf.Exp(-t * 28f) * vel * 0.05f;
            }
        }

        static float[] Music()
        {
            const float bpm = 72f;
            float beat = 60f / bpm;
            const int bars = 8;
            float length = bars * 4 * beat;
            float tail = 2.2f;
            var buf = Buf(length + tail);

            // ii–V–I–VI7 (Dm7, G7, Cmaj7, A7), dois compassos cada
            int[][] chords =
            {
                new[] { 53, 57, 60, 64 }, // Dm7  F A C E
                new[] { 53, 55, 59, 62 }, // G7   F G B D
                new[] { 52, 55, 59, 62 }, // Cmaj7 E G B D
                new[] { 52, 55, 61, 64 }, // A7   E G C# E
            };
            int[][] bassLines =
            {
                new[] { 38, 41, 45, 43 }, new[] { 38, 41, 45, 48 },
                new[] { 43, 47, 50, 47 }, new[] { 43, 47, 50, 53 },
                new[] { 48, 52, 55, 52 }, new[] { 48, 52, 55, 50 },
                new[] { 45, 49, 52, 49 }, new[] { 45, 48, 52, 50 },
            };
            int[] melody = { 76, 74, 72, 69, 71, 72, 74, 76, 79, 76, 74, 72, 69, 72, 71, 69 };

            for (int bar = 0; bar < bars; bar++)
            {
                float t0 = bar * 4 * beat;
                var chord = chords[bar / 2];
                // acordes em "comping" sincopado com leve swing
                float swing = beat * 0.16f;
                Comp(buf, t0 + 0f, chord, beat * 1.4f, 0.8f);
                Comp(buf, t0 + beat * 1.5f + swing, chord, beat * 0.9f, 0.55f);
                Comp(buf, t0 + beat * 2.5f + swing, chord, beat * 1.2f, 0.65f);
                // baixo andante
                for (int k = 0; k < 4; k++) Bass(buf, t0 + k * beat, beat * 0.95f, bassLines[bar][k], 0.9f);
                // escovinha no contratempo
                for (int k = 0; k < 4; k++) { Brush(buf, t0 + k * beat, beat * 0.4f, 0.5f); Brush(buf, t0 + k * beat + beat * 0.66f, beat * 0.3f, 0.35f); }
                // melodia esparsa
                if (bar % 2 == 1)
                {
                    int m0 = ((bar - 1) / 2) * 4;
                    Epiano(buf, t0 + beat * 0.5f, beat * 1.5f, melody[m0 % melody.Length] + 0, 0.55f);
                    Epiano(buf, t0 + beat * 2.0f, beat * 1.0f, melody[(m0 + 1) % melody.Length], 0.45f);
                    Epiano(buf, t0 + beat * 3.0f, beat * 2.0f, melody[(m0 + 2) % melody.Length], 0.5f);
                }
            }

            // dobra a cauda sobre o início para o loop ficar perfeito
            int loopN = Mathf.RoundToInt(length * Rate);
            var loop = new float[loopN];
            for (int i = 0; i < buf.Length; i++) loop[i % loopN] += buf[i];

            // leve chiado de vinil constante
            float lp = 0f;
            for (int i = 0; i < loopN; i++)
            {
                lp += (Noise() - lp) * 0.5f;
                float crackle = rng.NextDouble() < 0.0006 ? Noise() * 0.12f : 0f;
                loop[i] += lp * 0.004f + crackle;
            }
            return loop;
        }

        static void Comp(float[] buf, float start, int[] chord, float dur, float vel)
        {
            for (int n = 0; n < chord.Length; n++) Epiano(buf, start + n * 0.012f, dur, chord[n], vel);
        }
    }
}
#endif
