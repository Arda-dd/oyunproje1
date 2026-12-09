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

            playerInfoText.text = BuildSideText(ChefSide.Player, "SEN");
            opponentInfoText.text = BuildSideText(ChefSide.Opponent, "RAKİP AŞÇI");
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
            roundEndPanel.SetActive(true);
            string result = winner == null ? "BERABERE!" : winner == ChefSide.Player ? "KAZANDIN!" : "RAKİP KAZANDI!";
            roundEndText.text =
                $"{result}\n\nSen: {round.Scores.Get(ChefSide.Player)}   Rakip: {round.Scores.Get(ChefSide.Opponent)}";
        }
    }
}
