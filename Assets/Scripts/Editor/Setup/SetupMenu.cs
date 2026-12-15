using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.Setup
{
    /// <summary>Tools/Setup/Build All Scenes: generates placeholder art, prefabs, scenes and Build Settings.</summary>
    public static class SetupMenu
    {
        [MenuItem("Tools/Setup/Build All Scenes")]
        public static void BuildAllScenes()
        {
            if (File.Exists(GameSceneBuilder.ScenePath) && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog("Build All Scenes",
                    "Sahneler ve prefab'lar yeniden oluşturulacak; bunlarda elle yapılan değişiklikler kaybolur. Devam edilsin mi?",
                    "Evet", "İptal"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            PlaceholderSprites sprites = PlaceholderArt.EnsureSprites();
            KitchenPrefabs prefabs = PrefabFactory.BuildAll(sprites);

            EditorSetupUtil.EnsureFolder("Assets/Scenes");
            GameSceneBuilder.Build(sprites, prefabs);
            // Editor-only scene: left out of the Build Settings on purpose.
            TrainingSceneBuilder.Build(sprites, prefabs);
            MainMenuBuilder.Build();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuBuilder.ScenePath, true),
                new EditorBuildSettingsScene(GameSceneBuilder.ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MainMenuBuilder.ScenePath);
            Debug.Log("[Setup] Game scene, prefabs and Build Settings generated.");
        }
    }
}
