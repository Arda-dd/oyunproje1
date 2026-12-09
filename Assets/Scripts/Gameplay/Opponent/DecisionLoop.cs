using System;
using Game.AI;

namespace Game.Gameplay
{
    /// <summary>
    /// Pure "every 0.25 s: observe → ask brain → execute" loop, independent of MonoBehaviour so it
    /// can be tested. Feed it scaled delta time; while paused (0) nothing is observed, decided or trained.
    /// </summary>
    public sealed class DecisionLoop
    {
        private readonly DecisionTimer _timer;
        private readonly Func<float[]> _observe;
        private readonly Action<OpponentAction> _execute;

        public IOpponentBrain Brain { get; set; }
        public OpponentAction LastAction { get; private set; } = OpponentAction.Idle;
        public int DecisionCount { get; private set; }

        public DecisionLoop(float interval, IOpponentBrain brain, Func<float[]> observe, Action<OpponentAction> execute)
        {
            _timer = new DecisionTimer(interval);
            Brain = brain ?? throw new ArgumentNullException(nameof(brain));
            _observe = observe ?? throw new ArgumentNullException(nameof(observe));
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        }

        /// <summary>Returns the number of decisions taken this tick.</summary>
        public int Tick(float scaledDeltaTime)
        {
            int due = _timer.Tick(scaledDeltaTime);
            for (int i = 0; i < due; i++)
            {
                OpponentAction action = Brain.ChooseAction(_observe());
                LastAction = action;
                DecisionCount++;
                _execute(action);
            }
            return due;
        }
    }
}
