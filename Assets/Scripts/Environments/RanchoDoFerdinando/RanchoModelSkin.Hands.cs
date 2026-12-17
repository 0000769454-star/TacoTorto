using System.Collections.Generic;
using UnityEngine;

namespace Rancho
{
    /// <summary>Maos do modelo: orientacao do pulso, dedos, agachar e inclinar a cabeca.</summary>
    public partial class RanchoModelSkin
    {
        /// <summary>Formato da mao: graus das 4 juntas dos dedos e das 3 do polegar.</summary>
        public struct HandShape
        {
            public Vector4 fingers; public Vector3 thumb;
            public HandShape(Vector4 f, Vector3 t) { fingers = f; thumb = t; }
            public static HandShape Lerp(HandShape a, HandShape b, float t) =>
                new HandShape(Vector4.Lerp(a.fingers, b.fingers, t), Vector3.Lerp(a.thumb, b.thumb, t));
        }

        static readonly HandShape CueGrip = new HandShape(new Vector4(5f, 62f, 72f, 45f), new Vector3(15f, 25f, 25f));
        static readonly HandShape Bridge = new HandShape(new Vector4(0f, 6f, 10f, 8f), new Vector3(-22f, -8f, 0f));

        class Arm
        {
            public Transform ua, la, wr;
            public Quaternion frame;                       // referencial da palma (frente = dedos, cima = palma)
            public readonly List<Transform> bones = new List<Transform>();
            public readonly List<Quaternion> rest = new List<Quaternion>();
            public readonly List<Vector3> axis = new List<Vector3>();
            public readonly List<int> joint = new List<int>();   // 0..3 dedos, 10..12 polegar
        }

        Arm armR, armL;
        Transform bBody, ulL, llL, leL, ulR, llR, leR;
        readonly List<Transform> touched = new List<Transform>();
        readonly List<Vector3> touchedPos = new List<Vector3>();
        readonly List<Quaternion> touchedRot = new List<Quaternion>();

        public bool Ready => ready;
        public Vector3 RightShoulder => armR.ua.position;
        public Vector3 HeadPosition => bHead.position;
        public Vector3 RightWrist => armR.wr.position;

        void SetupHands()
        {
            armR = BuildArm(uaR, laR, wrR, ".R", 1f);
            armL = BuildArm(uaL, laL, wrL, ".L", -1f);
            bBody = Find(model.transform, "Body");
            ulL = Find(model.transform, "UpperLeg.L"); llL = Find(model.transform, "LowerLeg.L"); leL = Find(model.transform, "LowerLeg.L_end");
            ulR = Find(model.transform, "UpperLeg.R"); llR = Find(model.transform, "LowerLeg.R"); leR = Find(model.transform, "LowerLeg.R_end");
            foreach (var t in new[] { bBody, bAbd, bHead, ulL, llL, ulR, llR, uaL, laL, wrL, uaR, laR, wrR }) Remember(t);
        }

        void Remember(Transform t)
        {
            if (t == null) return;
            touched.Add(t); touchedPos.Add(t.localPosition); touchedRot.Add(t.localRotation);
        }

        // Desfaz a pose do frame anterior (a animacao roda em seguida por cima).
        void RestorePose()
        {
            for (int i = 0; i < touched.Count; i++) { touched[i].localPosition = touchedPos[i]; touched[i].localRotation = touchedRot[i]; }
        }

        Arm BuildArm(Transform ua, Transform la, Transform wr, string suffix, float side)
        {
            var a = new Arm { ua = ua, la = la, wr = wr };
            Vector3 fingerDir = -transform.up, palm = -transform.right * side;
            a.frame = Quaternion.Inverse(wr.rotation) * Quaternion.LookRotation(fingerDir, palm);
            foreach (var n in new[] { "Index", "Middle", "Ring", "Pinky", "Thumb" })
            {
                bool thumb = n == "Thumb";
                for (int j = 1; j <= (thumb ? 3 : 4); j++)
                {
                    var b = Find(wr, n + j + suffix);
                    if (b == null) continue;
                    Vector3 d = thumb && b.childCount > 0 ? (b.GetChild(0).position - b.position).normalized : fingerDir;
                    a.bones.Add(b);
                    a.rest.Add(b.localRotation);
                    a.axis.Add(Quaternion.Inverse(b.rotation) * Vector3.Cross(d, palm).normalized);
                    a.joint.Add(thumb ? 9 + j : j - 1);
                }
            }
            return a;
        }

