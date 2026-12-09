using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Turns chopped tomato into a plated salad.</summary>
    public sealed class PlateStation : Station
    {
        public override StationKind Kind => StationKind.PlateStation;

        public override bool TryInteract(Chef chef)
        {
            if (chef.HeldItem != ItemType.ChoppedTomato) return false;
            chef.TakeHeldItem();
            chef.GiveItem(ItemType.Salad);
            return true;
        }
    }
}
