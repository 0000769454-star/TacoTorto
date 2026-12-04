using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Aluno sentado assistindo: respira, acompanha a bolinha branca com o olhar,
    /// pula de alegria com os braços pro alto quando uma bolinha cai (cada um com um pequeno atraso, em onda)
    /// e leva as mãos ao rosto, assustado, quando a branca cai.
    /// </summary>
    public class StudentIdle : MonoBehaviour
    {
        public Transform body, head, armL, armR;
        public float phase;

        Quaternion body0, head0, armL0, armR0;
        Vector3 pos0;
        float cheerStart = -10f, cheerUntil, gaspStart = -10f, gaspUntil;

        void Awake()
        {
            body0 = body.localRotation; head0 = head.localRotation;
            armL0 = armL.localRotation; armR0 = armR.localRotation;
            pos0 = transform.localPosition;
        }

        void OnEnable() { ShoePocket.BallCaptured += OnCaptured; }
        void OnDisable() { ShoePocket.BallCaptured -= OnCaptured; transform.localPosition = pos0; }

        void OnCaptured(PaperBall b, ShoePocket p)
        {
            float delay = Mathf.Repeat(phase, 1f) * 0.3f;
            bool cue = BoardTable.Instance != null && b == BoardTable.Instance.cueBall;
            if (cue) { gaspStart = Time.time + delay; gaspUntil = gaspStart + 1.2f; return; }
            cheerStart = Time.time + delay;
            cheerUntil = cheerStart + 1.8f;
        }

        void Update()
        {
            float now = Time.time;
            float t = now + phase;
            bool cheer = now >= cheerStart && now < cheerUntil;
            bool gasp = now >= gaspStart && now < gaspUntil;
            float k = 1f - Mathf.Exp(-8f * Time.deltaTime);

            // pulinho de comemoração na cadeira (some aos poucos)
            float ct = now - cheerStart;
            float hop = cheer ? Mathf.Abs(Mathf.Sin(ct * 9f)) * 0.07f * Mathf.Clamp01((cheerUntil - now) / 0.8f) : 0f;
            transform.localPosition = pos0 + Vector3.up * hop;

            float lean = cheer ? -6f : (gasp ? -9f : 0f);
            body.localRotation = body0 * Quaternion.Euler(Mathf.Sin(t * 1.6f) * 1.5f + lean, Mathf.Sin(t * 0.45f) * 3f, 0f);

            var board = BoardTable.Instance;
            Vector3 look = board != null && board.cueBall != null ? board.cueBall.transform.position : Vector3.up;
            Vector3 local = body.InverseTransformPoint(look) - head.localPosition;
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -75f, 75f);
            float nod = Mathf.Sin(t * 0.9f) * 3f;
            float tilt = cheer ? -14f : (gasp ? -10f : 0f);
            head.localRotation = Quaternion.Slerp(head.localRotation, head0 * Quaternion.Euler(6f + nod + tilt, yaw, Mathf.Sin(t * 0.7f) * 4f), k * 0.6f);

            float wave = Mathf.Sin(t * 13f) * 15f;
            Quaternion tL = armL0, tR = armR0;
            if (cheer) { tL = Quaternion.Euler(-165f + wave, 0f, -14f); tR = Quaternion.Euler(-165f - wave, 0f, 14f); }
            else if (gasp) { tL = Quaternion.Euler(-115f, 0f, -22f); tR = Quaternion.Euler(-115f, 0f, 22f); }
            armL.localRotation = Quaternion.Slerp(armL.localRotation, tL, k);
            armR.localRotation = Quaternion.Slerp(armR.localRotation, tR, k);
        }
    }
}
