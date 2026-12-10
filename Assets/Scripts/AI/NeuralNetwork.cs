using System;
using System.Collections.Generic;

namespace Game.AI
{
    public enum LossType
    {
        MeanSquaredError,
        Huber
    }

    /// <summary>
    /// Fully connected feed-forward network written from scratch.
    /// Hidden layers use ReLU, the output layer is linear.
    /// Training: backpropagation + Adam optimizer, MSE or Huber loss.
    /// Single-threaded and allocation-free in the hot path (WebGL friendly).
    /// </summary>
    public sealed class NeuralNetwork
    {
        private readonly int[] _layerSizes;

        // _weights[l] has shape [out, in] stored row-major: index = o * in + i
        private readonly float[][] _weights;
        private readonly float[][] _biases;

        // Adam moment estimates
        private readonly float[][] _mW, _vW, _mB, _vB;

        // Gradient accumulators for one batch
        private readonly float[][] _gW, _gB;

        // Forward pass buffers: _activations[0] = input, _activations[L] = output
        private readonly float[][] _activations;
        // Pre-activation values for each non-input layer (index l-1 for layer l)
        private readonly float[][] _preActivations;
        // Error signal (dL/dz) per non-input layer
        private readonly float[][] _deltas;

        private long _adamStep;

        public float LearningRate { get; set; }
        public float Beta1 { get; set; } = 0.9f;
        public float Beta2 { get; set; } = 0.999f;
        public float Epsilon { get; set; } = 1e-8f;
        public float HuberDelta { get; set; } = 1f;
        /// <summary>Global gradient-norm clipping. Values &lt;= 0 disable it.</summary>
        public float GradientClipNorm { get; set; } = 10f;
        public LossType Loss { get; set; }

        public int InputSize => _layerSizes[0];
        public int OutputSize => _layerSizes[_layerSizes.Length - 1];
        public int LayerCount => _layerSizes.Length;
        public int[] LayerSizes => (int[])_layerSizes.Clone();

        public NeuralNetwork(int[] layerSizes, Random random, float learningRate = 0.001f,
            LossType loss = LossType.MeanSquaredError)
        {
            if (layerSizes == null || layerSizes.Length < 2)
                throw new ArgumentException("Network needs at least an input and an output layer.", nameof(layerSizes));
            foreach (int size in layerSizes)
                if (size <= 0) throw new ArgumentException("Layer sizes must be positive.", nameof(layerSizes));
            if (random == null) throw new ArgumentNullException(nameof(random));

            _layerSizes = (int[])layerSizes.Clone();
            LearningRate = learningRate;
            Loss = loss;

            int weightLayers = _layerSizes.Length - 1;
            _weights = new float[weightLayers][];
            _biases = new float[weightLayers][];
            _mW = new float[weightLayers][];
            _vW = new float[weightLayers][];
            _mB = new float[weightLayers][];
            _vB = new float[weightLayers][];
            _gW = new float[weightLayers][];
            _gB = new float[weightLayers][];
            _preActivations = new float[weightLayers][];
            _deltas = new float[weightLayers][];
            _activations = new float[_layerSizes.Length][];

            _activations[0] = new float[_layerSizes[0]];
            for (int l = 0; l < weightLayers; l++)
            {
                int fanIn = _layerSizes[l];
                int fanOut = _layerSizes[l + 1];
                _weights[l] = new float[fanIn * fanOut];
                _biases[l] = new float[fanOut];
                _mW[l] = new float[fanIn * fanOut];
                _vW[l] = new float[fanIn * fanOut];
                _mB[l] = new float[fanOut];
                _vB[l] = new float[fanOut];
                _gW[l] = new float[fanIn * fanOut];
                _gB[l] = new float[fanOut];
                _preActivations[l] = new float[fanOut];
                _deltas[l] = new float[fanOut];
                _activations[l + 1] = new float[fanOut];

                // He initialisation (good default for ReLU)
                double std = Math.Sqrt(2.0 / fanIn);
                for (int i = 0; i < _weights[l].Length; i++)
                    _weights[l][i] = (float)(NextGaussian(random) * std);
            }
        }

