using System.Collections.Generic;
using UnityEngine;
using TacoTorto.Core;

namespace TacoTorto.Menu
{
    /// <summary>
    /// Mini simulação 2D para as bolas decorativas do menu: de vez em quando uma bola
    /// recebe um empurrãozinho, rola, bate nas tabelas e nas outras bolas e para.
    /// Sem Rigidbody: custo mínimo e comportamento totalmente previsível.
    /// </summary>
    public class MenuBallSimulation : MonoBehaviour
    {
        [SerializeField] Transform[] balls;
        [SerializeField] float ballRadius = 0.0286f;
        [SerializeField] Vector2 halfExtents = new Vector2(1.27f, 0.635f);
        [SerializeField] Vector2 nudgeInterval = new Vector2(12f, 24f);
        [SerializeField] Vector2 nudgeSpeed = new Vector2(0.35f, 0.85f);
        [SerializeField] float rollingDrag = 0.45f;
        [SerializeField] float cushionRestitution = 0.82f;

        Vector2[] velocity;
        float timer;
        float nextNudge;
        bool wasMoving;

        void Awake()
        {
            velocity = new Vector2[balls.Length];
            nextNudge = Random.Range(4f, 7f); // primeira peripécia logo no começo
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            timer += dt;
            if (timer >= nextNudge)
            {
                timer = 0f;
                nextNudge = Random.Range(nudgeInterval.x, nudgeInterval.y);
                Nudge();
            }

            bool moving = false;
            for (int i = 0; i < balls.Length; i++)
            {
                if (velocity[i].sqrMagnitude < 0.0004f) { velocity[i] = Vector2.zero; continue; }
                moving = true;

                Vector2 v = velocity[i];
                Vector3 lp = balls[i].localPosition;
                lp.x += v.x * dt;
                lp.z += v.y * dt;

                float lx = halfExtents.x - ballRadius, lz = halfExtents.y - ballRadius;
                if (lp.x > lx) { lp.x = lx; v.x = -v.x * cushionRestitution; AudioManager.BallClick(0.35f); }
                else if (lp.x < -lx) { lp.x = -lx; v.x = -v.x * cushionRestitution; AudioManager.BallClick(0.35f); }
                if (lp.z > lz) { lp.z = lz; v.y = -v.y * cushionRestitution; AudioManager.BallClick(0.35f); }
                else if (lp.z < -lz) { lp.z = -lz; v.y = -v.y * cushionRestitution; AudioManager.BallClick(0.35f); }

                balls[i].localPosition = lp;

                // rolamento visual: gira em torno do eixo perpendicular ao movimento
                Vector3 worldMove = balls[i].parent.TransformDirection(new Vector3(v.x, 0f, v.y));
                float speed = worldMove.magnitude;
                if (speed > 0.0001f)
                {
                    Vector3 axis = Vector3.Cross(Vector3.up, worldMove).normalized;
                    balls[i].Rotate(axis, speed * dt / ballRadius * Mathf.Rad2Deg, Space.World);
                }

                v *= Mathf.Max(0f, 1f - rollingDrag * dt);
                velocity[i] = v;
            }

            if (moving) Collide();
            wasMoving = moving;
        }

        void Collide()
        {
            float minDist = ballRadius * 2f;
            for (int i = 0; i < balls.Length; i++)
            {
                for (int j = i + 1; j < balls.Length; j++)
                {
                    if (velocity[i] == Vector2.zero && velocity[j] == Vector2.zero) continue;
                    Vector3 pi = balls[i].localPosition, pj = balls[j].localPosition;
                    Vector2 d = new Vector2(pj.x - pi.x, pj.z - pi.z);
                    float dist = d.magnitude;
                    if (dist >= minDist || dist < 0.0001f) continue;

                    Vector2 n = d / dist;
                    float overlap = (minDist - dist) * 0.5f;
                    balls[i].localPosition = new Vector3(pi.x - n.x * overlap, pi.y, pi.z - n.y * overlap);
                    balls[j].localPosition = new Vector3(pj.x + n.x * overlap, pj.y, pj.z + n.y * overlap);

                    float vi = Vector2.Dot(velocity[i], n), vj = Vector2.Dot(velocity[j], n);
                    if (vi - vj <= 0f) continue; // já se afastando
                    float exchange = (vi - vj) * 0.96f;
                    velocity[i] -= n * exchange;
                    velocity[j] += n * exchange;
                    AudioManager.BallClick(Mathf.Clamp01(exchange * 0.6f));
                }
            }
        }

        public void Nudge()
        {
            if (balls.Length == 0) return;
            int i = Random.Range(0, balls.Length);
            float a = Random.value * Mathf.PI * 2f;
            velocity[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(nudgeSpeed.x, nudgeSpeed.y);
        }
    }
}
