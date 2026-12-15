using System;
using Game.AI;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Executes an action the model already chose. Dispatch is a table indexed by the action id,
    /// so nothing here branches on which action to take.
    /// Each action also sets the per-frame behaviour until the next decision:
    /// ContinueCooking → walk/cook, everything else → stand still.
    /// </summary>
    public sealed class OpponentActionExecutor
    {
        private readonly Func<ActionOutcome>[] _handlers = new Func<ActionOutcome>[OpponentActions.Count];
        private readonly CookingRoutine _cooking;
        private readonly Chef _chef;
        private readonly Action<float> _cookBehaviour;
        private readonly Action<float> _standBehaviour;

        /// <summary>Runs every frame between decisions.</summary>
        public Action<float> PerFrame { get; private set; }
        public CookingRoutine Cooking => _cooking;

        public OpponentActionExecutor(Chef chef, SabotageSystem sabotage)
        {
            _chef = chef;
            _cooking = new CookingRoutine(chef);
            _cookBehaviour = _cooking.Tick;
            _standBehaviour = _ => _chef.SetMoveInput(Vector2.zero);
            PerFrame = _standBehaviour;

            _handlers[(int)OpponentAction.ContinueCooking] = () => Behave(_cookBehaviour, ActionOutcome.Neutral);
            _handlers[(int)OpponentAction.FlourThrow] = () => Behave(_standBehaviour, sabotage.TryFlour());
            _handlers[(int)OpponentAction.Freeze] = () => Behave(_standBehaviour, sabotage.TryFreeze());
            _handlers[(int)OpponentAction.OilSpill] = () => Behave(_standBehaviour, sabotage.TryOilSpill());
            _handlers[(int)OpponentAction.StealIngredient] = () => Behave(_standBehaviour, sabotage.TrySteal());
            _handlers[(int)OpponentAction.Idle] = () => Behave(_standBehaviour, ActionOutcome.Neutral);
            _handlers[(int)OpponentAction.ReverseControls] = () => Behave(_standBehaviour, sabotage.TryReverseControls());
            _handlers[(int)OpponentAction.LightsOut] = () => Behave(_standBehaviour, sabotage.TryLightsOut());
        }

        public ActionOutcome Execute(OpponentAction action)
        {
            return _handlers[(int)action]();
        }

        private ActionOutcome Behave(Action<float> behaviour, ActionOutcome outcome)
        {
            PerFrame = behaviour;
            return outcome;
        }
    }
}
