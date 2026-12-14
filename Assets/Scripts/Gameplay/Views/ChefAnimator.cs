using Game.AI;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Feeds the chef's state into the Animator and flips the sprite to face the move direction.
    /// Purely visual: it never chooses or changes what the chef does.
    /// </summary>
    [RequireComponent(typeof(Chef), typeof(Animator))]
    public sealed class ChefAnimator : MonoBehaviour
    {
        public static readonly int SpeedParam = Animator.StringToHash("Speed");
        public static readonly int IsWorkingParam = Animator.StringToHash("IsWorking");
        public static readonly int IsFrozenParam = Animator.StringToHash("IsFrozen");
        public static readonly int ThrowParam = Animator.StringToHash("Throw");

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private float flipThreshold = 0.1f;

        private Chef _chef;
        private Animator _animator;
        private OpponentController _opponent;

        private void Awake()
        {
            _chef = GetComponent<Chef>();
            _animator = GetComponent<Animator>();
            _opponent = GetComponent<OpponentController>();
        }

        private void OnEnable()
        {
            if (_opponent != null) _opponent.ActionExecuted += OnActionExecuted;
        }

        private void OnDisable()
        {
            if (_opponent != null) _opponent.ActionExecuted -= OnActionExecuted;
        }

        private void Update()
        {
            Vector2 velocity = _chef.Velocity;
            _animator.SetFloat(SpeedParam, velocity.magnitude);
            _animator.SetBool(IsWorkingParam, _chef.IsWorking);
            _animator.SetBool(IsFrozenParam, _chef.IsFrozen);

            if (body != null && Mathf.Abs(velocity.x) > flipThreshold)
                body.flipX = velocity.x < 0f;
        }

        private void OnActionExecuted(OpponentAction action, ActionOutcome outcome)
        {
            bool isSabotage = action != OpponentAction.ContinueCooking && action != OpponentAction.Idle;
            if (isSabotage && outcome != ActionOutcome.Wasted)
                _animator.SetTrigger(ThrowParam);
        }
    }
}
