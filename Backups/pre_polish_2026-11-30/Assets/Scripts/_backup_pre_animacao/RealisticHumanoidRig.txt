using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Veste um modelo humano realista (rig Humanoid) com o esqueleto-guia do StylizedHumanoid. O guia continua
    /// resolvendo a pose (andar, tronco, cabeça, IK das mãos no taco/taça/mesa, sentar, cruzar as pernas); este
    /// componente copia essa pose para os ossos do modelo: mãos e pés vão exatamente aos alvos do guia (IK de dois
    /// ossos com os comprimentos do modelo), tronco e cabeça seguem a rotação do guia e os dedos fecham conforme
    /// a pegada. Os scripts de gameplay (PlayerController, ZeController, WomanController, OpponentAI) não mudam.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class RealisticHumanoidRig : MonoBehaviour
    {
        public StylizedHumanoid driver;
        public Animator modelAnimator;
        [Tooltip("Escala o modelo para que as pernas tenham o mesmo comprimento do esqueleto-guia.")]
        public bool autoScale = true;
        [Range(0f, 1f)] public float neckFollow = 0.4f;
        public float handRollL, handRollR;
        public float fingerCurlScale = 1f;
        [Tooltip("Ajuste vertical em pé. NaN = automático (pé do modelo no chão).")]
        public float standLift = float.NaN;
        public float seatedLift = 0f;

        struct AimBone { public Transform t; public Vector3 dir, rf; }

        class Limb
        {
            public AimBone upper, lower, hand;
            public Transform foot;
            public float l1, l2;
            public Quaternion footBindRel = Quaternion.identity;
        }

        class Finger { public Transform t; public Quaternion rest; public Vector3 axis; public float w; }

        Transform root, hips, neck, head;
        Transform[] spine; Quaternion[] spineRest; Quaternion neckRest = Quaternion.identity;
        Quaternion hipsBindRel, neckBindRel, headBindRel;
        Vector3 hipsOffsetLocal; float autoLift;
        readonly Limb[] arms = new Limb[2];
        readonly Limb[] legs = new Limb[2];
        readonly List<Finger>[] fingers = { new List<Finger>(), new List<Finger>() };
        bool ready;

        static Transform Bone(Animator a, HumanBodyBones b) { return a.GetBoneTransform(b); }

        static AimBone Mk(Transform bone, Transform child, Vector3 refWorld)
        {
            var ab = new AimBone { t = bone };
            ab.dir = bone.InverseTransformDirection((child.position - bone.position).normalized);
            ab.rf = bone.InverseTransformDirection(refWorld.normalized);
            return ab;
        }

        // vetor "costas da mão" do modelo, deduzido da geometria dos dedos (mesma convenção do guia)
        static Vector3 BackOfHand(Transform hand, Transform mid, Transform index, Transform little, int side)
        {
            Vector3 f = (mid.position - hand.position).normalized;
            Vector3 t = Vector3.ProjectOnPlane(index.position - little.position, f).normalized;
            Vector3 x = side == 0 ? t : -t;
            return Vector3.Cross(f, x).normalized;
        }

        void Init()
        {
            ready = false;
            if (driver == null) driver = GetComponent<StylizedHumanoid>();
            if (modelAnimator == null) modelAnimator = GetComponentInChildren<Animator>();
            var a = modelAnimator;
            if (driver == null || driver.hips == null || a == null || a.avatar == null || !a.avatar.isHuman)
            {
                Debug.LogWarning("RealisticHumanoidRig: falta o guia ou o Animator Humanoid em " + name, this);
                enabled = false; return;
            }
            root = driver.transform;

            var upL = Bone(a, HumanBodyBones.LeftUpperLeg); var loL = Bone(a, HumanBodyBones.LeftLowerLeg); var ftL = Bone(a, HumanBodyBones.LeftFoot);
            var upR = Bone(a, HumanBodyBones.RightUpperLeg); var loR = Bone(a, HumanBodyBones.RightLowerLeg); var ftR = Bone(a, HumanBodyBones.RightFoot);
            hips = Bone(a, HumanBodyBones.Hips); head = Bone(a, HumanBodyBones.Head); neck = Bone(a, HumanBodyBones.Neck);
            if (upL == null || loL == null || ftL == null || upR == null || loR == null || ftR == null || hips == null || head == null)
            {
                Debug.LogWarning("RealisticHumanoidRig: ossos obrigatórios ausentes em " + name, this);
                enabled = false; return;
            }

            if (autoScale)
            {
                float leg = Vector3.Distance(upL.position, loL.position) + Vector3.Distance(loL.position, ftL.position);
                float want = driver.thighLen + driver.shinLen;
                if (leg > 0.1f) a.transform.localScale = a.transform.localScale * (want / leg);
            }

            Quaternion rootInv = Quaternion.Inverse(root.rotation);
            hipsBindRel = rootInv * hips.rotation;
            headBindRel = rootInv * head.rotation;
            if (neck != null) { neckBindRel = rootInv * neck.rotation; neckRest = neck.localRotation; }

            var sp = new List<Transform>();
            foreach (var hb in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest })
            { var t = Bone(a, hb); if (t != null) sp.Add(t); }
            spine = sp.ToArray();
            spineRest = new Quaternion[spine.Length];
            for (int i = 0; i < spine.Length; i++) spineRest[i] = spine[i].localRotation;

            Vector3 midThigh = (upL.position + upR.position) * 0.5f;
            hipsOffsetLocal = root.InverseTransformVector(hips.position - midThigh);
            autoLift = ((ftL.position + ftR.position) * 0.5f - root.position).y - 0.07f;

            Vector3 back = -root.forward, fwd = root.forward;
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                var leg = new Limb();
                var u = left ? upL : upR; var l = left ? loL : loR; var f = left ? ftL : ftR;
                leg.upper = Mk(u, l, fwd); leg.lower = Mk(l, f, fwd);
                leg.l1 = Vector3.Distance(u.position, l.position); leg.l2 = Vector3.Distance(l.position, f.position);
                leg.foot = f; leg.footBindRel = rootInv * f.rotation;
                legs[s] = leg;

                var au = Bone(a, left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var al = Bone(a, left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var ah = Bone(a, left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                var mid = Bone(a, left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                var idx = Bone(a, left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
                var lit = Bone(a, left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
                if (au == null || al == null || ah == null || mid == null || idx == null || lit == null)
                {
                    Debug.LogWarning("RealisticHumanoidRig: braço/mão incompletos em " + name, this);
                    enabled = false; return;
                }
                var arm = new Limb();
                Vector3 backHand = BackOfHand(ah, mid, idx, lit, s);
                arm.upper = Mk(au, al, back); arm.lower = Mk(al, ah, back); arm.hand = Mk(ah, mid, backHand);
                arm.l1 = Vector3.Distance(au.position, al.position); arm.l2 = Vector3.Distance(al.position, ah.position);
                arms[s] = arm;

                // dedos
                HumanBodyBones baseBone = left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal;
                float[] weights = { 55f, 70f, 40f };
                for (int fi = 0; fi < 4; fi++)
                    for (int j = 0; j < 3; j++)
                    {
                        var bt = Bone(a, (HumanBodyBones)((int)baseBone + 3 * (1 + fi) + j));
                        if (bt == null) continue;
                        Transform other = j < 2 ? Bone(a, (HumanBodyBones)((int)baseBone + 3 * (1 + fi) + j + 1)) : null;
                        Vector3 fd;
                        if (other != null) fd = other.position - bt.position;
                        else
                        {
                            var prev = Bone(a, (HumanBodyBones)((int)baseBone + 3 * (1 + fi) + j - 1));
                            fd = prev != null ? bt.position - prev.position : (mid.position - ah.position);
                        }
                        fd.Normalize();
                        Vector3 axis = Vector3.Cross(backHand, fd).normalized;
                        if (Vector3.Dot(Quaternion.AngleAxis(30f, axis) * fd, backHand) > 0f) axis = -axis;
                        fingers[s].Add(new Finger { t = bt, rest = bt.localRotation, axis = bt.InverseTransformDirection(axis), w = weights[j] });
                    }
            }

            a.enabled = false; // a pose passa a ser inteiramente deste componente
            ready = true;
        }

        void LateUpdate()
        {
            if (!ready) { Init(); if (!ready) return; }
            var d = driver;
            if (d == null || d.hips == null) return;

            float lift = d.seated ? seatedLift : (float.IsNaN(standLift) ? autoLift : standLift);
            Vector3 liftV = Vector3.up * lift;

            // ---- quadril e coluna ----
            hips.position = d.hips.position + root.TransformVector(hipsOffsetLocal) + liftV;
            hips.rotation = root.rotation * hipsBindRel;
            Quaternion dW = d.waist.rotation * Quaternion.Inverse(root.rotation);
            float k = spine.Length > 0 ? 1f / spine.Length : 1f;
            Quaternion part = Quaternion.Slerp(Quaternion.identity, dW, k);
            for (int i = 0; i < spine.Length; i++)
            {
                spine[i].localRotation = spineRest[i];
                spine[i].rotation = part * spine[i].rotation;
            }

            // ---- pescoço e cabeça ----
            Quaternion hw = d.head.rotation;
            if (neck != null)
            {
                neck.localRotation = neckRest;
                neck.rotation = Quaternion.Slerp(neck.rotation, hw * neckBindRel, neckFollow);
            }
            head.rotation = hw * headBindRel;

            // ---- pernas ----
            for (int s = 0; s < 2; s++)
            {
                var leg = legs[s];
                Transform dt = s == 0 ? d.thighL : d.thighR, ds = s == 0 ? d.shinL : d.shinR, df = s == 0 ? d.footL : d.footR;
                Vector3 pole = PoleOf(dt.position, ds.position, df.position, root.forward);
                Solve(leg, df.position + liftV, pole);
                leg.foot.rotation = df.rotation * leg.footBindRel;
            }

            // ---- braços e mãos ----
            for (int s = 0; s < 2; s++)
            {
                var arm = arms[s];
                Transform du = s == 0 ? d.upperArmL : d.upperArmR, dfa = s == 0 ? d.foreArmL : d.foreArmR, dh = s == 0 ? d.handL : d.handR;
                Vector3 fallback = (s == 0 ? -root.right : root.right) * 0.3f - root.forward * 0.5f - Vector3.up * 0.2f;
                Vector3 pole = PoleOf(du.position, dfa.position, dh.position, fallback);
                Solve(arm, dh.position, pole);
                float roll = s == 0 ? handRollL : handRollR;
                Aim(arm.hand, dh.forward, Quaternion.AngleAxis(roll, dh.forward) * dh.up);
                Curl(s);
            }
        }

        static Vector3 PoleOf(Vector3 s, Vector3 e, Vector3 h, Vector3 fallback)
        {
            Vector3 line = h - s;
            Vector3 p = Vector3.zero;
            if (line.sqrMagnitude > 1e-6f) p = Vector3.ProjectOnPlane(e - s, line.normalized);
            if (p.sqrMagnitude < 1e-5f) p = fallback;
            return p.normalized;
        }

        void Solve(Limb L, Vector3 target, Vector3 pole)
        {
            Vector3 S = L.upper.t.position;
            Vector3 to = target - S;
            float dist = to.magnitude;
            Vector3 dir = dist > 1e-5f ? to / dist : Vector3.down;
            dist = Mathf.Clamp(dist, Mathf.Abs(L.l1 - L.l2) + 0.02f, (L.l1 + L.l2) * 0.999f);
            float cosA = Mathf.Clamp((L.l1 * L.l1 + dist * dist - L.l2 * L.l2) / (2f * L.l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 perp = Vector3.ProjectOnPlane(pole, dir);
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.ProjectOnPlane(root.forward, dir);
            perp.Normalize();
            Vector3 E = S + dir * (L.l1 * cosA) + perp * (L.l1 * sinA);
            Vector3 H = S + dir * dist;
            Aim(L.upper, (E - S).normalized, perp);
            Aim(L.lower, (H - L.lower.t.position).normalized, perp);
        }

        static void Aim(AimBone b, Vector3 dir, Vector3 up)
        {
            Transform t = b.t;
            Vector3 cur = t.TransformDirection(b.dir);
            t.rotation = Quaternion.FromToRotation(cur, dir) * t.rotation;
            Vector3 r = Vector3.ProjectOnPlane(t.TransformDirection(b.rf), dir);
            Vector3 u = Vector3.ProjectOnPlane(up, dir);
            if (r.sqrMagnitude > 1e-6f && u.sqrMagnitude > 1e-6f)
                t.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(r, u, dir), dir) * t.rotation;
        }

        void Curl(int s)
        {
            var fx = s == 0 ? driver.fingersL : driver.fingersR;
            float curl = 0.3f;
            if (fx != null && fx.Length > 1 && fx[1] != null)
            {
                float ang = fx[1].localEulerAngles.x;
                if (ang > 180f) ang -= 360f;
                curl = Mathf.Clamp(ang / 76f, -0.2f, 1.3f);
            }
            var list = fingers[s];
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i];
                f.t.localRotation = f.rest * Quaternion.AngleAxis(f.w * curl * fingerCurlScale, f.axis);
            }
        }
    }
}
