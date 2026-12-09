using System;
using System.Collections.Generic;
using System.IO;

namespace Game.AI
{
    /// <summary>
    /// Deep Q-Network agent: online + target network, experience replay, epsilon-greedy policy.
    /// Pure C#, no UnityEngine dependency, no threads.
    /// </summary>
    public sealed class DQNAgent
    {
        private readonly DQNConfig _config;
        private readonly Random _random;

        // Pre-allocated training buffers
        private readonly Transition[] _batch;
        private readonly float[][] _batchInputs;
        private readonly float[][] _batchTargets;
        private readonly float[][] _batchMasks;
        private readonly float[] _lastQValues;

        public NeuralNetwork OnlineNetwork { get; }
        public NeuralNetwork TargetNetwork { get; }
        public ReplayBuffer Replay { get; }
        public DQNConfig Config => _config;

        public float Epsilon { get; set; }
        public int RoundsPlayed { get; private set; }
        public long TrainSteps { get; private set; }
        public long DecisionSteps { get; private set; }
        public float LastLoss { get; private set; } = float.NaN;
        public bool LastActionWasRandom { get; private set; }
        public List<RoundRecord> History { get; } = new List<RoundRecord>();

        /// <summary>Q-values computed by the last <see cref="SelectAction"/> call (for the AI panel).</summary>
        public IReadOnlyList<float> LastQValues => _lastQValues;

        public DQNAgent(DQNConfig config, int seed)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _random = new Random(seed);

            int[] sizes = config.BuildLayerSizes();
            OnlineNetwork = new NeuralNetwork(sizes, _random, config.LearningRate, config.Loss);
            TargetNetwork = new NeuralNetwork(sizes, _random, config.LearningRate, config.Loss);
            TargetNetwork.CopyParametersFrom(OnlineNetwork);
            Replay = new ReplayBuffer(config.ReplayCapacity);
            Epsilon = config.UntrainedStartEpsilon;

            _batch = new Transition[config.BatchSize];
            _batchInputs = new float[config.BatchSize][];
            _batchTargets = new float[config.BatchSize][];
            _batchMasks = new float[config.BatchSize][];
            for (int i = 0; i < config.BatchSize; i++)
            {
                _batchTargets[i] = new float[config.ActionCount];
                _batchMasks[i] = new float[config.ActionCount];
            }
            _lastQValues = new float[config.ActionCount];
        }

        /// <summary>Q-values of the online network for a state (fresh array).</summary>
        public float[] GetQValues(float[] state)
        {
            return OnlineNetwork.Predict(state);
        }

        public int GreedyAction(float[] state)
        {
            return ArgMax(OnlineNetwork.Forward(state));
        }

        /// <summary>Epsilon-greedy action selection. Counts as one decision step.</summary>
        public int SelectAction(float[] state)
        {
            DecisionSteps++;
            float[] q = OnlineNetwork.Forward(state);
            Array.Copy(q, _lastQValues, _lastQValues.Length);

            LastActionWasRandom = _random.NextDouble() < Epsilon;
            return LastActionWasRandom ? _random.Next(_config.ActionCount) : ArgMax(q);
        }

        public void Remember(float[] state, int action, float reward, float[] nextState, bool done)
        {
            Replay.Add(state, action, reward, nextState, done);
        }

        public bool CanTrain => Replay.Count >= Math.Max(_config.BatchSize, _config.MinReplaySizeToTrain);

        /// <summary>
        /// One minibatch gradient update. Returns the loss, or NaN when there is not enough data yet.
        /// </summary>
        public float TrainStep()
        {
            if (!CanTrain) return float.NaN;

            Replay.Sample(_random, _batch);
            for (int i = 0; i < _batch.Length; i++)
            {
                Transition t = _batch[i];
                _batchInputs[i] = t.State;

                float maxNext = 0f;
                if (!t.Done)
                {
                    float[] nextQ = TargetNetwork.Forward(t.NextState);
                    maxNext = nextQ[ArgMax(nextQ)];
                }

                float[] target = _batchTargets[i];
                float[] mask = _batchMasks[i];
                Array.Clear(target, 0, target.Length);
                Array.Clear(mask, 0, mask.Length);
                target[t.Action] = t.Reward + _config.Gamma * maxNext;
                mask[t.Action] = 1f;
            }

            LastLoss = OnlineNetwork.TrainBatch(_batchInputs, _batchTargets, _batchMasks);
            TrainSteps++;
            if (TrainSteps % _config.TargetUpdateInterval == 0)
                TargetNetwork.CopyParametersFrom(OnlineNetwork);
            return LastLoss;
        }

        /// <summary>Runs <see cref="DQNConfig.TrainStepsPerDecision"/> minibatch updates.</summary>
        public void TrainAfterDecision()
        {
            for (int i = 0; i < _config.TrainStepsPerDecision; i++)
                TrainStep();
        }

        public void DecayEpsilon()
        {
            Epsilon = Math.Max(_config.EpsilonMin, Epsilon * _config.EpsilonDecayPerRound);
        }

        /// <summary>Call once at the end of every round: logs the result and decays epsilon.</summary>
        public void EndRound(int aiScore, int playerScore)
        {
            RoundsPlayed++;
            History.Add(new RoundRecord
            {
                round = RoundsPlayed,
                aiWon = aiScore > playerScore,
                draw = aiScore == playerScore,
                aiScore = aiScore,
                playerScore = playerScore,
                epsilon = Epsilon
            });
            DecayEpsilon();
        }

        /// <summary>Clears round count, step counters and history; keeps the weights.</summary>
        public void ResetBookkeeping()
        {
            RoundsPlayed = 0;
            TrainSteps = 0;
            DecisionSteps = 0;
            History.Clear();
        }

        public ModelSaveData ToSaveData(string mode)
        {
            return new ModelSaveData
            {
                mode = mode ?? "",
                layerSizes = OnlineNetwork.LayerSizes,
                weightsBase64 = WeightCodec.Encode(OnlineNetwork.GetParameters()),
                epsilon = Epsilon,
                roundsPlayed = RoundsPlayed,
                trainSteps = TrainSteps,
                history = new List<RoundRecord>(History)
            };
        }

        /// <summary>Restores weights, epsilon, round count and history. Throws if shapes differ.</summary>
        public void LoadFromSaveData(ModelSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            int[] expected = OnlineNetwork.LayerSizes;
            if (data.layerSizes == null || data.layerSizes.Length != expected.Length)
                throw new InvalidDataException("Saved model has a different number of layers.");
            for (int i = 0; i < expected.Length; i++)
                if (data.layerSizes[i] != expected[i])
                    throw new InvalidDataException(
                        $"Saved model layer {i} has size {data.layerSizes[i]}, expected {expected[i]}.");

            float[] parameters = WeightCodec.Decode(data.weightsBase64);
            OnlineNetwork.SetParameters(parameters);
            OnlineNetwork.ResetOptimizerState();
            TargetNetwork.CopyParametersFrom(OnlineNetwork);

            Epsilon = data.epsilon;
            RoundsPlayed = data.roundsPlayed;
            TrainSteps = data.trainSteps;
            History.Clear();
            if (data.history != null) History.AddRange(data.history);
        }

        private static int ArgMax(float[] values)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
                if (values[i] > values[best]) best = i;
            return best;
        }
    }
}
