using System;
using System.Collections.Generic;

namespace Game.AI
{
    /// <summary>
    /// Win-rate numbers for the AI statistics screen.
    /// </summary>
    public static class WinRateStats
    {
        /// <summary>
        /// AI win rate (0..1) over the last <paramref name="window"/> rounds, one value per round.
        /// </summary>
        public static List<float> RollingWinRate(IReadOnlyList<RoundRecord> history, int window)
        {
            var result = new List<float>();
            if (history == null || window <= 0) return result;

            int wins = 0;
            for (int i = 0; i < history.Count; i++)
            {
                if (history[i].aiWon) wins++;
                if (i >= window && history[i - window].aiWon) wins--;
                int count = Math.Min(i + 1, window);
                result.Add(wins / (float)count);
            }
            return result;
        }

        public static float OverallWinRate(IReadOnlyList<RoundRecord> history)
        {
            if (history == null || history.Count == 0) return 0f;
            int wins = 0;
            foreach (RoundRecord record in history)
                if (record.aiWon) wins++;
            return wins / (float)history.Count;
        }
    }
}