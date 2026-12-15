using Game.AI.Persistence;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Game.Core
{
    /// <summary>
    /// Normal file access, plus a flush to the browser's storage in WebGL builds. Without the flush,
    /// saved AI progress would be gone after the page is closed.
    /// </summary>
    public sealed class PersistentFileStore : IFileStore
    {
        private readonly SystemFileStore _files = new SystemFileStore();

        public bool Exists(string path) => _files.Exists(path);

        public string ReadAllText(string path) => _files.ReadAllText(path);

        public void WriteAllText(string path, string contents)
        {
            _files.WriteAllText(path, contents);
            Flush();
        }

        public void Delete(string path)
        {
            _files.Delete(path);
            Flush();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void SyncFilesToBrowser();

        private static void Flush() => SyncFilesToBrowser();
#else
        private static void Flush() { }
#endif
    }
}
