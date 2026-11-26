using UnityEngine;
using TacoTorto.Core;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Efeitos sonoros do cenário de sala de aula (bolinha de papel, tênis, lápis).
    /// Atalhos estáticos seguros: não fazem nada se não houver AudioManager na cena.
    /// PROVISÓRIO: ainda não existem clipes próprios de papel, tênis e lápis; por enquanto
    /// todos usam o clique de bola já existente no AudioManager, com volume diferente.
    /// Quando os clipes forem gerados, basta trocar o corpo destes três métodos.
    /// </summary>
    public static class ClassroomAmbience
    {
        /// <summary>Bolinha de papel batendo em outra bolinha ou na borda do quadro.</summary>
        public static void PaperHit(Vector3 position, float intensity01)
        {
            AudioManager.BallClick(Mathf.Lerp(0.15f, 0.6f, Mathf.Clamp01(intensity01)));
        }

        /// <summary>Bolinha engolida por um tênis.</summary>
        public static void ShoeThump(Vector3 position)
        {
            AudioManager.BallClick(0.7f);
        }

        /// <summary>Ponta do lápis tocando a bolinha branca.</summary>
        public static void PencilTap(Vector3 position, float power01)
        {
            AudioManager.BallClick(Mathf.Lerp(0.3f, 0.9f, Mathf.Clamp01(power01)));
        }
    }
}
