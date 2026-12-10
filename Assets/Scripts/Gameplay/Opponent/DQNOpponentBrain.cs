using System;
using Game.AI;

namespace Game.Gameplay
{
    /// <summary>
    /// The DQN makes every decision. Each call: store (previous state, previous action, reward
    /// collected since then, current state), pick a new action epsilon-greedily, then train on
    /// replayed minibatches. Learning continues while the game is played.
    /// </summary>
    public sealed class DQNOpponentBrain : IOpponentBrain
    {
        private readonly float[] _previousObservation;
        private int _previousAction = -1;

        public DQNAgent Agent { get; }
        public RewardCalculator Rewards { get; }
        /// <summary>False = play greedily from the current weights without updating them.</summary>
        public bool LearningEnabled { get; set; } = true;
        public float LastReward { get; private set; }

        public DQNOpponentBrain(DQNAgent agent, RewardCalculator rewards)
        {
            Agent = agent ?? throw new ArgumentNullException(nameof(agent));
            Rewards = rewards ?? throw new ArgumentNullException(nameof(rewards));
            _previousObservation = new float[agent.Config.InputSize];
        }

        public OpponentAction ChooseAction(float[] observation)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));

            LastReward = Rewards.Consume();
            if (LearningEnabled && _previousAction >= 0)
                Agent.Remember(_previousObservation, _previousAction, LastReward, observation, false);

            int action = Agent.SelectAction(observation);

            if (LearningEnabled) Agent.TrainAfterDecision();

            Array.Copy(observation, _previousObservation, _previousObservation.Length);
            _previousAction = action;
            return (OpponentAction)action;
        }

        public void EndRound(float[] finalObservation, int aiScore, int playerScore)
        {
            Rewards.AddRoundResult(aiScore, playerScore);
            LastReward = Rewards.Consume();
            if (LearningEnabled && _previousAction >= 0 && finalObservation != null)
            {
                Agent.Remember(_previousObservation, _previousAction, LastReward, finalObservation, true);
                Agent.TrainAfterDecision();
            }
            if (LearningEnabled) Agent.EndRound(aiScore, playerScore);
            _previousAction = -1;
            Rewards.ResetRound();
        }
    }
}
