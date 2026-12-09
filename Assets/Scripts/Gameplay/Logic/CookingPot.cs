using System;

namespace Game.Gameplay
{
    public enum PotState
    {
        Empty,
        Cooking,
        Cooked,
        Burnt
    }

    /// <summary>Pure pot logic: cook timer, then a burn timer once the soup is ready.</summary>
    public sealed class CookingPot
    {
        public float CookDuration { get; }
        /// <summary>How long a finished soup may sit in the pot before it burns.</summary>
        public float BurnDelay { get; }

        public PotState State { get; private set; } = PotState.Empty;
        /// <summary>Time spent in the current state.</summary>
        public float StateTime { get; private set; }

        public event Action Burned;
        public event Action Cooked;

        public CookingPot(float cookDuration = 6f, float burnDelay = 6f)
        {
            if (cookDuration <= 0f) throw new ArgumentOutOfRangeException(nameof(cookDuration));
            if (burnDelay <= 0f) throw new ArgumentOutOfRangeException(nameof(burnDelay));
            CookDuration = cookDuration;
            BurnDelay = burnDelay;
        }

        public ItemType Contents
        {
            get
            {
                switch (State)
                {
                    case PotState.Cooking: return ItemType.CookingSoup;
                    case PotState.Cooked: return ItemType.Soup;
                    case PotState.Burnt: return ItemType.BurntSoup;
                    default: return ItemType.None;
                }
            }
        }

        /// <summary>0..1 while cooking, 1 once cooked or burnt.</summary>
        public float CookProgress =>
            State == PotState.Cooking ? Math.Min(1f, StateTime / CookDuration) :
            State == PotState.Empty ? 0f : 1f;

        /// <summary>Seconds until the contents burn; +infinity when empty or already burnt.</summary>
        public float TimeUntilBurn
        {
            get
            {
                switch (State)
                {
                    case PotState.Cooking: return CookDuration - StateTime + BurnDelay;
                    case PotState.Cooked: return Math.Max(0f, BurnDelay - StateTime);
                    default: return float.PositiveInfinity;
                }
            }
        }

        public bool CanAccept(ItemType item) => State == PotState.Empty && item == ItemType.Potato;

        public bool TryAdd(ItemType item)
        {
            if (!CanAccept(item)) return false;
            SetState(PotState.Cooking);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!(deltaTime > 0f)) return;
            StateTime += deltaTime;
            if (State == PotState.Cooking && StateTime >= CookDuration)
            {
                float overflow = StateTime - CookDuration;
                SetState(PotState.Cooked);
                StateTime = overflow;
                Cooked?.Invoke();
            }
            if (State == PotState.Cooked && StateTime >= BurnDelay)
            {
                SetState(PotState.Burnt);
                Burned?.Invoke();
            }
        }

        public bool TryTakeSoup()
        {
            if (State != PotState.Cooked) return false;
            SetState(PotState.Empty);
            return true;
        }

        /// <summary>Throws away whatever is in the pot (used for burnt soup or sabotage).</summary>
        public ItemType Empty()
        {
            ItemType old = Contents;
            SetState(PotState.Empty);
            return old;
        }

        private void SetState(PotState state)
        {
            State = state;
            StateTime = 0f;
        }
    }
}
