using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Destroys whatever the chef is holding.</summary>
    public sealed class TrashBin : Station
    {
        public override StationKind Kind => StationKind.TrashBin;

        public override bool TryInteract(Chef chef)
        {
            if (!chef.IsHoldingSomething) return false;
            chef.TakeHeldItem();
            return true;
        }
    }
}
