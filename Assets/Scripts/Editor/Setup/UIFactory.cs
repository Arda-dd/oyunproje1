using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor.Setup
{
    /// <summary>uGUI construction helpers (legacy Text with the built-in font: no TMP import needed).</summary>
    internal static class UIFactory
    {
        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void Anchor(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, string name, string text, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<Text>();
            label.font = EditorSetupUtil.DefaultFont;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = Color.white;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        /// <summary>Full screen toggle in the top right corner.</summary>
        public static void FullscreenToggle(Transform parent)
        {
            Button button = Button(parent, "FullscreenButton", FullscreenButton.Caption(false));
            Anchor((RectTransform)button.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-30f, -30f), new Vector2(280f, 70f));
            var toggle = button.gameObject.AddComponent<FullscreenButton>();
            EditorSetupUtil.SetRef(toggle, "label", button.GetComponentInChildren<Text>());
        }

        public static Button Button(Transform parent, string name, string caption)
        {
            Image image = Panel(parent, name, new Color(0.95f, 0.6f, 0.15f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = Label(image.transform, "Text", caption, 32, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            text.color = new Color(0.1f, 0.1f, 0.1f);
            EditorSetupUtil.Stretch(text.rectTransform);
            return button;
        }
    }
}
