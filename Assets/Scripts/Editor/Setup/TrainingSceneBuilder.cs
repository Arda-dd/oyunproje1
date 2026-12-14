using Game.Gameplay;
using Game.Training;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Game.Editor.Setup.EditorSetupUtil;

namespace Game.Editor.Setup
{
    /// <summary>
    /// Builds Assets/Scenes/Training.unity: the same kitchen as the game, but the player chef is
    /// driven by BotPlayer and TrainingManager plays rounds back to back.
    /// </summary>
    internal static class TrainingSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Training.unity";

        public static void Build(PlaceholderSprites sprites, KitchenPrefabs prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            KitchenScene kitchen = GameSceneBuilder.BuildKitchen(sprites, prefabs);
            kitchen.Player.gameObject.AddComponent<BotPlayer>();

            // Visual effects only cost time here.
            foreach (ChefAnimator animator in Object.FindObjectsByType<ChefAnimator>(FindObjectsSortMode.None))
            {
                animator.enabled = false;
                animator.GetComponent<Animator>().enabled = false;
            }

            var manager = new GameObject("TrainingManager").AddComponent<TrainingManager>();
            SetRef(manager, "round", kitchen.Round);

            Canvas canvas = UIFactory.CreateCanvas("TrainingHUD");
            Image panel = UIFactory.Panel(canvas.transform, "Panel", new Color(0f, 0f, 0f, 0.7f));
            UIFactory.Anchor(panel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 190f));
            Text text = UIFactory.Label(panel.transform, "Text", "", 30, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(30f, 0f);

            var hud = canvas.gameObject.AddComponent<TrainingHUD>();
            SetRef(hud, "round", kitchen.Round);
            SetRef(hud, "text", text);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
