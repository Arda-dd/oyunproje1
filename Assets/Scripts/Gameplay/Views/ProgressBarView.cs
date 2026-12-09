using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>World-space bar built from two sprites; the fill grows from the left.</summary>
    public sealed class ProgressBarView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private float width = 1f;

        public void Show(float value, Color color)
        {
            value = Mathf.Clamp01(value);
            SetVisible(true);
            fill.color = color;
            Transform t = fill.transform;
            t.localScale = new Vector3(width * value, t.localScale.y, 1f);
            t.localPosition = new Vector3(-width * 0.5f + width * value * 0.5f, t.localPosition.y, t.localPosition.z);
        }

        public void Hide()
        {
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (background != null) background.enabled = visible;
            if (fill != null) fill.enabled = visible;
        }
    }
}
