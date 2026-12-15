using System;
using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Quando o jogador demora na própria vez, o adversário perde a paciência de forma progressiva:
    /// falas cada vez mais ríspidas na legenda e "batidas" de impaciência (BeatFired) que o
    /// personagem usa para variar as animações.
    /// </summary>
    public class OpponentTaunts : MonoBehaviour
    {
        public static OpponentTaunts Instance { get; private set; }

        [SerializeField] float firstDelay = 10f;
        [SerializeField] float interval = 8f;
        [SerializeField] float minInterval = 4.5f;

        /// <summary>(nível de impaciência 0..n, variação aleatória 0..99)</summary>
        public event Action<int, int> BeatFired;
        public event Action<string> LineSpoken;

        static readonly string[][] Stages =
        {
            new[] { "Tá esperando a bola jogar sozinha?", "Vai ficar olhando pra mesa até amanhã?" },
            new[] { "Anda logo, rapaz!", "Ei, seu idiota, vai jogar ou não?" },
            new[] { "Que demora do inferno!", "Ei, seu idiota, vai jogar ou não?", "Anda logo, rapaz!" },
        };

        TurnManager tm;
        float waited;
        int stage;
        int lastLine = -1;
        int lastStage = -1;
        float nextAt;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            tm = TurnManager.Instance;
            if (tm != null) { tm.TurnStarted += _ => ResetWait(); tm.ShotTaken += ResetWait; }
            ResetWait();
        }

        void ResetWait()
        {
            waited = 0f; stage = 0; nextAt = firstDelay; lastLine = -1;
        }

        void Update()
        {
            if (tm == null || !tm.VsComputer) return;
            // só zomba quando é a vez do humano e ele não está carregando a tacada
            if (!tm.IsHumanTurn || tm.CurrentPlayer != 0) return;
            var shots = ShotController.Instance;
            if (shots != null && shots.Charging) return;
            if (TacoTorto.Club.ClubUI.AnyOpen) return; // no cardápio/preparo do bar a contagem de paciência espera

            waited += Time.deltaTime;
            if (waited < nextAt) return;

            Speak();
            stage++;
            float step = Mathf.Max(minInterval, interval - stage * 1.2f);
            nextAt = waited + step;
        }

        void Speak()
        {
            int s = Mathf.Min(stage, Stages.Length - 1);
            var pool = Stages[s];
            int idx = UnityEngine.Random.Range(0, pool.Length);
            if (pool.Length > 1 && s == lastStage && idx == lastLine) idx = (idx + 1) % pool.Length;
            lastStage = s; lastLine = idx;

            string line = pool[idx];
            if (GameHud.Instance != null) GameHud.Instance.ShowDialogue(tm.PlayerName(1), line);
            LineSpoken?.Invoke(line);
            BeatFired?.Invoke(stage, UnityEngine.Random.Range(0, 100));
        }
    }
}
