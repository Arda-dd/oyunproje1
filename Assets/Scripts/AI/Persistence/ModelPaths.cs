using System;
using System.IO;

namespace Game.AI.Persistence
{
    public enum AIMode
    {
        /// <summary>Starts from random weights, progress in untrained_progress.json.</summary>
        Untrained,
        /// <summary>Starts from the read-only pretrained model, progress in pretrained_progress.json.</summary>
        Pretrained
    }

    /// <summary>Resolves every file location used by the AI save system.</summary>
    public sealed class ModelPaths
    {
        /// <summary>Path for Resources.Load (no extension).</summary>
        public const string PretrainedResourceName = "AI/pretrained_model";
        /// <summary>Project-relative asset path. Only the editor export command may write here.</summary>
        public const string PretrainedAssetPath = "Assets/Resources/AI/pretrained_model.json";
        public const string PretrainedModelFileName = "pretrained_model.json";

        public const string UntrainedProgressFileName = "untrained_progress.json";
        public const string PretrainedProgressFileName = "pretrained_progress.json";

        public string PersistentDataPath { get; }
        public string UntrainedProgressPath { get; }
        public string PretrainedProgressPath { get; }

        /// <param name="persistentDataPath">Application.persistentDataPath at runtime, a temp dir in tests.</param>
        public ModelPaths(string persistentDataPath)
        {
            if (string.IsNullOrEmpty(persistentDataPath))
                throw new ArgumentException("Persistent data path is required.", nameof(persistentDataPath));
            PersistentDataPath = persistentDataPath;
            UntrainedProgressPath = Path.Combine(persistentDataPath, UntrainedProgressFileName);
            PretrainedProgressPath = Path.Combine(persistentDataPath, PretrainedProgressFileName);
        }

        public string ProgressPathFor(AIMode mode)
        {
            return mode == AIMode.Untrained ? UntrainedProgressPath : PretrainedProgressPath;
        }

        /// <summary>
        /// True for any path that points at the shipped pretrained model. The runtime save
        /// system refuses to write such paths.
        /// </summary>
        public static bool IsProtectedPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string fileName = Path.GetFileName(path.Replace('\\', '/').TrimEnd('/'));
            return string.Equals(fileName, PretrainedModelFileName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
