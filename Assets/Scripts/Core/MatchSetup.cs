namespace TacoTorto.Core
{
    public enum Difficulty { Easy, Medium, Hard }

    /// <summary>
    /// Configuração da próxima partida, escolhida na tela "Jogar".
    /// Estática para que a futura cena de jogo possa lê-la sem depender do menu.
    /// </summary>
    public static class MatchSetup
    {
        public static GameModeDefinition Mode;
        public static MatchType Opponent = MatchType.VsComputer;
        public static Difficulty Difficulty = Difficulty.Medium;
        public static int BestOf = 1;
        public static int TableTheme;
        /// <summary>Nome da cena do cenário escolhido na tela "Jogar" (vazio = cena padrão "Game").</summary>
        public static string ScenarioScene = "";
        public static string ScenarioName = "";

        public static readonly string[] TableThemeNames = { "Verde clássico", "Azul meia-noite", "Vinho de cantina" };

        public static string Describe()
        {
            string opp = Opponent == MatchType.LocalTwoPlayers ? "Dois jogadores" : "Contra o computador";
            string mode = Mode != null ? Mode.displayName : "Livre";
            string scen = string.IsNullOrEmpty(ScenarioName) ? "" : ScenarioName + "  •  ";
            return scen + opp + "  •  " + mode + "  •  Melhor de " + BestOf;
        }
    }
}
