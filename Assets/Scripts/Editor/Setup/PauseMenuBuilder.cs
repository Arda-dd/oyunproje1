using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor.Setup
{
    /// <summary>
    /// Adds the Esc pause menu (hidden at start) to the currently open scene.
    /// </summary>
    internal static class PauseMenuBuilder
    {
        public static void Create()
        {
            Canvas canvas = UIFactory.CreateCanvas("PauseCanvas", 50);

            Image panel = UIFactory.Panel(canvas.transform, "PausePanel", new Color(0.04f, 0.04f, 0.06f, 0.95f));
            EditorSetupUtil.Stretch(panel.rectTransform);

            Text title = UIFactory.Label(panel.transform, "Title", "<b>DURAKLATILDI</b>", 72, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 260f, new Vector2(1000f, 110f));

            Button resume = UIFactory.Button(panel.transform, "ResumeButton", "Devam Et");
            Place((RectTransform)resume.transform, 120f, new Vector2(500f, 80f));

            Button restart = UIFactory.Button(panel.transform, "RestartButton", "Yeniden Başla");
            Place((RectTransform)restart.transform, 20f, new Vector2(500f, 80f));

            Button mainMenu = UIFactory.Button(panel.transform, "MainMenuButton", "Ana Menü");
            Place((RectTransform)mainMenu.transform, -80f, new Vector2(500f, 80f));

            Text musicLabel = UIFactory.Label(panel.transform, "MusicLabel", "Müzik", 28, TextAnchor.MiddleCenter);
            Place(musicLabel.rectTransform, -170f, new Vector2(500f, 40f));
            Slider music = CreateSlider(panel.transform, "MusicSlider");
            Place((RectTransform)music.transform, -210f, new Vector2(500f, 30f));

            Text sfxLabel = UIFactory.Label(panel.transform, "SfxLabel", "Efektler", 28, TextAnchor.MiddleCenter);
            Place(sfxLabel.rectTransform, -255f, new Vector2(500f, 40f));
            Slider sfx = CreateSlider(panel.transform, "SfxSlider");
            Place((RectTransform)sfx.transform, -295f, new Vector2(500f, 30f));

            UIFactory.FullscreenToggle(panel.transform);

            var menu = canvas.gameObject.AddComponent<PauseMenu>();
            EditorSetupUtil.SetRef(menu, "panel", panel.gameObject);
            EditorSetupUtil.SetRef(menu, "resumeButton", resume);
            EditorSetupUtil.SetRef(menu, "restartButton", restart);
            EditorSetupUtil.SetRef(menu, "mainMenuButton", mainMenu);
            EditorSetupUtil.SetRef(menu, "musicSlider", music);
            EditorSetupUtil.SetRef(menu, "sfxSlider", sfx);        
        }

        private static Slider CreateSlider(Transform parent, string name)
        {
            var resources = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")
            };
            GameObject go = DefaultControls.CreateSlider(resources);
            go.name = name;
            go.transform.SetParent(parent, false);
            return go.GetComponent<Slider>();
        }

        private static void Place(RectTransform rect, float y, Vector2 size)
        {
            var center = new Vector2(0.5f, 0.5f);
            UIFactory.Anchor(rect, center, center, center, new Vector2(0f, y), size);
        }
    }
}