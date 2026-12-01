using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Pose detalhada dos dedos de uma mão (usada pelas mãos em primeira pessoa: ponte aberta e pegada do taco).
    /// Grupos: 0 = polegar, 1 = indicador, 2 = médio, 3 = anelar, 4 = mínimo.
    /// </summary>
    [System.Serializable]
    public class FingerPose
    {
        /// <summary>Flexão de cada grupo (0 = estendido, 1 = flexão completa).</summary>
        public float[] curl = new float[5];
        /// <summary>Abertura lateral (graus) da base de cada dedo; + afasta em direção ao dedo mínimo.</summary>
        public float[] spread = new float[5];
        /// <summary>Polegar: afasta no plano da palma (graus).</summary>
        public float thumbAbduct;
        /// <summary>Polegar: levanta para fora da palma, em direção às costas da mão (graus).</summary>
        public float thumbLift;

        public FingerPose() { }

        public FingerPose(float thumb, float index, float middle, float ring, float little)
        {
            curl[0] = thumb; curl[1] = index; curl[2] = middle; curl[3] = ring; curl[4] = little;
        }

        public FingerPose WithSpread(float index, float middle, float ring, float little)
        {
            spread[1] = index; spread[2] = middle; spread[3] = ring; spread[4] = little;
            return this;
        }

        public FingerPose WithThumb(float abduct, float lift)
        {
            thumbAbduct = abduct; thumbLift = lift;
            return this;
        }

        public FingerPose Clone()
        {
            var p = new FingerPose();
            System.Array.Copy(curl, p.curl, 5);
            System.Array.Copy(spread, p.spread, 5);
            p.thumbAbduct = thumbAbduct; p.thumbLift = thumbLift;
            return p;
        }

        /// <summary>Copia 'to' para dentro de 'this' (sem alocar).</summary>
        public void CopyFrom(FingerPose o)
        {
            System.Array.Copy(o.curl, curl, 5);
            System.Array.Copy(o.spread, spread, 5);
            thumbAbduct = o.thumbAbduct; thumbLift = o.thumbLift;
        }

        // ---- poses prontas ----

        /// <summary>Ponte aberta: mão espalmada no feltro, dedos levemente abertos, polegar levantado formando o "V" do taco.</summary>
        public static FingerPose OpenBridge()
        {
            return new FingerPose(0.10f, 0.22f, 0.10f, 0.12f, 0.16f)
                .WithSpread(-6f, -1f, 5f, 12f)
                .WithThumb(10f, 55f);
        }

        /// <summary>Pegada solta da mão de trás: dedos envolvem o taco, polegar por cima.</summary>
        public static FingerPose CueGrip()
        {
            return new FingerPose(0.55f, 0.70f, 0.82f, 0.86f, 0.90f)
                .WithSpread(0f, 0f, 0f, 0f)
                .WithThumb(0f, 0f);
        }
    }
}
