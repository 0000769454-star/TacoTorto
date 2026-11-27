using System.Collections;
using UnityEngine;

namespace TacoTorto.Game
{
    public enum ExpressionMood { Neutral, Focused, Impatient, Angry, Smug, Happy, Surprised, Frustrated, Defeated, Bored }

    /// <summary>Pose do rosto: tudo que o controlador anima de forma suave.</summary>
    [System.Serializable]
    public struct FacePose
    {
        public float eyeOpen;      // 1 = normal, 0 = fechado, >1 = arregalado
        public float pupil;        // escala da pupila
        public float browAngle;    // graus; + = ponta de dentro para baixo (bravo), - = para cima (triste)
        public float browLift;     // metros (sobe a sobrancelha)
        public float browRaiseR;   // metros extras só na sobrancelha direita (sobrancelha "esperta")
        public float mouthCurve;   // -1 (tristeza/bravo) .. +1 (sorriso)
        public float mouthOpen;    // 0..1
        public float mouthWidth;   // 1 = normal
        public float mouthSkew;    // -1..1 (sorriso de canto)
        public float headRoll, headPitch, bend;  // linguagem corporal (graus)

        public static FacePose Lerp(FacePose a, FacePose b, float t)
        {
            FacePose r;
            r.eyeOpen = Mathf.Lerp(a.eyeOpen, b.eyeOpen, t);
            r.pupil = Mathf.Lerp(a.pupil, b.pupil, t);
            r.browAngle = Mathf.Lerp(a.browAngle, b.browAngle, t);
            r.browLift = Mathf.Lerp(a.browLift, b.browLift, t);
            r.browRaiseR = Mathf.Lerp(a.browRaiseR, b.browRaiseR, t);
            r.mouthCurve = Mathf.Lerp(a.mouthCurve, b.mouthCurve, t);
            r.mouthOpen = Mathf.Lerp(a.mouthOpen, b.mouthOpen, t);
            r.mouthWidth = Mathf.Lerp(a.mouthWidth, b.mouthWidth, t);
            r.mouthSkew = Mathf.Lerp(a.mouthSkew, b.mouthSkew, t);
            r.headRoll = Mathf.Lerp(a.headRoll, b.headRoll, t);
            r.headPitch = Mathf.Lerp(a.headPitch, b.headPitch, t);
            r.bend = Mathf.Lerp(a.bend, b.bend, t);
            return r;
        }
    }

    /// <summary>
    /// Expressões faciais reutilizáveis (Jogador e Zé do Taco). O rosto é feito de peças simples dentro da cabeça de gel:
    /// olhos, pupilas que seguem o olhar, sobrancelhas, uma boca procedural e (no Zé) o bigode.
    /// As expressões são disparadas por eventos reais do jogo (ExpressionDirector): SetBase() define o estado de fundo
    /// (ex.: concentrado na própria vez) e SetMood() dispara uma reação passageira que depois volta ao estado de fundo.
    /// A linguagem corporal usa só os campos ADITIVOS do StylizedHumanoid (extra*), então nunca briga com os outros scripts.
    /// </summary>
    [DefaultExecutionOrder(58)]
    [DisallowMultipleComponent]
    public class CharacterExpressionController : MonoBehaviour
    {
        [Header("Rosto (preenchido pelo editor)")]
        public Transform eyeL, eyeR;
        public Transform pupilL, pupilR;
        public Transform browL, browR;
        public MeshFilter mouth;
        public Transform mustacheL, mustacheR;
        public StylizedHumanoid body;
        public bool isOpponent;

        [Header("Medidas do rosto")]
        public Vector3 eyeSize = new Vector3(0.062f, 0.074f, 0.030f);
        public float pupilSize = 0.034f;
        public float mouthHalfWidth = 0.040f;
        public float mouthHeight = 0.030f;
        public float mouthOpenHeight = 0.050f;

        [Header("Comportamento")]
        [Range(0.5f, 1.6f)] public float intensity = 1f;
        [Range(0f, 1.5f)] public float bodyLanguage = 1f;

        public ExpressionMood Current { get { return active; } }
        public ExpressionMood Base { get { return baseMood; } }

        ExpressionMood baseMood = ExpressionMood.Neutral, active = ExpressionMood.Neutral;
        float holdUntil;
        FacePose cur, tgt;
        float blendSpeed = 10f;

