using System;

namespace Game.AI
{
    /// <summary>Every reward value in one place. Tweak here to reshape the AI's behaviour.</summary>
    [Serializable]
    public sealed class RewardConfig
    {
        public float OwnDelivery = 1.0f;
        public float PlayerDelivery = -1.0f;
        public float SabotageHit = 0.3f;
        public float WastedAction = -0.05f;
        public float OwnFoodBurned = -0.5f;
        public float RoundWon = 5f;
        public float RoundLost = -5f;
        public float RoundDraw = 0f;
    }

    public enum RewardEvent
    {
        OwnDelivery,
        PlayerDelivery,
        SabotageHit,
        WastedAction,
        OwnFoodBurned,
        RoundWon,
        RoundLost,
        RoundDraw
    }

    /// <summary>
    /// Accumulates rewards between two decisions. The total is credited to the previous action
    /// when the next decision is made (or when the round ends).
    /// </summary>
    public sealed class RewardCalculator
    {
        private readonly float[] _values;

        public RewardConfig Config { get; }
        public float Pending { get; private set; }
        /// <summary>Sum of all rewards this round (for the AI panel / statistics).</summary>
        public float RoundTotal { get; private set; }

        public RewardCalculator(RewardConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            _values = new float[Enum.GetValues(typeof(RewardEvent)).Length];
            _values[(int)RewardEvent.OwnDelivery] = config.OwnDelivery;
            _values[(int)RewardEvent.PlayerDelivery] = config.PlayerDelivery;
            _values[(int)RewardEvent.SabotageHit] = config.SabotageHit;
            _values[(int)RewardEvent.WastedAction] = config.WastedAction;
            _values[(int)RewardEvent.OwnFoodBurned] = config.OwnFoodBurned;
            _values[(int)RewardEvent.RoundWon] = config.RoundWon;
            _values[(int)RewardEvent.RoundLost] = config.RoundLost;
            _values[(int)RewardEvent.RoundDraw] = config.RoundDraw;
        }

        public float ValueOf(RewardEvent rewardEvent) => _values[(int)rewardEvent];

        public void Add(RewardEvent rewardEvent)
        {
            float value = ValueOf(rewardEvent);
            Pending += value;
            RoundTotal += value;
        }

        /// <summary>Round result reward: win, loss or draw from the AI's point of view.</summary>
        public void AddRoundResult(int aiScore, int playerScore)
        {
            Add(aiScore > playerScore ? RewardEvent.RoundWon :
                aiScore < playerScore ? RewardEvent.RoundLost : RewardEvent.RoundDraw);
        }

        /// <summary>Returns the pending reward and resets it to zero.</summary>
        public float Consume()
        {
            float value = Pending;
            Pending = 0f;
            return value;
        }

        public void ResetRound()
        {
            Pending = 0f;
            RoundTotal = 0f;
        }
    }
}
