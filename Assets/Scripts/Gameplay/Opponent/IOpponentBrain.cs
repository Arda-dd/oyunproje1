using System;
using Game.AI;

namespace Game.Gameplay
{
    /// <summary>
    /// Whatever decides the AI chef's next action. The opponent's own classes never decide;
    /// they only ask the brain and execute the answer.
    /// </summary>
    public interface IOpponentBrain
    {
        OpponentAction ChooseAction(float[] observation);
    }

    /// <summary>Stage-2 placeholder brain: uniformly random actions (replaced by the DQN in stage 3).</summary>
    public sealed class RandomOpponentBrain : IOpponentBrain
    {
        private readonly Random _random;

        public RandomOpponentBrain(int seed)
        {
            _random = new Random(seed);
        }

        public OpponentAction ChooseAction(float[] observation)
        {
            return (OpponentAction)_random.Next(OpponentActions.Count);
        }
    }
}
