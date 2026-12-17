using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TacoTorto.Core
{
    public enum MatchType { Quick, VsComputer, LocalTwoPlayers }

    /// <summary>
    /// Ponto único de entrada do fluxo "menu -> partida".
    /// Ainda não existe cena de jogo: quando existir uma cena chamada GameSceneName
    /// nos Build Settings, o menu passa a carregá-la automaticamente.
    /// </summary>
    public static class MatchLauncher
    {
        public const string GameSceneName = "Game";

        public static MatchType PendingMatch { get; private set; }
        public static GameModeDefinition PendingMode { get; private set; }

        /// <summary>Disparado quando o jogador pede uma partida, antes de carregar a cena.</summary>
        public static event Action<MatchType, GameModeDefinition> MatchRequested;

        public static bool GameSceneAvailable => Application.CanStreamedLevelBeLoaded(GameSceneName);

        /// <returns>true se a cena foi carregada; false se o gameplay ainda não existe.</returns>
        public static bool Launch(MatchType type, GameModeDefinition mode = null)
        {
            PendingMatch = type;
            PendingMode = mode;
            MatchRequested?.Invoke(type, mode);

            // Prioridade: cena da modalidade -> cenário escolhido no menu -> cena padrão.
            string scene = mode != null && !string.IsNullOrEmpty(mode.sceneName) ? mode.sceneName
                         : !string.IsNullOrEmpty(MatchSetup.ScenarioScene) ? MatchSetup.ScenarioScene
                         : GameSceneName;
            if (!Application.CanStreamedLevelBeLoaded(scene)) return false;

            SceneManager.LoadScene(scene);
            return true;
        }
    }
}
