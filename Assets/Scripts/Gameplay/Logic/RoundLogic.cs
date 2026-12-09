using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Counts down the round. Feed it scaled delta time.</summary>
    public sealed class RoundClock
    {
        public float Duration { get; }
        public float Remaining { get; private set; }
        public bool IsOver => Remaining <= 0f;
        public float NormalizedRemaining => Duration > 0f ? Remaining / Duration : 0f;

        public RoundClock(float duration)
        {
            if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
            Duration = duration;
            Remaining = duration;
        }

        /// <summary>Returns true on the tick the round ends.</summary>
        public bool Tick(float deltaTime)
        {
            if (IsOver || !(deltaTime > 0f)) return false;
            Remaining = Math.Max(0f, Remaining - deltaTime);
            return IsOver;
        }
    }

    /// <summary>
    /// Infinite order sequence for one chef. Both sides use the same seed so they get the
    /// same orders in the same order (fair race).
    /// </summary>
    public sealed class OrderQueue
    {
        private readonly Random _random;
        private readonly IReadOnlyList<Recipe> _recipes;
        private readonly List<Recipe> _upcoming = new List<Recipe>();

        public int CompletedCount { get; private set; }
        public Recipe Current => Peek(0);

        public OrderQueue(int seed, IReadOnlyList<Recipe> recipes)
        {
            if (recipes == null || recipes.Count == 0) throw new ArgumentException("No recipes.", nameof(recipes));
            _random = new Random(seed);
            _recipes = recipes;
        }

        /// <summary>Order at position <paramref name="index"/> (0 = current).</summary>
        public Recipe Peek(int index)
        {
            while (_upcoming.Count <= index)
                _upcoming.Add(_recipes[_random.Next(_recipes.Count)]);
            return _upcoming[index];
        }

        public void Advance()
        {
            Peek(0);
            _upcoming.RemoveAt(0);
            CompletedCount++;
        }
    }

    public sealed class ScoreBoard
    {
        private readonly int[] _scores = new int[2];

        public int Get(ChefSide side) => _scores[(int)side];
        public void Add(ChefSide side, int points) => _scores[(int)side] += points;

        /// <summary>Null on a draw.</summary>
        public ChefSide? Leader
        {
            get
            {
                int player = Get(ChefSide.Player), opponent = Get(ChefSide.Opponent);
                if (player == opponent) return null;
                return player > opponent ? ChefSide.Player : ChefSide.Opponent;
            }
        }
    }
}
