using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.AI.Persistence;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class TrainingStoreTests
    {
        private sealed class MemoryFiles : IFileStore
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public bool Exists(string path) => Files.ContainsKey(path);
            public string ReadAllText(string path) => Files[path];
            public void WriteAllText(string path, string contents) => Files[path] = contents;
            public void Delete(string path) => Files.Remove(path);
        }

        private MemoryFiles _files;

        [SetUp]
        public void SetUp() => _files = new MemoryFiles();

        private TrainingStore CreateStore() =>
            new TrainingStore("data", _files, new JsonUtilityModelSerializer(), null, window: 2, minRoundsForBest: 2);

        private static DQNAgent CreateAgent(int seed, int inputSize = 4) =>
            new DQNAgent(new DQNConfig { InputSize = inputSize }, seed);

        [Test]
        public void Resume_WithoutCheckpoint_ReturnsFalse()
        {
            Assert.IsFalse(CreateStore().TryResume(CreateAgent(1)));
        }

        [Test]
        public void SaveThenResume_RestoresWeightsEpsilonAndRounds()
        {
            DQNAgent trained = CreateAgent(1);
            trained.EndRound(10, 20);
            CreateStore().Save(trained);

            DQNAgent resumed = CreateAgent(2);
            Assert.IsTrue(CreateStore().TryResume(resumed));
            CollectionAssert.AreEqual(trained.OnlineNetwork.GetParameters(), resumed.OnlineNetwork.GetParameters());
            Assert.AreEqual(trained.Epsilon, resumed.Epsilon);
            Assert.AreEqual(1, resumed.RoundsPlayed);
        }

        [Test]
        public void Best_IsKept_WhenLaterRoundsAreWorse()
        {
            TrainingStore store = CreateStore();
            DQNAgent agent = CreateAgent(1);
            agent.EndRound(50, 10);
            Assert.IsFalse(store.Save(agent), "not enough rounds yet");
            agent.EndRound(50, 10);
            Assert.IsTrue(store.Save(agent));
            agent.EndRound(0, 100);
            Assert.IsFalse(store.Save(agent));

            Assert.AreEqual(2, store.ReadForExport().roundsPlayed);
            TrainingStore reopened = CreateStore();
            Assert.IsTrue(reopened.TryResume(CreateAgent(2)));
            Assert.AreEqual(40f, reopened.BestAverage, 1e-4f);
        }

        [Test]
        public void Resume_WithDifferentNetworkShape_ClearsOldFiles()
        {
            TrainingStore store = CreateStore();
            DQNAgent agent = CreateAgent(1);
            agent.EndRound(50, 10);
            agent.EndRound(50, 10);
            store.Save(agent);

            Assert.IsFalse(CreateStore().TryResume(CreateAgent(1, inputSize: 5)));
            Assert.IsEmpty(_files.Files);
        }

        [Test]
        public void Store_NeverUsesPlayerProgressOrPretrainedPaths()
        {
            var paths = new ModelPaths("data");
            TrainingStore store = CreateStore();
            foreach (string path in new[] { store.CheckpointPath, store.BestPath })
            {
                Assert.IsFalse(ModelPaths.IsProtectedPath(path));
                Assert.AreNotEqual(paths.UntrainedProgressPath, path);
                Assert.AreNotEqual(paths.PretrainedProgressPath, path);
            }
        }

        [Test]
        public void Averages_UseOnlyTheLastRounds()
        {
            List<RoundRecord> history = new[] { (100, 0), (10, 20), (30, 20) }
                .Select(s => new RoundRecord { aiScore = s.Item1, playerScore = s.Item2, aiWon = s.Item1 > s.Item2 }).ToList();
            Assert.AreEqual(0f, TrainingStore.AverageScoreDifference(history, 2), 1e-5f);
            Assert.AreEqual(0.5f, TrainingStore.WinRate(history, 2), 1e-5f);
            Assert.AreEqual(0f, TrainingStore.WinRate(new List<RoundRecord>(), 2));
        }
    }
}