        // piscar / olhar
        float nextBlink, blinkT = -1f;
        Vector2 gaze, saccade;
        float nextSaccade;

        // gestos (aditivos, em graus)
        float gestBend, gestPitch, gestYaw, gestRoll;
        Coroutine gesture;

        // bases
        Vector3 browLBase, browRBase, mustLBase, mustRBase;
        Mesh mouthMesh;
        const int Seg = 16;
        Vector3[] mv; Vector3[] mn; int[] mt;
        float mouthHash = -999f;

        void Awake()
        {
            if (body == null) body = GetComponent<StylizedHumanoid>();
            if (browL != null) browLBase = browL.localPosition;
            if (browR != null) browRBase = browR.localPosition;
            if (mustacheL != null) mustLBase = mustacheL.localPosition;
            if (mustacheR != null) mustRBase = mustacheR.localPosition;
            BuildMouthMesh();
            tgt = Preset(ExpressionMood.Neutral);
            cur = tgt;
            nextBlink = Time.time + Random.Range(1.5f, 4f);
        }

        void OnDestroy() { if (mouthMesh != null) Destroy(mouthMesh); }

        // ------------------------------------------------------------------ API pública
        /// <summary>Estado de fundo (volta a ele quando a reação passageira termina).</summary>
        public void SetBase(ExpressionMood m)
        {
            baseMood = m;
            if (Time.time >= holdUntil) Apply(m);
        }

        /// <summary>Reação passageira: aparece agora e volta ao estado de fundo depois de 'hold' segundos.</summary>
        public void SetMood(ExpressionMood m, float hold = 2.5f)
        {
            active = m;
            holdUntil = Time.time + hold;
            Apply(m);
        }

        /// <summary>Cancela reações passageiras e volta ao estado de fundo (ex.: revanche).</summary>
        public void ClearHold()
        {
            holdUntil = 0f;
            Apply(baseMood);
        }

        /// <summary>Reação em duas etapas (ex.: surpresa e depois frustração).</summary>
        public void React(ExpressionMood first, float firstTime, ExpressionMood second, float secondTime)
        {
            StartCoroutine(ReactRoutine(first, firstTime, second, secondTime));
        }

        public void ShakeHead(float seconds = 1.2f) { StartGesture(ShakeRoutine(seconds)); }
        public void Celebrate(float seconds = 1.8f) { StartGesture(CelebrateRoutine(seconds)); }
        public void Flinch() { StartGesture(FlinchRoutine()); }

