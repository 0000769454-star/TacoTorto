#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>Sintetiza passos e as músicas da jukebox (WAV 16 bits, sem assets externos).</summary>
    public static class TTGameAudioGen
    {
        const int Rate = 32000;
        static System.Random rng = new System.Random(23);
        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];
        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        [MenuItem("Taco Torto/Game/Generate Game Audio")]
        public static string GenerateAll()
        {
            Directory.CreateDirectory("Assets/Audio/SFX");
            Directory.CreateDirectory("Assets/Audio/Music");
            for (int i = 0; i < 4; i++) Save("Assets/Audio/SFX/sfx_step_" + i + ".wav", Step(i), 0.9f);
            Save("Assets/Audio/SFX/sfx_cue_hit.wav", CueHit(), 0.92f);
            Save("Assets/Audio/SFX/sfx_cushion_hit.wav", CushionHit(), 0.85f);
            Save("Assets/Audio/SFX/sfx_pocket_drop.wav", PocketDrop(), 0.88f);
            Save("Assets/Audio/SFX/sfx_ze_bump.wav", ZeBump(), 0.88f);
            Save("Assets/Audio/Music/music_bossa_bar.wav", Bossa(), 0.8f);
            Save("Assets/Audio/Music/music_blues_madrugada.wav", Blues(), 0.8f);
            Save("Assets/Audio/Music/music_samba_boteco.wav", Samba(), 0.8f);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Áudio do jogo gerado.";
        }


        [MenuItem("Taco Torto/Game/Generate Missing SFX (partida + power-ups)")]
        public static string GenerateMissingSfx()
        {
            Directory.CreateDirectory("Assets/Audio/SFX");
            string d = "Assets/Audio/SFX/";
            if (!File.Exists(d + "sfx_cue_hit.wav")) Save(d + "sfx_cue_hit.wav", CueHit(), 0.92f);
            if (!File.Exists(d + "sfx_cushion_hit.wav")) Save(d + "sfx_cushion_hit.wav", CushionHit(), 0.85f);
            if (!File.Exists(d + "sfx_pocket_drop.wav")) Save(d + "sfx_pocket_drop.wav", PocketDrop(), 0.88f);
            if (!File.Exists(d + "sfx_ze_bump.wav")) Save(d + "sfx_ze_bump.wav", ZeBump(), 0.88f);
            if (!File.Exists(d + "sfx_powerup_collect.wav")) Save(d + "sfx_powerup_collect.wav", PowerCollect(), 0.85f);
            if (!File.Exists(d + "sfx_powerup_activate.wav")) Save(d + "sfx_powerup_activate.wav", PowerActivate(), 0.9f);
            if (!File.Exists(d + "sfx_blind.wav")) Save(d + "sfx_blind.wav", BlindSwell(), 0.85f);
            if (!File.Exists(d + "sfx_impact.wav")) Save(d + "sfx_impact.wav", Impact(), 0.95f);
            if (!File.Exists(d + "sfx_notify.wav")) Save(d + "sfx_notify.wav", Notify(), 0.7f);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "SFX ausentes gerados.";
        }

        static float[] PowerCollect()
        {
            var b = Buf(0.7f);
            int[] notes = { 76, 81, 85, 88 };
            for (int n = 0; n < notes.Length; n++)
            {
                int s0 = Mathf.RoundToInt(n * 0.07f * Rate);
                float f = Hz(notes[n]);
                for (int i = s0; i < b.Length; i++)
                {
                    float t = (i - s0) / (float)Rate;
                    b[i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)) * Mathf.Exp(-t * 7f) * 0.35f;
                }
            }
            return b;
        }

        static float[] PowerActivate()
        {
            var b = Buf(0.9f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float sweep = Mathf.Sin(2f * Mathf.PI * (180f * t + 900f * t * t) ) * Mathf.Exp(-t * 3.5f) * 0.5f;
                lp += (Noise() - lp) * 0.08f;
                float air = lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)) * 0.9f * Mathf.Exp(-t * 2f);
                float chime = Mathf.Sin(2f * Mathf.PI * Hz(88) * t) * Mathf.Exp(-(t - 0.25f > 0 ? t - 0.25f : 0f) * 9f) * (t > 0.25f ? 0.4f : 0f);
                b[i] = sweep + air + chime;
            }
            return b;
        }

        static float[] BlindSwell()
        {
            var b = Buf(1.6f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.6f));
                lp += (Noise() - lp) * 0.03f;
                b[i] = (Mathf.Sin(2f * Mathf.PI * (70f + 40f * t) * t) * 0.6f + lp * 4f * 0.5f) * env;
            }
            return b;
        }

        static float[] Impact()
        {
            var b = Buf(0.7f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise() - lp) * 0.12f;
                b[i] = Mathf.Sin(2f * Mathf.PI * 55f * t * (1f + 0.8f * Mathf.Exp(-t * 18f))) * Mathf.Exp(-t * 7f) + lp * Mathf.Exp(-t * 30f) * 0.5f;
            }
            return b;
        }

        static float[] Notify()
        {
            var b = Buf(0.35f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                b[i] = Mathf.Sin(2f * Mathf.PI * Hz(79) * t) * Mathf.Exp(-t * 14f) * 0.6f + (t > 0.09f ? Mathf.Sin(2f * Mathf.PI * Hz(72) * (t - 0.09f)) * Mathf.Exp(-(t - 0.09f) * 14f) * 0.5f : 0f);
            }
            return b;
        }

        static float[] CueHit()
        {
            var b = Buf(0.14f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float snap = Mathf.Sin(2f * Mathf.PI * 1150f * t) * Mathf.Exp(-t * 140f);
                float wood = Mathf.Sin(2f * Mathf.PI * 320f * t * (1f + 0.3f * Mathf.Exp(-t * 70f))) * Mathf.Exp(-t * 55f);
                lp += (Noise() - lp) * 0.4f;
                b[i] = (snap * 0.7f + wood * 0.6f + lp * Mathf.Exp(-t * 110f) * 0.4f);
            }
            return b;
        }

        static float[] CushionHit()
        {
            var b = Buf(0.16f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float thud = Mathf.Sin(2f * Mathf.PI * 115f * t * (1f + 0.5f * Mathf.Exp(-t * 45f))) * Mathf.Exp(-t * 36f);
                float rubber = Mathf.Sin(2f * Mathf.PI * 240f * t) * Mathf.Exp(-t * 50f) * 0.35f;
                b[i] = thud + rubber;
            }
            return b;
        }

        static float[] PocketDrop()
        {
            var b = Buf(0.45f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float drop1 = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 28f);
                float drop2 = t > 0.08f ? Mathf.Sin(2f * Mathf.PI * 145f * (t - 0.08f)) * Mathf.Exp(-(t - 0.08f) * 20f) * 0.8f : 0f;
                lp += (Noise() - lp) * 0.18f;
                float rattle = t > 0.05f ? lp * Mathf.Exp(-(t - 0.05f) * 10f) * 0.45f : 0f;
                b[i] = drop1 + drop2 + rattle;
            }
            return b;
        }

        static float[] ZeBump()
        {
            var b = Buf(0.28f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float thump = Mathf.Sin(2f * Mathf.PI * 82f * t) * Mathf.Exp(-t * 20f);
                float grunt = Mathf.Sin(2f * Mathf.PI * (140f - 35f * t) * t) * Mathf.Exp(-t * 11f) * 0.5f;
                lp += (Noise() - lp) * 0.2f;
                b[i] = thump * 0.8f + grunt + lp * Mathf.Exp(-t * 18f) * 0.3f;
            }
            return b;
        }

        static void Save(string path, float[] data, float target)
        {
            float peak = 0f;
            for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float norm = peak > 0f ? target / peak : 1f;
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

        // ---------- passos em piso de madeira ----------
        static float[] Step(int v)
        {
            var b = Buf(0.24f);
            float lp = 0f;
            float f = 92f + v * 13f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float thump = Mathf.Sin(2f * Mathf.PI * f * t * (1f + 0.6f * Mathf.Exp(-t * 55f))) * Mathf.Exp(-t * 26f);
                lp += (Noise() - lp) * 0.22f;
                float scuff = lp * Mathf.Exp(-t * 42f) * 0.55f;
                float tap = Mathf.Sin(2f * Mathf.PI * (480f + v * 45f) * t) * Mathf.Exp(-t * 85f) * 0.28f;
                float creak = v == 2 ? Mathf.Sin(2f * Mathf.PI * (210f + 90f * t) * t) * Mathf.Exp(-t * 18f) * 0.12f : 0f;
                b[i] = (thump * 0.95f + scuff + tap + creak) * 0.8f;
            }
            return b;
        }

        // ---------- instrumentos ----------
        static void Pluck(float[] b, float start, float dur, int midi, float vel)
        {
            float f = Hz(midi);
            int s0 = Mathf.RoundToInt(start * Rate), n = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx < 0 || idx >= b.Length) continue;
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * 4.5f) * Mathf.Clamp01((dur - t) / 0.06f);
                float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) * Mathf.Exp(-t * 9f)
                        + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 3f * t) * Mathf.Exp(-t * 14f);
                b[idx] += v * env * vel * 0.12f;
            }
        }

        static void Organ(float[] b, float start, float dur, int midi, float vel)
        {
            float f = Hz(midi);
            int s0 = Mathf.RoundToInt(start * Rate), n = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx < 0 || idx >= b.Length) continue;
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Clamp01((dur - t) / 0.08f);
                float trem = 1f + 0.08f * Mathf.Sin(2f * Mathf.PI * 5.2f * t);
                float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 3f * t);
                b[idx] += v * env * trem * vel * 0.07f;
            }
        }

        static void Bass(float[] b, float start, float dur, int midi, float vel)
        {
            float f = Hz(midi);
            int s0 = Mathf.RoundToInt(start * Rate), n = Mathf.RoundToInt(dur * Rate);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx < 0 || idx >= b.Length) continue;
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.012f) * Mathf.Clamp01((dur - t) / 0.06f) * Mathf.Exp(-t * 3f);
                float v = Mathf.Sin(2f * Mathf.PI * f * t) + 0.38f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
                b[idx] += v * env * vel * 0.3f;
            }
        }

        static void Kick(float[] b, float start, float vel, float baseHz)
        {
            int s0 = Mathf.RoundToInt(start * Rate), n = Mathf.RoundToInt(0.35f * Rate);
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx < 0 || idx >= b.Length) continue;
                float t = i / (float)Rate;
                b[idx] += Mathf.Sin(2f * Mathf.PI * (baseHz + 70f * Mathf.Exp(-t * 28f)) * t) * Mathf.Exp(-t * 9f) * vel * 0.45f;
            }
        }

        static void Shaker(float[] b, float start, float vel)
        {
            int s0 = Mathf.RoundToInt(start * Rate), n = Mathf.RoundToInt(0.09f * Rate);
            float hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx < 0 || idx >= b.Length) continue;
                float t = i / (float)Rate;
                float x = Noise(); hp = 0.9f * (hp + x - prev); prev = x;
                b[idx] += hp * Mathf.Exp(-t * 45f) * vel * 0.07f;
            }
        }

        static void Pandeiro(float[] b, float start, float vel, bool open)
        {
            int s0 = Mathf.RoundToInt(start * Rate), n = Mathf.RoundToInt(0.16f * Rate);
            float hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                int idx = s0 + i; if (idx < 0 || idx >= b.Length) continue;
                float t = i / (float)Rate;
                float x = Noise(); hp = 0.85f * (hp + x - prev); prev = x;
                float tone = open ? Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 40f) * 0.5f : 0f;
                b[idx] += (hp * Mathf.Exp(-t * (open ? 28f : 70f)) * 0.12f + tone * 0.08f) * vel;
            }
        }

        static float[] LoopWrap(float[] buf, float length, float vinyl)
        {
            int loopN = Mathf.RoundToInt(length * Rate);
            var loop = new float[loopN];
            for (int i = 0; i < buf.Length; i++) loop[i % loopN] += buf[i];
            float lp = 0f;
            for (int i = 0; i < loopN; i++)
            {
                lp += (Noise() - lp) * 0.5f;
                float crackle = rng.NextDouble() < 0.0005 ? Noise() * 0.1f : 0f;
                loop[i] += lp * vinyl + crackle;
            }
            return loop;
        }

        // ---------- Bossa nova ----------
        static float[] Bossa()
        {
            const float bpm = 100f; float beat = 60f / bpm; const int bars = 8;
            float length = bars * 4 * beat;
            var buf = Buf(length + 2f);
            int[][] chords =
            {
                new[] { 62, 65, 69, 72 }, new[] { 59, 62, 65, 67 }, new[] { 60, 64, 67, 71 }, new[] { 57, 60, 64, 67 },
                new[] { 62, 65, 69, 72 }, new[] { 59, 62, 65, 67 }, new[] { 60, 64, 67, 71 }, new[] { 60, 64, 67, 71 },
            };
            int[] root = { 38, 43, 36, 45, 38, 43, 36, 36 };
            int[] fifth = { 45, 50, 43, 40, 45, 50, 43, 43 };
            float[] comp = { 0f, 1.5f, 2.5f, 3f, 3.5f };
            int[] mel = { 77, 76, 74, 72, 74, 72, 71, 69, 74, 72, 71, 67, 72, 71, 69, 67 };
            for (int bar = 0; bar < bars; bar++)
            {
                float t0 = bar * 4 * beat;
                foreach (float c in comp)
                    for (int n = 0; n < 4; n++) Pluck(buf, t0 + c * beat + n * 0.008f, beat * 0.8f, chords[bar][n], c == 0f ? 0.9f : 0.6f);
                Bass(buf, t0, beat * 1.4f, root[bar], 0.9f);
                Bass(buf, t0 + beat * 1.5f, beat * 0.9f, fifth[bar], 0.7f);
                Bass(buf, t0 + beat * 2f, beat * 1.4f, root[bar], 0.8f);
                Bass(buf, t0 + beat * 3.5f, beat * 0.5f, fifth[bar], 0.6f);
                for (int k = 0; k < 8; k++) Shaker(buf, t0 + k * beat * 0.5f, k % 2 == 0 ? 0.9f : 0.5f);
                Pluck(buf, t0 + beat * 0.5f, beat * 1.4f, mel[(bar * 2) % mel.Length], 1.0f);
                Pluck(buf, t0 + beat * 2.5f, beat * 1.2f, mel[(bar * 2 + 1) % mel.Length], 0.9f);
            }
            return LoopWrap(buf, length, 0.003f);
        }

        // ---------- Blues lento (12 compassos em Lá) ----------
        static float[] Blues()
        {
            const float bpm = 66f; float beat = 60f / bpm; const int bars = 12;
            float length = bars * 4 * beat;
            var buf = Buf(length + 2f);
            int[][] voic =
            {
                new[] { 57, 61, 64, 67 }, new[] { 62, 66, 69, 72 }, new[] { 64, 68, 71, 74 },
            };
            int[] prog = { 0, 1, 0, 0, 1, 1, 0, 0, 2, 1, 0, 2 };
            int[][] walk =
            {
                new[] { 33, 37, 40, 42 }, new[] { 38, 42, 45, 47 }, new[] { 40, 44, 47, 49 },
            };
            int[] pent = { 69, 72, 74, 75, 76, 79, 76, 75, 74, 72 };
            var r = new System.Random(5);
            float sw = beat * 0.667f;
            for (int bar = 0; bar < bars; bar++)
            {
                float t0 = bar * 4 * beat;
                var v = voic[prog[bar]]; var w = walk[prog[bar]];
                for (int k = 0; k < 4; k++) Bass(buf, t0 + k * beat, beat * 0.9f, w[k], 0.9f);
                for (int k = 0; k < 4; k += 2) for (int n = 0; n < 4; n++) Organ(buf, t0 + (k + 1) * beat + n * 0.01f, beat * 0.9f, v[n], 0.75f);
                for (int n = 0; n < 4; n++) Organ(buf, t0 + beat * 3f + sw + n * 0.01f, beat * 0.4f, v[n], 0.5f);
                for (int k = 0; k < 4; k++) { Shaker(buf, t0 + k * beat, 0.7f); Shaker(buf, t0 + k * beat + sw, 0.4f); }
                if (r.NextDouble() < 0.75)
                {
                    int notes = r.Next(2, 4); float at = beat * (r.Next(0, 2) == 0 ? 0.0f : 1.0f);
                    for (int n = 0; n < notes; n++)
                    {
                        Pluck(buf, t0 + at, beat * (n == notes - 1 ? 1.6f : 0.8f), pent[r.Next(pent.Length)], 1.0f);
                        at += (n % 2 == 0 ? sw : beat - sw) + (n == 1 ? beat * 0.5f : 0f);
                    }
                }
            }
            return LoopWrap(buf, length, 0.005f);
        }

        // ---------- Samba de boteco ----------
        static float[] Samba()
        {
            const float bpm = 112f; float beat = 60f / bpm; const int bars = 8;
            float length = bars * 4 * beat;
            var buf = Buf(length + 2f);
            int[][] chords =
            {
                new[] { 62, 65, 69, 72 }, new[] { 59, 62, 65, 67 }, new[] { 60, 64, 67, 71 }, new[] { 61, 64, 67, 69 },
                new[] { 62, 65, 69, 72 }, new[] { 59, 62, 65, 67 }, new[] { 60, 64, 67, 69 }, new[] { 60, 64, 67, 69 },
            };
            int[] root = { 38, 43, 36, 45, 38, 43, 36, 36 };
            int[] fifth = { 45, 50, 43, 40, 45, 50, 43, 43 };
            int[] mel = { 76, 74, 72, 74, 76, 79, 77, 76, 74, 72, 71, 72, 74, 71, 72, 67 };
            bool[] strum = { true, false, true, true, false, true, false, true, true, false, true, true, false, true, false, true };
            for (int bar = 0; bar < bars; bar++)
            {
                float t0 = bar * 4 * beat;
                for (int s = 0; s < 16; s++)
                {
                    float t = t0 + s * beat * 0.25f;
                    if (strum[s]) for (int n = 0; n < 4; n++) Pluck(buf, t + n * 0.006f, beat * 0.3f, chords[bar][n], s % 4 == 0 ? 0.8f : 0.55f);
                    Pandeiro(buf, t, s % 4 == 0 ? 1f : 0.55f, s % 4 == 2);
                }
                Kick(buf, t0 + beat * 1f, 0.9f, 62f);
                Kick(buf, t0 + beat * 3f, 1.0f, 55f);
                Bass(buf, t0, beat * 0.9f, root[bar], 0.9f);
                Bass(buf, t0 + beat * 1.5f, beat * 0.45f, fifth[bar], 0.7f);
                Bass(buf, t0 + beat * 2f, beat * 0.9f, root[bar], 0.8f);
                Bass(buf, t0 + beat * 3.5f, beat * 0.45f, fifth[bar], 0.7f);
                Pluck(buf, t0 + beat * 0.5f, beat * 0.9f, mel[(bar * 2) % mel.Length], 1.0f);
                Pluck(buf, t0 + beat * 2.5f, beat * 0.9f, mel[(bar * 2 + 1) % mel.Length], 0.9f);
            }
            return LoopWrap(buf, length, 0.003f);
        }
    }
}
#endif
