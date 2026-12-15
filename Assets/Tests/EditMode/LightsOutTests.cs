using Game.AI;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public class LightsOutTests
    {
        [Test]
        public void LightsOut_IsActionSevenOfEight()
        {
            Assert.AreEqual(7, (int)OpponentAction.LightsOut);
            Assert.AreEqual(8, OpponentActions.Count);
        }

        [Test]
        public void LightsOut_HasItsOwnCooldown()
        {
            var cooldowns = new SabotageCooldowns(new SabotageSettings { LightsOutCooldown = 15f });
            Assert.IsTrue(cooldowns.TryUse(SabotageType.LightsOut));
            Assert.IsFalse(cooldowns.TryUse(SabotageType.LightsOut), "Second use before the cooldown is wasted.");
            Assert.IsTrue(cooldowns.IsReady(SabotageType.ReverseControls), "Other sabotages are not affected.");

            cooldowns.Tick(15f);
            Assert.IsTrue(cooldowns.TryUse(SabotageType.LightsOut));
        }

        [Test]
        public void LightsOut_HitOnlyWhilePlayerWalks()
        {
            Assert.AreEqual(ActionOutcome.Hit, SabotageRules.LightsOutOutcome(3f));
            Assert.AreEqual(ActionOutcome.Neutral, SabotageRules.LightsOutOutcome(0f));
        }

        [Test]
        public void Observation_HasLightsInputsAtTheEnd()
        {
            Assert.AreEqual(27, ObservationBuilder.Size);
            float[] values = ObservationBuilder.Build(new ObservationInputs { LightsOutCooldown = 0.5f, PlayerInDark = true });
            Assert.AreEqual(0.5f, values[25], 1e-6f);
            Assert.AreEqual(1f, values[26], 1e-6f);
            Assert.AreEqual("player_dark", ObservationBuilder.Names[26]);
        }
    }
}
