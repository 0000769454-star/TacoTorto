using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>Aluno sentado assistindo: respira, acompanha a bolinha branca com o olhar e comemora quando uma bolinha cai.</summary>
    public class StudentIdle : MonoBehaviour
    {
        public Transform body, head, armL, armR;
        public float phase;

        Quaternion body0, head0, armL0, armR0;
        float cheerUntil;

        void Awake()
        {
            body0 = body.localRotation; head0 = head.localRotation;
            armL0 = armL.localRotation; armR0 = armR.localRotation;
        }

        void OnEnable() { ShoePocket.BallCaptured += OnCaptured; }
        void OnDisable() { ShoePocket.BallCaptured -= OnCaptured; }

        void OnCaptured(PaperBall b, ShoePocket p) { cheerUntil = Time.time + 1.2f + Mathf.Repeat(phase, 1f) * 0.5f; }

        void Update()
        {
            float t = Time.time + phase;
            float cheer = Time.time < cheerUntil ? 1f : 0f;
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);

            body.localRotation = body0 * Quaternion.Euler(Mathf.Sin(t * 1.6f) * 1.5f, Mathf.Sin(t * 0.45f) * 3f, 0f);

            var board = BoardTable.Instance;
            Vector3 look = board != null && board.cueBall != null ? board.cueBall.transform.position : Vector3.up;
            Vector3 local = body.InverseTransformPoint(look) - head.localPosition;
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -75f, 75f);
            float nod = Mathf.Sin(t * 0.9f) * 3f;
            head.localRotation = Quaternion.Slerp(head.localRotation, head0 * Quaternion.Euler(6f + nod - 14f * cheer, yaw, Mathf.Sin(t * 0.7f) * 4f), k * 0.6f);

            float wave = Mathf.Sin(t * 13f) * 15f;
            armL.localRotation = Quaternion.Slerp(armL.localRotation, cheer > 0f ? Quaternion.Euler(-165f + wave, 0f, -14f) : armL0, k);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, cheer > 0f ? Quaternion.Euler(-165f - wave, 0f, 14f) : armR0, k);
        }
    }
}
