
using UnityEngine;
using TacoTorto.Core;

namespace Rancho
{
    /// <summary>
    /// Vida extra dos animais da fazenda, por cima do FarmAnimal (que continua cuidando de passear e parar):
    /// pastar, observar o jogador, reagir a aproximacao, pernas com joelho, cauda, orelhas, asas e voz.
    /// </summary>
    [RequireComponent(typeof(FarmAnimal))]
    public class AnimalLife : MonoBehaviour
    {
        public enum Species { Cow, Chicken }
        public Species species;
        public Transform visual, tail, earL, earR;
        public Transform[] knees;
        public Transform[] wings;
        public bool enableVoice = true;
        [Range(0f, 1.5f)] public float voiceVolume = 0.8f;
        public float voicePitch = 1f;

        public bool Grazing { get { return grazeLeft > 0f; } }
        public bool Fleeing { get { return fleeLeft > 0f; } }

        FarmAnimal fa; Transform player, head; AudioSource src;
        Vector3 lastPos, headPosRest, visualRest, fleeDir;
        Quaternion headRest, tailRest, earLRest, earRRest;
        Quaternion[] wingRest; float[] prevLeg, kneeFlex;
        float speed, walkPhase, pitch, yaw, seed, grazeLeft, nextGraze, nextVoice, greetCd, nextFlick, flick, fleeLeft, fleeCd;
        bool flickLeft, heldByMe;
        static AudioClip mooClip, cluckClip;
        float curVoiceVol;

        void OnEnable()
        {
            GameSettings.Load();
            GameSettings.Changed += ApplyVoiceVolume;
        }

        void OnDisable() { GameSettings.Changed -= ApplyVoiceVolume; }

        // Mantem o volume do som que esta tocando em dia com o slider de Animais.
        void ApplyVoiceVolume()
        {
            if (src != null) src.volume = curVoiceVol * GameSettings.Animals;
        }

        void Start()
        {
            fa = GetComponent<FarmAnimal>(); head = fa.head;
            var p = FindAnyObjectByType<PlayerWalker>(); if (p != null) player = p.transform;
            seed = Random.value * 100f; lastPos = transform.position;
            if (head != null) { headRest = head.localRotation; headPosRest = head.localPosition; }
            if (visual != null) visualRest = visual.localPosition;
            if (tail != null) tailRest = tail.localRotation;
            if (earL != null) earLRest = earL.localRotation;
            if (earR != null) earRRest = earR.localRotation;
            if (wings != null) { wingRest = new Quaternion[wings.Length]; for (int i = 0; i < wings.Length; i++) if (wings[i] != null) wingRest[i] = wings[i].localRotation; }
            int n = fa.legs != null ? fa.legs.Length : 0; prevLeg = new float[n]; kneeFlex = new float[n];
            nextGraze = Random.Range(3f, 12f); nextFlick = Random.Range(1f, 6f);
            nextVoice = species == Species.Cow ? Random.Range(5f, 25f) : Random.Range(3f, 12f);
            if (enableVoice)
            {
                src = GetComponent<AudioSource>(); if (src == null) src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false; src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 2f; src.maxDistance = species == Species.Cow ? 35f : 18f; src.dopplerLevel = 0f;
            }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f || fa == null) return;
            Vector3 d = transform.position - lastPos; d.y = 0f; speed = d.magnitude / dt; lastPos = transform.position;
            bool moving = speed > 0.05f;
            float dist = 99f; Vector3 toPlayer = transform.forward;
            if (player != null) { toPlayer = player.position - transform.position; toPlayer.y = 0f; dist = toPlayer.magnitude; }
            walkPhase += speed * dt * (species == Species.Cow ? 11f : 14f);
            float t = Time.time + seed;
            if (species == Species.Cow) UpdateCow(dt, t, moving, dist, toPlayer); else UpdateChicken(dt, t, moving, dist, toPlayer);
            UpdateKnees(dt, moving);
            UpdateVoice(dt, dist);
        }

