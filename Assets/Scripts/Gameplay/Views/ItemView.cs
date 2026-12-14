using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Shows the item sprite from the library, or a tinted placeholder if none.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ItemView : MonoBehaviour
    {
        [SerializeField] private ItemSpriteLibrary library;

        private SpriteRenderer _renderer;
        private Sprite _fallbackSprite;
        private Vector3 _baseScale;
        private bool _initialized;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_initialized) return;
            _renderer = GetComponent<SpriteRenderer>();
            _fallbackSprite = _renderer.sprite;
            _baseScale = transform.localScale;
            _initialized = true;
        }

        public void SetItem(ItemType item)
        {
            Initialize();
            _renderer.enabled = item != ItemType.None;

            Sprite art = library != null ? library.Get(item) : null;
            if (art != null)
            {
                _renderer.sprite = art;
                _renderer.color = Color.white;
                transform.localScale = _baseScale * ItemSpriteLibrary.FitScale(art);
            }
            else
            {
                _renderer.sprite = _fallbackSprite;
                _renderer.color = ItemColors.Get(item);
                transform.localScale = _baseScale;
            }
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
