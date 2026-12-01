using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Figura humana (guia) de corpo inteiro. Resolve a pose que o RealisticHumanoidRig copia para o modelo importado.
    /// Caminhada procedural com pés plantados (IK de perna, sem deslizar), transferência de peso, rotação oposta de
    /// pelve e ombros, balanço alternado dos braços com flexão do cotovelo, cabeça estabilizada com limites anatômicos,
    /// aceleração e desaceleração graduais. Braços com IK de dois ossos para alvos do mundo (taco, mesa, taça).
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class StylizedHumanoid : MonoBehaviour
    {
        [Header("Estrutura")]
        public Transform hips, waist, head, eyes;
        public Transform thighL, shinL, footL, thighR, shinR, footR;
        public Transform upperArmL, foreArmL, handL, upperArmR, foreArmR, handR;
        public Transform[] fingersL, fingersR;
        public Transform thumbL, thumbR;
        public Renderer[] bodyRenderers;
        public Renderer[] armRenderers;

        [Header("Medidas")]
        public float thighLen = 0.44f, shinLen = 0.43f, upperLen = 0.36f, foreLen = 0.33f;
        public float hipHalf = 0.09f, hipsHeight = 0.94f, shoulderHalf = 0.2f, shoulderUp = 0.47f;

        [Header("Caminhada")]
        [Tooltip("Distância extra (m) da mão em repouso para fora do ombro: mantém braço e mão fora do tronco.")]
        public float armSpread = 0.11f;
        [Tooltip("Amplitude do balanço dos braços ao andar (graus no ombro).")]
        public float armSwingDeg = 24f;
        [Tooltip("Meio passo máximo (m).")]
        public float maxHalfStride = 0.30f;

        // ---- controle externo ----
        [HideInInspector] public float bend;       // inclinação do tronco para frente (graus)
        [HideInInspector] public float twist;      // giro do tronco (graus)
        [HideInInspector] public float tapRight;   // batida do pé direito
        [HideInInspector] public float tapLeft;
        [HideInInspector] public bool hasLook;
        [HideInInspector] public Vector3 lookPoint;
        [HideInInspector] public float headRoll;
        [HideInInspector] public bool freezeWalk;  // ignora o deslocamento do transform (pernas paradas)
        [HideInInspector] public float headPitch;  // inclinação da cabeça para trás (graus, ex.: ao beber)
        // ---- ajustes ADITIVOS das expressões (CharacterExpressionController): nunca sobrescrevem o que os outros scripts definem ----
        [HideInInspector] public float extraBend;      // inclinação extra do tronco (graus)
        [HideInInspector] public float extraTwist;     // giro extra do tronco (graus)
        [HideInInspector] public float extraHeadPitch; // cabeça: + = olha para baixo
        [HideInInspector] public float extraHeadYaw;   // cabeça: giro lateral extra (ex.: negar com a cabeça)
        [HideInInspector] public float extraHeadRoll;  // cabeça: inclinação lateral extra
        [Header("Sentado")]
        public bool seated;                        // pernas na pose sentada (coxas para frente)
        public bool crossLegs;                     // perna esquerda cruzada sobre a direita

        class Arm
        {
            public bool active;
            public Vector3 pos, handUp = Vector3.up, pole;
            public float curl = 0.56f, thumb = 0.22f;
            public float blend;
            public Vector3 solvedHand;
            public Vector3 fwd; public bool hasFwd; public FingerPose fingers;
        }
        readonly Arm[] arms = { new Arm(), new Arm() };

        const float AnkleHeight = 0.07f;
        const float Duty = 0.58f;                  // fração do ciclo com o pé no chão

        Vector3 lastPos;
        float speed, cycle, breath, gait, hipsH = -1f;
        float pelvisYaw, torsoYaw, swingL, swingR;
        float prevUL = 0f, prevUR = 0.5f;
        float idleAmt, idlePhase;
        Quaternion headRot = Quaternion.identity;
        bool initialized;

        public float Speed => speed;
        /// <summary>0 = parado, 1 = andando (mistura suave entre as poses).</summary>
        public float Gait => gait;
        /// <summary>Disparado quando um pé toca o chão (0 = esquerdo, 1 = direito) enquanto o personagem anda.</summary>
        public event System.Action<int> FootPlanted;
        public Vector3 EyePosition => eyes != null ? eyes.position : (head != null ? head.position : transform.position + Vector3.up * 1.65f);
        /// <summary>Balanço atual do braço (graus no ombro, + = para frente).</summary>
        public float ArmSwing(int side) { return side == 0 ? swingL : swingR; }
        /// <summary>Curvatura atual dos dedos (0 = aberta, 1 = fechada).</summary>
        public float GetHandCurl(int side) { return arms[side].active ? Mathf.Lerp(0.56f, arms[side].curl, arms[side].blend) : 0.56f + Mathf.Sin(breath * 0.7f + side) * 0.03f; }
        /// <summary>Abertura/elevação do polegar (0..1).</summary>
        public float GetThumbLift(int side) { return arms[side].active ? Mathf.Lerp(0.22f, arms[side].thumb, arms[side].blend) : 0.22f; }

        /// <summary>side: 0 = esquerda, 1 = direita.</summary>
        public void SetHand(int side, Vector3 pos, Vector3 handUp, float curl, float thumbLift, Vector3 pole)
        {
            var a = arms[side];
            a.active = true; a.pos = pos; a.handUp = handUp; a.curl = curl; a.thumb = thumbLift; a.pole = pole;
        }

        public void ReleaseHand(int side) { arms[side].active = false; }
        public Vector3 HandPosition(int side) { return arms[side].solvedHand; }

        /// <summary>Orientação própria da mão (direção punho → dedos), independente da direção do antebraço. Vale enquanto a mão está ativa.</summary>
        public void SetHandForward(int side, Vector3 forward)
        {
            var a = arms[side];
            if (forward.sqrMagnitude < 1e-6f) { a.hasFwd = false; return; }
            a.fwd = forward.normalized; a.hasFwd = true;
        }

        /// <summary>Pose detalhada dos dedos (null = usa só a flexão simples de SetHand).</summary>
        public void SetFingerPose(int side, FingerPose pose) { arms[side].fingers = pose; }
        public FingerPose GetFingerPose(int side) { return arms[side].fingers; }
        /// <summary>0..1: quanto a pose detalhada dos dedos vale agora (acompanha a mistura do braço).</summary>
        public float GetFingerPoseWeight(int side) { return Mathf.SmoothStep(0f, 1f, arms[side].blend); }

        public Vector3 ShoulderPos(int side)
        {
            float s = side == 0 ? -1f : 1f;
            return waist.TransformPoint(new Vector3(s * shoulderHalf, shoulderUp, 0f));
        }

        public void SetBodyVisible(bool visible)
        {
            var mode = visible ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            if (bodyRenderers != null) foreach (var r in bodyRenderers) if (r != null) r.shadowCastingMode = mode;
        }

        void OnEnable() { lastPos = transform.position; initialized = false; hipsH = -1f; }

        static float Wrap01(float x) { return x - Mathf.Floor(x); }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || hips == null) return;
            if (!initialized) { headRot = head.rotation; initialized = true; }
            if (idlePhase == 0f) idlePhase = ((name.Length * 37 & 0xFF) + 1) * 0.11f;   // fase própria de cada personagem

            // ---- velocidade horizontal suavizada ----
            Vector3 flat = (transform.position - lastPos) / dt; flat.y = 0f;
            if (freezeWalk) flat = Vector3.zero;
            lastPos = transform.position;
            float vt = flat.magnitude;
            if (vt > 6f) vt = speed;                              // teleporte: ignora
            vt = Mathf.Min(vt, 4f);
            float tau = vt > speed ? 0.14f : 0.20f;
            speed = Mathf.Lerp(speed, vt, 1f - Mathf.Exp(-dt / tau));
            breath += dt;

            bool walkingPose = !seated;
            float gaitTarget = walkingPose ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((speed - 0.05f) / 0.30f)) : 0f;
            gait = Mathf.MoveTowards(gait, gaitTarget, dt * 5f);

            float A = Mathf.Lerp(0.12f, maxHalfStride, Mathf.Clamp01(speed / 1.25f));
            if (speed > 0.04f && walkingPose) cycle = Wrap01(cycle + Duty * speed / (2f * A) * dt);
            float uL = Wrap01(cycle), uR = Wrap01(cycle + 0.5f);
            if (gait > 0.2f)
            {
                if (uL < prevUL && prevUL > 0.8f) FootPlanted?.Invoke(0);
                if (uR < prevUR && prevUR > 0.8f) FootPlanted?.Invoke(1);
            }
            prevUL = uL; prevUR = uR;

            // ---- pelve moderada e natural ----
            float amp = gait * Mathf.Clamp01(0.45f + speed * 0.5f);
            pelvisYaw = Mathf.Cos(2f * Mathf.PI * uL) * 3.8f * amp;
            float shiftSin = -Mathf.Sin(2f * Mathf.PI * (uL - 0.04f));
            float roll = shiftSin * 1.9f * amp;
            float lateral = shiftSin * 0.018f * amp;
            // vida em repouso: troca lenta de peso e leve giro da pelve (some ao andar; sentado é bem discreto)
            idleAmt = (1f - gait) * (seated ? 0.30f : 1f);
            float idleShift = Mathf.Sin(breath * 0.55f + idlePhase);
            lateral += idleShift * 0.012f * idleAmt;
            roll += idleShift * 1.1f * idleAmt;
            pelvisYaw += Mathf.Sin(breath * 0.31f + idlePhase * 1.7f) * 1.3f * idleAmt;
            torsoYaw = -pelvisYaw * 1.4f;

            // ---- pés ----
            float footLat = hipHalf + 0.014f;
            FootCurve(uL, A, speed, out float fwdL, out float liftL, out float pitchL);
            FootCurve(uR, A, speed, out float fwdR, out float liftR, out float pitchR);
            fwdL *= gait; fwdR *= gait; liftL *= gait; liftR *= gait; pitchL *= gait; pitchR *= gait;
            liftL += tapLeft * 0.0025f; liftR += tapRight * 0.0025f; pitchL -= tapLeft * 0.8f; pitchR -= tapRight * 0.8f;

            // ---- altura do quadril ----
            float legLen = (thighLen + shinLen) * 0.985f;
            float needL = AnkleHeight + liftL + Mathf.Sqrt(Mathf.Max(0.01f, legLen * legLen - (fwdL * fwdL)));
            float needR = AnkleHeight + liftR + Mathf.Sqrt(Mathf.Max(0.01f, legLen * legLen - (fwdR * fwdR)));
            float want = Mathf.Min(hipsHeight, Mathf.Min(needL, needR));
            if (seated) want = hipsHeight;
            if (hipsH < 0f) hipsH = want;
            hipsH = Mathf.Lerp(hipsH, want, 1f - Mathf.Exp(-dt / 0.045f));
            hips.localPosition = new Vector3(lateral, hipsH, 0f);
            hips.localRotation = Quaternion.Euler(0f, pelvisYaw, roll);

            // ---- tronco ----
            float breathing = Mathf.Sin(breath * 1.6f) * 0.8f;
            waist.localRotation = Quaternion.Euler(bend + extraBend + breathing + gait * 2.5f, twist + extraTwist + torsoYaw, -roll * 0.6f);

            // ---- cabeça: sempre estabilizada no espaço do corpo com limites anatômicos reais (nunca gira 360° nem olha pro chão na tacada) ----
            float nod = Mathf.Sin(4f * Mathf.PI * uL) * 0.9f * amp;
            float sway = Mathf.Sin(2f * Mathf.PI * uL) * 1.1f * amp;
            float targetYaw = (twist + torsoYaw) * 0.35f;
            targetYaw += Mathf.Sin(breath * 0.37f + idlePhase) * 4.5f * idleAmt;   // olhar que passeia levemente quando parado
            // ao inclinar o tronco (bend > 0), a cabeça compensa para continuar olhando à frente (máx 18° para baixo na tacada)
            float targetPitch = Mathf.Clamp(bend * 0.24f, 0f, 18f);

            if (hasLook)
            {
                Vector3 d = lookPoint - head.position;
                if (d.sqrMagnitude > 0.001f)
                {
                    Vector3 ld = transform.InverseTransformDirection(d.normalized);
                    float lyaw = Mathf.Atan2(ld.x, ld.z) * Mathf.Rad2Deg;
                    float lpitch = -Mathf.Asin(Mathf.Clamp(ld.y, -0.95f, 0.95f)) * Mathf.Rad2Deg;
                    targetYaw = Mathf.Clamp(lyaw, -60f, 60f);
                    targetPitch = Mathf.Clamp(lpitch, -30f, 36f);
                }
            }

            Quaternion wantRot = transform.rotation * Quaternion.Euler(targetPitch - headPitch + nod + extraHeadPitch, targetYaw + extraHeadYaw, headRoll + extraHeadRoll + sway);
            headRot = Quaternion.Slerp(headRot, wantRot, 1f - Mathf.Exp(-8f * dt));
            head.rotation = headRot;

            // ---- pernas ----
            if (seated)
            {
                LegSeated(thighL, shinL, footL, -1f);
                LegSeated(thighR, shinR, footR, 1f);
            }
            else
            {
                LegIK(thighL, shinL, footL, -1f, footLat, fwdL, liftL, pitchL);
                LegIK(thighR, shinR, footR, 1f, footLat, fwdR, liftR, pitchR);
            }

            // ---- braços ----
            swingL = -Mathf.Cos(2f * Mathf.PI * uL) * armSwingDeg * amp;
            swingR = Mathf.Cos(2f * Mathf.PI * uL) * armSwingDeg * amp;
            SolveArm(0, upperArmL, foreArmL, handL, fingersL, thumbL, dt);
            SolveArm(1, upperArmR, foreArmR, handR, fingersR, thumbR, dt);
        }

        static void FootCurve(float u, float A, float v, out float fwd, out float lift, out float pitch)
        {
            if (u < Duty)
            {
                float s = u / Duty;
                fwd = A * (1f - 2f * s);
                float heel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((s - 0.62f) / 0.38f));
                pitch = Mathf.Lerp(-9f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s / 0.22f))) + heel * 24f;
                lift = heel * 0.028f;
            }
            else
            {
                float s = (u - Duty) / (1f - Duty);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s * 1.06f));
                fwd = -A + 2f * A * e;
                float clear = Mathf.Lerp(0.04f, 0.085f, Mathf.Clamp01(v / 1.1f));
                lift = Mathf.Lerp(0.028f, 0f, Mathf.Clamp01(s * 1.4f)) + Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.85f)) * clear;
                pitch = Mathf.Lerp(24f, -9f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s * 1.3f)));
            }
        }

        void LegIK(Transform thigh, Transform shin, Transform foot, float side, float lat, float fwd, float lift, float pitch)
        {
            Vector3 right = transform.right, forward = transform.forward;
            Vector3 hip = hips.position + hips.rotation * new Vector3(side * hipHalf, 0f, 0f);
            Vector3 ankle = transform.position + right * (side * lat) + forward * fwd + Vector3.up * (AnkleHeight + lift);

            Vector3 to = ankle - hip;
            float dist = Mathf.Clamp(to.magnitude, 0.2f, (thighLen + shinLen) * 0.999f);
            Vector3 dir = to.sqrMagnitude > 1e-6f ? to.normalized : Vector3.down;
            float cosA = Mathf.Clamp((thighLen * thighLen + dist * dist - shinLen * shinLen) / (2f * thighLen * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 perp = Vector3.ProjectOnPlane(forward + right * side * 0.10f, dir);
            if (perp.sqrMagnitude < 1e-6f) perp = forward;
            perp.Normalize();
            Vector3 knee = hip + dir * (thighLen * cosA) + perp * (thighLen * sinA);
            ankle = hip + dir * dist;

            Place(thigh, hip, knee, forward);
            Place(shin, knee, ankle, forward);
            foot.position = ankle;
            foot.rotation = transform.rotation * Quaternion.Euler(pitch, side * 4f, 0f);
        }

        void LegSeated(Transform thigh, Transform shin, Transform foot, float side)
        {
            Vector3 right = transform.right;
            Vector3 hip = hips.position + right * side * hipHalf;
            SeatedLeg(side, hip, out Vector3 kneeP, out Vector3 ankle);
            Place(thigh, hip, kneeP, transform.forward);
            Place(shin, kneeP, ankle, transform.forward);
            foot.position = ankle;
            foot.rotation = transform.rotation * Quaternion.Euler((crossLegs && side < 0f) ? 32f : 0f, (crossLegs && side < 0f) ? 14f : 0f, 0f);
        }

void SeatedLeg(float side, Vector3 hip, out Vector3 knee, out Vector3 ankle)
        {
            Vector3 f = transform.forward, r = transform.right;
            bool over = crossLegs && side < 0f;
            Vector3 dt, ds;
            if (over)
            {
                dt = (f * 0.85f + r * 0.50f + Vector3.up * 0.14f).normalized;
                ds = (Vector3.down * 0.72f + f * 0.26f + r * 0.34f).normalized;
            }
            else
            {
                // pose natural na banqueta: coxa avançando e descendo, joelhos levemente afastados, canela quase vertical
                dt = (f * 0.90f - Vector3.up * 0.40f + r * side * 0.10f).normalized;
                ds = (Vector3.down * 0.98f - f * 0.10f).normalized;
            }
            knee = hip + dt * thighLen;
            ankle = knee + ds * shinLen;
            if (over) ankle += f * Mathf.Sin(Time.time * 1.2f) * 0.025f;
        }

        void SolveArm(int side, Transform upper, Transform fore, Transform hand, Transform[] fingers, Transform thumb, float dt)
        {
            var a = arms[side];
            float sgn = side == 0 ? -1f : 1f;
            a.blend = Mathf.MoveTowards(a.blend, a.active ? 1f : 0f, dt * 4.5f);
            if (!a.active && a.blend <= 0.0001f) { a.hasFwd = false; a.fingers = null; }

            Vector3 S = ShoulderPos(side);
            float armLen = upperLen + foreLen;

            // repouso relaxado: cotovelo levemente flexionado (~16°), braço afastado do tronco
            float swing = side == 0 ? swingL : swingR;
            float fwdness = Mathf.Clamp01(swing / Mathf.Max(1f, armSwingDeg));
            float reach = armLen * Mathf.Lerp(0.925f, 0.855f, fwdness);
            Vector3 hang = Quaternion.AngleAxis(-swing, transform.right) * Vector3.down;
            float breathSway = Mathf.Sin(breath * 1.3f + side) * 0.005f;
            Vector3 rest = S + hang * reach + transform.right * sgn * (armSpread + breathSway) + transform.forward * 0.045f;
            rest += Vector3.up * (-Mathf.Abs(swing) * 0.001f);

            Vector3 T = a.active || a.blend > 0.001f ? Vector3.Lerp(rest, a.pos, Mathf.SmoothStep(0f, 1f, a.blend)) : rest;
            Vector3 restPole = transform.right * sgn * 0.45f - transform.forward * 0.70f - Vector3.up * 0.08f;
            Vector3 pole = a.active ? Vector3.Lerp(restPole, a.pole, Mathf.SmoothStep(0f, 1f, a.blend)) : restPole;
            if (pole.sqrMagnitude < 0.0001f) pole = transform.right * sgn - Vector3.up * 0.3f;

            Vector3 toT = T - S;
            float dist = Mathf.Clamp(toT.magnitude, 0.08f, armLen * 0.999f);
            Vector3 dir = toT.sqrMagnitude > 0.00001f ? toT.normalized : -Vector3.up;
            float cosA = Mathf.Clamp((upperLen * upperLen + dist * dist - foreLen * foreLen) / (2f * upperLen * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 perp = Vector3.ProjectOnPlane(pole, dir);
            if (perp.sqrMagnitude < 0.0001f) perp = Vector3.ProjectOnPlane(-transform.forward, dir);
            if (perp.sqrMagnitude < 0.0001f) perp = Vector3.ProjectOnPlane(Vector3.up, dir);
            perp.Normalize();
            Vector3 E = S + dir * (upperLen * cosA) + perp * (upperLen * sinA);
            Vector3 H = S + dir * dist;

            Place(upper, S, E, perp);
            Place(fore, E, H, perp);
            a.solvedHand = H;

            Vector3 fdir = (H - E).normalized;
            // costas da mão apontam naturalmente para FORA do corpo (e levemente para frente) em repouso
            Vector3 restUp = (transform.right * sgn * 0.94f + transform.forward * 0.22f).normalized;
            Vector3 up = a.active ? Vector3.Slerp(restUp, a.handUp, Mathf.SmoothStep(0f, 1f, a.blend)) : restUp;
            Vector3 hf = fdir;
            if (a.hasFwd) hf = Vector3.Slerp(fdir, a.fwd, Mathf.SmoothStep(0f, 1f, a.blend));
            up = Vector3.ProjectOnPlane(up, hf);
            if (up.sqrMagnitude < 0.0001f) up = Vector3.up;
            hand.position = H;
            hand.rotation = Quaternion.LookRotation(hf, up.normalized);

            float curl = GetHandCurl(side);
            if (fingers != null)
                for (int i = 0; i < fingers.Length; i++)
                    if (fingers[i] != null) fingers[i].localRotation = Quaternion.Euler(curl * (70f + i * 6f), (i - 1.5f) * (1f - curl) * 4f, 0f);
            if (thumb != null)
            {
                float lift = GetThumbLift(side);
                thumb.localRotation = Quaternion.Euler(-lift * 55f + curl * 20f, -sgn * (28f - lift * 14f), 0f);
            }
        }

        static void Place(Transform bone, Vector3 from, Vector3 to, Vector3 up)
        {
            Vector3 d = to - from;
            bone.position = from;
            if (d.sqrMagnitude < 1e-8f) return;
            Vector3 u = Vector3.ProjectOnPlane(up, d.normalized);
            if (u.sqrMagnitude < 1e-6f) u = Vector3.up;
            bone.rotation = Quaternion.LookRotation(d.normalized, u.normalized);
        }
    }
}
