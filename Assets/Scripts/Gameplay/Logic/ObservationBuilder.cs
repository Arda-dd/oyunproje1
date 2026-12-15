using System;

namespace Game.Gameplay
{
    /// <summary>Raw game facts the AI sees, before normalisation.</summary>
    public struct ObservationInputs
    {
        public float OwnRecipeProgress;        // 0..1
        public float PlayerRecipeProgress;     // 0..1
        public int OwnScore;
        public int PlayerScore;
        public float RemainingTimeNormalized;  // 1 = round just started
        public float FlourCooldown;            // 0 = ready, 1 = just used
        public float FreezeCooldown;
        public float OilCooldown;
        public float StealCooldown;
        public bool PlayerFrozen;
        public bool PlayerFloured;
        public bool PlayerHoldingItem;
        public bool PlayerHoldingIngredient;
        public bool StealTargetExists;          // ingredient in player's hand, on board or counter
        public float OwnPotTimeUntilBurn;      // seconds, +inf if nothing can burn
        public bool OwnPotReady;               // soup cooked, waiting to be taken out
        public bool PlayerHoldingFinalDish;
        public float PlayerDistanceToDelivery; // world units
        public bool PlayerOnOil;
        public bool OilActiveOnPlayerSide;
        public bool OwnRecipeIsSoup;
        public bool PlayerRecipeIsSoup;
        public bool OwnHoldingItem;
        public float ReverseControlsCooldown;
        public bool PlayerReversed;
        public float LightsOutCooldown;
        public bool PlayerInDark;
    }

    /// <summary>Turns <see cref="ObservationInputs"/> into the network input (every value in [-1, 1]).</summary>
    public static class ObservationBuilder
    {
        public const int Size = 27;

        public const float ScoreScale = 100f;
        public const float ScoreDiffScale = 50f;
        public const float BurnTimeScale = 12f;
        public const float DistanceScale = 10f;

        public static readonly string[] Names =
        {
            "own_progress", "player_progress", "own_score", "player_score", "score_diff", "time_left",
            "cd_flour", "cd_freeze", "cd_oil", "cd_steal",
            "player_frozen", "player_floured", "player_holding", "player_holding_ingredient", "steal_target",
            "own_pot_burn_time", "own_pot_ready",
            "player_near_delivery", "player_on_oil", "oil_active",
            "own_recipe_soup", "player_recipe_soup", "own_holding", "cd_reverse", "player_reversed",
            "cd_lights", "player_dark"
        };

        public static float[] Build(in ObservationInputs o)
        {
            var result = new float[Size];
            Build(in o, result);
            return result;
        }

        public static void Build(in ObservationInputs o, float[] destination)
        {
            if (destination == null || destination.Length != Size)
                throw new ArgumentException($"Destination must have length {Size}.", nameof(destination));

            int i = 0;
            destination[i++] = Clamp01(o.OwnRecipeProgress);
            destination[i++] = Clamp01(o.PlayerRecipeProgress);
            destination[i++] = Clamp01(o.OwnScore / ScoreScale);
            destination[i++] = Clamp01(o.PlayerScore / ScoreScale);
            destination[i++] = Clamp(-1f, 1f, (o.OwnScore - o.PlayerScore) / ScoreDiffScale);
            destination[i++] = Clamp01(o.RemainingTimeNormalized);
            destination[i++] = Clamp01(o.FlourCooldown);
            destination[i++] = Clamp01(o.FreezeCooldown);
            destination[i++] = Clamp01(o.OilCooldown);
            destination[i++] = Clamp01(o.StealCooldown);
            destination[i++] = Flag(o.PlayerFrozen);
            destination[i++] = Flag(o.PlayerFloured);
            destination[i++] = Flag(o.PlayerHoldingItem);
            destination[i++] = Flag(o.PlayerHoldingIngredient);
            destination[i++] = Flag(o.StealTargetExists);
            // 1 = safe (nothing burning soon), 0 = about to burn
            destination[i++] = float.IsInfinity(o.OwnPotTimeUntilBurn) ? 1f : Clamp01(o.OwnPotTimeUntilBurn / BurnTimeScale);
            destination[i++] = Flag(o.OwnPotReady);
            // 1 = player is standing at the window with a finished dish, 0 = no dish in hand
            destination[i++] = o.PlayerHoldingFinalDish ? 1f - Clamp01(o.PlayerDistanceToDelivery / DistanceScale) : 0f;
            destination[i++] = Flag(o.PlayerOnOil);
            destination[i++] = Flag(o.OilActiveOnPlayerSide);
            destination[i++] = Flag(o.OwnRecipeIsSoup);
            destination[i++] = Flag(o.PlayerRecipeIsSoup);
            destination[i++] = Flag(o.OwnHoldingItem);
            destination[i++] = Clamp01(o.ReverseControlsCooldown);
            destination[i++] = Flag(o.PlayerReversed);
            destination[i++] = Clamp01(o.LightsOutCooldown);
            destination[i++] = Flag(o.PlayerInDark);
        }

        private static float Flag(bool value) => value ? 1f : 0f;
        private static float Clamp01(float value) => Clamp(0f, 1f, value);

        private static float Clamp(float min, float max, float value)
        {
            if (float.IsNaN(value)) return min;
            return value < min ? min : value > max ? max : value;
        }
    }
}
