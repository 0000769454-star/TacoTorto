using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Medidas da mesa (em metros, mesa centrada na origem). Fonte única de verdade para
    /// física, mira, câmeras e regras. Valores medidos na mesa do salão.
    /// </summary>
    public static class TableLayout
    {
        public const float FeltY = 0.80f;          // topo do feltro
        public const float BallRadius = 0.0285f;   // raio real: esfera de 0,5 x escala 0,057
        public const float BallY = FeltY + BallRadius;

        public const float HalfX = 1.27f;          // face visível da borracha (eixo longo)
        public const float HalfZ = 0.635f;         // face visível da borracha (eixo curto)
        public const float CushionThickness = 0.14f;

        // Espaço livre deixado nas tabelas para as bocas das caçapas
        public const float CornerGap = 0.09f;      // vão no eixo X (bocas de canto)
        public const float CornerGapZ = 0.06f;     // vão no eixo Z (bocas de canto)
        public const float SideHalfGap = 0.085f;

        public static readonly Vector3 CueSpot = new Vector3(-0.65f, BallY, 0f);
        public static readonly Vector3 ColoredSpotA = new Vector3(0.55f, BallY, 0.22f);
        public static readonly Vector3 ColoredSpotB = new Vector3(0.55f, BallY, -0.22f);
        public static readonly Vector3 ColoredSpotC = new Vector3(0.95f, BallY, 0f);
        public static readonly Vector3[] ColoredSpots = { ColoredSpotA, ColoredSpotB, ColoredSpotC };

        public static readonly Vector3[] PocketPositions =
        {
            new Vector3(-1.335f, FeltY, -0.70f),
            new Vector3(-1.335f, FeltY,  0.70f),
            new Vector3( 1.335f, FeltY, -0.70f),
            new Vector3( 1.335f, FeltY,  0.70f),
            new Vector3( 0f,     FeltY, -0.765f),
            new Vector3( 0f,     FeltY,  0.765f),
        };

        public static bool IsOutOfBounds(Vector3 p)
        {
            return p.y < FeltY - 0.25f || Mathf.Abs(p.x) > HalfX + 0.35f || Mathf.Abs(p.z) > HalfZ + 0.35f;
        }

        /// <summary>Mantém um ponto (centro de bola) dentro da área jogável.</summary>
        public static Vector3 ClampInside(Vector3 p)
        {
            float mx = HalfX - BallRadius, mz = HalfZ - BallRadius;
            var q = PocketCapture.KeepOnFelt(new Vector2(Mathf.Clamp(p.x, -mx, mx), Mathf.Clamp(p.z, -mz, mz)), BallRadius * 1.2f);
            return new Vector3(q.x, BallY, q.y);
        }
    }
}
