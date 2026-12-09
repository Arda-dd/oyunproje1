using System;
using Game.AI;

namespace Game.Gameplay
{
    /// <summary>
    /// Executes an action the brain already chose. Dispatch is a lookup table indexed by the
    /// action id, so there is no branching on which action to take here either.
    /// Stage 2: every handler is a stub; stage 3 fills in sabotage and ContinueCooking.
    /// </summary>
    public sealed class OpponentActionExecutor
    {
        private readonly Action[] _handlers = new Action[OpponentActions.Count];

        public OpponentActionExecutor()
        {
            _handlers[(int)OpponentAction.ContinueCooking] = () => { };
            _handlers[(int)OpponentAction.FlourThrow] = () => { };
            _handlers[(int)OpponentAction.Freeze] = () => { };
            _handlers[(int)OpponentAction.OilSpill] = () => { };
            _handlers[(int)OpponentAction.StealIngredient] = () => { };
            _handlers[(int)OpponentAction.Idle] = () => { };
        }

        public void Execute(OpponentAction action)
        {
            _handlers[(int)action]();
        }
    }
}
