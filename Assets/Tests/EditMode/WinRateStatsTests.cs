using System.Collections.Generic;
using Game.AI;
using NUnit.Framework;

namespace Game.Tests
{
    public class WinRateStatsTests
    {
        private static List<RoundRecord> Rounds(params bool[] aiWon)
        {
            var list = new List<RoundRecord>();
            for (int i = 0; i < aiWon.Length; i++)
                list.Add(new RoundRecord { round = i + 1, aiWon = aiWon[i] });
            return list;
        }

        [Test]
        public void RollingWinRate_UsesOnlyTheLastWindowRounds()
        {
            List<float> rates = WinRateStats.RollingWinRate(Rounds(false, false, true, true), 2);
            CollectionAssert.AreEqual(new[] { 0f, 0f, 0.5f, 1f }, rates);
        }

        [Test]
        public void OverallWinRate_CountsWins_AndIsZeroForEmptyHistory()
        {
            Assert.AreEqual(0.5f, WinRateStats.OverallWinRate(Rounds(true, false, true, false)));
            Assert.AreEqual(0f, WinRateStats.OverallWinRate(new List<RoundRecord>()));
        }
    }
}