        // ------------------------------------------------------------------ presets
        FacePose Preset(ExpressionMood m)
        {
            FacePose p = new FacePose { eyeOpen = 1f, pupil = 1f, mouthWidth = 1f };
            switch (m)
            {
                case ExpressionMood.Neutral:
                    p.mouthCurve = 0.14f; break;
                case ExpressionMood.Focused:
                    p.eyeOpen = 0.78f; p.pupil = 0.92f; p.browAngle = 11f; p.browLift = -0.004f;
                    p.mouthCurve = -0.06f; p.mouthWidth = 0.78f; p.bend = 2f; p.headPitch = 2f; break;
                case ExpressionMood.Impatient:
                    p.eyeOpen = 0.70f; p.pupil = 0.88f; p.browAngle = 15f; p.browLift = -0.002f;
                    p.mouthCurve = -0.38f; p.mouthWidth = 0.9f; p.headRoll = 6f; p.bend = 2f; break;
                case ExpressionMood.Angry:
                    p.eyeOpen = 0.60f; p.pupil = 0.78f; p.browAngle = 32f; p.browLift = -0.006f;
                    p.mouthCurve = -0.85f; p.mouthOpen = 0.38f; p.mouthWidth = 1.18f; p.bend = -4f; p.headPitch = -3f; break;
                case ExpressionMood.Smug:
                    p.eyeOpen = 0.58f; p.pupil = 1f; p.browAngle = 4f; p.browRaiseR = 0.014f;
                    p.mouthCurve = 0.8f; p.mouthSkew = 0.55f; p.mouthWidth = 1.12f; p.headRoll = -6f; p.headPitch = -5f; p.bend = -3f; break;
                case ExpressionMood.Happy:
                    p.eyeOpen = 1.06f; p.pupil = 1.12f; p.browAngle = -6f; p.browLift = 0.009f;
                    p.mouthCurve = 1f; p.mouthOpen = 0.6f; p.mouthWidth = 1.28f; p.headPitch = -5f; p.bend = -4f; break;
                case ExpressionMood.Surprised:
                    p.eyeOpen = 1.32f; p.pupil = 0.62f; p.browAngle = -9f; p.browLift = 0.018f;
                    p.mouthCurve = 0f; p.mouthOpen = 0.95f; p.mouthWidth = 0.52f; p.bend = -7f; p.headPitch = -7f; break;
                case ExpressionMood.Frustrated:
                    p.eyeOpen = 0.70f; p.pupil = 0.9f; p.browAngle = 23f; p.mouthCurve = -0.62f;
                    p.mouthOpen = 0.2f; p.headRoll = 7f; p.headPitch = 4f; p.bend = 3f; break;
                case ExpressionMood.Defeated:
                    p.eyeOpen = 0.55f; p.pupil = 0.9f; p.browAngle = -22f; p.browLift = -0.002f;
                    p.mouthCurve = -0.95f; p.mouthOpen = 0.12f; p.mouthWidth = 0.9f; p.bend = 11f; p.headPitch = 15f; p.headRoll = 4f; break;
                case ExpressionMood.Bored:
                    p.eyeOpen = 0.52f; p.browAngle = -4f; p.mouthCurve = -0.16f; p.mouthWidth = 0.8f; p.headRoll = 7f; p.headPitch = 4f; p.bend = 2f; break;
            }
            // intensidade: afasta o rosto do neutro
            p.browAngle *= intensity; p.browLift *= intensity; p.browRaiseR *= intensity;
            p.mouthCurve = Mathf.Clamp(p.mouthCurve * intensity, -1f, 1f);
            p.eyeOpen = 1f + (p.eyeOpen - 1f) * intensity;
            return p;
        }

        void Apply(ExpressionMood m)
        {
            active = m;
            tgt = Preset(m);
            switch (m)
            {
                case ExpressionMood.Surprised: blendSpeed = 22f; break;
                case ExpressionMood.Happy: case ExpressionMood.Smug: case ExpressionMood.Angry: blendSpeed = 14f; break;
                case ExpressionMood.Defeated: case ExpressionMood.Bored: blendSpeed = 4.5f; break;
                default: blendSpeed = 9f; break;
            }
        }

        // ------------------------------------------------------------------ laço principal
        void Update()
        {
            if (active != baseMood && Time.time >= holdUntil) Apply(baseMood);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            cur = FacePose.Lerp(cur, tgt, 1f - Mathf.Exp(-blendSpeed * dt));

            // piscar (não pisca quando está arregalado ou furioso)
            float blink = 1f;
            if (blinkT < 0f && Time.time >= nextBlink && cur.eyeOpen < 1.2f && active != ExpressionMood.Angry)
            {
                blinkT = 0f;
                nextBlink = Time.time + Random.Range(2.2f, 5.5f);
            }
            if (blinkT >= 0f)
            {
                blinkT += dt;
                float u = blinkT / 0.15f;
                blink = u >= 1f ? 1f : 1f - Mathf.Sin(u * Mathf.PI) * 0.92f;
                if (u >= 1f) blinkT = -1f;
            }

            UpdateEyes(dt, blink);
            UpdateBrows();
            UpdateMouth();
            UpdateBody();
        }

        void UpdateEyes(float dt, float blink)
        {
            float open = Mathf.Max(0.06f, cur.eyeOpen * blink);
            if (eyeL != null) eyeL.localScale = new Vector3(1f, open, 1f);
            if (eyeR != null) eyeR.localScale = new Vector3(1f, open, 1f);

            // olhar: pupilas seguem o ponto de interesse (a cabeça já gira em direção a ele)
            Vector2 want = Vector2.zero;
            Transform head = body != null ? body.head : null;
            if (head != null && body.hasLook)
            {
                Vector3 local = head.InverseTransformPoint(body.lookPoint);
                if (local.sqrMagnitude > 1e-4f)
                {
                    local.Normalize();
                    want = new Vector2(Mathf.Clamp(local.x * 1.6f, -1f, 1f), Mathf.Clamp((local.y - 0.05f) * 1.6f, -1f, 1f));
                }
            }
            // movimentos sutis dos olhos (concentrado: mais atentos)
            if (Time.time >= nextSaccade)
            {
                nextSaccade = Time.time + Random.Range(0.5f, 1.6f);
                float amp = active == ExpressionMood.Focused ? 0.45f : 0.2f;
                saccade = new Vector2(Random.Range(-amp, amp), Random.Range(-amp * 0.5f, amp * 0.5f));
            }
            want += saccade;
            gaze = Vector2.Lerp(gaze, want, 1f - Mathf.Exp(-14f * dt));

            PlacePupil(pupilL);
            PlacePupil(pupilR);
        }

