using System;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// A chef (player or AI). Holds at most one item, moves with a Rigidbody2D and interacts
    /// with the nearest station on its own side of the kitchen.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Chef : MonoBehaviour
    {
        [SerializeField] private ChefSide side = ChefSide.Player;
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float acceleration = 40f;
        [SerializeField] private float interactRange = 1.3f;
        [SerializeField] private ItemView heldItemView;

        private Rigidbody2D _body;
        private Vector2 _moveInput;

        public ChefSide Side => side;
        public ItemType HeldItem { get; private set; } = ItemType.None;
        public bool IsHoldingSomething => HeldItem != ItemType.None;
        public float InteractRange => interactRange;
        public float MoveSpeed => moveSpeed;
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;
        public Vector2 MoveInput => _moveInput;

        /// <summary>True while chopping (used for the Cook animation later).</summary>
        public bool IsWorking { get; set; }

        /// <summary>1 = normal grip. Lower values make the chef slide (oil spill).</summary>
        public float TractionMultiplier { get; set; } = 1f;

        /// <summary>When true the chef ignores movement input (round over).</summary>
        public bool MovementLocked { get; set; }

        /// <summary>Freeze sabotage: no movement input and no interaction.</summary>
        public bool IsFrozen { get; set; }
        /// <summary>Reverse controls sabotage: movement input is inverted (left/right, up/down).</summary>
        public bool ControlsReversed { get; set; }
        /// <summary>Lights-out sabotage slows the chef down (1 = normal speed).</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        public event Action<ItemType> HeldItemChanged;
        public event Action<Station> Interacted;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
        }

        private void Start()
        {
            RefreshHeldView();
        }

        public void SetMoveInput(Vector2 input)
        {
            _moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        private void FixedUpdate()
        {
            Vector2 input = ControlsReversed ? -_moveInput : _moveInput;
            Vector2 target = MovementLocked || IsFrozen ? Vector2.zero : input * moveSpeed * SpeedMultiplier;
            float maxDelta = acceleration * Mathf.Max(0.01f, TractionMultiplier) * Time.fixedDeltaTime;
            _body.linearVelocity = Vector2.MoveTowards(_body.linearVelocity, target, maxDelta);
        }

        /// <summary>Nearest station on this chef's side within interaction range, or null.</summary>
        public Station FindNearestStation()
        {
            Station best = null;
            float bestDistance = interactRange;
            Vector2 position = Position;
            foreach (Station station in Station.All)
            {
                if (station.Side != side) continue;
                float distance = Vector2.Distance(position, station.Position);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    best = station;
                }
            }
            return best;
        }

        public bool IsInRangeOf(Station station)
        {
            return station != null && Vector2.Distance(Position, station.Position) <= interactRange;
        }

        public bool TryInteract()
        {
            Station station = FindNearestStation();
            return TryInteractWith(station);
        }

        public bool TryInteractWith(Station station)
        {
            if (IsFrozen || station == null || station.Side != side || !IsInRangeOf(station)) return false;
            bool success = station.TryInteract(this);
            if (success) Interacted?.Invoke(station);
            return success;
        }

        public void GiveItem(ItemType item)
        {
            if (IsHoldingSomething)
                throw new InvalidOperationException($"{name} already holds {HeldItem}.");
            HeldItem = item;
            RefreshHeldView();
            HeldItemChanged?.Invoke(HeldItem);
        }

        public ItemType TakeHeldItem()
        {
            ItemType item = HeldItem;
            HeldItem = ItemType.None;
            RefreshHeldView();
            HeldItemChanged?.Invoke(HeldItem);
            return item;
        }

        /// <summary>Used by StealIngredient: destroys the held item if it is an ingredient.</summary>
        public bool TryDestroyHeldIngredient()
        {
            if (!ItemTypes.IsIngredient(HeldItem)) return false;
            TakeHeldItem();
            return true;
        }

        private void RefreshHeldView()
        {
            if (heldItemView != null) heldItemView.SetItem(HeldItem);
        }
    }
}
