using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Hands the held dish to the round manager, which checks it against the order.</summary>
    public sealed class DeliveryWindow : Station
    {
        public override StationKind Kind => StationKind.DeliveryWindow;

        public override bool TryInteract(Chef chef)
        {
            RoundManager round = RoundManager.Instance;
            return round != null && round.TryDeliver(chef);
        }
    }
}
