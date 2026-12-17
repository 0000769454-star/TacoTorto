using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Core
{
    /// <summary>
    /// Cenários jogáveis do Taco Torto. Cada cenário é uma cena independente (feita por um
    /// integrante do grupo) e precisa estar nos Build Settings. Para adicionar um novo cenário,
    /// basta incluir uma linha em <see cref="All"/>; o menu "Jogar" lista tudo automaticamente.
    /// </summary>
    public static class ScenarioCatalog
    {
        public readonly struct Scenario
        {
            public readonly string id;
            public readonly string displayName;
            public readonly string sceneName;
            public Scenario(string id, string displayName, string sceneName)
            {
                this.id = id; this.displayName = displayName; this.sceneName = sceneName;
            }
        }

        public static readonly Scenario[] All =
        {
            new Scenario("clube",          "Clube do Taco (João)",              "Game"),
            new Scenario("sala_deivisson", "Sala de Aula (Deivisson)",          "Game_Deivisson"),
            new Scenario("rancho",         "Rancho do Ferdinando (Deivisson)",  "RanchoDoFerdinando"),
            new Scenario("sala_luiz",      "Sala de Aula (Luiz)",               "Game_Luiz"),
        };

        /// <summary>Cenários cuja cena está nos Build Settings (os demais ficam de fora do menu).</summary>
        public static List<Scenario> Available()
        {
            var list = new List<Scenario>();
            foreach (var s in All)
                if (Application.CanStreamedLevelBeLoaded(s.sceneName)) list.Add(s);
            return list;
        }

        public static bool IsScenarioScene(string sceneName)
        {
            foreach (var s in All) if (s.sceneName == sceneName) return true;
            return false;
        }
    }
}
