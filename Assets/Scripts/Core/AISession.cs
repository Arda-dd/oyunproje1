using System;
using Game.AI;
using Game.Gameplay;
using UnityEngine;
using Game.AI.Persistence;

namespace Game.Core
{
    /// <summary>
    /// Keeps the DQN agent alive across rounds (scene reloads) so learning carries over.
    /// Stage 4 adds the two modes and saving/loading on top of this.
    /// </summary>
    public static class AISession
    {
        private static DQNAgent s_agent;
        private static AIModelStore s_store;
        // False for agents handed in from outside (training keeps its own files).
        private static bool s_savesProgress = true;
        /// <summary> </summary>
        public static AIMode Mode {get;private set; } = AIMode.Untrained;
        public static AIModelStore Store => s_store ?? (s_store = AIModelStoreFactory.CreateDefault(CreateConfig()));

        public static readonly RewardConfig RewardConfig = new RewardConfig();

        public static DQNAgent Agent => s_agent;

        public static DQNConfig CreateConfig()
        {
            return new DQNConfig { InputSize = ObservationBuilder.Size };
        }

        public static DQNAgent GetOrCreateAgent()
        {
            return s_agent ?? (s_agent = Store.LoadOrCreate(Mode, Environment.TickCount));
        }

        /// <summary>Uses an agent owned by someone else (training); its progress is not saved to a mode file.</summary>
        public static void SetAgent(DQNAgent agent)
        {
            s_agent = agent;
            s_savesProgress = false;
        }

        public static void Clear()
        {
            s_agent = null;
            s_savesProgress = true;
        }
        /// <summary>
        /// Called by the main menu buttons
        /// </summary>
        public static void StartSession(AIMode mode)
        {
            Mode = mode;
            s_agent = null;
            s_savesProgress = true;
        }

        /// <summary>
        /// Saves the current agent to its own mode s file
        /// </summary>
        public static void SaveProgress()
        {
            if (s_savesProgress && s_agent != null) Store.Save(Mode, s_agent);
        }

        /// <summary>
        /// "Eğitimsiz İlerlemeyi Sıfırla" Button
        /// </summary>
        public static void ResetUntrainedProgress()
        {
            Store.ResetProgress(AIMode.Untrained);
            if(Mode == AIMode.Untrained) s_agent = null;
        }


        // Also clears state when "Enter Play Mode" runs without a domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_agent = null;
            s_savesProgress = true;
        }
    }
}
