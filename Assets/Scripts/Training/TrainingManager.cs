using System;
using Game.AI;
using Game.AI.Persistence;
using Game.Audio;
using Game.Core;
using Game.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Training
{
    /// <summary>
    /// Runs rounds back to back (AI chef vs. BotPlayer) as fast as the machine allows and saves the agent.
    /// Every frame advances the game by the same small step, so high speed does not make the chefs'
    /// movement or the decision timing any coarser than in the real game.
    /// </summary>
    [DefaultExecutionOrder(-100)] // the agent must exist before OpponentController.Start
    public sealed class TrainingManager : MonoBehaviour
    {
        [SerializeField] private RoundManager round;
        [SerializeField] private float timeScale = 20f;
        [Tooltip("Game seconds simulated per frame.")]
        [SerializeField] private float gameSecondsPerFrame = 0.04f;
        [Tooltip("Slower than in the game, because training plays many more rounds.")]
        [SerializeField] private float epsilonDecayPerRound = 0.98f;
        [Tooltip("Play mode stops after this many rounds. 0 = keep going.")]
        [SerializeField] private int roundsPerSession = 300;

        private static TrainingStore s_store;
        private static int s_sessionRounds;
        private static float s_sessionStart;

        private bool _roundOver;

        public static TrainingStore Store => s_store;
        public static int SessionRounds => s_sessionRounds;
        public static float SessionSeconds => Time.realtimeSinceStartup - s_sessionStart;

        /// <summary>Overrides the rounds per session (command line training). 0 = use the scene's value.</summary>
        public static int RoundLimitOverride { get; set; }
        public static event Action SessionFinished;

        private int RoundLimit => RoundLimitOverride > 0 ? RoundLimitOverride : roundsPerSession;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_store = null;
            s_sessionRounds = 0;
        }

        public static TrainingStore CreateStore()
        {
            return new TrainingStore(Application.persistentDataPath, new SystemFileStore(),
                new JsonUtilityModelSerializer(false), message => Debug.LogWarning("[Training] " + message));
        }

        private void Awake()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Time.timeScale = timeScale;
            Time.captureDeltaTime = gameSecondsPerFrame / timeScale;

            if (s_store == null) BeginSession();
        }

        private void Start()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMuted(true);
            round.RoundEnded += OnRoundEnded;
        }

        private void OnDestroy()
        {
            if (round != null) round.RoundEnded -= OnRoundEnded;
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
        }

        private void BeginSession()
        {
            s_store = CreateStore();
            s_sessionRounds = 0;
            s_sessionStart = Time.realtimeSinceStartup;

            DQNConfig config = AISession.CreateConfig();
            config.EpsilonDecayPerRound = epsilonDecayPerRound;
            var agent = new DQNAgent(config, Environment.TickCount);
            bool resumed = s_store.TryResume(agent);
            AISession.SetAgent(agent);
            Debug.Log(resumed
                ? $"[Training] Resumed at round {agent.RoundsPlayed}, epsilon {agent.Epsilon:F2}."
                : "[Training] Started from random weights.");
        }

        // The agent records the round in the same event; act one frame later so it is complete.
        private void OnRoundEnded(ChefSide? winner) => _roundOver = true;

        private void Update()
        {
            if (!_roundOver) return;
            _roundOver = false;

            DQNAgent agent = AISession.Agent;
            s_sessionRounds++;
            bool isBest = s_store.Save(agent);
            RoundRecord last = agent.History[agent.History.Count - 1];
            Debug.Log($"[Training] Round {last.round}: AI {last.aiScore} - Bot {last.playerScore} | " +
                      $"last {s_store.Window}: win {TrainingStore.WinRate(agent.History, s_store.Window):P0}, " +
                      $"avg diff {TrainingStore.AverageScoreDifference(agent.History, s_store.Window):F1} | " +
                      $"epsilon {agent.Epsilon:F2}{(isBest ? " | new best" : "")}");

            if (RoundLimit > 0 && s_sessionRounds >= RoundLimit)
            {
                enabled = false;
                Debug.Log($"[Training] Session finished: {s_sessionRounds} rounds in {SessionSeconds / 60f:F1} min.");
                SessionFinished?.Invoke();
                return;
            }
            ReloadScene();
        }

        private void ReloadScene()
        {
#if UNITY_EDITOR
            // Training is deliberately not in the Build Settings, so it cannot be loaded by name.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                gameObject.scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.name);
#endif
        }
    }
}
