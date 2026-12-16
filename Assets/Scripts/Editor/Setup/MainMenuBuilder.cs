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
            
            Text title = UIFactory.Label(canvas.transform, "Title", "<b>ArtiChef</b>", 96, TextAnchor.MiddleCenter);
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
            
            Button stats = UIFactory.Button(canvas.transform, "StatsButton", "Yapay Zeka İstatistikleri");
            Place((RectTransform)stats.transform, -260f, new Vector2(700f, 70f));

            Text info = UIFactory.Label(canvas.transform, "Info", "", 28, TextAnchor.MiddleCenter);
            Place(info.rectTransform, -350f, new Vector2(1400, 50f));
            UIFactory.FullscreenToggle(canvas.transform);
            StatsPanel statsPanel = CreateStatsPanel(canvas.transform);

            var menu = canvas.gameObject.AddComponent<MainMenu>();
            EditorSetupUtil.SetRef(menu, "untrainedButton", untrained);
            EditorSetupUtil.SetRef(menu, "pretrainedButton", pretrained);
            EditorSetupUtil.SetRef(menu, "resetButton", reset);
            EditorSetupUtil.SetRef(menu, "infoText", info);
            EditorSetupUtil.SetRef(menu, "statsButton", stats);
            EditorSetupUtil.SetRef(menu, "statsPanel", statsPanel);

            EditorSceneManager.SaveScene(scene,ScenePath);

        }

        /// <summary>
        /// Centers the element horizantally at the given height
        /// </summary>
        private static void Place(RectTransform rect, float y, Vector2 size, float x = 0f)
        {
            var center = new Vector2(0.5f, 0.5f);
            UIFactory.Anchor(rect, center, center, center, new Vector2(x, y), size);
        }
        private static StatsPanel CreateStatsPanel(Transform parent)
        {
            Image panel = UIFactory.Panel(parent, "StatsPanel", new Color(0.08f, 0.07f, 0.1f, 1f));
            EditorSetupUtil.Stretch(panel.rectTransform);

            Text title = UIFactory.Label(panel.transform, "Title", "<b>YAPAY ZEKA İSTATİSTİKLERİ</b>", 56, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 430f, new Vector2(1400f, 80f));

            Button untrainedTab = UIFactory.Button(panel.transform, "UntrainedTab", "Eğitimsiz");
            Place((RectTransform)untrainedTab.transform, 340f, new Vector2(300f, 60f), -170f);
            Button pretrainedTab = UIFactory.Button(panel.transform, "PretrainedTab", "Eğitimli");
            Place((RectTransform)pretrainedTab.transform, 340f, new Vector2(300f, 60f), 170f);

            Text axis = UIFactory.Label(panel.transform, "AxisLabel", "Son 5 turdaki kazanma oranı (her çubuk bir tur)", 26, TextAnchor.MiddleCenter);
            Place(axis.rectTransform, 275f, new Vector2(1400f, 40f));

            Image chart = UIFactory.Panel(panel.transform, "Chart", new Color(1f, 1f, 1f, 0.08f));
            Place(chart.rectTransform, -20f, new Vector2(1400f, 520f));
            Text top = UIFactory.Label(panel.transform, "Max", "%100", 24, TextAnchor.MiddleRight);
            Place(top.rectTransform, 225f, new Vector2(100f, 30f), -770f);
            Text bottom = UIFactory.Label(panel.transform, "Min", "%0", 24, TextAnchor.MiddleRight);
            Place(bottom.rectTransform, -265f, new Vector2(100f, 30f), -770f);

            Text summary = UIFactory.Label(panel.transform, "Summary", "", 30, TextAnchor.MiddleCenter);
            Place(summary.rectTransform, -340f, new Vector2(1400f, 50f));

            Button close = UIFactory.Button(panel.transform, "CloseButton", "Kapat");
            Place((RectTransform)close.transform, -440f, new Vector2(400f, 70f));

            var stats = panel.gameObject.AddComponent<StatsPanel>();
            EditorSetupUtil.SetRef(stats, "chartArea", chart.rectTransform);
            EditorSetupUtil.SetRef(stats, "summaryText", summary);
            EditorSetupUtil.SetRef(stats, "untrainedTab", untrainedTab);
            EditorSetupUtil.SetRef(stats, "pretrainedTab", pretrainedTab);
            EditorSetupUtil.SetRef(stats, "closeButton", close);

            panel.gameObject.SetActive(false);
            return stats;
        }
    }
}