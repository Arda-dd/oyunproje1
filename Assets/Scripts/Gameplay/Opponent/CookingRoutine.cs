using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Deterministic EXECUTION of "the next step of the active recipe": find the station that step
    /// needs, walk there, interact. It never decides WHETHER to cook — for the AI chef it only
    /// runs while the model's latest decision is ContinueCooking. (Also reused by the BotPlayer.)
    /// </summary>
    public sealed class CookingRoutine
    {
        private const float InteractInterval = 0.2f;

        private readonly Chef _chef;
        private readonly List<ItemType> _items = new List<ItemType>(16);
        private float _interactCooldown;

        public Station CurrentTarget { get; private set; }

        /// <summary>Optional steering hook (BotPlayer uses it to walk around oil).</summary>
        public System.Func<Vector2, Vector2> SteeringFilter { get; set; }

        public CookingRoutine(Chef chef)
        {
            _chef = chef;
        }

        /// <summary>Call every frame while cooking is the active behaviour.</summary>
        public void Tick(float deltaTime)
        {
            _interactCooldown -= deltaTime;
            RoundManager round = RoundManager.Instance;
            if (round == null || !round.IsPlaying)
            {
                Stop();
                return;
            }

            CurrentTarget = ResolveTarget(round);
            if (CurrentTarget == null)
            {
                _chef.SetMoveInput(Vector2.zero);
                return;
            }

            if (_chef.IsInRangeOf(CurrentTarget))
            {
                _chef.SetMoveInput(Vector2.zero);
                if (_interactCooldown <= 0f)
                {
                    _chef.TryInteractWith(CurrentTarget);
                    _interactCooldown = InteractInterval;
                }
                return;
            }

            Vector2 direction = (StandPoint(CurrentTarget) - _chef.Position).normalized;
            if (SteeringFilter != null) direction = SteeringFilter(direction);
            _chef.SetMoveInput(direction);
        }

        public void Stop()
        {
            CurrentTarget = null;
            _chef.SetMoveInput(Vector2.zero);
        }

        /// <summary>Which station serves the next step, given what is held and where items are.</summary>
        private Station ResolveTarget(RoundManager round)
        {
            ChefSide side = _chef.Side;
            ItemType held = _chef.HeldItem;

            // A burnt pot blocks the stove: clean it first (needs empty hands).
            Station stove = Station.FindOnSide(side, StationKind.Stove);
            if (stove != null && stove.StoredItem == ItemType.BurntSoup)
                return held == ItemType.None ? stove : Disposal(side, held);

            Recipe recipe = round.CurrentRecipe(side);
            int done = RecipeProgress.CompletedSteps(recipe, round.CollectItemsOnSide(side, _items));
            RecipeStep step = recipe.Steps[done];
            ItemType needed = done > 0 ? recipe.Steps[done - 1].Result : ItemType.None;

            switch (step.Kind)
            {
                case StepKind.TakeIngredient:
                    return held == ItemType.None
                        ? Station.FindOnSide(side, StationKind.IngredientCrate, step.Result)
                        : Disposal(side, held);

                case StepKind.Cook:
                    // Soup is in the pot: stand by the stove and take it out when ready.
                    return held == ItemType.None ? stove : Disposal(side, held);
            }

            Station stepStation = StationFor(step.Kind, side);

            if (held == needed) return stepStation;
            if (held != ItemType.None) return Disposal(side, held);

            // Cooked soup still sits in the pot (progress already counts it): go take it out.
            if (stove != null && stove.StoredItem == needed) return stove;

            // Hands empty: the needed item lies on a station. On the board it may simply need chopping.
            Station holder = FindStationHolding(side, needed);
            return holder ?? stepStation;
        }

        private static Station StationFor(StepKind kind, ChefSide side)
        {
            switch (kind)
            {
                case StepKind.Chop: return Station.FindOnSide(side, StationKind.CuttingBoard);
                case StepKind.Plate: return Station.FindOnSide(side, StationKind.PlateStation);
                case StepKind.PutInPot: return Station.FindOnSide(side, StationKind.Stove);
                case StepKind.Deliver: return Station.FindOnSide(side, StationKind.DeliveryWindow);
                default: return null;
            }
        }

        private static Station FindStationHolding(ChefSide side, ItemType item)
        {
            foreach (Station station in Station.All)
                if (station.Side == side && station.StoredItem == item && station.Kind != StationKind.Stove)
                    return station;
            return null;
        }

        /// <summary>Where to drop an item that is in the way: the trash bin.</summary>
        private static Station Disposal(ChefSide side, ItemType held)
        {
            return Station.FindOnSide(side, StationKind.TrashBin);
        }

        /// <summary>A point on the floor right next to the station (stations hug the walls).</summary>
        private Vector2 StandPoint(Station station)
        {
            Vector2 floorCenter = new Vector2(_chef.Side == ChefSide.Player ? -5f : 5f, -1f);
            Vector2 toFloor = floorCenter - station.Position;
            Vector2 axis = Mathf.Abs(toFloor.x) > Mathf.Abs(toFloor.y)
                ? new Vector2(Mathf.Sign(toFloor.x), 0f)
                : new Vector2(0f, Mathf.Sign(toFloor.y));
            return station.Position + axis * 0.95f;
        }
    }
}
