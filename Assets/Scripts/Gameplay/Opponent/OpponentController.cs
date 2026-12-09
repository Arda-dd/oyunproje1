using System;
using Game.AI;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Drives the AI chef: every 0.25 s of scaled game time it asks the brain for an action and
    /// hands it to the executor. Paused game (timeScale 0) => deltaTime 0 => no decisions.
    /// </summary>
    [RequireComponent(typeof(Chef))]
    public sealed class OpponentController : MonoBehaviour
    {
        [Tooltip("0 = random seed.")]
        [SerializeField] private int seed;
        [SerializeField] private float decisionInterval = 0.25f;

        private DecisionTimer _timer;
        private IOpponentBrain _brain;
        private OpponentActionExecutor _executor;

        public Chef Chef { get; private set; }
        public OpponentAction LastAction { get; private set; } = OpponentAction.Idle;
        public int DecisionCount { get; private set; }

        public event Action<OpponentAction> ActionChosen;

        private void Awake()
        {
            Chef = GetComponent<Chef>();
            _timer = new DecisionTimer(decisionInterval);
            _brain = new RandomOpponentBrain(seed != 0 ? seed : Environment.TickCount);
            _executor = new OpponentActionExecutor();
        }

        public void SetBrain(IOpponentBrain brain)
        {
            _brain = brain ?? throw new ArgumentNullException(nameof(brain));
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;
            if (round != null && !round.IsPlaying) return;

            int due = _timer.Tick(Time.deltaTime);
            for (int i = 0; i < due; i++) Decide();
        }

        private void Decide()
        {
            OpponentAction action = _brain.ChooseAction(null);
            LastAction = action;
            DecisionCount++;
            _executor.Execute(action);
            ActionChosen?.Invoke(action);
        }
    }
}