        void Fingers(Arm a, HandShape s, float w)
        {
            for (int i = 0; i < a.bones.Count; i++)
            {
                int j = a.joint[i];
                float deg = j >= 10 ? s.thumb[j - 10] : s.fingers[j];
                Quaternion goal = a.rest[i] * Quaternion.AngleAxis(deg, a.axis[i]);
                a.bones[i].localRotation = Quaternion.Slerp(a.bones[i].localRotation, goal, w);
            }
        }

        /// <summary>
        /// Leva a mao ate grip. frame: forward = direcao dos dedos, up = para onde a palma olha.
        /// along/depth: posicao do ponto de pega em relacao ao pulso (ao longo dos dedos / da palma).
        /// </summary>
        public void PoseHand(bool right, Vector3 grip, Quaternion frame, float along, float depth, Vector3 pole, float w, HandShape shape)
        {
            if (!ready || w <= 0f) return;
            var a = right ? armR : armL;
            Vector3 wrist = grip - frame * new Vector3(0f, depth, along);
            TwoBone(a.ua, a.la, a.wr, wrist, pole, w);

            Quaternion goal = frame * Quaternion.Inverse(a.frame);
            // Metade da torcao vai para o antebraco, para o pulso nao 'enrolar'.
            Vector3 axis = (a.wr.position - a.la.position).normalized;
            Quaternion delta = goal * Quaternion.Inverse(a.wr.rotation);
            float proj = Vector3.Dot(new Vector3(delta.x, delta.y, delta.z), axis);
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(proj, delta.w) * Mathf.Rad2Deg);
            a.la.rotation = Quaternion.AngleAxis(twist * 0.5f * w, axis) * a.la.rotation;
            a.wr.rotation = Quaternion.Slerp(a.wr.rotation, goal, w);
            Fingers(a, shape, w);
        }

