using System.Threading.Tasks;
using Game.AI.Persistence;
using Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    ///<summary>Main Menu: pick the AI mode or reset the untrained progress.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        public const string GameSceneName = "Game";

        [SerializeField] private Button untrainedButton;
        [SerializeField] private Button pretrainedButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Text infoText;

        private async Task Start()
        {
            untrainedButton.onClick.AddListener(() => StartGame(AIMode.Untrained));
            pretrainedButton.onClick.AddListener(() => StartGame(AIMode.Pretrained));
            resetButton.onClick.AddListener(ResetUntrained);
            RefreshInfo();
        }

        private void StartGame(AIMode mode)
        {
            AISession.StartSession(mode);
            SceneManager.LoadScene(GameSceneName);
        }

        private void ResetUntrained()
        {
            AISession.ResetUntrainedProgress();
            RefreshInfo();
        }
        private void RefreshInfo()
        {
            infoText.text = AISession.Store.HasProgress(AIMode.Untrained) ? "Eğitimsiz yapay zekanın kayıtlı bir ilerlemesi var, kaldığı yerden devam edecek." : "Eğitimsiz yapay zeka sıfırdan, rastgele kararlarla başlayacak.";
        }
    }
}