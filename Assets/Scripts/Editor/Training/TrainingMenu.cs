using System;
using System.IO;
using Game.AI;
using Game.AI.Persistence;
using Game.Core;
using Game.Editor.Setup;
using Game.Training;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.Training
{
    /// <summary>
    /// Tools/AI: start training, export the trained model for the game, throw training away.
    /// Training without opening the editor window:
    /// Unity -batchmode -nographics -projectPath . -executeMethod Game.Editor.Training.TrainingMenu.TrainFromCommandLine -trainingRounds 300
    /// </summary>
    [InitializeOnLoad]
    public static class TrainingMenu
    {
        private const string RoundsKey = "Game.Training.Rounds";
        private const string ExitKey = "Game.Training.ExitWhenDone";

        static TrainingMenu()
        {
            TrainingManager.SessionFinished += () => EditorApplication.isPlaying = false;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            // Static fields are lost when play mode reloads scripts, SessionState is not.
            TrainingManager.RoundLimitOverride = SessionState.GetInt(RoundsKey, 0);
        }

        [MenuItem("Tools/AI/Start Training")]
        public static void StartTraining()
        {
            if (EditorApplication.isPlaying) return;
            if (!File.Exists(TrainingSceneBuilder.ScenePath))
            {
                EditorUtility.DisplayDialog("Training", "Önce Tools/Setup/Build All Scenes çalıştırılmalı.", "Tamam");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(TrainingSceneBuilder.ScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/AI/Export Pretrained Model")]
        public static void ExportPretrainedModel()
        {
            string problem = TryExport(out string summary);
            if (problem != null) Debug.LogError("[Training] Export failed: " + problem);
            else Debug.Log("[Training] " + summary);
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Export Pretrained Model", problem ?? summary, "Tamam");
        }

        /// <summary>Copies the best trained model into Resources. Returns null on success, else the problem.</summary>
        private static string TryExport(out string summary)
        {
            summary = null;
            ModelSaveData data = TrainingManager.CreateStore().ReadForExport();
            if (data == null) return "Eğitilmiş model bulunamadı. Önce Tools/AI/Start Training çalıştırılmalı.";

            try { new DQNAgent(AISession.CreateConfig(), 1).LoadFromSaveData(data); }
            catch (Exception e) { return "Model şu anki ağ yapısına uymuyor, yeniden eğitim gerekli. " + e.Message; }

            if (File.Exists(ModelPaths.PretrainedAssetPath) && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Export Pretrained Model",
                    "Mevcut eğitimli model değiştirilecek. Devam edilsin mi?", "Evet", "İptal"))
                return "İptal edildi.";

            float average = TrainingStore.AverageScoreDifference(data.history, 20);
            float winRate = TrainingStore.WinRate(data.history, 20);
            data.mode = "pretrained";
            EditorSetupUtil.EnsureFolder(Path.GetDirectoryName(ModelPaths.PretrainedAssetPath)?.Replace('\\', '/'));
            File.WriteAllText(ModelPaths.PretrainedAssetPath, new JsonUtilityModelSerializer(false).Serialize(data));
            AssetDatabase.ImportAsset(ModelPaths.PretrainedAssetPath);
            summary = $"Model kaydedildi: {ModelPaths.PretrainedAssetPath} ({data.roundsPlayed} tur; " +
                      $"son 20 tur: kazanma {winRate:P0}, ortalama fark {average:F1})";
            return null;
        }

        [MenuItem("Tools/AI/Delete Training Progress")]
        public static void DeleteTrainingProgress()
        {
            if (EditorApplication.isPlaying) return;
            if (EditorUtility.DisplayDialog("Delete Training Progress",
                    "Eğitim kayıtları silinecek, sonraki eğitim sıfırdan başlayacak. Dışa aktarılmış model silinmez.", "Sil", "İptal"))
                TrainingManager.CreateStore().Clear();
        }

        public static void TrainFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-trainingRounds");
            int rounds = index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int n) ? n : 300;

            SetupMenu.BuildAllScenes();
            EditorSceneManager.OpenScene(TrainingSceneBuilder.ScenePath);
            SessionState.SetInt(RoundsKey, rounds);
            TrainingManager.RoundLimitOverride = rounds;
            SessionState.SetBool(ExitKey, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(ExitKey, false)) return;
            SessionState.EraseBool(ExitKey);
            SessionState.EraseInt(RoundsKey);
            EditorApplication.Exit(0);
        }
    }
}
