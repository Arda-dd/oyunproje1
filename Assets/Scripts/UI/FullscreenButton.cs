using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Switches between full screen and windowed. The browser may also leave full screen by itself (Esc).</summary>
    [RequireComponent(typeof(Button))]
    public sealed class FullscreenButton : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private Text label;

        // On press, not on click: browsers apply the request at the next input event, which is then the release.
        public void OnPointerDown(PointerEventData eventData) => Screen.fullScreen = !Screen.fullScreen;

        private void Update() => label.text = Caption(Screen.fullScreen);

        public static string Caption(bool isFullscreen) => isFullscreen ? "Pencere Modu" : "Tam Ekran";
    }
}
