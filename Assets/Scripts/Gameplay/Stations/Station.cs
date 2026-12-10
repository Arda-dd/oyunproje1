using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    public enum StationKind
    {
        IngredientCrate,
        CuttingBoard,
        Stove,
        PlateStation,
        DeliveryWindow,
        Counter,
        TrashBin
    }

    /// <summary>Base class for everything a chef can interact with. Belongs to one side.</summary>
    public abstract class Station : MonoBehaviour
    {
        private static readonly List<Station> s_all = new List<Station>();

        /// <summary>All enabled stations in the loaded scene(s).</summary>
        public static IReadOnlyList<Station> All => s_all;

        [SerializeField] private ChefSide side = ChefSide.Player;

        public ChefSide Side => side;
        public Vector2 Position => transform.position;
        public abstract StationKind Kind { get; }

        /// <summary>The item currently on/in this station (None if empty).</summary>
        public virtual ItemType StoredItem => ItemType.None;

        /// <summary>Performs the station's interaction for this chef. Returns false if nothing happened.</summary>
        public abstract bool TryInteract(Chef chef);

        /// <summary>For the StealIngredient sabotage: destroys a stored ingredient if there is one.</summary>
        public virtual bool TryDestroyStoredIngredient() => false;

        protected virtual void OnEnable()
        {
            if (!s_all.Contains(this)) s_all.Add(this);
        }

        protected virtual void OnDisable()
        {
            s_all.Remove(this);
        }

        public static Station FindOnSide(ChefSide side, StationKind kind, ItemType provides = ItemType.None)
        {
            foreach (Station station in s_all)
            {
                if (station.side != side || station.Kind != kind) continue;
                if (provides != ItemType.None && station is IngredientCrate crate && crate.Provides != provides) continue;
                return station;
            }
            return null;
        }
    }
}
