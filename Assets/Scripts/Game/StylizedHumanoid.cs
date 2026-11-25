using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Figura humana estilizada de corpo inteiro (montada por TTCharacterBuilder, sem modelos
    /// externos). Pernas animadas pelo deslocamento, tronco inclinável, cabeça que olha para um
    /// ponto e braços com IK de dois ossos: as mãos vão até qualquer alvo do mundo (taco, mesa,
    /// taça) com os dedos curvados conforme o gesto.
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

        // ---- controle externo ----
        [HideInInspector] public float bend;       // inclinação do tronco para frente (graus)
        [HideInInspector] public float twist;      // giro do tronco (graus)
        [HideInInspector] public float tapRight;   // batida do pé direito (graus extras no joelho)
        [HideInInspector] public float tapLeft;
        [HideInInspector] public bool hasLook;
        [HideInInspector] public Vector3 lookPoint;
        [HideInInspector] public float headRoll;
        [HideInInspector] public bool freezeWalk;  // ignora o deslocamento do transform (pernas paradas)
        [HideInInspector] public float headPitch;  // inclinação da cabeça para trás (graus, ex.: ao beber)
        [Header("Sentado")]
        public bool seated;                        // pernas na pose sentada (coxas para frente)
        public bool crossLegs;                     // perna esquerda cruzada sobre a direita

        class Arm
        {
            public bool active;
            public Vector3 pos, handUp = Vector3.up, pole;
            public float curl = 0.3f, thumb;
            public float blend;
            public Vector3 solvedHand;
            public Quaternion handRot = Quaternion.identity;
        }
        readonly Arm[] arms = { new Arm(), new Arm() };

        Vector3 lastPos;
        float speed, phase, breath;
        Quaternion headRot = Quaternion.identity;
        bool initialized;

        public float Speed => speed;
        public Vector3 EyePosition => eyes != null ? eyes.position : head.position;

        /// <summary>side: 0 = esquerda, 1 = direita.</summary>
        public void SetHand(int side, Vector3 pos, Vector3 handUp, float curl, float thumbLift, Vector3 pole)
        {
            var a = arms[side];
            a.active = true; a.pos = pos; a.handUp = handUp; a.curl = curl; a.thumb = thumbLift; a.pole = pole;
        }

        public void ReleaseHand(int side) { arms[side].active = false; }
        public Vector3 HandPosition(int side) { return arms[side].solvedHand; }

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

        void OnEnable() { lastPos = transform.position; initialized = false; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || hips == null) return;
            if (!initialized) { headRot = head.rotation; initialized = true; }

            Vector3 flat = (transform.position - lastPos) / dt; flat.y = 0f;
            if (freezeWalk) flat = Vector3.zero;
            lastPos = transform.position;
            speed = Mathf.Lerp(speed, Mathf.Min(flat.magnitude, 4f), 1f - Mathf.Exp(-12f * dt));
            float walk = Mathf.Clamp01(speed / 1.0f);
            phase += speed * dt * 4.6f;
            breath += dt;

            // ---- tronco ----
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.018f * walk;
            hips.localPosition = new Vector3(0f, hipsHeight + bob, 0f);
            hips.localRotation = Quaternion.identity;
            float breathing = Mathf.Sin(breath * 1.6f) * 0.8f;
            waist.localRotation = Quaternion.Euler(bend + breathing + walk * 3f, twist, 0f);

            // ---- cabeça ----
            Quaternion baseRot = waist.rotation;
            Quaternion want = baseRot;
            if (hasLook)
            {
                Vector3 d = lookPoint - head.position;
                if (d.sqrMagnitude > 0.0001f)
                {
                    Quaternion look = Quaternion.LookRotation(d.normalized, Vector3.up);
                    want = Quaternion.RotateTowards(Quaternion.LookRotation(transform.forward, Vector3.up), look, 75f);
                }
            }
            want = want * Quaternion.Euler(-headPitch, 0f, headRoll);
            headRot = Quaternion.Slerp(headRot, want, 1f - Mathf.Exp(-7f * dt));
            head.rotation = headRot;

            // ---- pernas ----
            Leg(thighL, shinL, footL, -1f, phase, tapLeft, walk);
            Leg(thighR, shinR, footR, 1f, phase + Mathf.PI, tapRight, walk);

            // ---- braços ----
            SolveArm(0, upperArmL, foreArmL, handL, fingersL, thumbL, dt);
            SolveArm(1, upperArmR, foreArmR, handR, fingersR, thumbR, dt);
        }

        void Leg(Transform thigh, Transform shin, Transform foot, float side, float ph, float tap, float walk)
        {
            Vector3 right = transform.right;
            Vector3 hip = hips.position + right * side * hipHalf;
            float sw = Mathf.Sin(ph) * 26f * walk;                       // + = perna à frente
            float knee = Mathf.Max(0f, Mathf.Cos(ph)) * 42f * walk + tap;
            Vector3 d1 = Quaternion.AngleAxis(-sw + tap * 0.4f, right) * Vector3.down;
            Vector3 kneeP = hip + d1 * thighLen;
            Vector3 d2 = Quaternion.AngleAxis(-sw + tap * 0.4f + knee, right) * Vector3.down;
            Vector3 ankle = kneeP + d2 * shinLen;
            if (seated) SeatedLeg(side, hip, out kneeP, out ankle);
            Place(thigh, hip, kneeP, transform.forward);
            Place(shin, kneeP, ankle, transform.forward);
            foot.position = ankle;
            foot.rotation = transform.rotation * Quaternion.Euler(-tap * 0.8f - Mathf.Max(0f, -Mathf.Sin(ph)) * 15f * walk, 0f, 0f);
            if (seated) foot.rotation = transform.rotation * Quaternion.Euler((crossLegs && side < 0f) ? 38f : 0f, 0f, 0f);
        }

        void SeatedLeg(float side, Vector3 hip, out Vector3 knee, out Vector3 ankle)
        {
            Vector3 f = transform.forward, r = transform.right;
            bool over = crossLegs && side < 0f;
            Vector3 dt, ds;
            if (over)
            {
                dt = (f * 0.82f + r * 0.55f + Vector3.up * 0.12f).normalized;
                ds = (Vector3.down * 0.62f + f * 0.30f + r * 0.40f).normalized;
            }
            else
            {
                dt = (f * 0.98f + Vector3.down * 0.10f).normalized;
                ds = (Vector3.down * 0.97f - f * (crossLegs ? 0.05f : 0.2f)).normalized;
            }
            knee = hip + dt * thighLen;
            ankle = knee + ds * shinLen;
            if (over) ankle += f * Mathf.Sin(Time.time * 1.4f) * 0.035f;
        }

        void SolveArm(int side, Transform upper, Transform fore, Transform hand, Transform[] fingers, Transform thumb, float dt)
        {
            var a = arms[side];
            float sgn = side == 0 ? -1f : 1f;
            a.blend = Mathf.MoveTowards(a.blend, a.active ? 1f : 0f, dt * 4.5f);

            Vector3 S = ShoulderPos(side);
            Vector3 rest = S + transform.right * sgn * 0.05f - Vector3.up * (upperLen + foreLen) * 0.9f + transform.forward * 0.04f;
            // balanço dos braços ao andar
            float walk = Mathf.Clamp01(speed / 1.0f);
            float swing = Mathf.Sin(phase + (side == 0 ? Mathf.PI : 0f)) * 0.16f * walk;
            rest += transform.forward * swing + transform.right * sgn * Mathf.Sin(breath * 1.3f + side) * 0.008f;

            Vector3 T = a.active || a.blend > 0.001f ? Vector3.Lerp(rest, a.pos, Mathf.SmoothStep(0f, 1f, a.blend)) : rest;
            Vector3 pole = a.active ? a.pole : (transform.right * sgn * 0.4f - transform.forward * 0.5f - Vector3.up * 0.4f);
            if (pole.sqrMagnitude < 0.0001f) pole = transform.right * sgn - Vector3.up * 0.3f;

            Vector3 toT = T - S;
            float dist = Mathf.Clamp(toT.magnitude, 0.08f, (upperLen + foreLen) * 0.999f);
            Vector3 dir = toT.sqrMagnitude > 0.00001f ? toT.normalized : -Vector3.up;
            float cosA = Mathf.Clamp((upperLen * upperLen + dist * dist - foreLen * foreLen) / (2f * upperLen * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 perp = Vector3.ProjectOnPlane(pole, dir);
            if (perp.sqrMagnitude < 0.0001f) perp = Vector3.ProjectOnPlane(Vector3.up, dir);
            perp.Normalize();
            Vector3 E = S + dir * (upperLen * cosA) + perp * (upperLen * sinA);
            Vector3 H = S + dir * dist;
            if ((T - S).magnitude > dist) H = S + dir * dist; // alvo fora do alcance: mão para no limite

            Place(upper, S, E, perp);
            Place(fore, E, H, perp);
            a.solvedHand = H;

            Vector3 fdir = (H - E).normalized;
            Vector3 up = a.active ? a.handUp : Vector3.Cross(fdir, transform.right * sgn);
            up = Vector3.ProjectOnPlane(up, fdir);
            if (up.sqrMagnitude < 0.0001f) up = Vector3.up;
            hand.position = H;
            hand.rotation = Quaternion.LookRotation(fdir, up.normalized);

            float curl = a.active ? a.curl : 0.3f + Mathf.Sin(breath * 0.7f + side) * 0.03f;
            if (fingers != null)
                for (int i = 0; i < fingers.Length; i++)
                    if (fingers[i] != null) fingers[i].localRotation = Quaternion.Euler(curl * (70f + i * 6f), (i - 1.5f) * (1f - curl) * 4f, 0f);
            if (thumb != null)
            {
                float lift = a.active ? a.thumb : 0.1f;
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
