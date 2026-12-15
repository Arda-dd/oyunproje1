using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ReverseControlsTests
    {
        [Test]
        public void ReverseControls_IsWasted_WhenPlayerIsAlreadyFrozen()
        {
            var player = new GameObject("Player");
            var system = new GameObject("SabotageSystem");
            try
            {
                var status = player.AddComponent<ChefStatus>();
                var sabotage = system.AddComponent<SabotageSystem>();
                typeof(SabotageSystem).GetField("target", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(sabotage, status);

                status.ApplyFreeze(2f);

                Assert.AreEqual(ActionOutcome.Wasted, sabotage.TryReverseControls());
                Assert.IsFalse(status.IsReversed);
                Assert.IsFalse(sabotage.Cooldowns.IsReady(SabotageType.ReverseControls));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(system);
            }
        }
    }
}