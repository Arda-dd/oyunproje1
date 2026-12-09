using System;
using Game.AI;
using NUnit.Framework;

namespace Game.Tests
{
    public class ReplayBufferTests
    {
        private static void AddMarked(ReplayBuffer buffer, int marker)
        {
            buffer.Add(new[] { (float)marker }, marker % 6, marker, new[] { marker + 0.5f }, false);
        }

        [Test]
        public void Add_BeyondCapacity_OverwritesOldest()
        {
            var buffer = new ReplayBuffer(3);
            for (int i = 1; i <= 5; i++) AddMarked(buffer, i);

            Assert.AreEqual(3, buffer.Count);
            Assert.AreEqual(3, buffer.Capacity);
            // 1 and 2 were removed; oldest remaining is 3, newest is 5.
            Assert.AreEqual(3f, buffer.GetChronological(0).Reward);
            Assert.AreEqual(4f, buffer.GetChronological(1).Reward);
            Assert.AreEqual(5f, buffer.GetChronological(2).Reward);
        }

        [Test]
        public void Count_GrowsUntilCapacity()
        {
            var buffer = new ReplayBuffer(10000);
            for (int i = 0; i < 12000; i++) AddMarked(buffer, i);
            Assert.AreEqual(10000, buffer.Count);
            Assert.AreEqual(2000f, buffer.GetChronological(0).Reward);
        }

        [Test]
        public void Sample_ReturnsRequestedSize_FromStoredItems()
        {
            var buffer = new ReplayBuffer(100);
            for (int i = 0; i < 50; i++) AddMarked(buffer, i);

            Transition[] batch = buffer.Sample(new Random(0), 32);

            Assert.AreEqual(32, batch.Length);
            foreach (Transition t in batch)
            {
                Assert.IsNotNull(t);
                Assert.That(t.Reward, Is.InRange(0f, 49f));
            }
        }

        [Test]
        public void Sample_EmptyBuffer_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new ReplayBuffer(4).Sample(new Random(0), 2));
        }

        [Test]
        public void Add_CopiesArrays()
        {
            var buffer = new ReplayBuffer(4);
            var state = new[] { 1f, 2f };
            buffer.Add(state, 0, 0f, state, false);
            state[0] = 99f;
            Assert.AreEqual(1f, buffer.GetChronological(0).State[0]);
        }
    }
}
