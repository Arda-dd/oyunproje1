using Game.AI;
using Game.AI.Persistence;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class BundledModelTests
    {
        /// <summary>Fails when actions or inputs change without retraining and exporting the model again.</summary>
        [Test]
        public void PretrainedModel_IsBundled_AndFitsTheCurrentNetwork()
        {
            var asset = Resources.Load<TextAsset>(ModelPaths.PretrainedResourceName);
            Assert.IsNotNull(asset, "Missing " + ModelPaths.PretrainedAssetPath);

            ModelSaveData data = new JsonUtilityModelSerializer().Deserialize(asset.text);
            var agent = new DQNAgent(AISession.CreateConfig(), 1);

            Assert.DoesNotThrow(() => agent.LoadFromSaveData(data));
            Assert.Greater(agent.RoundsPlayed, 0);
        }
    }
}
