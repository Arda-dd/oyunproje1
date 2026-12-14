using System.Collections.Generic;
using Game.AI;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public class RewardCalculatorTests
    {
        [Test]
        public void DefaultValues_MatchSpecification()
        {
            var calc = new RewardCalculator(new RewardConfig());
            Assert.AreEqual(1.0f, calc.ValueOf(RewardEvent.OwnDelivery));
            Assert.AreEqual(-1.0f, calc.ValueOf(RewardEvent.PlayerDelivery));
            Assert.AreEqual(0.3f, calc.ValueOf(RewardEvent.SabotageHit));
            Assert.AreEqual(-0.05f, calc.ValueOf(RewardEvent.WastedAction));
            Assert.AreEqual(-0.5f, calc.ValueOf(RewardEvent.OwnFoodBurned));
            Assert.AreEqual(5f, calc.ValueOf(RewardEvent.RoundWon));
            Assert.AreEqual(-5f, calc.ValueOf(RewardEvent.RoundLost));
        }

        [Test]
        public void Rewards_Accumulate_AndConsumeResetsPending()
        {
            var calc = new RewardCalculator(new RewardConfig());
            calc.Add(RewardEvent.OwnDelivery);
            calc.Add(RewardEvent.SabotageHit);
            calc.Add(RewardEvent.WastedAction);

            Assert.AreEqual(1.25f, calc.Consume(), 1e-6f);
            Assert.AreEqual(0f, calc.Pending);
            Assert.AreEqual(1.25f, calc.RoundTotal, 1e-6f);

            calc.Add(RewardEvent.OwnFoodBurned);
            Assert.AreEqual(-0.5f, calc.Consume(), 1e-6f);
            Assert.AreEqual(0.75f, calc.RoundTotal, 1e-6f);
        }

        [Test]
        public void RoundResult_GivesWinLossOrDraw()
        {
            var calc = new RewardCalculator(new RewardConfig());
            calc.AddRoundResult(30, 10);
            Assert.AreEqual(5f, calc.Consume());
            calc.AddRoundResult(10, 30);
            Assert.AreEqual(-5f, calc.Consume());
            calc.AddRoundResult(20, 20);
            Assert.AreEqual(0f, calc.Consume());
        }

        [Test]
        public void CustomConfig_IsRespected()
        {
            var calc = new RewardCalculator(new RewardConfig { SabotageHit = 0.7f });
            calc.Add(RewardEvent.SabotageHit);
            Assert.AreEqual(0.7f, calc.Consume(), 1e-6f);
        }
    }

    public class SabotageCooldownTests
    {
        [Test]
        public void Cooldown_BlocksReuse_UntilItExpires()
        {
            var cooldowns = new SabotageCooldowns(new SabotageSettings { FreezeCooldown = 10f });
            Assert.IsTrue(cooldowns.TryUse(SabotageType.Freeze));
            Assert.IsFalse(cooldowns.TryUse(SabotageType.Freeze));
            Assert.AreEqual(1f, cooldowns.Normalized(SabotageType.Freeze));

            cooldowns.Tick(5f);
            Assert.AreEqual(0.5f, cooldowns.Normalized(SabotageType.Freeze), 1e-6f);
            Assert.IsFalse(cooldowns.TryUse(SabotageType.Freeze));

            cooldowns.Tick(5f);
            Assert.IsTrue(cooldowns.IsReady(SabotageType.Freeze));
            Assert.IsTrue(cooldowns.TryUse(SabotageType.Freeze));
        }

        [Test]
        public void Cooldowns_AreIndependent_AndPausedTickDoesNothing()
        {
            var cooldowns = new SabotageCooldowns(new SabotageSettings());
            cooldowns.TryUse(SabotageType.FlourThrow);
            Assert.IsTrue(cooldowns.IsReady(SabotageType.OilSpill));
            cooldowns.Tick(0f);
            Assert.AreEqual(1f, cooldowns.Normalized(SabotageType.FlourThrow));
        }
        
        [Test]
        public void ReverseControls_HasItsOwnCooldown()
        {
            var cooldowns = new SabotageCooldowns( new SabotageSettings {ReverseControlsCooldown = 10f});
            Assert.IsTrue(cooldowns.TryUse(SabotageType.ReverseControls));
            Assert.IsFalse(cooldowns.TryUse(SabotageType.ReverseControls));
            Assert.IsTrue(cooldowns.IsReady(SabotageType.Freeze));
            cooldowns.Tick(10f);
            Assert.IsTrue(cooldowns.TryUse(SabotageType.ReverseControls));
        }

        [Test]
        public void ActionCount_MatchesEnum()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(OpponentAction)).Length, OpponentActions.Count);
        }
    }

    

    public class ObservationBuilderTests
    {
        [Test]
        public void Size_MatchesNamesAndNetworkInput()
        {
            Assert.AreEqual(ObservationBuilder.Size, ObservationBuilder.Names.Length);
            var agent = new DQNAgent(new DQNConfig { InputSize = ObservationBuilder.Size }, 1);
            Assert.AreEqual(OpponentActions.Count, agent.GetQValues(ObservationBuilder.Build(new ObservationInputs())).Length);
        }

        [Test]
        public void AllValues_StayInRange_EvenForExtremeInputs()
        {
            var extreme = new ObservationInputs
            {
                OwnRecipeProgress = 5f, PlayerRecipeProgress = -3f, OwnScore = 10000, PlayerScore = -50,
                RemainingTimeNormalized = float.NaN, FlourCooldown = 2f, OwnPotTimeUntilBurn = -4f,
                PlayerHoldingFinalDish = true, PlayerDistanceToDelivery = 1000f
            };
            foreach (float value in ObservationBuilder.Build(extreme))
                Assert.That(value, Is.InRange(-1f, 1f));
        }

        [Test]
        public void KeyFeatures_AreEncodedAsExpected()
        {
            float[] v = ObservationBuilder.Build(new ObservationInputs
            {
                OwnScore = 25, PlayerScore = 50, RemainingTimeNormalized = 0.5f,
                OwnPotTimeUntilBurn = float.PositiveInfinity, PlayerFrozen = true,
                PlayerHoldingFinalDish = true, PlayerDistanceToDelivery = 0f
            });
            int Index(string name) => System.Array.IndexOf(ObservationBuilder.Names, name);

            Assert.AreEqual(0.25f, v[Index("own_score")], 1e-6f);
            Assert.AreEqual(-0.5f, v[Index("score_diff")], 1e-6f);
            Assert.AreEqual(0.5f, v[Index("time_left")], 1e-6f);
            Assert.AreEqual(1f, v[Index("own_pot_burn_time")]);
            Assert.AreEqual(1f, v[Index("player_frozen")]);
            Assert.AreEqual(1f, v[Index("player_near_delivery")]);
        }
    }

    public class DQNOpponentBrainTests
    {
        private static DQNOpponentBrain CreateBrain(out DQNAgent agent)
        {
            agent = new DQNAgent(new DQNConfig { InputSize = 3, HiddenLayers = new[] { 8, 8 } }, 1);
            return new DQNOpponentBrain(agent, new RewardCalculator(new RewardConfig()));
        }

        [Test]
        public void RewardsBetweenDecisions_AreCreditedToPreviousAction()
        {
            DQNOpponentBrain brain = CreateBrain(out DQNAgent agent);
            OpponentAction first = brain.ChooseAction(new[] { 0.1f, 0.2f, 0.3f });
            Assert.AreEqual(0, agent.Replay.Count, "No transition before a second state exists.");

            brain.Rewards.Add(RewardEvent.OwnDelivery);
            brain.Rewards.Add(RewardEvent.WastedAction);
            brain.ChooseAction(new[] { 0.4f, 0.5f, 0.6f });

            Assert.AreEqual(1, agent.Replay.Count);
            Transition t = agent.Replay.GetChronological(0);
            Assert.AreEqual((int)first, t.Action);
            Assert.AreEqual(0.95f, t.Reward, 1e-6f);
            CollectionAssert.AreEqual(new[] { 0.1f, 0.2f, 0.3f }, t.State);
            CollectionAssert.AreEqual(new[] { 0.4f, 0.5f, 0.6f }, t.NextState);
            Assert.IsFalse(t.Done);
        }

        [Test]
        public void EndRound_StoresTerminalTransitionWithWinReward_AndDecaysEpsilon()
        {
            DQNOpponentBrain brain = CreateBrain(out DQNAgent agent);
            brain.ChooseAction(new[] { 0f, 0f, 0f });
            float epsilonBefore = agent.Epsilon;

            brain.EndRound(new[] { 1f, 1f, 1f }, aiScore: 40, playerScore: 10);

            Transition t = agent.Replay.GetChronological(agent.Replay.Count - 1);
            Assert.IsTrue(t.Done);
            Assert.AreEqual(5f, t.Reward, 1e-6f);
            Assert.AreEqual(1, agent.RoundsPlayed);
            Assert.IsTrue(agent.History[0].aiWon);
            Assert.Less(agent.Epsilon, epsilonBefore);
            Assert.AreEqual(0f, brain.Rewards.RoundTotal);
        }

        [Test]
        public void NextRound_DoesNotLinkToLastRoundsState()
        {
            DQNOpponentBrain brain = CreateBrain(out DQNAgent agent);
            brain.ChooseAction(new[] { 0f, 0f, 0f });
            brain.EndRound(new[] { 1f, 1f, 1f }, 0, 0);
            int count = agent.Replay.Count;

            brain.ChooseAction(new[] { 0.5f, 0.5f, 0.5f });
            Assert.AreEqual(count, agent.Replay.Count);
        }
    }

    public class DecisionLoopTests
    {
        private sealed class CountingBrain : IOpponentBrain
        {
            public int Calls;
            public OpponentAction ChooseAction(float[] observation) { Calls++; return OpponentAction.Freeze; }
            public void EndRound(float[] finalObservation, int aiScore, int playerScore) { }
        }

        [Test]
        public void Paused_NoObservationNoDecisionNoExecution()
        {
            var brain = new CountingBrain();
            int observed = 0, executed = 0;
            var loop = new DecisionLoop(0.25f, brain, () => { observed++; return new float[1]; }, _ => executed++);

            for (int frame = 0; frame < 500; frame++) loop.Tick(0f); // Time.timeScale = 0

            Assert.AreEqual(0, brain.Calls);
            Assert.AreEqual(0, observed);
            Assert.AreEqual(0, executed);
        }

        [Test]
        public void Paused_DQNBrainDoesNotTrain()
        {
            var agent = new DQNAgent(new DQNConfig { InputSize = 2, HiddenLayers = new[] { 8, 8 }, MinReplaySizeToTrain = 32 }, 3);
            for (int i = 0; i < 64; i++) agent.Remember(new float[2], i % 6, 1f, new float[2], false);
            var brain = new DQNOpponentBrain(agent, new RewardCalculator(new RewardConfig()));
            var loop = new DecisionLoop(0.25f, brain, () => new float[2], _ => { });

            for (int frame = 0; frame < 500; frame++) loop.Tick(0f);
            Assert.AreEqual(0, agent.TrainSteps);
            Assert.AreEqual(0, agent.DecisionSteps);

            loop.Tick(0.25f); // unpaused: exactly one decision with two minibatch updates
            Assert.AreEqual(1, agent.DecisionSteps);
            Assert.AreEqual(2, agent.TrainSteps);
        }

        [Test]
        public void RunningAtFourDecisionsPerSecond()
        {
            var brain = new CountingBrain();
            var executed = new List<OpponentAction>();
            var loop = new DecisionLoop(0.25f, brain, () => new float[1], executed.Add);
            for (int frame = 0; frame < 120; frame++) loop.Tick(1f / 60f);
            Assert.That(brain.Calls, Is.InRange(7, 8));
            Assert.AreEqual(brain.Calls, executed.Count);
            Assert.AreEqual(OpponentAction.Freeze, loop.LastAction);
        }
    }
}
