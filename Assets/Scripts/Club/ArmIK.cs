using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Club
{
    /// <summary>
    /// Cinemática inversa de dois ossos para um braço do esqueleto Rocketbox (Bip01): leva o punho até o alvo,
    /// orienta a mão (dedos e palma) e fecha os dedos. Aplicada depois da animação, com peso de 0 a 1.
    /// </summary>
    public class ArmIK
    {
        readonly Transform upper, fore, hand;
        readonly List<Transform> fingers = new List<Transform>();
        readonly Vector3 localFingers, localPalm;
        readonly float side;

        public Vector3 target, fingersDir = Vector3.forward, palmDir = Vector3.down;
        public float weight, curl;
        /// <summary>Distância entre a palma e o centro do objeto segurado (cresce com o raio dele).</summary>
        public float palmOffset = 0.028f;

        public Vector3 CurrentFingers => hand.TransformDirection(localFingers);
        public Vector3 CurrentPalm => hand.TransformDirection(localPalm);

        public Transform Hand => hand;
        /// <summary>Ponto onde um objeto segurado fica (no vão entre os dedos e o polegar).</summary>
        public Vector3 Grip => hand.position + hand.TransformDirection(localFingers) * 0.075f + hand.TransformDirection(localPalm) * palmOffset;

        public static Transform Deep(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var r = Deep(c, n); if (r != null) return r; }
            return null;
        }

        public ArmIK(Transform root, bool left)
        {
            string s = left ? "L" : "R";
            side = left ? -1f : 1f;
            upper = Deep(root, "Bip01 " + s + " UpperArm"); fore = Deep(root, "Bip01 " + s + " Forearm"); hand = Deep(root, "Bip01 " + s + " Hand");
            if (hand == null) return;
            foreach (var f in new[] { "1", "2", "3", "4" })
                foreach (var seg in new[] { "", "1", "2" })
                {
                    var b = Deep(hand, "Bip01 " + s + " Finger" + f + seg);
                    if (b != null) fingers.Add(b);
                }
            var mid = Deep(hand, "Bip01 " + s + " Finger2"); var index = Deep(hand, "Bip01 " + s + " Finger1"); var pinky = Deep(hand, "Bip01 " + s + " Finger4");
            Vector3 fd = mid != null ? (mid.position - hand.position).normalized : hand.right;
            Vector3 across = index != null && pinky != null ? (index.position - pinky.position).normalized : hand.forward;
            Vector3 palm = Vector3.Cross(fd, across).normalized * (left ? -1f : 1f);
            localFingers = hand.InverseTransformDirection(fd); localPalm = hand.InverseTransformDirection(palm);
        }

        public bool Valid => upper != null && fore != null && hand != null;

        public void Apply(Transform body)
        {
            if (!Valid || weight <= 0.001f) return;
            Vector3 a = upper.position, b = fore.position, c = hand.position;
            float l1 = Vector3.Distance(a, b), l2 = Vector3.Distance(b, c);
            // o alvo é o ponto de pega; o punho fica atrás dele
            Vector3 fd = fingersDir.normalized, pd = Vector3.ProjectOnPlane(palmDir, fd).normalized;
            Vector3 wrist = target - fd * 0.075f - pd * palmOffset;
            Vector3 goal = Vector3.Lerp(c, wrist, weight);
            Vector3 at = goal - a;
            float d = Mathf.Clamp(at.magnitude, Mathf.Abs(l1 - l2) + 0.02f, l1 + l2 - 0.005f);
            at.Normalize();
            // cotovelo para fora e para baixo
            Vector3 pole = body.right * side * 0.8f + Vector3.down * 0.7f - body.forward * 0.25f;
            Vector3 bend = Vector3.ProjectOnPlane(pole, at).normalized;
            float cos = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f);
            Vector3 elbow = a + at * (cos * l1) + bend * (Mathf.Sqrt(1f - cos * cos) * l1);
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, a + at * d - fore.position) * fore.rotation;

            Quaternion want = Quaternion.LookRotation(fd, pd) * Quaternion.Inverse(Quaternion.LookRotation(localFingers, localPalm));
            hand.rotation = Quaternion.Slerp(hand.rotation, want, weight);

            if (curl <= 0.001f) return;
            Vector3 hf = hand.TransformDirection(localFingers), hp = hand.TransformDirection(localPalm);
            Vector3 axis = Vector3.Cross(hf, hp).normalized;
            foreach (var f in fingers) f.rotation = Quaternion.AngleAxis(34f * curl * weight, axis) * f.rotation;
        }
    }
}