        void UpdateCow(float dt, float t, bool moving, float dist, Vector3 toPlayer)
        {
            bool busy = fa.hold;
            if (grazeLeft > 0f) { grazeLeft -= dt; if (moving || busy || dist < 2.2f) grazeLeft = 0f; }
            else { nextGraze -= dt; if (nextGraze <= 0f) { nextGraze = Random.Range(8f, 20f); if (!moving && !busy && dist > 3.5f) grazeLeft = Random.Range(4f, 9f); } }
            bool grazing = grazeLeft > 0f;
            float tp = 0f, ty = 0f;
            if (grazing) tp = 62f;
            else if (!moving && dist < 6f) { ty = Mathf.Clamp(Vector3.SignedAngle(transform.forward, toPlayer, Vector3.up), -65f, 65f); tp = -3f; }
            else if (busy) tp = 10f;
            else if (moving) tp = 6f + Mathf.Sin(t * 5f) * 2f;
            float k = 1f - Mathf.Exp(-3f * dt);
            pitch = Mathf.Lerp(pitch, tp, k); yaw = Mathf.Lerp(yaw, ty, k);
            float g = Mathf.Clamp01(pitch / 55f);
            float chew = grazing ? Mathf.Sin(Time.time * 7f + seed) * 2.5f : (!moving ? Mathf.Sin(Time.time * 3f + seed) * 1.2f : 0f);
            if (head != null)
            {
                head.localRotation = headRest * Quaternion.Euler(pitch, yaw + chew, 0f);
                head.localPosition = headPosRest + new Vector3(0f, -0.52f * g + (moving ? Mathf.Sin(walkPhase) * 0.012f : 0f), 0.14f * g);
            }
            if (visual != null)
            {
                float br = 1f + Mathf.Sin(Time.time * 1.7f + seed) * 0.007f;
                visual.localPosition = visualRest + new Vector3(0f, moving ? Mathf.Abs(Mathf.Sin(walkPhase)) * 0.012f : 0f, 0f);
                visual.localScale = new Vector3(br, br, 1f);
                visual.localRotation = Quaternion.Euler(0f, 0f, moving ? Mathf.Sin(walkPhase) * 1.2f : 0f);
            }
            if (tail != null) tail.localRotation = tailRest * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 5f, 0f, Mathf.Sin(t * 0.8f) * 10f + (moving ? Mathf.Sin(walkPhase) * 10f : 0f));
            nextFlick -= dt;
            if (nextFlick <= 0f) { flick = 1f; flickLeft = Random.value < 0.5f; nextFlick = Random.Range(2f, 8f); }
            flick = Mathf.MoveTowards(flick, 0f, dt * 3f);
            float fl = Mathf.Sin(flick * Mathf.PI) * 30f;
            if (earL != null) earL.localRotation = earLRest * Quaternion.Euler(0f, 0f, flickLeft ? fl : 0f);
            if (earR != null) earR.localRotation = earRRest * Quaternion.Euler(0f, 0f, flickLeft ? 0f : -fl);
        }

        void UpdateChicken(float dt, float t, bool moving, float dist, Vector3 toPlayer)
        {
            fleeCd -= dt;
            if (fleeLeft <= 0f && dist < 1.3f && fleeCd <= 0f && !fa.hold)
            {
                fleeLeft = 0.85f; fleeCd = 3.5f; fleeDir = -toPlayer.normalized;
                if (fleeDir.sqrMagnitude < 0.01f) fleeDir = -transform.forward;
                fa.hold = true; heldByMe = true; PlayVoice(1.15f, 1.1f);
            }
            if (fleeLeft > 0f)
            {
                fleeLeft -= dt;
                Vector3 np = transform.position + fleeDir * (2.4f * dt);
                np.x = Mathf.Clamp(np.x, fa.zoneMin.x, fa.zoneMax.x); np.z = Mathf.Clamp(np.z, fa.zoneMin.y, fa.zoneMax.y);
                transform.position = np;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(fleeDir), 600f * dt);
                if (fleeLeft <= 0f && heldByMe) { fa.hold = false; heldByMe = false; }
                if (fa.legs != null) for (int i = 0; i < fa.legs.Length; i++) if (fa.legs[i] != null) fa.legs[i].localRotation = Quaternion.Euler((i % 2 == 0 ? 1f : -1f) * Mathf.Sin(Time.time * 24f) * 45f, 0f, 0f);
            }
            float k = 1f - Mathf.Exp(-4f * dt);
            float ty = (!moving && dist < 4f) ? Mathf.Clamp(Vector3.SignedAngle(transform.forward, toPlayer, Vector3.up), -50f, 50f) : 0f;
            yaw = Mathf.Lerp(yaw, ty, k);
            if (head != null)
            {
                head.localRotation = head.localRotation * Quaternion.Euler(0f, yaw, 0f);
                head.localPosition = headPosRest + new Vector3(0f, 0f, moving ? Mathf.Sin(walkPhase * 2f) * 0.02f : 0f);
            }
            if (wings != null && wingRest != null)
            {
                float flap = fleeLeft > 0f ? Mathf.Max(0f, Mathf.Sin(Time.time * 32f)) * 55f + 15f : 0f;
                float idleW = moving ? Mathf.Sin(walkPhase * 2f) * 3f : Mathf.Sin(t * 0.9f) * 1.5f;
                for (int i = 0; i < wings.Length; i++) if (wings[i] != null) wings[i].localRotation = wingRest[i] * Quaternion.Euler(0f, 0f, (i == 0 ? -1f : 1f) * (flap + idleW));
            }
            if (visual != null) visual.localPosition = visualRest + new Vector3(0f, moving ? Mathf.Abs(Mathf.Sin(walkPhase * 2f)) * 0.008f : 0f, 0f);
        }

        void UpdateKnees(float dt, bool moving)
        {
            if (knees == null || fa.legs == null) return;
            for (int i = 0; i < knees.Length && i < fa.legs.Length; i++)
            {
                if (knees[i] == null || fa.legs[i] == null) continue;
                float s = Mathf.DeltaAngle(0f, fa.legs[i].localEulerAngles.x);
                float w = (s - prevLeg[i]) / dt; prevLeg[i] = s;
                float target = (moving && w > 0f) ? 42f * Mathf.Clamp01(1f - Mathf.Abs(s) / Mathf.Max(1f, fa.legSwing)) : 0f;
                kneeFlex[i] = Mathf.Lerp(kneeFlex[i], target, 1f - Mathf.Exp(-18f * dt));
                knees[i].localRotation = Quaternion.Euler(kneeFlex[i], 0f, 0f);
            }
        }

        void UpdateVoice(float dt, float dist)
        {
            if (!enableVoice || src == null) return;
            greetCd -= dt; nextVoice -= dt;
            if (species == Species.Cow && dist < 4f && greetCd <= 0f) { greetCd = 40f; nextVoice = Mathf.Min(nextVoice, Random.Range(0.4f, 1.5f)); }
            if (nextVoice > 0f) return;
            nextVoice = species == Species.Cow ? Random.Range(16f, 40f) : Random.Range(12f, 32f);
            if (dist > 40f) return;
            PlayVoice(1f, 1f);
        }

        void PlayVoice(float vol, float pitchMul)
        {
            if (!enableVoice || src == null || src.isPlaying) return;
            if (species == Species.Cow) { if (mooClip == null) mooClip = BuildMoo(); src.clip = mooClip; }
            else { if (cluckClip == null) cluckClip = BuildCluck(); src.clip = cluckClip; }
            curVoiceVol = voiceVolume * vol; src.volume = curVoiceVol * GameSettings.Animals; src.pitch = voicePitch * pitchMul * Random.Range(0.94f, 1.06f); src.Play();
        }

        static AudioClip BuildMoo()
        {
            const int sr = 22050; const float dur = 1.6f; int n = (int)(sr * dur);
            var data = new float[n]; float ph = 0f, peak = 0.0001f; var rnd = new System.Random(11);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr, u = t / dur;
                float f0 = 88f + 34f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.15f)) - 18f * u * u + 2.5f * Mathf.Sin(t * 41f);
                ph += 2f * Mathf.PI * f0 / sr;
                float s = 0f;
                for (int h = 1; h <= 16; h++)
                {
                    float fh = f0 * h;
                    float form = Mathf.Exp(-Mathf.Pow((fh - 520f) / 240f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((fh - 1000f) / 380f, 2f)) + 0.08f;
                    s += Mathf.Sin(h * ph) * form / h;
                }
                float env = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((dur - t) / 0.55f) * (0.88f + 0.12f * Mathf.Sin(t * 6f));
                s = s * env + ((float)rnd.NextDouble() - 0.5f) * 0.01f * env;
                data[i] = s; peak = Mathf.Max(peak, Mathf.Abs(s));
            }
            for (int i = 0; i < n; i++) data[i] *= 0.85f / peak;
            var c = AudioClip.Create("Muu", n, 1, sr, false); c.SetData(data, 0); return c;
        }

        static AudioClip BuildCluck()
        {
            const int sr = 22050; const float dur = 0.75f; int n = (int)(sr * dur);
            var data = new float[n]; var rnd = new System.Random(5); float peak = 0.0001f;
            float[] st = { 0f, 0.13f, 0.26f, 0.46f }, ln = { 0.07f, 0.07f, 0.08f, 0.2f }, fr = { 520f, 560f, 600f, 700f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr, s = 0f;
                for (int b = 0; b < 4; b++)
                {
                    float lt = t - st[b]; if (lt < 0f || lt > ln[b]) continue;
                    float u = lt / ln[b], phs = 2f * Mathf.PI * fr[b] * lt * (1f + (b == 3 ? -0.15f : 0.3f) * u);
                    float env = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.7f), h = 0f;
                    for (int k = 1; k <= 6; k++) h += Mathf.Sin(k * phs) / Mathf.Pow(k, 0.7f);
                    s += (h + ((float)rnd.NextDouble() - 0.5f) * 0.5f) * env;
                }
                data[i] = s; peak = Mathf.Max(peak, Mathf.Abs(s));
            }
            for (int i = 0; i < n; i++) data[i] *= 0.8f / peak;
            var c = AudioClip.Create("Poc", n, 1, sr, false); c.SetData(data, 0); return c;
        }
    }
}
