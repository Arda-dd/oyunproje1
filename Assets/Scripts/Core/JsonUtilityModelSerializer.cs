using System;
using Game.AI;
using Game.AI.Persistence;
using UnityEngine;

namespace Game.Core
{
    /// <summary>JsonUtility-based serializer for <see cref="ModelSaveData"/>.</summary>
    public sealed class JsonUtilityModelSerializer : IModelSerializer
    {
        private readonly bool _prettyPrint;

        public JsonUtilityModelSerializer(bool prettyPrint = true)
        {
            _prettyPrint = prettyPrint;
        }

        public string Serialize(ModelSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return JsonUtility.ToJson(data, _prettyPrint);
        }

        public ModelSaveData Deserialize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new FormatException("Empty model file.");
            var data = JsonUtility.FromJson<ModelSaveData>(text);
            if (data == null || data.layerSizes == null || data.layerSizes.Length < 2 || string.IsNullOrEmpty(data.weightsBase64))
                throw new FormatException("File does not contain a valid model.");
            return data;
        }
    }

    /// <summary>Reads Assets/Resources/AI/pretrained_model.json (read-only TextAsset).</summary>
    public sealed class ResourcesPretrainedModelSource : IPretrainedModelSource
    {
        public string LoadPretrainedText()
        {
            var asset = Resources.Load<TextAsset>(ModelPaths.PretrainedResourceName);
            return asset != null ? asset.text : null;
        }
    }

    public static class AIModelStoreFactory
    {
        /// <summary>The store used by the game: persistentDataPath + JsonUtility + Resources.</summary>
        public static AIModelStore CreateDefault(DQNConfig config)
        {
            return new AIModelStore(
                new ModelPaths(Application.persistentDataPath),
                new PersistentFileStore(),
                new JsonUtilityModelSerializer(),
                new ResourcesPretrainedModelSource(),
                config,
                message => Debug.LogWarning("[AI] " + message));
        }
    }
}
