using System;

namespace Game.Gameplay
{
    public enum SabotageType
    {
        FlourThrow = 0,
        Freeze = 1,
        OilSpill = 2,
        StealIngredient = 3,
        ReverseControls = 4,
        LightsOut = 5
    }

    /// <summary>Result of executing one opponent action (drives the reward).</summary>
    public enum ActionOutcome
    {
        /// <summary>No immediate reward (cooking, idle, oil placed but not stepped on yet).</summary>
        Neutral,
        /// <summary>Sabotage landed.</summary>
        Hit,
        /// <summary>Action was on cooldown or had nothing to act on.</summary>
        Wasted
    }

    [Serializable]
    public sealed class SabotageSettings
    {
        public float FlourCooldown = 8f;
        public float FreezeCooldown = 10f;
        public float OilCooldown = 12f;
        public float StealCooldown = 9f;
        public float ReverseControlsCooldown = 18f;
        public float LightsOutCooldown = 15f;
        public float FlourDuration = 2f;
        public float FreezeDuration = 1.2f;
        public float OilLifetime = 8f;
        public float ReverseControlsDuration = 2f;
        public float LightsOutDuration = 3f;

        public float CooldownOf(SabotageType type)
        {
            switch (type)
            {
                case SabotageType.FlourThrow: return FlourCooldown;
                case SabotageType.Freeze: return FreezeCooldown;
                case SabotageType.OilSpill: return OilCooldown;
                case SabotageType.ReverseControls: return ReverseControlsCooldown;
                case SabotageType.LightsOut: return LightsOutCooldown;
                default: return StealCooldown;
            }
        }
    }

    /// <summary>Pure cooldown bookkeeping for every sabotage.</summary>
    public sealed class SabotageCooldowns
    {
        public const int Count = 6;

        private readonly float[] _remaining = new float[Count];
        private readonly SabotageSettings _settings;

        public SabotageCooldowns(SabotageSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool IsReady(SabotageType type) => _remaining[(int)type] <= 0f;
        public float Remaining(SabotageType type) => _remaining[(int)type];

        /// <summary>0 = ready, 1 = just used.</summary>
        public float Normalized(SabotageType type)
        {
            float cooldown = _settings.CooldownOf(type);
            return cooldown > 0f ? Math.Min(1f, _remaining[(int)type] / cooldown) : 0f;
        }

        /// <summary>Starts the cooldown if ready. Returns false (and changes nothing) otherwise.</summary>
        public bool TryUse(SabotageType type)
        {
            if (!IsReady(type)) return false;
            _remaining[(int)type] = _settings.CooldownOf(type);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!(deltaTime > 0f)) return;
            for (int i = 0; i < Count; i++)
                _remaining[i] = Math.Max(0f, _remaining[i] - deltaTime);
        }
    }

    /// <summary>Reward rules for sabotages whose effect depends on what the player is doing.</summary>
    public static class SabotageRules
    {
        /// <summary>Speed (units/s) above which the player counts as walking.</summary>
        public const float MovingSpeedThreshold = 0.2f;

        /// <summary>
        /// Darkness only slows a walking player, so it is a Hit only then; while the player stands
        /// (chopping, waiting at the stove) it still lands but has no effect yet, so it is Neutral.
        /// </summary>
        public static ActionOutcome LightsOutOutcome(float playerSpeed) =>
            playerSpeed > MovingSpeedThreshold ? ActionOutcome.Hit : ActionOutcome.Neutral;
    }
}
