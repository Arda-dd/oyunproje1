using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Reads the scene into <see cref="ObservationInputs"/> and builds the network input.</summary>
    public sealed class ObservationCollector
    {
        private readonly RoundManager _round;
        private readonly SabotageSystem _sabotage;
        private readonly Chef _self;
        private readonly List<ItemType> _items = new List<ItemType>(16);
        private readonly float[] _buffer = new float[ObservationBuilder.Size];

        public ObservationCollector(RoundManager round, SabotageSystem sabotage, Chef self)
        {
            _round = round;
            _sabotage = sabotage;
            _self = self;
        }

        public ObservationInputs Collect()
        {
            ChefSide own = _self.Side;
            ChefSide other = own == ChefSide.Player ? ChefSide.Opponent : ChefSide.Player;
            Chef player = _round.GetChef(other);
            ChefStatus playerStatus = _sabotage != null ? _sabotage.Target : null;
            SabotageCooldowns cooldowns = _sabotage != null ? _sabotage.Cooldowns : null;

            Recipe ownRecipe = _round.CurrentRecipe(own);
            Recipe playerRecipe = _round.CurrentRecipe(other);

            var stove = Station.FindOnSide(own, StationKind.Stove) as StoveStation;
            Station delivery = Station.FindOnSide(other, StationKind.DeliveryWindow);

            return new ObservationInputs
            {
                OwnRecipeProgress = RecipeProgress.Normalized(ownRecipe, _round.CollectItemsOnSide(own, _items)),
                PlayerRecipeProgress = RecipeProgress.Normalized(playerRecipe, _round.CollectItemsOnSide(other, _items)),
                OwnScore = _round.Scores.Get(own),
                PlayerScore = _round.Scores.Get(other),
                RemainingTimeNormalized = _round.Clock.NormalizedRemaining,
                FlourCooldown = cooldowns?.Normalized(SabotageType.FlourThrow) ?? 1f,
                FreezeCooldown = cooldowns?.Normalized(SabotageType.Freeze) ?? 1f,
                OilCooldown = cooldowns?.Normalized(SabotageType.OilSpill) ?? 1f,
                StealCooldown = cooldowns?.Normalized(SabotageType.StealIngredient) ?? 1f,
                PlayerFrozen = playerStatus != null && playerStatus.IsFrozen,
                PlayerFloured = playerStatus != null && playerStatus.IsFloured,
                PlayerHoldingItem = player != null && player.IsHoldingSomething,
                PlayerHoldingIngredient = player != null && ItemTypes.IsIngredient(player.HeldItem),
                StealTargetExists = _sabotage != null && _sabotage.StealTargetExists(),
                OwnPotTimeUntilBurn = stove != null ? stove.Pot.TimeUntilBurn : float.PositiveInfinity,
                OwnPotReady = stove != null && stove.Pot.State == PotState.Cooked,
                PlayerHoldingFinalDish = player != null && player.HeldItem == playerRecipe.FinalItem,
                PlayerDistanceToDelivery = player != null && delivery != null
                    ? Vector2.Distance(player.Position, delivery.Position) : ObservationBuilder.DistanceScale,
                PlayerOnOil = playerStatus != null && playerStatus.IsOnOil,
                OilActiveOnPlayerSide = _sabotage != null && _sabotage.OilActive,
                OwnRecipeIsSoup = ownRecipe == RecipeBook.Soup,
                PlayerRecipeIsSoup = playerRecipe == RecipeBook.Soup,
                OwnHoldingItem = _self.IsHoldingSomething,
                ReverseControlsCooldown = cooldowns?.Normalized(SabotageType.ReverseControls) ?? 1f,
                PlayerReversed = playerStatus != null && playerStatus.IsReversed,
                LightsOutCooldown = cooldowns?.Normalized(SabotageType.LightsOut) ?? 1f,
                PlayerInDark = playerStatus != null && playerStatus.IsInDark
            };
        }

        /// <summary>Returns a reused buffer; the brain copies what it needs to keep.</summary>
        public float[] Build()
        {
            ObservationInputs inputs = Collect();
            ObservationBuilder.Build(in inputs, _buffer);
            return _buffer;
        }
    }
}
