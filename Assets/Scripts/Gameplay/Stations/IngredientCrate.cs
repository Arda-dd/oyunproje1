using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Endless supply of one raw ingredient.</summary>
    public sealed class IngredientCrate : Station
    {
        [SerializeField] private ItemType provides = ItemType.Tomato;

        public ItemType Provides => provides;
        public override StationKind Kind => StationKind.IngredientCrate;

        public override bool TryInteract(Chef chef)
        {
            if (chef.IsHoldingSomething) return false;
            chef.GiveItem(provides);
            return true;
        }
    }
}
