using UnityEngine;

namespace TacoTorto.Game
{
    public enum GameState { Loading, Playing, Paused, MatchOver }

    /// <summary>
    /// Ponto de entrada da cena de jogo: configura a física para bolas pequenas e rápidas
    /// e guarda o estado global (jogando, pausado, fim de partida).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Loading;

        [Header("Física")]
        [SerializeField] float fixedTimestep = 0.005f;
        [SerializeField] int solverIterations = 12;
        [SerializeField] int solverVelocityIterations = 8;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            // bolas de 6 cm a vários m/s precisam de passo fino para não atravessar tabelas
            Time.fixedDeltaTime = fixedTimestep;
            Physics.defaultSolverIterations = solverIterations;
            Physics.defaultSolverVelocityIterations = solverVelocityIterations;
            Physics.bounceThreshold = 0.05f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        public void SetState(GameState state)
        {
            State = state;
            Time.timeScale = state == GameState.Paused ? 0f : 1f;
        }
    }
}
