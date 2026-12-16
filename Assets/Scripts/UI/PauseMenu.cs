using Game.Core;
using Game.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Game.Audio;

namespace Game.UI
{
    /// <summary>
    /// Esc pauses the game: resume, restart round, back to main menu, master volume.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public const string MainMenuSceneName = "MainMenu";

        [SerializeField] private GameObject panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        private InputAction _pauseAction;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            _pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            // In the browser Esc also leaves full screen, so P pauses too.
            _pauseAction.AddBinding("<Keyboard>/p");
            _pauseAction.AddBinding("<Gamepad>/start");
        }

        private void OnEnable() => _pauseAction.Enable();
        private void OnDisable() => _pauseAction.Disable();

        private void OnDestroy()
        {
            _pauseAction?.Dispose();
            Time.timeScale = 1f;
        }

        private void Start()
        {
            resumeButton.onClick.AddListener(Resume);
            restartButton.onClick.AddListener(Restart);
            mainMenuButton.onClick.AddListener(GoToMainMenu);
            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                musicSlider.value = audio.MusicVolume;
                sfxSlider.value = audio.SfxVolume;
                musicSlider.onValueChanged.AddListener(audio.SetMusicVolume);
                sfxSlider.onValueChanged.AddListener(audio.SetSfxVolume);
            }
            panel.SetActive(false);
        }

        private void Update()
        {
            if (!_pauseAction.WasPressedThisFrame()) return;
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            panel.SetActive(true);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            panel.SetActive(false);
        }

        private void Restart()
        {
            Time.timeScale = 1f;
            AISession.SaveProgress();
            RoundManager.Instance.RestartRound();
        }

        private void GoToMainMenu()
        {
            Time.timeScale = 1f;
            AISession.SaveProgress();
            SceneManager.LoadScene(MainMenuSceneName);
        }
    }
}