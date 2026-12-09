using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Placeholder item visual: a tinted sprite, hidden when empty.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ItemView : MonoBehaviour
    {
        private SpriteRenderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        public void SetItem(ItemType item)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            _renderer.enabled = item != ItemType.None;
            _renderer.color = ItemColors.Get(item);
        }
    }

    public static class ItemColors
    {
        public static Color Get(ItemType item)
        {
            switch (item)
            {
                case ItemType.Tomato: return new Color(0.9f, 0.15f, 0.15f);
                case ItemType.ChoppedTomato: return new Color(1f, 0.5f, 0.4f);
                case ItemType.Salad: return new Color(0.3f, 0.8f, 0.3f);
                case ItemType.Potato: return new Color(0.8f, 0.65f, 0.4f);
                case ItemType.CookingSoup: return new Color(0.95f, 0.85f, 0.3f);
                case ItemType.Soup: return new Color(0.95f, 0.55f, 0.15f);
                case ItemType.BurntSoup: return new Color(0.15f, 0.1f, 0.1f);
                default: return Color.clear;
            }
        }
    }
}
