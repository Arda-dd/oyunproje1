using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI
{
    /// <summary>The AI panel is hidden for normal play; the I key shows it. The choice is kept between rounds.</summary>
    public sealed class AIPanelToggle : MonoBehaviour
    {
        [SerializeField] private GameObject panel;

        private static bool s_visible;

        private InputAction _action;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_visible = false;

        private void Awake() => _action = new InputAction("AIPanel", InputActionType.Button, "<Keyboard>/i");
        private void OnEnable() => _action.Enable();
        private void OnDisable() => _action.Disable();
        private void OnDestroy() => _action?.Dispose();

        private void Start() => panel.SetActive(s_visible);

        private void Update()
        {
            if (_action.WasPressedThisFrame()) Toggle();
        }

        public void Toggle()
        {
            s_visible = !panel.activeSelf;
            panel.SetActive(s_visible);
        }
    }
}
