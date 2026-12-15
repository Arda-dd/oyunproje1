using System;
using System.IO;
using System.IO.Compression;
using Game.AI;
using Game.AI.Persistence;
using Game.Core;
using Game.Editor.Setup;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor.WebBuild
{
    /// <summary>
    /// Tools/Build/Build WebGL: rebuilds the scenes, builds the game for the browser and zips it for itch.io.
    /// Player settings are only changed for the duration of the build.
    /// </summary>
    public static class WebGLBuilder
    {
        private const string OutputFolder = "Builds/WebGL";
        private const string ZipPath = "Builds/two-chefs-webgl.zip";
        private const string GameTitle = "İki Aşçı";
        private const int Width = 1280;
        private const int Height = 720;

        [MenuItem("Tools/Build/Build WebGL")]
        public static void Build()
        {
            string modelProblem = CheckPretrainedModel();
            if (modelProblem != null)
            {
                Debug.LogWarning("[Build] " + modelProblem);
                if (!Application.isBatchMode &&
                    !EditorUtility.DisplayDialog("Build WebGL", modelProblem + "\n\nYine de devam edilsin mi?", "Evet", "İptal"))
                    return;
            }

            SetupMenu.BuildAllScenes();

            BuildReport report = BuildWithWebSettings();
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"WebGL build {report.summary.result}, {report.summary.totalErrors} error(s).");

            if (File.Exists(ZipPath)) File.Delete(ZipPath);
            ZipFile.CreateFromDirectory(OutputFolder, ZipPath);
            float megabytes = new FileInfo(ZipPath).Length / (1024f * 1024f);
            Debug.Log($"[Build] WebGL build ready: {ZipPath} ({megabytes:F1} MB)");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(ZipPath);
        }

        /// <summary>Null when the shipped model exists and fits the current network.</summary>
        private static string CheckPretrainedModel()
        {
            string text = new ResourcesPretrainedModelSource().LoadPretrainedText();
            if (string.IsNullOrEmpty(text)) return "Eğitilmiş model yok (Tools/AI/Export Pretrained Model).";
            try
            {
                new DQNAgent(AISession.CreateConfig(), 1).LoadFromSaveData(new JsonUtilityModelSerializer().Deserialize(text));
                return null;
            }
            catch (Exception e)
            {
                return "Eğitilmiş model şu anki ağa uymuyor, yeniden eğitim gerekli: " + e.Message;
            }
        }

        private static BuildReport BuildWithWebSettings()
        {
            string productName = PlayerSettings.productName;
            int width = PlayerSettings.defaultWebScreenWidth;
            int height = PlayerSettings.defaultWebScreenHeight;
            WebGLCompressionFormat compression = PlayerSettings.WebGL.compressionFormat;
            bool fallback = PlayerSettings.WebGL.decompressionFallback;
            try
            {
                PlayerSettings.productName = GameTitle;
                PlayerSettings.defaultWebScreenWidth = Width;
                PlayerSettings.defaultWebScreenHeight = Height;
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                // Works on any host, even one that does not send the gzip header.
                PlayerSettings.WebGL.decompressionFallback = true;

                if (Directory.Exists(OutputFolder)) Directory.Delete(OutputFolder, true);
                return BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
                    locationPathName = OutputFolder,
                    target = BuildTarget.WebGL,
                    targetGroup = BuildTargetGroup.WebGL
                });
            }
            finally
            {
                PlayerSettings.productName = productName;
                PlayerSettings.defaultWebScreenWidth = width;
                PlayerSettings.defaultWebScreenHeight = height;
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
            }
        }
    }
}
