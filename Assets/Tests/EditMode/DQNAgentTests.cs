using Game.AI;
using NUnit.Framework;

namespace Game.Tests
{
    public class DQNAgentTests
    {
        private static DQNConfig SmallConfig()
        {
            return new DQNConfig
            {
                InputSize = 4,
                HiddenLayers = new[] { 16, 16 },
                MinReplaySizeToTrain = 32,
                ReplayCapacity = 1000,
                LearningRate = 0.005f
            };
        }

        [Test]
        public void DefaultNetwork_HasArchitecture_Input_64_64_Actions()
        {
            var agent = new DQNAgent(new DQNConfig { InputSize = 20 }, 1);
            CollectionAssert.AreEqual(new[] { 20, 64, 64, OpponentActions.Count }, agent.OnlineNetwork.LayerSizes);
            Assert.AreEqual(1.0f, agent.Epsilon);
        }

        [Test]
        public void Epsilon_DecreasesEachRound_AndNeverGoesBelowMinimum()
        {
            var config = SmallConfig();
            var agent = new DQNAgent(config, 1);
            float previous = agent.Epsilon;

            for (int round = 0; round < 200; round++)
            {
                agent.EndRound(1, 0);
                Assert.LessOrEqual(agent.Epsilon, previous);
                Assert.GreaterOrEqual(agent.Epsilon, config.EpsilonMin);
                if (previous > config.EpsilonMin) Assert.Less(agent.Epsilon, previous);
                previous = agent.Epsilon;
            }
            Assert.AreEqual(config.EpsilonMin, agent.Epsilon, 1e-6f);
            Assert.AreEqual(200, agent.RoundsPlayed);
            Assert.AreEqual(200, agent.History.Count);
        }

        [Test]
        public void TrainStep_WithoutEnoughData_DoesNothing()
        {
            var agent = new DQNAgent(SmallConfig(), 1);
            agent.Remember(new float[4], 0, 1f, new float[4], true);
            Assert.IsNaN(agent.TrainStep());
            Assert.AreEqual(0, agent.TrainSteps);
        }

        [Test]
        public void TargetNetwork_IsSyncedEveryInterval()
        {
            var config = SmallConfig();
            config.TargetUpdateInterval = 10;
            var agent = new DQNAgent(config, 3);
            for (int i = 0; i < 64; i++)
                agent.Remember(new[] { i % 2, 0f, 0f, 1f }, i % 6, i % 2, new float[4], true);

            var probe = new[] { 1f, 0f, 0f, 1f };
            for (int i = 0; i < 9; i++) agent.TrainStep();
            CollectionAssert.AreNotEqual(agent.OnlineNetwork.Predict(probe), agent.TargetNetwork.Predict(probe));

            agent.TrainStep(); // 10th step => copy
            CollectionAssert.AreEqual(agent.OnlineNetwork.Predict(probe), agent.TargetNetwork.Predict(probe));
        }

        [Test]
        public void Agent_LearnsWhichActionIsRewarded()
        {
            // Context bandit: in state A action 2 pays, in state B action 4 pays.
            var agent = new DQNAgent(SmallConfig(), 11);
            var stateA = new[] { 1f, 0f, 0f, 0f };
            var stateB = new[] { 0f, 1f, 0f, 0f };
            var random = new System.Random(5);

            for (int i = 0; i < 1500; i++)
            {
                bool useA = random.Next(2) == 0;
                float[] state = useA ? stateA : stateB;
                int action = random.Next(OpponentActions.Count);
                float reward = action == (useA ? 2 : 4) ? 1f : -0.05f;
                agent.Remember(state, action, reward, state, true);
                agent.TrainAfterDecision();
            }

            Assert.AreEqual(2, agent.GreedyAction(stateA));
            Assert.AreEqual(4, agent.GreedyAction(stateB));
        }

        [Test]
        public void SelectAction_WithEpsilonZero_IsGreedy_AndStoresQValues()
        {
            var agent = new DQNAgent(SmallConfig(), 2) { Epsilon = 0f };
            var state = new[] { 0.3f, 0.1f, 0.9f, 0.5f };
            int action = agent.SelectAction(state);

            Assert.AreEqual(agent.GreedyAction(state), action);
            Assert.IsFalse(agent.LastActionWasRandom);
            Assert.AreEqual(OpponentActions.Count, agent.LastQValues.Count);
            Assert.AreEqual(1, agent.DecisionSteps);
        }
    }
}
