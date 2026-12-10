using System;

namespace Game.AI
{
    /// <summary>One (s, a, r, s', done) experience tuple.</summary>
    public sealed class Transition
    {
        public float[] State;
        public int Action;
        public float Reward;
        public float[] NextState;
        public bool Done;

        public Transition(float[] state, int action, float reward, float[] nextState, bool done)
        {
            State = state;
            Action = action;
            Reward = reward;
            NextState = nextState;
            Done = done;
        }
    }

    /// <summary>
    /// Fixed-capacity circular experience replay buffer.
    /// When full, adding a transition overwrites the oldest one.
    /// </summary>
    public sealed class ReplayBuffer
    {
        private readonly Transition[] _items;
        private int _next;   // index where the next item is written
        private int _count;

        public int Capacity => _items.Length;
        public int Count => _count;

        public ReplayBuffer(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _items = new Transition[capacity];
        }

        /// <summary>Stores a copy of the given arrays so callers may reuse their buffers.</summary>
        public void Add(float[] state, int action, float reward, float[] nextState, bool done)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (nextState == null) throw new ArgumentNullException(nameof(nextState));
            _items[_next] = new Transition((float[])state.Clone(), action, reward, (float[])nextState.Clone(), done);
            _next = (_next + 1) % _items.Length;
            if (_count < _items.Length) _count++;
        }

        /// <summary>Returns the transition at logical index 0 = oldest ... Count-1 = newest.</summary>
        public Transition GetChronological(int index)
        {
            if (index < 0 || index >= _count) throw new ArgumentOutOfRangeException(nameof(index));
            int start = _count < _items.Length ? 0 : _next;
            return _items[(start + index) % _items.Length];
        }

        /// <summary>Uniform random sampling (with replacement) into <paramref name="destination"/>.</summary>
        public void Sample(Random random, Transition[] destination)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (_count == 0) throw new InvalidOperationException("Cannot sample from an empty buffer.");
            for (int i = 0; i < destination.Length; i++)
                destination[i] = _items[random.Next(_count)];
        }

        public Transition[] Sample(Random random, int batchSize)
        {
            if (batchSize <= 0) throw new ArgumentOutOfRangeException(nameof(batchSize));
            var result = new Transition[batchSize];
            Sample(random, result);
            return result;
        }

        public void Clear()
        {
            Array.Clear(_items, 0, _items.Length);
            _next = 0;
            _count = 0;
        }
    }
}