        void PlacePupil(Transform pupil)
        {
            if (pupil == null) return;
            float maxX = eyeSize.x * 0.5f * 0.50f;
            float maxY = eyeSize.y * 0.5f * 0.45f;
            float gx = Mathf.Clamp(gaze.x, -1f, 1f) * maxX;
            float gy = Mathf.Clamp(gaze.y, -1f, 1f) * maxY;
            float nx = gx / (eyeSize.x * 0.5f), ny = gy / (eyeSize.y * 0.5f);
            float z = (eyeSize.z * 0.5f) * Mathf.Sqrt(Mathf.Max(0.1f, 1f - nx * nx - ny * ny)) * 0.93f;
            pupil.localPosition = new Vector3(gx, gy, z);
            float ps = pupilSize * cur.pupil;
            pupil.localScale = new Vector3(ps, ps, ps * 0.55f);
        }

        void UpdateBrows()
        {
            float ang = cur.browAngle;
            if (browL != null)
            {
                browL.localPosition = browLBase + new Vector3(0f, cur.browLift, 0f);
                browL.localRotation = Quaternion.Euler(0f, 0f, -ang);
            }
            if (browR != null)
            {
                browR.localPosition = browRBase + new Vector3(0f, cur.browLift + cur.browRaiseR, 0f);
                browR.localRotation = Quaternion.Euler(0f, 0f, ang + cur.browRaiseR * 260f);
            }
            if (mustacheL != null) { mustacheL.localPosition = mustLBase + new Vector3(0f, cur.mouthCurve * 0.004f, 0f); mustacheL.localRotation = Quaternion.Euler(0f, 0f, -cur.mouthCurve * 16f + cur.mouthOpen * 6f); }
            if (mustacheR != null) { mustacheR.localPosition = mustRBase + new Vector3(0f, cur.mouthCurve * 0.004f, 0f); mustacheR.localRotation = Quaternion.Euler(0f, 0f, cur.mouthCurve * 16f - cur.mouthOpen * 6f); }
        }

        // ------------------------------------------------------------------ boca procedural
        void BuildMouthMesh()
        {
            if (mouth == null) return;
            mouthMesh = new Mesh { name = "Gel_BocaDinamica" };
            mouthMesh.MarkDynamic();
            int pairs = Seg + 1;
            mv = new Vector3[pairs * 2];
            mn = new Vector3[pairs * 2];
            for (int i = 0; i < mn.Length; i++) mn[i] = new Vector3(0f, 0f, 1f);
            mt = new int[Seg * 12];
            int k = 0;
            for (int i = 0; i < Seg; i++)
            {
                int t0 = i * 2, t1 = i * 2 + 1, n0 = (i + 1) * 2, n1 = (i + 1) * 2 + 1;
                // dois sentidos de face: a boca é visível de qualquer lado (rosto fino dentro do vidro)
                mt[k++] = t0; mt[k++] = n0; mt[k++] = t1;
                mt[k++] = t1; mt[k++] = n0; mt[k++] = n1;
                mt[k++] = t0; mt[k++] = t1; mt[k++] = n0;
                mt[k++] = t1; mt[k++] = n1; mt[k++] = n0;
            }
            mouthMesh.vertices = mv;
            mouthMesh.normals = mn;
            mouthMesh.triangles = mt;
            mouth.sharedMesh = mouthMesh;
            UpdateMouth(true);
        }

