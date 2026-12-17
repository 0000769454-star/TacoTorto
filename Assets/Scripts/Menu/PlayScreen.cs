using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TacoTorto.Core;
using TacoTorto.UI;

namespace TacoTorto.Menu
{
    /// <summary>
    /// Tela de preparação de partida: adversário, modalidade, dificuldade, melhor de N e mesa.
    /// "Começar" grava a escolha em MatchSetup e pede a partida ao MatchLauncher;
    /// enquanto o gameplay não existe, avisa o jogador com um toast.
    /// </summary>
    public class PlayScreen : MonoBehaviour
    {
        [Header("Seletores")]
        [SerializeField] OptionSelector opponent;
        [SerializeField] OptionSelector mode;
        [SerializeField] OptionSelector difficulty;
        [SerializeField] OptionSelector bestOf;
        [SerializeField] OptionSelector tableTheme;

        [Header("Ação")]
        [SerializeField] Button startButton;
        [SerializeField] TMP_Text summary;
        [SerializeField] GameModeDefinition[] modes;

        static readonly int[] BestOfValues = { 1, 3, 5 };
        System.Collections.Generic.List<ScenarioCatalog.Scenario> scenarios;

        void Awake()
        {
            opponent.SetOptions(new[] { "Contra o computador", "Dois jogadores" }, 0);

            var names = new string[modes.Length];
            for (int i = 0; i < modes.Length; i++) names[i] = modes[i].displayName;
            mode.SetOptions(names, 0);

            difficulty.SetOptions(new[] { "Fácil", "Médio", "Difícil" }, 1);
            bestOf.SetOptions(new[] { "1 rodada", "3 rodadas", "5 rodadas" }, 0);
            // O seletor que era "Mesa" agora escolhe o cenário (cada cenário é uma cena independente).
            scenarios = ScenarioCatalog.Available();
            if (scenarios.Count == 0) scenarios.Add(ScenarioCatalog.All[0]);
            var scenarioNames = new string[scenarios.Count];
            for (int i = 0; i < scenarios.Count; i++) scenarioNames[i] = scenarios[i].displayName;
            tableTheme.SetOptions(scenarioNames, 0);

            opponent.Changed += _ => Refresh();
            mode.Changed += _ => Refresh();
            difficulty.Changed += _ => Refresh();
            bestOf.Changed += _ => Refresh();
            tableTheme.Changed += _ => Refresh();

            startButton.onClick.AddListener(StartMatch);
            Refresh();
        }

        MatchType CurrentOpponent => opponent.Index == 0 ? MatchType.VsComputer : MatchType.LocalTwoPlayers;

        void Refresh()
        {
            difficulty.SetInteractable(CurrentOpponent == MatchType.VsComputer);
            Apply();
            if (summary != null) summary.text = MatchSetup.Describe();
        }

        void Apply()
        {
            MatchSetup.Opponent = CurrentOpponent;
            MatchSetup.Mode = modes.Length > 0 ? modes[Mathf.Clamp(mode.Index, 0, modes.Length - 1)] : null;
            MatchSetup.Difficulty = (Difficulty)difficulty.Index;
            MatchSetup.BestOf = BestOfValues[Mathf.Clamp(bestOf.Index, 0, BestOfValues.Length - 1)];
            MatchSetup.TableTheme = tableTheme.Index;
            var sc = scenarios[Mathf.Clamp(tableTheme.Index, 0, scenarios.Count - 1)];
            MatchSetup.ScenarioScene = sc.sceneName;
            MatchSetup.ScenarioName = sc.displayName;
        }

        void StartMatch()
        {
            Apply();
            if (!MatchLauncher.Launch(MatchSetup.Opponent, MatchSetup.Mode))
                Toast.Show("A mesa ainda está sendo montada. Volte em breve!");
        }
    }
}
