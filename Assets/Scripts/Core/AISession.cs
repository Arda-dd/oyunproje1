using System;
using Game.AI;
using Game.Gameplay;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Keeps the DQN agent alive across rounds (scene reloads) so learning carries over.
    /// Stage 4 adds the two modes and saving/loading on top of this.
    /// </summary>
    public static class AISession
    {
        private static DQNAgent s_agent;

        public static readonly RewardConfig RewardConfig = new RewardConfig();

        public static DQNAgent Agent => s_agent;

        public static DQNConfig CreateConfig()
        {
            return new DQNConfig { InputSize = ObservationBuilder.Size };
        }

        public static DQNAgent GetOrCreateAgent()
        {
            return s_agent ?? (s_agent = new DQNAgent(CreateConfig(), Environment.TickCount));
        }

        public static void SetAgent(DQNAgent agent)
        {
            s_agent = agent;
        }

        public static void Clear()
        {
            s_agent = null;
        }

        // Also clears state when "Enter Play Mode" runs without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_agent = null;
        }
    }
}
