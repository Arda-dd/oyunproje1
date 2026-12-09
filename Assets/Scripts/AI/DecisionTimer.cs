using System;

namespace Game.AI
{
    /// <summary>
    /// Converts scaled frame time into a number of decision steps (default 4 per second).
    /// Feed it Time.deltaTime: when the game is paused (timeScale = 0) deltaTime is 0,
    /// so no decision (and therefore no training) happens.
    /// </summary>
    public sealed class DecisionTimer
    {
        private float _accumulator;

        public float Interval { get; }
        /// <summary>Upper bound per Tick so a long hitch (or very high timeScale) cannot freeze the game.</summary>
        public int MaxStepsPerTick { get; }

        public DecisionTimer(float interval = 0.25f, int maxStepsPerTick = 4)
        {
            if (interval <= 0f) throw new ArgumentOutOfRangeException(nameof(interval));
            if (maxStepsPerTick <= 0) throw new ArgumentOutOfRangeException(nameof(maxStepsPerTick));
            Interval = interval;
            MaxStepsPerTick = maxStepsPerTick;
        }

        /// <summary>Returns how many decisions are due after <paramref name="scaledDeltaTime"/> seconds.</summary>
        public int Tick(float scaledDeltaTime)
        {
            if (!(scaledDeltaTime > 0f)) return 0; // also rejects NaN

            _accumulator += scaledDeltaTime;
            int steps = 0;
            while (_accumulator >= Interval && steps < MaxStepsPerTick)
            {
                _accumulator -= Interval;
                steps++;
            }
            // Drop backlog we could not process instead of letting it grow forever.
            if (steps == MaxStepsPerTick && _accumulator >= Interval)
                _accumulator %= Interval;
            return steps;
        }

        public void Reset()
        {
            _accumulator = 0f;
        }
    }
}
