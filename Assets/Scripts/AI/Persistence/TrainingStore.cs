using System;
using System.Collections.Generic;
using System.IO;

namespace Game.AI.Persistence
{
    /// <summary>
    /// Files used while pretraining against the bot: the latest checkpoint and the best model so far.
    /// They live in their own folder, apart from the players' progress files, and the shipped
    /// pretrained model is only ever written by the editor export command.
    /// </summary>
    public sealed class TrainingStore
    {
        public const string FolderName = "training";
        public const string CheckpointFileName = "checkpoint.json";
        public const string BestFileName = "best.json";
        public const string ModeName = "training";

        private readonly IFileStore _files;
        private readonly IModelSerializer _serializer;
        private readonly Action<string> _log;

        /// <summary>Rounds averaged when comparing models.</summary>
        public int Window { get; }
        /// <summary>No "best" model before this many rounds (early rounds are mostly random actions).</summary>
        public int MinRoundsForBest { get; }
        public string CheckpointPath { get; }
        public string BestPath { get; }
        /// <summary>Average score difference of the best model, or -infinity if there is none.</summary>
        public float BestAverage { get; private set; } = float.NegativeInfinity;

        public TrainingStore(string persistentDataPath, IFileStore files, IModelSerializer serializer,
            Action<string> log = null, int window = 20, int minRoundsForBest = 60)
        {
            if (string.IsNullOrEmpty(persistentDataPath))
                throw new ArgumentException("Persistent data path is required.", nameof(persistentDataPath));
            if (window <= 0) throw new ArgumentOutOfRangeException(nameof(window));
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _log = log ?? (_ => { });
            Window = window;
            MinRoundsForBest = Math.Max(window, minRoundsForBest);
            string folder = Path.Combine(persistentDataPath, FolderName);
            CheckpointPath = Path.Combine(folder, CheckpointFileName);
            BestPath = Path.Combine(folder, BestFileName);
        }

        /// <summary>
        /// Continues from the checkpoint. If there is none, or the network shape has changed since
        /// (a new action or input), old files are removed and training starts from random weights.
        /// </summary>
        public bool TryResume(DQNAgent agent)
        {
            if (agent == null) throw new ArgumentNullException(nameof(agent));
            ModelSaveData data = Read(CheckpointPath);
            if (data != null)
            {
                try
                {
                    agent.LoadFromSaveData(data);
                    ModelSaveData best = Read(BestPath);
                    BestAverage = best != null && best.history != null && best.history.Count > 0
                        ? AverageScoreDifference(best.history, Window)
                        : float.NegativeInfinity;
                    return true;
                }
                catch (Exception e)
                {
                    _log($"Checkpoint does not fit the current network, starting over: {e.Message}");
                }
            }
            Clear();
            return false;
        }

        /// <summary>Saves the checkpoint; also keeps it as "best" when the recent average improved.</summary>
        public bool Save(DQNAgent agent)
        {
            if (agent == null) throw new ArgumentNullException(nameof(agent));
            string text = _serializer.Serialize(agent.ToSaveData(ModeName));
            _files.WriteAllText(CheckpointPath, text);

            if (agent.History.Count < MinRoundsForBest) return false;
            float average = AverageScoreDifference(agent.History, Window);
            if (average <= BestAverage) return false;
            BestAverage = average;
            _files.WriteAllText(BestPath, text);
            return true;
        }

        /// <summary>The model to ship: the best one, else the latest checkpoint, else null.</summary>
        public ModelSaveData ReadForExport() => Read(BestPath) ?? Read(CheckpointPath);

        public void Clear()
        {
            _files.Delete(CheckpointPath);
            _files.Delete(BestPath);
            BestAverage = float.NegativeInfinity;
        }

        /// <summary>Mean of (AI score - player score) over the last <paramref name="window"/> rounds.</summary>
        public static float AverageScoreDifference(IReadOnlyList<RoundRecord> history, int window)
        {
            int count = Math.Min(window, history.Count);
            if (count == 0) return 0f;
            float sum = 0f;
            for (int i = history.Count - count; i < history.Count; i++)
                sum += history[i].aiScore - history[i].playerScore;
            return sum / count;
        }

        /// <summary>Share of rounds won by the AI (0..1) over the last <paramref name="window"/> rounds.</summary>
        public static float WinRate(IReadOnlyList<RoundRecord> history, int window)
        {
            int count = Math.Min(window, history.Count);
            if (count == 0) return 0f;
            int wins = 0;
            for (int i = history.Count - count; i < history.Count; i++)
                if (history[i].aiWon) wins++;
            return wins / (float)count;
        }

        private ModelSaveData Read(string path)
        {
            if (!_files.Exists(path)) return null;
            try { return _serializer.Deserialize(_files.ReadAllText(path)); }
            catch (Exception e) { _log($"Could not read {path}: {e.Message}"); return null; }
        }
    }
}
