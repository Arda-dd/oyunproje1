using System.IO;

namespace Game.AI.Persistence
{
    /// <summary>Turns save data into text and back (JsonUtility at runtime).</summary>
    public interface IModelSerializer
    {
        string Serialize(ModelSaveData data);
        ModelSaveData Deserialize(string text);
    }

    /// <summary>Minimal file access, so tests can record every write.</summary>
    public interface IFileStore
    {
        bool Exists(string path);
        string ReadAllText(string path);
        void WriteAllText(string path, string contents);
        void Delete(string path);
    }

    /// <summary>Supplies the read-only pretrained model text (Resources.Load at runtime).</summary>
    public interface IPretrainedModelSource
    {
        /// <summary>Returns null when no pretrained model is bundled.</summary>
        string LoadPretrainedText();
    }

    /// <summary>System.IO implementation (also works on WebGL's virtual file system, single-threaded).</summary>
    public sealed class SystemFileStore : IFileStore
    {
        public bool Exists(string path) => File.Exists(path);

        public string ReadAllText(string path) => File.ReadAllText(path);

        public void WriteAllText(string path, string contents)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(path, contents);
        }

        public void Delete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
