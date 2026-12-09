using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Slippery puddle (trigger). Chefs on it lose traction. Disappears after its lifetime.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class OilSlick : MonoBehaviour
    {
        private readonly List<ChefStatus> _inside = new List<ChefStatus>();
        private float _remaining = 8f;
        private bool _hitReported;

        public static int ActiveCount { get; private set; }

        /// <summary>Fired the first time a chef steps on this slick.</summary>
        public event Action<OilSlick> FirstContact;

        public bool HasBeenSteppedOn => _hitReported;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveCount = 0;

        public void Initialize(float lifetime)
        {
            _remaining = lifetime;
        }

        private void OnEnable() => ActiveCount++;

        private void OnDisable()
        {
            ActiveCount--;
            foreach (ChefStatus status in _inside)
                if (status != null) status.ExitOil();
            _inside.Clear();
        }

        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var status = other.GetComponentInParent<ChefStatus>();
            if (status == null || _inside.Contains(status)) return;
            _inside.Add(status);
            status.EnterOil();
            if (!_hitReported)
            {
                _hitReported = true;
                FirstContact?.Invoke(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var status = other.GetComponentInParent<ChefStatus>();
            if (status == null || !_inside.Remove(status)) return;
            status.ExitOil();
        }
    }
}
