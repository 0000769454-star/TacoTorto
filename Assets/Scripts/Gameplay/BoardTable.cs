using System;
using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// O quadro negro como mesa de sinuca: dimensões da área de jogo, bolinhas, tênis-caçapas,
    /// posições de início e utilidades de geometria usadas pela partida e pela IA.
    /// Camadas: bolinhas = 9, mesa = 11, personagens = 10, mobília = 8.
    /// </summary>
    public class BoardTable : MonoBehaviour
    {
        public const int LayerFurniture = 8, LayerBall = 9, LayerActor = 10, LayerTable = 11;

        public static BoardTable Instance { get; private set; }

        public float halfX = 1.76f;
        public float halfZ = 0.88f;
        public float surfaceY = 0.92f;
        public float frameWidth = 0.16f;

        public PaperBall cueBall;
        public PaperBall[] gameBalls;
        public ShoePocket[] pockets;
        /// <summary>Material da superfície do quadro (cor muda com o tema escolhido no menu).</summary>
        public Renderer boardSurface;

        public static event Action<PaperBall> BallLost;

        static readonly Vector2[] Rack =
        {
            new Vector2(0.48f, 0f), new Vector2(0.585f, 0.0585f), new Vector2(0.585f, -0.0585f)
        };

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public Vector3 BallPos(float x, float z) => new Vector3(x, surfaceY + PaperBall.Radius + 0.002f, z);
        public Vector3 FootSpot => BallPos(-0.88f, 0f);
        public Vector3 Center => new Vector3(0f, surfaceY, 0f);

        public IEnumerable<PaperBall> ActiveBalls()
        {
            if (cueBall != null && !cueBall.Pocketed) yield return cueBall;
            if (gameBalls != null)
                foreach (var b in gameBalls) if (b != null && !b.Pocketed) yield return b;
        }

        public int RemainingGameBalls()
        {
            int n = 0;
            foreach (var b in gameBalls) if (!b.Pocketed) n++;
            return n;
        }

        public bool AnyMoving()
        {
            foreach (var b in ActiveBalls()) if (b.IsMoving) return true;
            return false;
        }

        public void RackBalls()
        {
            cueBall.Respawn(FootSpot);
            for (int i = 0; i < gameBalls.Length; i++)
                gameBalls[i].Respawn(BallPos(Rack[i].x, Rack[i].y));
        }

        /// <summary>Procura um ponto livre na mesa o mais perto possível de 'preferred'.</summary>
        public Vector3 FindFreeSpot(Vector3 preferred)
        {
            for (int ring = 0; ring < 14; ring++)
            {
                int steps = ring == 0 ? 1 : 8 * ring;
                for (int i = 0; i < steps; i++)
                {
                    float a = i * Mathf.PI * 2f / steps;
                    Vector3 p = preferred + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (ring * 0.07f);
                    p.x = Mathf.Clamp(p.x, -halfX + 0.1f, halfX - 0.1f);
                    p.z = Mathf.Clamp(p.z, -halfZ + 0.1f, halfZ - 0.1f);
                    p.y = preferred.y;
                    if (IsFree(p)) return p;
                }
            }
            return preferred;
        }

        bool IsFree(Vector3 p)
        {
            foreach (var b in ActiveBalls())
            {
                Vector3 d = b.transform.position - p; d.y = 0;
                if (d.magnitude < PaperBall.Radius * 2.3f) return false;
            }
            foreach (var s in pockets)
            {
                Vector3 d = s.mouth.position - p; d.y = 0;
                if (d.magnitude < 0.2f) return false;
            }
            return true;
        }

        /// <summary>Ponto de pé atrás da bolinha, fora da moldura da mesa.</summary>
        public Vector3 StandSpot(Vector3 ball, Vector3 dir, float margin = 0.42f)
        {
            dir.y = 0; dir.Normalize();
            float ex = halfX + frameWidth + margin, ez = halfZ + frameWidth + margin;
            for (float t = 0.3f; t < 5f; t += 0.02f)
            {
                Vector3 p = ball - dir * t;
                if (Mathf.Abs(p.x) > ex || Mathf.Abs(p.z) > ez)
                {
                    p.x = Mathf.Clamp(p.x, -4.5f, 4.5f);
                    p.z = Mathf.Clamp(p.z, -3.5f, 3.5f);
                    p.y = 0f;
                    return p;
                }
            }
            return new Vector3(ball.x - dir.x * 2f, 0, ball.z - dir.z * 2f);
        }

        public bool InsideRect(Vector3 p, float margin)
        {
            return Mathf.Abs(p.x) < halfX + frameWidth + margin && Mathf.Abs(p.z) < halfZ + frameWidth + margin;
        }

        void FixedUpdate()
        {
            foreach (var b in ActiveBalls())
            {
                Vector3 p = b.transform.position;
                if (p.y < surfaceY - 0.25f || Mathf.Abs(p.x) > halfX + 0.7f || Mathf.Abs(p.z) > halfZ + 0.7f)
                {
                    b.MarkLost();
                    BallLost?.Invoke(b);
                }
            }
        }
    }
}
