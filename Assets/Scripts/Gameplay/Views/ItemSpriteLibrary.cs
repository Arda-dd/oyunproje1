using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    [CreateAssetMenu(menuName = "Game/Item Sprite Library", fileName = "ItemSprites")]
    public sealed class ItemSpriteLibrary : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public ItemType item;
            public Sprite sprite;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public Sprite Get(ItemType item)
        {
            foreach (Entry entry in entries)
                if (entry.item == item) return entry.sprite;
            return null;
        }

        public void Set(ItemType item, Sprite sprite)
        {
            entries.RemoveAll(e => e.item == item);
            entries.Add(new Entry { item = item, sprite = sprite });
        }

        /// <summary>Scale that makes the sprite's longest side 1 local unit.</summary>
        public static float FitScale(Sprite sprite)
        {
            Vector3 size = sprite.bounds.size;
            return 1f / Mathf.Max(size.x, size.y);
        }
    }
}
