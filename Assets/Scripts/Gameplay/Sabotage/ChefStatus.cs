using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Timed status effects caused by sabotage: frozen, floured, standing on oil.</summary>
    [RequireComponent(typeof(Chef))]
    public sealed class ChefStatus : MonoBehaviour
    {
        [SerializeField] private GameObject frozenVisual;
        [Tooltip("Traction multiplier while standing on oil (lower = slides more).")]
        [SerializeField] private float oilTraction = 0.06f;

        private Chef _chef;
        private float _frozenRemaining;
        private float _flourRemaining;
        private float _reversedControlsRemaining;
        private int _oilContacts;

        public Chef Chef => _chef;
        public bool IsFrozen => _frozenRemaining > 0f;
        public bool IsFloured => _flourRemaining > 0f;
        public bool IsReversed => _reversedControlsRemaining > 0f;
        public float ReverseControlsRemaining => _reversedControlsRemaining;
        public bool IsOnOil => _oilContacts > 0;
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
            _chef.TractionMultiplier = IsOnOil ? oilTraction : 1f;
            if (frozenVisual != null && frozenVisual.activeSelf != IsFrozen) frozenVisual.SetActive(IsFrozen);
        }
    }
}
