using System;

namespace Game.AI
{
    /// <summary>All DQN hyper-parameters in one place.</summary>
    [Serializable]
    public sealed class DQNConfig
    {
        /// <summary>Size of the observation vector (set by the game's observation builder).</summary>
        public int InputSize = 20;
        public int[] HiddenLayers = { 64, 64 };
        public int ActionCount = OpponentActions.Count;

        public float Gamma = 0.95f;
        public float LearningRate = 0.0005f;
        public LossType Loss = LossType.Huber;

        public int BatchSize = 32;
        public int TrainStepsPerDecision = 2;
        /// <summary>Target network is overwritten by the online network every N gradient updates.</summary>
        public int TargetUpdateInterval = 500;
        public int ReplayCapacity = 10000;
        /// <summary>No training until the buffer holds at least this many transitions.</summary>
        public int MinReplaySizeToTrain = 128;

        public float UntrainedStartEpsilon = 1.0f;
        public float PretrainedStartEpsilon = 0.1f;
        public float EpsilonMin = 0.05f;
        /// <summary>Multiplied into epsilon at the end of every round.</summary>
        public float EpsilonDecayPerRound = 0.92f;

        public float DecisionInterval = 0.25f;

        public int[] BuildLayerSizes()
        {
            var sizes = new int[HiddenLayers.Length + 2];
            sizes[0] = InputSize;
            for (int i = 0; i < HiddenLayers.Length; i++) sizes[i + 1] = HiddenLayers[i];
            sizes[sizes.Length - 1] = ActionCount;
            return sizes;
        }
    }
}