        /// <summary>
        /// Runs a forward pass. The returned array is an internal buffer that is overwritten
        /// by the next call; copy it if you need to keep it.
        /// </summary>
        public float[] Forward(float[] input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (input.Length != InputSize)
                throw new ArgumentException($"Expected input of size {InputSize}, got {input.Length}.", nameof(input));

            Array.Copy(input, _activations[0], input.Length);
            int lastLayer = _weights.Length - 1;
            for (int l = 0; l <= lastLayer; l++)
            {
                float[] inAct = _activations[l];
                float[] outAct = _activations[l + 1];
                float[] z = _preActivations[l];
                float[] w = _weights[l];
                float[] b = _biases[l];
                int fanIn = inAct.Length;
                bool isOutput = l == lastLayer;

                for (int o = 0; o < outAct.Length; o++)
                {
                    float sum = b[o];
                    int row = o * fanIn;
                    for (int i = 0; i < fanIn; i++)
                        sum += w[row + i] * inAct[i];
                    z[o] = sum;
                    outAct[o] = isOutput ? sum : (sum > 0f ? sum : 0f);
                }
            }
            return _activations[_activations.Length - 1];
        }

        /// <summary>Forward pass that returns a fresh copy of the output.</summary>
        public float[] Predict(float[] input)
        {
            return (float[])Forward(input).Clone();
        }

        /// <summary>
        /// One gradient step over a batch. <paramref name="outputMasks"/> (optional) selects
        /// which outputs contribute to the loss (1 = train, 0 = ignore). DQN uses this so that
        /// only the Q-value of the action actually taken is trained.
        /// Returns the mean loss of the batch (before the update).
        /// </summary>
        public float TrainBatch(IList<float[]> inputs, IList<float[]> targets, IList<float[]> outputMasks = null)
        {
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));
            if (targets == null) throw new ArgumentNullException(nameof(targets));
            if (inputs.Count != targets.Count) throw new ArgumentException("inputs and targets must have the same count.");
            if (outputMasks != null && outputMasks.Count != inputs.Count)
                throw new ArgumentException("outputMasks must match inputs count.");
            int batchSize = inputs.Count;
            if (batchSize == 0) return 0f;

            for (int l = 0; l < _gW.Length; l++)
            {
                Array.Clear(_gW[l], 0, _gW[l].Length);
                Array.Clear(_gB[l], 0, _gB[l].Length);
            }

            double totalLoss = 0;
            float invBatch = 1f / batchSize;
            int lastLayer = _weights.Length - 1;

            for (int s = 0; s < batchSize; s++)
            {
                float[] output = Forward(inputs[s]);
                float[] target = targets[s];
                float[] mask = outputMasks?[s];
                if (target.Length != OutputSize)
                    throw new ArgumentException($"Target size must be {OutputSize}.");

                // Output layer delta (linear activation => dL/dz = dL/dy)
                float[] deltaOut = _deltas[lastLayer];
                for (int o = 0; o < output.Length; o++)
                {
                    float m = mask == null ? 1f : mask[o];
                    float err = output[o] - target[o];
                    float loss, grad;
                    LossAndGradient(err, out loss, out grad);
                    totalLoss += loss * m;
                    deltaOut[o] = grad * m;
                }

                // Backpropagate through hidden layers
                for (int l = lastLayer; l >= 0; l--)
                {
                    float[] delta = _deltas[l];
                    float[] inAct = _activations[l];
                    float[] gW = _gW[l];
                    float[] gB = _gB[l];
                    int fanIn = inAct.Length;

                    for (int o = 0; o < delta.Length; o++)
                    {
                        float d = delta[o];
                        if (d == 0f) continue;
                        gB[o] += d;
                        int row = o * fanIn;
                        for (int i = 0; i < fanIn; i++)
                            gW[row + i] += d * inAct[i];
                    }

                    if (l == 0) break;

                    // delta for previous layer: (W^T * delta) * relu'(z)
                    float[] prevDelta = _deltas[l - 1];
                    float[] prevZ = _preActivations[l - 1];
                    float[] w = _weights[l];
                    for (int i = 0; i < fanIn; i++)
                    {
                        if (prevZ[i] <= 0f) { prevDelta[i] = 0f; continue; }
                        float sum = 0f;
                        for (int o = 0; o < delta.Length; o++)
                            sum += w[o * fanIn + i] * delta[o];
                        prevDelta[i] = sum;
                    }
                }
            }

            // Average gradients over the batch
            double sqNorm = 0;
            for (int l = 0; l < _gW.Length; l++)
            {
                float[] gW = _gW[l];
                float[] gB = _gB[l];
                for (int i = 0; i < gW.Length; i++) { gW[i] *= invBatch; sqNorm += gW[i] * gW[i]; }
                for (int i = 0; i < gB.Length; i++) { gB[i] *= invBatch; sqNorm += gB[i] * gB[i]; }
            }

            float clipScale = 1f;
            if (GradientClipNorm > 0f)
            {
                double norm = Math.Sqrt(sqNorm);
                if (norm > GradientClipNorm) clipScale = (float)(GradientClipNorm / norm);
            }

