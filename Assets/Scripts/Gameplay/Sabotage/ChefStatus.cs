using System.Collections;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Timed status effects caused by sabotage: frozen, floured, reversed, on oil, in the dark.</summary>
    [RequireComponent(typeof(Chef))]
    public sealed class ChefStatus : MonoBehaviour
    {
        [SerializeField] private GameObject frozenVisual;
        [Tooltip("Traction multiplier while standing on oil (lower = slides more).")]
        [SerializeField] private float oilTraction = 0.06f;
        [Tooltip("Movement speed multiplier while the lights are out.")]
        [SerializeField] private float darkSpeedMultiplier = 0.6f;

        private Chef _chef;
        private float _frozenRemaining;
        private float _flourRemaining;
        private float _reversedControlsRemaining;
        private int _oilContacts;
        private Coroutine _darkRoutine;
        private float _darkEndsAt;

        public Chef Chef => _chef;
        public bool IsFrozen => _frozenRemaining > 0f;
        public bool IsFloured => _flourRemaining > 0f;
        public bool IsReversed => _reversedControlsRemaining > 0f;
        public float ReverseControlsRemaining => _reversedControlsRemaining;
        public bool IsOnOil => _oilContacts > 0;
        public bool IsInDark { get; private set; }
        public float DarkRemaining => IsInDark ? Mathf.Max(0f, _darkEndsAt - Time.time) : 0f;
        public float FrozenRemaining => _frozenRemaining;
        public float FlourRemaining => _flourRemaining;

        private void Awake()
        {
            _chef = GetComponent<Chef>();
            Apply();
        }

        public void ApplyFreeze(float seconds) => _frozenRemaining = Mathf.Max(_frozenRemaining, seconds);
        public void ApplyFlour(float seconds) => _flourRemaining = Mathf.Max(_flourRemaining, seconds);
        public void ApplyReverse(float seconds) => _reversedControlsRemaining = Mathf.Max(_reversedControlsRemaining, seconds);
        /// <summary>
        /// Lights out for <paramref name="seconds"/> (scaled game time). Calling again restarts the
        /// timer instead of stacking a second one.
        /// </summary>
        public void ApplyDarkness(float seconds)
        {
            if (_darkRoutine != null) StopCoroutine(_darkRoutine);
            _darkRoutine = StartCoroutine(DarknessRoutine(seconds));
        }

        private IEnumerator DarknessRoutine(float seconds)
        {
            IsInDark = true;
            _darkEndsAt = Time.time + seconds;
            DarknessOverlay.Darken(_chef.Side, seconds);
            Apply();

            yield return new WaitForSeconds(seconds);

            IsInDark = false;
            _darkRoutine = null;
            Apply();
        }

        private void OnDisable()
        {
            if (_darkRoutine != null) StopCoroutine(_darkRoutine);
            _darkRoutine = null;
            IsInDark = false;
        }

        public void EnterOil() => _oilContacts++;
        public void ExitOil() => _oilContacts = Mathf.Max(0, _oilContacts - 1);

        private void Update()
        {
            float dt = Time.deltaTime;
            _frozenRemaining = Mathf.Max(0f, _frozenRemaining - dt);
            _flourRemaining = Mathf.Max(0f, _flourRemaining - dt);
            _reversedControlsRemaining = Mathf.Max(0f, _reversedControlsRemaining - dt);
            Apply();
        }

        private void Apply()
        {
            _chef.IsFrozen = IsFrozen;
            _chef.ControlsReversed = IsReversed;
            _chef.SpeedMultiplier = IsInDark ? darkSpeedMultiplier : 1f;
            _chef.TractionMultiplier = IsOnOil ? oilTraction : 1f;
            if (frozenVisual != null && frozenVisual.activeSelf != IsFrozen) frozenVisual.SetActive(IsFrozen);
        }
    }
}
