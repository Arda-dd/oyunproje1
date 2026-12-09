using Game.AI;
using NUnit.Framework;

namespace Game.Tests
{
    public class DecisionTimerTests
    {
        [Test]
        public void OneSecond_GivesFourDecisions()
        {
            var timer = new DecisionTimer(0.25f);
            int total = 0;
            for (int frame = 0; frame < 60; frame++) total += timer.Tick(1f / 60f);
            Assert.That(total, Is.InRange(3, 4)); // float accumulation may land just under the 4th tick
            total += timer.Tick(0.01f);
            Assert.AreEqual(4, total);
        }

        [Test]
        public void Paused_ZeroDeltaTime_NoDecisionAndNoTraining()
        {
            var timer = new DecisionTimer(0.25f);
            var agent = new DQNAgent(new DQNConfig { InputSize = 4, MinReplaySizeToTrain = 32 }, 1);
            for (int i = 0; i < 64; i++) agent.Remember(new float[4], i % 6, 1f, new float[4], true);

            // Simulates the game loop while Time.timeScale == 0 (Time.deltaTime == 0).
            for (int frame = 0; frame < 1000; frame++)
            {
                int decisions = timer.Tick(0f);
                for (int d = 0; d < decisions; d++)
                {
                    agent.SelectAction(new float[4]);
                    agent.TrainAfterDecision();
                }
            }

            Assert.AreEqual(0, agent.DecisionSteps);
            Assert.AreEqual(0, agent.TrainSteps);
        }

        [Test]
        public void NegativeOrNaNDelta_IsIgnored()
        {
            var timer = new DecisionTimer(0.25f);
            Assert.AreEqual(0, timer.Tick(-5f));
            Assert.AreEqual(0, timer.Tick(float.NaN));
            Assert.AreEqual(1, timer.Tick(0.25f));
        }

        [Test]
        public void HugeDelta_IsCappedPerTick()
        {
            var timer = new DecisionTimer(0.25f, maxStepsPerTick: 4);
            Assert.AreEqual(4, timer.Tick(100f));
            Assert.LessOrEqual(timer.Tick(0f), 0);
        }
    }
}
