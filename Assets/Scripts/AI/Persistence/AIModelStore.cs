using System;

namespace Game.AI.Persistence
{
    /// <summary>
    /// Loads and saves agents for both modes. Writes only ever go to
    /// persistentDataPath/{untrained|pretrained}_progress.json; the bundled pretrained
    /// model is read-only from the game's point of view.
    /// </summary>
    public sealed class AIModelStore
    {
        private readonly ModelPaths _paths;
        private readonly IFileStore _files;
        private readonly IModelSerializer _serializer;
        private readonly IPretrainedModelSource _pretrained;
        private readonly DQNConfig _config;
        private readonly Action<string> _log;

        public ModelPaths Paths => _paths;

        public AIModelStore(ModelPaths paths, IFileStore files, IModelSerializer serializer,
            IPretrainedModelSource pretrained, DQNConfig config, Action<string> log = null)
        {
            _paths = paths ?? throw new ArgumentNullException(nameof(paths));
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _pretrained = pretrained;
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _log = log ?? (_ => { });
        }

        public static string ModeName(AIMode mode) => mode == AIMode.Untrained ? "untrained" : "pretrained";

        public bool HasProgress(AIMode mode) => _files.Exists(_paths.ProgressPathFor(mode));

        /// <summary>
        /// Untrained: saved progress, else random weights with epsilon 1.0.
        /// Pretrained: saved progress, else the bundled pretrained weights with epsilon 0.1.
        /// </summary>
        public DQNAgent LoadOrCreate(AIMode mode, int seed)
        {
            var agent = new DQNAgent(_config, seed);

            ModelSaveData progress = TryRead(_paths.ProgressPathFor(mode));
            if (progress != null && TryApply(agent, progress, "progress"))
                return agent;

            if (mode == AIMode.Untrained)
            {
                agent.Epsilon = _config.UntrainedStartEpsilon;
                return agent;
            }

            string pretrainedText = _pretrained?.LoadPretrainedText();
            if (string.IsNullOrEmpty(pretrainedText))
            {
                _log("No pretrained model bundled; pretrained mode starts from random weights.");
            }
            else
            {
                ModelSaveData data = SafeDeserialize(pretrainedText, ModelPaths.PretrainedAssetPath);
                if (data != null && TryApply(agent, data, "pretrained model"))
                {
                    // Fresh pretrained session: keep the weights, restart the bookkeeping.
                    agent.ResetBookkeeping();
                }
            }
            agent.Epsilon = _config.PretrainedStartEpsilon;
            return agent;
        }

        /// <summary>Saves to this mode's progress file. Never touches the pretrained model.</summary>
        public void Save(AIMode mode, DQNAgent agent)
        {
            if (agent == null) throw new ArgumentNullException(nameof(agent));
            string path = _paths.ProgressPathFor(mode);
            if (ModelPaths.IsProtectedPath(path))
                throw new InvalidOperationException($"Refusing to write protected model file: {path}");
            _files.WriteAllText(path, _serializer.Serialize(agent.ToSaveData(ModeName(mode))));
        }

        /// <summary>Deletes saved progress for a mode (the pretrained model itself is untouched).</summary>
        public void ResetProgress(AIMode mode)
        {
            string path = _paths.ProgressPathFor(mode);
            if (ModelPaths.IsProtectedPath(path))
                throw new InvalidOperationException($"Refusing to delete protected model file: {path}");
            _files.Delete(path);
        }

        /// <summary>Reads only the saved data (for the statistics screen). Null if none.</summary>
        public ModelSaveData ReadProgress(AIMode mode) => TryRead(_paths.ProgressPathFor(mode));

        private ModelSaveData TryRead(string path)
        {
            if (!_files.Exists(path)) return null;
            string text;
            try { text = _files.ReadAllText(path); }
            catch (Exception e) { _log($"Could not read {path}: {e.Message}"); return null; }
            return SafeDeserialize(text, path);
        }

        private ModelSaveData SafeDeserialize(string text, string source)
        {
            try { return _serializer.Deserialize(text); }
            catch (Exception e) { _log($"Could not parse {source}: {e.Message}"); return null; }
        }

        private bool TryApply(DQNAgent agent, ModelSaveData data, string what)
        {
            try
            {
                agent.LoadFromSaveData(data);
                return true;
            }
            catch (Exception e)
            {
                _log($"Ignoring incompatible {what}: {e.Message}");
                return false;
            }
        }

    }
}
