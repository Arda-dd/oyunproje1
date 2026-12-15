using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Gameplay
{
    /// <summary>
    /// Executes the sabotages against the player and keeps their cooldowns.
    /// An action used while on cooldown is wasted (the AI gets a small penalty) — never masked.
    /// </summary>
    public sealed class SabotageSystem : MonoBehaviour
    {
        [SerializeField] private SabotageSettings settings = new SabotageSettings();
        [SerializeField] private ChefStatus target;
        [SerializeField] private OilSlick oilSlickPrefab;
        [Tooltip("World-space area of the target's floor where oil may land.")]
        [SerializeField] private Rect oilArea = new Rect(-9.2f, -4.0f, 7.6f, 6.0f);
        [SerializeField] private float minDistanceFromStations = 1.1f;

        private SabotageCooldowns _cooldowns;

        public SabotageSettings Settings => settings;
        public SabotageCooldowns Cooldowns => _cooldowns ?? (_cooldowns = new SabotageCooldowns(settings));
        public ChefStatus Target => target;
        public bool OilActive => OilSlick.ActiveCount > 0;

        /// <summary>A sabotage was attempted (type, outcome). Used for sounds, animation and UI.</summary>
        public event Action<SabotageType, ActionOutcome> SabotageAttempted;
        /// <summary>The player stepped on a slick (delayed "hit" for OilSpill).</summary>
        public event Action OilStepped;

        private void Update()
        {
            Cooldowns.Tick(Time.deltaTime);
        }

        public ActionOutcome TryFlour()
        {
            if (!Use(SabotageType.FlourThrow)) return Report(SabotageType.FlourThrow, ActionOutcome.Wasted);
            target.ApplyFlour(settings.FlourDuration);
            return Report(SabotageType.FlourThrow, ActionOutcome.Hit);
        }

        public ActionOutcome TryFreeze()
        {
            if (!Use(SabotageType.Freeze)) return Report(SabotageType.Freeze, ActionOutcome.Wasted);
            target.ApplyFreeze(settings.FreezeDuration);
            return Report(SabotageType.Freeze, ActionOutcome.Hit);
        }
        public ActionOutcome TryReverseControls()
        {
            if (!Use(SabotageType.ReverseControls)) return Report(SabotageType.ReverseControls, ActionOutcome.Wasted);
            if (target.IsFrozen || target.IsReversed) return Report(SabotageType.ReverseControls, ActionOutcome.Wasted);
            target.ApplyReverse(settings.ReverseControlsDuration);
            return Report(SabotageType.ReverseControls, ActionOutcome.Hit);
        }

        /// <summary>
        /// Turns the lights off on the player's side. Wasted on cooldown or if it is already dark;
        /// otherwise Hit while the player walks and Neutral while they stand (see SabotageRules).
        /// </summary>
        public ActionOutcome TryLightsOut()
        {
            if (target == null || target.IsInDark || !Use(SabotageType.LightsOut))
                return Report(SabotageType.LightsOut, ActionOutcome.Wasted);

            float playerSpeed = target.Chef.Velocity.magnitude;
            target.ApplyDarkness(settings.LightsOutDuration);
            return Report(SabotageType.LightsOut, SabotageRules.LightsOutOutcome(playerSpeed));
        }

        /// <summary>Placing oil is neutral; the hit reward comes when the player steps on it.</summary>
        public ActionOutcome TryOilSpill()
        {
            if (!Use(SabotageType.OilSpill) || oilSlickPrefab == null)
                return Report(SabotageType.OilSpill, ActionOutcome.Wasted);

            OilSlick slick = Instantiate(oilSlickPrefab, FindOilPosition(), Quaternion.identity);
            slick.Initialize(settings.OilLifetime);
            slick.FirstContact += _ => OilStepped?.Invoke();
            return Report(SabotageType.OilSpill, ActionOutcome.Neutral);
        }

        /// <summary>Destroys the ingredient in the player's hand, else one on their board/counter.</summary>
        public ActionOutcome TrySteal()
        {
            if (!Use(SabotageType.StealIngredient)) return Report(SabotageType.StealIngredient, ActionOutcome.Wasted);

            if (target.Chef.TryDestroyHeldIngredient()) return Report(SabotageType.StealIngredient, ActionOutcome.Hit);
            foreach (Station station in Station.All)
                if (station.Side == target.Chef.Side && station.TryDestroyStoredIngredient())
                    return Report(SabotageType.StealIngredient, ActionOutcome.Hit);

            return Report(SabotageType.StealIngredient, ActionOutcome.Wasted);
        }

        /// <summary>True if StealIngredient would currently find something to destroy.</summary>
        public bool StealTargetExists()
        {
            if (target == null) return false;
            if (ItemTypes.IsIngredient(target.Chef.HeldItem)) return true;
            foreach (Station station in Station.All)
                if (station.Side == target.Chef.Side && ItemTypes.IsIngredient(station.StoredItem))
                    return true;
            return false;
        }

        private bool Use(SabotageType type) => target != null && Cooldowns.TryUse(type);

        private ActionOutcome Report(SabotageType type, ActionOutcome outcome)
        {
            SabotageAttempted?.Invoke(type, outcome);
            return outcome;
        }

        private Vector2 FindOilPosition()
        {
            Vector2 candidate = oilArea.center;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                candidate = new Vector2(Random.Range(oilArea.xMin, oilArea.xMax), Random.Range(oilArea.yMin, oilArea.yMax));
                if (IsClearOfStations(candidate)) return candidate;
            }
            return candidate;
        }

        private bool IsClearOfStations(Vector2 point)
        {
            foreach (Station station in Station.All)
                if (Vector2.Distance(point, station.Position) < minDistanceFromStations) return false;
            return true;
        }
    }
}