            ApplyAdam(clipScale);
            return (float)(totalLoss * invBatch);
        }

        private void LossAndGradient(float err, out float loss, out float grad)
        {
            if (Loss == LossType.Huber)
            {
                float absErr = Math.Abs(err);
                if (absErr <= HuberDelta)
                {
                    loss = 0.5f * err * err;
                    grad = err;
                }
                else
                {
                    loss = HuberDelta * (absErr - 0.5f * HuberDelta);
                    grad = err > 0f ? HuberDelta : -HuberDelta;
                }
            }
            else
            {
                // 0.5 * err^2 so the gradient is simply err
                loss = 0.5f * err * err;
                grad = err;
            }
        }

        private void ApplyAdam(float gradScale)
        {
            _adamStep++;
            float lr = LearningRate;
            float b1 = Beta1, b2 = Beta2, eps = Epsilon;
            float correction1 = 1f - (float)Math.Pow(b1, _adamStep);
            float correction2 = 1f - (float)Math.Pow(b2, _adamStep);
            float stepSize = lr * (float)Math.Sqrt(correction2) / correction1;

            for (int l = 0; l < _weights.Length; l++)
            {
                AdamUpdate(_weights[l], _gW[l], _mW[l], _vW[l], gradScale, b1, b2, eps, stepSize);
                AdamUpdate(_biases[l], _gB[l], _mB[l], _vB[l], gradScale, b1, b2, eps, stepSize);
            }
        }

        private static void AdamUpdate(float[] param, float[] grad, float[] m, float[] v,
            float gradScale, float b1, float b2, float eps, float stepSize)
        {
            for (int i = 0; i < param.Length; i++)
            {
                float g = grad[i] * gradScale;
                m[i] = b1 * m[i] + (1f - b1) * g;
                v[i] = b2 * v[i] + (1f - b2) * g * g;
                param[i] -= stepSize * m[i] / ((float)Math.Sqrt(v[i]) + eps);
            }
        }

        /// <summary>Total number of trainable parameters (weights + biases).</summary>
        public int ParameterCount
        {
            get
            {
                int count = 0;
                for (int l = 0; l < _weights.Length; l++) count += _weights[l].Length + _biases[l].Length;
                return count;
            }
        }

        /// <summary>Flattens all parameters: for each layer, weights then biases.</summary>
        public float[] GetParameters()
        {
            var flat = new float[ParameterCount];
            int offset = 0;
            for (int l = 0; l < _weights.Length; l++)
            {
                Array.Copy(_weights[l], 0, flat, offset, _weights[l].Length);
                offset += _weights[l].Length;
                Array.Copy(_biases[l], 0, flat, offset, _biases[l].Length);
                offset += _biases[l].Length;
            }
            return flat;
        }

        public void SetParameters(float[] flat)
        {
            if (flat == null) throw new ArgumentNullException(nameof(flat));
            if (flat.Length != ParameterCount)
                throw new ArgumentException($"Expected {ParameterCount} parameters, got {flat.Length}.", nameof(flat));
            int offset = 0;
            for (int l = 0; l < _weights.Length; l++)
            {
                Array.Copy(flat, offset, _weights[l], 0, _weights[l].Length);
                offset += _weights[l].Length;
                Array.Copy(flat, offset, _biases[l], 0, _biases[l].Length);
                offset += _biases[l].Length;
            }
        }

        /// <summary>Copies parameters (not optimizer state) from a network with identical shape.</summary>
        public void CopyParametersFrom(NeuralNetwork other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (!HasSameShape(other)) throw new ArgumentException("Network shapes differ.", nameof(other));
            for (int l = 0; l < _weights.Length; l++)
            {
                Array.Copy(other._weights[l], _weights[l], _weights[l].Length);
                Array.Copy(other._biases[l], _biases[l], _biases[l].Length);
            }
        }

        public bool HasSameShape(NeuralNetwork other)
        {
            if (other == null || other._layerSizes.Length != _layerSizes.Length) return false;
            for (int i = 0; i < _layerSizes.Length; i++)
                if (other._layerSizes[i] != _layerSizes[i]) return false;
            return true;
        }

        /// <summary>Clears Adam moments, e.g. after loading weights from disk.</summary>
        public void ResetOptimizerState()
        {
            _adamStep = 0;
            for (int l = 0; l < _weights.Length; l++)
            {
                Array.Clear(_mW[l], 0, _mW[l].Length);
                Array.Clear(_vW[l], 0, _vW[l].Length);
                Array.Clear(_mB[l], 0, _mB[l].Length);
                Array.Clear(_vB[l], 0, _vB[l].Length);
            }
        }

        private static double NextGaussian(Random random)
        {
            // Box-Muller transform
            double u1 = 1.0 - random.NextDouble();
            double u2 = random.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }
    }
}
