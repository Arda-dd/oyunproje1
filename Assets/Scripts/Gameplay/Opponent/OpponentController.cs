using System;
using Game.AI;
using Game.Core;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Wires the AI chef together: observation → brain (DQN) → executor, plus reward routing.
    /// It contains no logic that picks an action; the brain does that.
    /// Paused game (timeScale 0) => deltaTime 0 => no decision, no training, no movement.
    /// </summary>
    [RequireComponent(typeof(Chef))]
    public sealed class OpponentController : MonoBehaviour
    {
        [SerializeField] private SabotageSystem sabotage;
        [Tooltip("Debug only: replace the DQN by a uniformly random brain.")]
        [SerializeField] private bool useRandomBrain;
        [Tooltip("0 = random seed (random brain only).")]
        [SerializeField] private int seed;
        [SerializeField] private float decisionInterval = 0.25f;

        // Reward for each ActionOutcome, indexed by the enum value.
        private static readonly RewardEvent?[] OutcomeRewards =
        {
            null,                       // Neutral
            RewardEvent.SabotageHit,    // Hit
            RewardEvent.WastedAction    // Wasted
        };

        private RoundManager _round;
        private DecisionLoop _loop;
        private OpponentActionExecutor _executor;
        private ObservationCollector _observer;
        private RewardCalculator _rewards;
        private IOpponentBrain _brain;

        public Chef Chef { get; private set; }
        public SabotageSystem Sabotage => sabotage;
        public DQNOpponentBrain DqnBrain { get; private set; }
        public DQNAgent Agent => DqnBrain?.Agent;
        public RewardCalculator Rewards => _rewards;
        public OpponentAction LastAction => _loop != null ? _loop.LastAction : OpponentAction.Idle;
        public ActionOutcome LastOutcome { get; private set; }
        public int DecisionCount => _loop != null ? _loop.DecisionCount : 0;
        public CookingRoutine Cooking => _executor?.Cooking;

        /// <summary>Raised after each executed decision (animation, audio).</summary>
        public event Action<OpponentAction, ActionOutcome> ActionExecuted;

        private void Awake()
        {
            Chef = GetComponent<Chef>();
        }

        private void Start()
        {
            _round = RoundManager.Instance;
            _rewards = new RewardCalculator(AISession.RewardConfig);

            if (useRandomBrain)
                _brain = new RandomOpponentBrain(seed != 0 ? seed : Environment.TickCount);
            else
                _brain = DqnBrain = new DQNOpponentBrain(AISession.GetOrCreateAgent(), _rewards);

            _executor = new OpponentActionExecutor(Chef, sabotage);
            _observer = new ObservationCollector(_round, sabotage, Chef);
            _loop = new DecisionLoop(decisionInterval, _brain, _observer.Build, Execute);

            _round.OrderDelivered += OnOrderDelivered;
            _round.FoodBurned += OnFoodBurned;
            _round.RoundEnded += OnRoundEnded;
            if (sabotage != null) sabotage.OilStepped += OnOilStepped;
        }

        private void OnDestroy()
        {
            if (_round != null)
            {
                _round.OrderDelivered -= OnOrderDelivered;
                _round.FoodBurned -= OnFoodBurned;
                _round.RoundEnded -= OnRoundEnded;
            }
            if (sabotage != null) sabotage.OilStepped -= OnOilStepped;
        }

        private void Update()
        {
            if (_loop == null || _round == null || !_round.IsPlaying) return;
            float dt = Time.deltaTime;
            _loop.Tick(dt);
            _executor.PerFrame(dt);
        }

        private void Execute(OpponentAction action)
        {
            LastOutcome = _executor.Execute(action);
            RewardEvent? reward = OutcomeRewards[(int)LastOutcome];
            if (reward.HasValue) _rewards.Add(reward.Value);
            ActionExecuted?.Invoke(action, LastOutcome);
        }

        private void OnOrderDelivered(ChefSide side, Recipe recipe)
        {
            _rewards.Add(side == Chef.Side ? RewardEvent.OwnDelivery : RewardEvent.PlayerDelivery);
        }

        private void OnFoodBurned(ChefSide side)
        {
            if (side == Chef.Side) _rewards.Add(RewardEvent.OwnFoodBurned);
        }

        private void OnOilStepped()
        {
            _rewards.Add(RewardEvent.SabotageHit);
        }

        private void OnRoundEnded(ChefSide? winner)
        {
            Chef.SetMoveInput(Vector2.zero);
            ChefSide other = Chef.Side == ChefSide.Player ? ChefSide.Opponent : ChefSide.Player;
            _brain.EndRound(_observer.Build(), _round.Scores.Get(Chef.Side), _round.Scores.Get(other));
            AISession.SaveProgress();
        }
    }
}