        void UpdateMouth(bool force = false)
        {
            if (mouthMesh == null) return;
            float hash = cur.mouthCurve * 3.1f + cur.mouthOpen * 7.3f + cur.mouthWidth * 11.7f + cur.mouthSkew * 5.9f;
            if (!force && Mathf.Abs(hash - mouthHash) < 0.0005f) return;
            mouthHash = hash;

            float w = mouthHalfWidth * Mathf.Max(0.3f, cur.mouthWidth);
            float hc = mouthHeight;
            float thick = 0.0075f + Mathf.Abs(cur.mouthCurve) * 0.0015f;
            for (int i = 0; i <= Seg; i++)
            {
                float u = (i / (float)Seg) * 2f - 1f;
                float prof = 1f - u * u;
                float yc = -cur.mouthCurve * hc * prof + cur.mouthSkew * hc * 0.65f * u;
                float drop = cur.mouthOpen * mouthOpenHeight * Mathf.Pow(Mathf.Max(0f, prof), 0.7f);
                mv[i * 2] = new Vector3(u * w, yc + thick * 0.5f, 0f);
                mv[i * 2 + 1] = new Vector3(u * w, yc - thick * 0.5f - drop, 0f);
            }
            mouthMesh.vertices = mv;
            mouthMesh.RecalculateBounds();
        }

        // ------------------------------------------------------------------ corpo (aditivo)
        void UpdateBody()
        {
            if (body == null) return;
            bool allow;
            if (isOpponent)
            {
                var ze = ZeController.Instance;
                allow = ze == null || !ze.Busy;
            }
            else
            {
                var pc = PlayerController.Instance;
                allow = pc == null || pc.State == PlayerState.Roam;
            }
            float k = allow ? bodyLanguage : 0f;
            body.extraBend = (cur.bend + gestBend) * k;
            body.extraHeadPitch = (cur.headPitch + gestPitch) * k;
            body.extraHeadRoll = (cur.headRoll + gestRoll) * k;
            body.extraHeadYaw = gestYaw * k;
        }

        // ------------------------------------------------------------------ gestos
        void StartGesture(IEnumerator r)
        {
            if (gesture != null) StopCoroutine(gesture);
            gestBend = gestPitch = gestYaw = gestRoll = 0f;
            gesture = StartCoroutine(r);
        }

        IEnumerator ReactRoutine(ExpressionMood first, float firstTime, ExpressionMood second, float secondTime)
        {
            SetMood(first, firstTime + 0.1f);
            yield return new WaitForSeconds(firstTime);
            SetMood(second, secondTime);
        }

        IEnumerator ShakeRoutine(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float u = t / seconds;
                gestYaw = Mathf.Sin(t * 13f) * 15f * (1f - u) * Mathf.Clamp01(t * 8f);
                gestRoll = Mathf.Sin(t * 13f + 1.2f) * 4f * (1f - u);
                yield return null;
            }
            gestYaw = gestRoll = 0f; gesture = null;
        }

        IEnumerator FlinchRoutine()
        {
            float t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                float u = t / 0.7f;
                float env = u < 0.18f ? u / 0.18f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.18f) / 0.82f);
                gestBend = -9f * env; gestPitch = -8f * env;
                yield return null;
            }
            gestBend = gestPitch = 0f; gesture = null;
        }

        IEnumerator CelebrateRoutine(float seconds)
        {
            var ze = ZeController.Instance;
            bool hands = isOpponent && body != null && ze != null && ze.Free;
            if (hands) ze.CancelIdleBeat();
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / seconds);
                float env = Mathf.Sin(u * Mathf.PI);
                gestBend = -6f * env; gestPitch = -8f * env; gestRoll = Mathf.Sin(t * 7f) * 3f * env;
                if (hands)
                {
                    if (!ze.Free) { hands = false; body.ReleaseHand(1); }
                    else
                    {
                        float pump = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.07f * env;
                        Vector3 p = transform.TransformPoint(new Vector3(0.30f, 1.40f + 0.30f * env + pump, 0.20f));
                        body.SetHand(1, p, Vector3.up, 0.95f, 0.5f, transform.right * 0.7f - transform.forward * 0.45f - Vector3.up * 0.2f);
                    }
                }
                yield return null;
            }
            gestBend = gestPitch = gestRoll = 0f;
            if (hands) body.ReleaseHand(1);
            gesture = null;
        }
    }
}
