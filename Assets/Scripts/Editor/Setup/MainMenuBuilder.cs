using UnityEngine;
using Game.UI;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Editor.Setup
{
    ///<summary>Builds Assets/Scene/MainMenu.unity: title, mode buttons and reset button </summary>
    internal static class MainMenuBuilder
    {
        public const string ScenePath = "Assets/Scenes/MainMenu.unity";
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.1f, 0.14f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Canvas canvas = UIFactory.CreateCanvas("MainMenuCanvas");
            
            Text title = UIFactory.Label(canvas.transform, "Title", "<b>YEMEK YARIŞMASI</b>", 96, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 300f, new Vector2(1400f, 140f));
            
            Text subtitle = UIFactory.Label(canvas.transform, "Subtitle", "Yapay zekalı rakip aşçıya karşı", 36, TextAnchor.MiddleCenter);
            Place(subtitle.rectTransform, 200f, new Vector2(1400f, 60f));

            Button untrained = UIFactory.Button(canvas.transform, "UntrainedButton", "Eğitimsiz Yapay Zeka ile Başla");
            Place((RectTransform)untrained.transform, 60f, new Vector2(700f, 90f));

            Button pretrained = UIFactory.Button(canvas.transform, "PretrainedButton", "Eğitimli Yapay Zeka ile Başla");
            Place((RectTransform)pretrained.transform, -50f, new Vector2(700f, 90f));

            Button reset = UIFactory.Button(canvas.transform, "ResetButton", "Eğitimsiz İlerlemeyi Sıfırla");
            Place((RectTransform)reset.transform, -160f, new Vector2(700F, 90F));
            reset.GetComponent<Image>().color = new Color(0.6f, 0.6f, 0.65f);

            Text info = UIFactory.Label(canvas.transform, "Info", "", 28, TextAnchor.MiddleCenter);
            Place(info.rectTransform, -260f, new Vector2(1400, 50f));

            var menu = canvas.gameObject.AddComponent<MainMenu>();
            EditorSetupUtil.SetRef(menu, "untrainedButton", untrained);
            EditorSetupUtil.SetRef(menu, "pretrainedButton", pretrained);
            EditorSetupUtil.SetRef(menu, "resetButton", reset);
            EditorSetupUtil.SetRef(menu, "infoText", info);

            EditorSceneManager.SaveScene(scene,ScenePath);

        }

        /// <summary>
        /// Centers the element horizantally at the given height
        /// </summary>
        private static void Place(RectTransform rect, float y, Vector2 size)
        {
            var center = new Vector2(0.5f, 0.5f);
            UIFactory.Anchor(rect, center, center, center, new Vector2(0f, y), size);
        }
    }
}