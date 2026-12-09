using System;
using System.Collections.Generic;
using System.IO;
using Game.AI;
using Game.AI.Persistence;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class ModelPersistenceTests
    {
        /// <summary>In-memory file store that records every write and delete.</summary>
        private sealed class RecordingFileStore : IFileStore
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public readonly List<string> Writes = new List<string>();
            public readonly List<string> Deletes = new List<string>();

            public bool Exists(string path) => Files.ContainsKey(path);
            public string ReadAllText(string path) => Files[path];
            public void WriteAllText(string path, string contents) { Writes.Add(path); Files[path] = contents; }
            public void Delete(string path) { Deletes.Add(path); Files.Remove(path); }
        }

        private sealed class FixedPretrainedSource : IPretrainedModelSource
        {
            public string Text;
            public string LoadPretrainedText() => Text;
        }

        private const string PersistentDir = "/persistent";
        private static DQNConfig Config() => new DQNConfig { InputSize = 8, HiddenLayers = new[] { 16, 16 } };

        private static AIModelStore CreateStore(RecordingFileStore files, string pretrainedText = null)
        {
            return new AIModelStore(new ModelPaths(PersistentDir), files, new JsonUtilityModelSerializer(),
                new FixedPretrainedSource { Text = pretrainedText }, Config());
        }

        private static string PretrainedJson(float epsilon)
        {
            var donor = new DQNAgent(Config(), 99) { Epsilon = epsilon };
            donor.EndRound(3, 1);
            return new JsonUtilityModelSerializer().Serialize(donor.ToSaveData("pretrained"));
        }

        [Test]
        public void SaveThenLoad_WeightsAreBitExact_ThroughJsonUtility()
        {
            var config = Config();
            var original = new DQNAgent(config, 123) { Epsilon = 0.37f };
            // Train a little so the weights are not just the initialisation.
            for (int i = 0; i < 200; i++)
                original.Remember(new[] { i % 3, 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f }, i % 6, i % 2, new float[8], i % 5 == 0);
            for (int i = 0; i < 20; i++) original.TrainStep();
            original.EndRound(4, 2);
            original.EndRound(1, 5);

            var serializer = new JsonUtilityModelSerializer();
            string json = serializer.Serialize(original.ToSaveData("untrained"));
            var restored = new DQNAgent(config, 456);
            restored.LoadFromSaveData(serializer.Deserialize(json));

            CollectionAssert.AreEqual(original.OnlineNetwork.GetParameters(), restored.OnlineNetwork.GetParameters());
            CollectionAssert.AreEqual(original.OnlineNetwork.GetParameters(), restored.TargetNetwork.GetParameters());
            Assert.AreEqual(original.Epsilon, restored.Epsilon);
            Assert.AreEqual(2, restored.RoundsPlayed);
            Assert.AreEqual(2, restored.History.Count);
            Assert.IsTrue(restored.History[0].aiWon);
            Assert.IsFalse(restored.History[1].aiWon);
            Assert.AreEqual(original.TrainSteps, restored.TrainSteps);
        }

        [Test]
        public void LoadFromSaveData_WithDifferentShape_Throws()
        {
            var data = new DQNAgent(Config(), 1).ToSaveData("untrained");
            var other = new DQNAgent(new DQNConfig { InputSize = 9, HiddenLayers = new[] { 16, 16 } }, 1);
            Assert.Throws<InvalidDataException>(() => other.LoadFromSaveData(data));
        }

        [Test]
        public void UntrainedMode_NeverWritesPretrainedPaths()
        {
            var files = new RecordingFileStore();
            var store = CreateStore(files, PretrainedJson(0.5f));

            DQNAgent agent = store.LoadOrCreate(AIMode.Untrained, 1);
            for (int round = 0; round < 5; round++)
            {
                agent.EndRound(round, 2);
                store.Save(AIMode.Untrained, agent);
                agent = store.LoadOrCreate(AIMode.Untrained, round);
            }
            store.ResetProgress(AIMode.Untrained);

            string untrainedPath = Path.Combine(PersistentDir, ModelPaths.UntrainedProgressFileName);
            Assert.IsNotEmpty(files.Writes);
            foreach (string path in files.Writes)
            {
                Assert.AreEqual(untrainedPath, path);
                Assert.IsFalse(ModelPaths.IsProtectedPath(path), path);
                StringAssert.DoesNotContain("pretrained", Path.GetFileName(path));
            }
            foreach (string path in files.Deletes)
                Assert.AreEqual(untrainedPath, path);
        }

        [Test]
        public void UntrainedMode_StartsRandom_IgnoringPretrainedModel()
        {
            var files = new RecordingFileStore();
            string pretrained = PretrainedJson(0.5f);
            var store = CreateStore(files, pretrained);

            DQNAgent agent = store.LoadOrCreate(AIMode.Untrained, 1);
            var pretrainedWeights = WeightCodec.Decode(new JsonUtilityModelSerializer().Deserialize(pretrained).weightsBase64);

            Assert.AreEqual(1.0f, agent.Epsilon);
            Assert.AreEqual(0, agent.RoundsPlayed);
            CollectionAssert.AreNotEqual(pretrainedWeights, agent.OnlineNetwork.GetParameters());
        }

        [Test]
        public void PretrainedMode_LoadsBundledWeights_WithEpsilon01_AndSavesToItsOwnProgressFile()
        {
            var files = new RecordingFileStore();
            string pretrained = PretrainedJson(0.5f);
            var store = CreateStore(files, pretrained);

            DQNAgent agent = store.LoadOrCreate(AIMode.Pretrained, 1);
            var expected = WeightCodec.Decode(new JsonUtilityModelSerializer().Deserialize(pretrained).weightsBase64);
            CollectionAssert.AreEqual(expected, agent.OnlineNetwork.GetParameters());
            Assert.AreEqual(0.1f, agent.Epsilon, 1e-6f);
            Assert.AreEqual(0, agent.RoundsPlayed);

            agent.EndRound(2, 1);
            store.Save(AIMode.Pretrained, agent);
            CollectionAssert.AreEqual(new[] { Path.Combine(PersistentDir, ModelPaths.PretrainedProgressFileName) }, files.Writes);

            // Next session resumes from progress, not from the bundled model.
            DQNAgent resumed = store.LoadOrCreate(AIMode.Pretrained, 2);
            Assert.AreEqual(1, resumed.RoundsPlayed);
        }

        [Test]
        public void CorruptProgressFile_FallsBackToFreshAgent()
        {
            var files = new RecordingFileStore();
            files.Files[Path.Combine(PersistentDir, ModelPaths.UntrainedProgressFileName)] = "{ not json";
            var store = CreateStore(files);

            DQNAgent agent = store.LoadOrCreate(AIMode.Untrained, 1);
            Assert.AreEqual(1.0f, agent.Epsilon);
        }

        [Test]
        public void IsProtectedPath_DetectsPretrainedModel()
        {
            Assert.IsTrue(ModelPaths.IsProtectedPath(ModelPaths.PretrainedAssetPath));
            Assert.IsTrue(ModelPaths.IsProtectedPath(@"C:\proj\Assets\Resources\AI\PRETRAINED_MODEL.json"));
            Assert.IsFalse(ModelPaths.IsProtectedPath("/persistent/untrained_progress.json"));
            Assert.IsFalse(ModelPaths.IsProtectedPath("/persistent/pretrained_progress.json"));
        }
    }
}
