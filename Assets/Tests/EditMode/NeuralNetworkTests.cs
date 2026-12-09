using System;
using Game.AI;
using NUnit.Framework;

namespace Game.Tests
{
    public class NeuralNetworkTests
    {
        [Test]
        public void Forward_ReturnsOutputOfConfiguredSize()
        {
            var net = new NeuralNetwork(new[] { 20, 64, 64, 6 }, new Random(1));
            float[] output = net.Forward(new float[20]);

            Assert.AreEqual(6, output.Length);
            Assert.AreEqual(20, net.InputSize);
            Assert.AreEqual(6, net.OutputSize);
            Assert.AreEqual(20 * 64 + 64 + 64 * 64 + 64 + 64 * 6 + 6, net.ParameterCount);
        }

        [Test]
        public void Forward_WrongInputSize_Throws()
        {
            var net = new NeuralNetwork(new[] { 3, 4, 2 }, new Random(1));
            Assert.Throws<ArgumentException>(() => net.Forward(new float[5]));
        }

        [Test]
        public void Network_LearnsXor()
        {
            var net = new NeuralNetwork(new[] { 2, 16, 16, 1 }, new Random(42), learningRate: 0.01f);
            var inputs = new[]
            {
                new[] { 0f, 0f }, new[] { 0f, 1f }, new[] { 1f, 0f }, new[] { 1f, 1f }
            };
            var targets = new[]
            {
                new[] { 0f }, new[] { 1f }, new[] { 1f }, new[] { 0f }
            };

            float initialLoss = net.TrainBatch(inputs, targets);
            float loss = initialLoss;
            for (int epoch = 0; epoch < 3000 && loss > 0.001f; epoch++)
                loss = net.TrainBatch(inputs, targets);

            Assert.Less(loss, 0.005f, $"XOR loss did not converge (start {initialLoss}, end {loss}).");
            for (int i = 0; i < inputs.Length; i++)
                Assert.AreEqual(targets[i][0], net.Forward(inputs[i])[0], 0.15f, $"Wrong XOR output for sample {i}");
        }

        [Test]
        public void TrainBatch_WithMask_OnlyMaskedOutputMoves()
        {
            var net = new NeuralNetwork(new[] { 2, 8, 3 }, new Random(3), learningRate: 0.01f);
            var input = new[] { 0.5f, -0.2f };
            float[] before = net.Predict(input);

            // A mask of zeros means zero gradient: nothing may change.
            net.TrainBatch(new[] { input }, new[] { new[] { 5f, 5f, 5f } }, new[] { new[] { 0f, 0f, 0f } });
            CollectionAssert.AreEqual(before, net.Predict(input));

            for (int i = 0; i < 200; i++)
                net.TrainBatch(new[] { input }, new[] { new[] { 0f, 3f, 0f } }, new[] { new[] { 0f, 1f, 0f } });
            Assert.AreEqual(3f, net.Predict(input)[1], 0.05f);
        }

        [Test]
        public void HuberLoss_AlsoConverges()
        {
            var net = new NeuralNetwork(new[] { 1, 16, 1 }, new Random(5), 0.01f, LossType.Huber);
            var x = new[] { new[] { 0.2f }, new[] { 0.8f } };
            var y = new[] { new[] { 4f }, new[] { -4f } };
            float loss = 0f;
            for (int i = 0; i < 2000; i++) loss = net.TrainBatch(x, y);
            Assert.Less(loss, 0.01f);
        }

        [Test]
        public void SetParameters_RoundTripsExactly_AndCopyMatchesSource()
        {
            var a = new NeuralNetwork(new[] { 4, 8, 3 }, new Random(7));
            var b = new NeuralNetwork(new[] { 4, 8, 3 }, new Random(8));

            b.SetParameters(a.GetParameters());
            CollectionAssert.AreEqual(a.GetParameters(), b.GetParameters());

            var c = new NeuralNetwork(new[] { 4, 8, 3 }, new Random(9));
            c.CopyParametersFrom(a);
            var input = new[] { 0.1f, 0.2f, 0.3f, 0.4f };
            CollectionAssert.AreEqual(a.Predict(input), c.Predict(input));
        }
    }
}
