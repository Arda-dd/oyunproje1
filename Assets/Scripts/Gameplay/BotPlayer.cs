using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Rule-based stand-in for the human player: cooks with the same CookingRoutine as the AI chef
    /// and walks around oil. Add it to Chef_Player in a scene; the human controller is turned off while it runs.
    /// </summary>
    [RequireComponent(typeof(Chef))]
    public sealed class BotPlayer : MonoBehaviour
    {
        [Tooltip("Distance kept from an oil center: oil radius (0.65) + chef radius (0.35).")]
        [SerializeField] private float avoidRadius = 1.0f;
        [SerializeField] private float lookAhead = 1.0f;
        [Tooltip("If the bot barely moves for this long while avoiding, it walks straight through the oil.")]
        [SerializeField] private float stuckTime = 0.75f;
        [SerializeField] private float ignoreOilTime = 1.5f;

        private readonly List<Vector2> _oilPositions = new List<Vector2>(8);
        private Chef _chef;
        private PlayerController _player;
        private CookingRoutine _routine;
        private Vector2 _lastPosition;
        private float _stuckTimer;
        private float _ignoreOilTimer;

        private void Awake()
        {
            _chef = GetComponent<Chef>();
            _player = GetComponent<PlayerController>();
        }

        private void OnEnable()
        {
            if (_player != null) _player.enabled = false;
        }

        private void OnDisable()
        {
            _routine?.Stop();
            if (_player != null) _player.enabled = true;
        }

        private void Start()
        {
            _routine = new CookingRoutine(_chef) { SteeringFilter = AvoidOil };
            _lastPosition = _chef.Position;
        }

        private void Update()
        {
            _routine.Tick(Time.deltaTime);
        }

        private Vector2 AvoidOil(Vector2 direction)
        {
            float dt = Time.deltaTime;
            Vector2 position = _chef.Position;
            bool barelyMoved = (position - _lastPosition).sqrMagnitude < 0.0001f;
            _lastPosition = position;

            if (_ignoreOilTimer > 0f)
            {
                _ignoreOilTimer -= dt;
                return direction.normalized;
            }

            _oilPositions.Clear();
            foreach (OilSlick oil in OilSlick.Active)
                if (oil != null) _oilPositions.Add(oil.transform.position);

            float toTarget = _routine.CurrentTarget != null
                ? Vector2.Distance(position, _routine.CurrentTarget.Position)
                : float.PositiveInfinity;
            Vector2 steered = OilAvoidance.Steer(position, direction, _oilPositions, avoidRadius, lookAhead, toTarget);

            bool avoiding = Vector2.Dot(steered, direction.normalized) < 0.99f;
            _stuckTimer = avoiding && barelyMoved ? _stuckTimer + dt : 0f;
            if (_stuckTimer >= stuckTime)
            {
                _stuckTimer = 0f;
                _ignoreOilTimer = ignoreOilTime;
            }
            return steered;
        }
    }
}
