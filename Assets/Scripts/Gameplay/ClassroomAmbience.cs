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
            float k = Mathf.Clamp01(intensity01);
            if (GameAudio.Instance != null) GameAudio.Play(Sfx.BallHit, position, Mathf.Lerp(0.25f, 1f, k), 0.08f);
            else AudioManager.BallClick(Mathf.Lerp(0.15f, 0.6f, k));
        }

        /// <summary>Bolinha engolida por um tênis.</summary>
public static void ShoeThump(Vector3 position)
        {
            if (GameAudio.Instance != null) GameAudio.Play(Sfx.Pocket, position, 1f, 0.05f);
            else AudioManager.BallClick(0.7f);
        }

        /// <summary>Ponta do lápis tocando a bolinha branca.</summary>
public static void PencilTap(Vector3 position, float power01)
        {
            float k = Mathf.Clamp01(power01);
            if (GameAudio.Instance != null) GameAudio.Play(Sfx.CueHit, position, Mathf.Lerp(0.55f, 1f, k), 0.04f);
            else AudioManager.BallClick(Mathf.Lerp(0.3f, 0.9f, k));
        }

        /// <summary>Lápis levantado da mesa do professor.</summary>
        public static void PencilPickup(Vector3 position)
        {
            if (GameAudio.Instance != null) GameAudio.Play(Sfx.PencilPickup, position, 0.9f, 0.04f);
            else AudioManager.BallClick(0.5f);
        }

        /// <summary>Passo de um jogador; o volume cresce com a velocidade.</summary>
        public static void Step(Vector3 position, float speed)
        {
            GameAudio.Play(Sfx.Step, position, Mathf.Lerp(0.4f, 0.8f, Mathf.Clamp01(speed / 5f)), 0.1f);
        }
    }
}
