using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Stores one item of any kind.</summary>
    public sealed class CounterStation : Station
    {
        [SerializeField] private ItemView itemView;

        private ItemType _item = ItemType.None;

        public override StationKind Kind => StationKind.Counter;
        public override ItemType StoredItem => _item;

        private void Start()
        {
            Refresh();
        }

        public override bool TryInteract(Chef chef)
        {
            if (chef.IsHoldingSomething && _item == ItemType.None)
            {
                _item = chef.TakeHeldItem();
                Refresh();
                return true;
            }
            if (!chef.IsHoldingSomething && _item != ItemType.None)
            {
                chef.GiveItem(_item);
                _item = ItemType.None;
                Refresh();
                return true;
            }
            return false;
        }

        public override bool TryDestroyStoredIngredient()
        {
            if (!ItemTypes.IsIngredient(_item)) return false;
            _item = ItemType.None;
            Refresh();
            return true;
        }

        private void Refresh()
        {
            if (itemView != null) itemView.SetItem(_item);
        }
    }
}
