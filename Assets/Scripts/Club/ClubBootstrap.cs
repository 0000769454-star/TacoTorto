using UnityEngine;
using UnityEngine.SceneManagement;
using TacoTorto.Game;

namespace TacoTorto.Club
{
    /// <summary>
    /// Liga os recursos do clube quando a cena da partida é carregada (inclusive vindo do menu), sem alterar a cena salva.
    /// </summary>
    public static class ClubBootstrap
    {
        static bool hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            ClubUI.Reset();
            if (hooked) return;
            hooked = true;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            ClubUI.Reset();
            if (Object.FindAnyObjectByType<MatchManager>() == null)
            {
                var menu = Object.FindAnyObjectByType<TacoTorto.Menu.MainMenuController>();
                if (menu != null) new GameObject("Manual_Do_Menu").AddComponent<PowerManual>().AttachToMenu(menu);
                return;
            }

            // Poderes: o PowerUpManager só se criava na primeira cena aberta; entrando pelo menu a partida ficava sem poderes.
            // Aqui ele é criado em toda partida. Nenhuma regra, valor ou sorteio dele muda.
            if (PowerUpManager.Instance == null && Object.FindAnyObjectByType<PowerUpManager>() == null)
                new GameObject("PowerUps").AddComponent<PowerUpManager>();

            var root = new GameObject("Clube_Interativo");
            root.AddComponent<ClubInteraction>();
            root.AddComponent<Seating>();
            root.AddComponent<DrunkSystem>();
            root.AddComponent<Barman>();
            root.AddComponent<BarMenu>();
            root.AddComponent<GuestTalk>();
            root.AddComponent<JukeboxPanel>();
            root.AddComponent<Curiosities>();
            root.AddComponent<PowerManual>();
        }
    }
}