        static void TwoBone(Transform ua, Transform la, Transform end, Vector3 target, Vector3 pole, float w)
        {
            Vector3 S = ua.position, E = la.position, W = end.position;
            float l1 = (E - S).magnitude, l2 = (W - E).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            Vector3 to = target - S;
            float dist = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.999f);
            Vector3 d = to.sqrMagnitude > 1e-8f ? to.normalized : Vector3.down;
            float x = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            Vector3 pd = Vector3.ProjectOnPlane(pole, d).normalized;
            Vector3 En = S + d * x + pd * h;
            Quaternion q1 = Quaternion.FromToRotation(E - S, En - S);
            Quaternion q2 = Quaternion.FromToRotation(q1 * (W - E), S + d * dist - En);
            Quaternion uaT = q1 * ua.rotation, laT = q2 * q1 * la.rotation;
            ua.rotation = Quaternion.Slerp(ua.rotation, uaT, w);
            la.rotation = Quaternion.Slerp(la.rotation, laT, w);
        }

        // ---- postura de tacada ----
        void StanceArms(float w)
        {
            var cue = rc.cue;
            if (cue == null || cue.cueRoot == null || cue.Target == null) return;
            Vector3 tip = cue.cueRoot.position, cf = cue.cueRoot.forward;
            // Base de tacada: agacha um pouco e gira o tronco (ombro esquerdo a frente, direito atras).
            Crouch(0.07f * w, 0f);
            bAbd.rotation = Quaternion.AngleAxis(24f * w, Vector3.up) * bAbd.rotation;
            // ombro direito mais alto: o cotovelo fica acima e o antebraco desce ate o taco
            bAbd.rotation = Quaternion.AngleAxis(24f * w, transform.forward) * bAbd.rotation;
            Vector3 fwd = transform.forward, right = transform.right;

            // Mao de tras: dedos para baixo, palma virada para o corpo, abracando o taco.
            Vector3 f = Vector3.ProjectOnPlane(Vector3.down, cf).normalized;
            Vector3 p = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(-right, cf), f).normalized;
            Quaternion grab = Quaternion.LookRotation(f, p);
            // empunhadura atras do ombro, perto do quadril
            float t0 = Vector3.Dot(armR.ua.position - tip, cf) - 0.14f;
            Vector3 gripR = OnCue(armR, tip, cf, t0, -1.42f, -0.35f, grab * new Vector3(0f, 0.03f, 0.10f), null);
            PoseHand(true, gripR, grab, 0.10f, 0.03f, right * 0.35f + Vector3.up - fwd * 0.7f, w, CueGrip);

            // Mao da frente: apoiada no feltro, taco entre o polegar e o indicador.
            Vector3 lf = Vector3.ProjectOnPlane(Quaternion.AngleAxis(25f, Vector3.up) * cue.Dir, Vector3.up).normalized;
            Quaternion rest = Quaternion.LookRotation(lf, Vector3.down);
            Vector3 thumbSide = Vector3.Cross(Vector3.up, lf);
            float topY = rc.felt != null ? rc.felt.position.y + rc.felt.lossyScale.y * 0.5f : rc.handL.position.y - 0.04f;
            float t1 = Vector3.Dot(rc.handL.position - tip, cf);
            Vector3 offset = lf * 0.09f + thumbSide * 0.035f;
            Vector3 gripL = OnCue(armL, tip, cf, t1, -0.9f, -0.08f, offset, topY + 0.035f);
            PoseHand(false, gripL, rest, 0f, 0f, -right + Vector3.down * 0.4f, w, Bridge);
        }

        // Ponto do taco mais proximo do desejado que o braco alcanca; se nenhum, estica o braco ate 25%.
        // Com height definido devolve a posicao do PULSO (mao apoiada); senao devolve o ponto de pega.
        Vector3 OnCue(Arm a, Vector3 tip, Vector3 cf, float want, float min, float max, Vector3 offset, float? height)
        {
            float reach = ((a.la.position - a.ua.position).magnitude + (a.wr.position - a.la.position).magnitude) * 0.98f;
            Vector3 best = Vector3.zero, bestWrist = Vector3.zero;
            float bestScore = float.MaxValue;
            for (float t = min; t <= max; t += 0.02f)
            {
                Vector3 point = tip + cf * t;
                Vector3 wrist = point - offset;
                if (height.HasValue) wrist.y = height.Value;
                float over = Mathf.Max(0f, (wrist - a.ua.position).magnitude - reach * (height.HasValue ? 1.25f : 1f));
                float score = over * (height.HasValue ? 6f : 20f) + Mathf.Abs(t - want);
                if (score < bestScore) { bestScore = score; best = height.HasValue ? wrist : point; bestWrist = wrist; }
            }
            float stretch = Mathf.Clamp((bestWrist - a.ua.position).magnitude / reach, 1f, 1.3f);
            float s = Mathf.Lerp(1f, stretch, Mathf.Clamp01(rc.StanceWeight));
            a.la.localPosition *= s;
            a.wr.localPosition *= s;
            return best;
        }

        // ---- corpo ----
        /// <summary>Abaixa o quadril (mantendo os pes no chao) e inclina o tronco para frente.</summary>
        public void Crouch(float drop, float bendDegrees)
        {
            if (!ready || bBody == null) return;
            bool legs = ulL && llL && leL && ulR && llR && leR;
            Vector3 footL = legs ? leL.position : Vector3.zero, footR = legs ? leR.position : Vector3.zero;
            if (legs)
            {
                bBody.position += Vector3.down * drop;
                TwoBone(ulL, llL, leL, footL, transform.forward, 1f);
                TwoBone(ulR, llR, leR, footR, transform.forward, 1f);
            }
            bAbd.rotation = Quaternion.AngleAxis(bendDegrees, transform.right) * bAbd.rotation;
        }

        /// <summary>Positivo olha para baixo, negativo joga a cabeca para tras.</summary>
        public void TiltHead(float degrees)
        {
            if (ready) bHead.rotation = Quaternion.AngleAxis(degrees, transform.right) * bHead.rotation;
        }
    }
}
