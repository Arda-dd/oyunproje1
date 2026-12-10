using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Gameplay
{
    /// <summary>Human input: WASD to move, E to interact (gamepad: left stick + south button).</summary>
    [RequireComponent(typeof(Chef))]
    public sealed class PlayerController : MonoBehaviour
    {
        private Chef _chef;
        private InputAction _move;
        private InputAction _interact;

        private void Awake()
        {
            _chef = GetComponent<Chef>();

            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddBinding("<Gamepad>/leftStick");

            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonSouth");
        }

        private void OnEnable()
        {
            _move.Enable();
            _interact.Enable();
        }

        private void OnDisable()
        {
            _move.Disable();
            _interact.Disable();
            if (_chef != null) _chef.SetMoveInput(Vector2.zero);
        }

        private void OnDestroy()
        {
            _move.Dispose();
            _interact.Dispose();
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;
            bool active = Time.timeScale > 0f && (round == null || round.IsPlaying);

            _chef.SetMoveInput(active ? _move.ReadValue<Vector2>() : Vector2.zero);
            if (active && _interact.WasPressedThisFrame())
                _chef.TryInteract();
        }
    }
}
