using System.Collections.Generic;
using System.Text;
using Game.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Top bar: timer, scores, current order with step checklist, round-end panel.</summary>
    public sealed class GameHUD : MonoBehaviour
    {
        [SerializeField] private RoundManager round;
        [SerializeField] private OpponentController opponent;

        [SerializeField] private Text timerText;
        [SerializeField] private Text playerInfoText;
        [SerializeField] private Text opponentInfoText;

        [SerializeField] private GameObject roundEndPanel;
        [SerializeField] private Text roundEndText;
        [SerializeField] private Button restartButton;

        [Header("Sabotage effects")]
        [SerializeField] private ChefStatus playerStatus;
        [SerializeField] private Image flourOverlay;
        [SerializeField] private Text statusText;
        [SerializeField] private float flourMaxAlpha = 0.88f;

        private readonly StringBuilder _sb = new StringBuilder(256);
        private readonly List<ItemType> _items = new List<ItemType>(16);

        private void Start()
        {
            if (round == null) round = RoundManager.Instance;
            if (roundEndPanel != null) roundEndPanel.SetActive(false);
            if (restartButton != null) restartButton.onClick.AddListener(() => round.RestartRound());
            if (round != null) round.RoundEnded += OnRoundEnded;
        }

        private void OnDestroy()
        {
            if (round != null) round.RoundEnded -= OnRoundEnded;
        }

        private void Update()
        {
            if (round == null || round.Clock == null) return;

            int seconds = Mathf.CeilToInt(round.Clock.Remaining);
            timerText.text = $"{seconds / 60}:{seconds % 60:00}";
            timerText.color = seconds <= 10 ? new Color(1f, 0.35f, 0.3f) : Color.white;

            UpdateSabotageEffects();
            playerInfoText.text = BuildSideText(ChefSide.Player, "SEN");
            opponentInfoText.text = BuildSideText(ChefSide.Opponent, "RAKİP AŞÇI");
        }

        private void UpdateSabotageEffects()
        {
            if (playerStatus == null) return;
            if (flourOverlay != null)
            {
                // Full white for most of the effect, fades out during the last 0.6 s.
                float alpha = flourMaxAlpha * Mathf.Clamp01(playerStatus.FlourRemaining / 0.6f);
                flourOverlay.enabled = alpha > 0.001f;
                flourOverlay.color = new Color(1f, 1f, 1f, alpha);
            }
            if (statusText != null)
            {
                _sb.Clear();
                if (playerStatus.IsFrozen) _sb.Append("DONDUN! ").Append(playerStatus.FrozenRemaining.ToString("F1")).Append(" sn  ");
                if(playerStatus.IsReversed) _sb.Append("KONTROLLER TERS! ").Append(playerStatus.ReverseControlsRemaining.ToString("F1")).Append(" sn  ");
                if (playerStatus.IsInDark) _sb.Append("IŞIKLAR KAPALI! ").Append(playerStatus.DarkRemaining.ToString("F1")).Append(" sn  ");
                if (playerStatus.IsOnOil) _sb.Append("KAYIYORSUN!");
                statusText.text = _sb.ToString();
            }
        }

        private string BuildSideText(ChefSide side, string title)
        {
            Recipe recipe = round.CurrentRecipe(side);
            int done = RecipeProgress.CompletedSteps(recipe, round.CollectItemsOnSide(side, _items));
            Chef chef = round.GetChef(side);

            _sb.Clear();
            _sb.Append("<b>").Append(title).Append("</b>   Puan: <b>").Append(round.Scores.Get(side)).Append("</b>\n");
            _sb.Append("Sipariş: <b>").Append(recipe.DisplayName).Append("</b> (").Append(recipe.Points).Append("p)")
               .Append("    Sıradaki: ").Append(round.GetOrders(side).Peek(1).DisplayName).Append('\n');

            for (int i = 0; i < recipe.Steps.Count; i++)
            {
                if (i > 0) _sb.Append("   ");
                string label = recipe.Steps[i].Label;
                if (i < done) _sb.Append("<color=#7CDB7C>[x] ").Append(label).Append("</color>");
                else if (i == done) _sb.Append("<color=#FFD54A><b>[>] ").Append(label).Append("</b></color>");
                else _sb.Append("<color=#9A9A9A>[ ] ").Append(label).Append("</color>");
            }
            _sb.Append('\n');

            if (chef != null) _sb.Append("Elinde: ").Append(ItemTypes.DisplayName(chef.HeldItem));
            if (side == ChefSide.Opponent && opponent != null)
                _sb.Append("    Son aksiyon: ").Append(opponent.LastAction);
            return _sb.ToString();
        }

        private void OnRoundEnded(ChefSide? winner)
        {
            if (roundEndPanel == null) return;
            string result = winner == null ? "BERABERE!" : winner == ChefSide.Player ? "KAZANDIN!" : "RAKİP KAZANDI!";
            roundEndText.text =
                $"{result}\n\nSen: {round.Scores.Get(ChefSide.Player)}   Rakip: {round.Scores.Get(ChefSide.Opponent)}";
        }
    }
}
