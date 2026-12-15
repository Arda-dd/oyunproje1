using System.Collections.Generic;
using Game.AI;
using Game.AI.Persistence;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// AI statistics: rolling win rate per round as a bar chart, for each AI mode.
    /// </summary>
    public sealed class StatsPanel : MonoBehaviour
    {
        public const int Window = 5;
        public const int MaxBars = 50;

        [SerializeField] private RectTransform chartArea;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button untrainedTab;
        [SerializeField] private Button pretrainedTab;
        [SerializeField] private Button closeButton;

        private readonly List<GameObject> _bars = new List<GameObject>();

        private void Start()
        {
            untrainedTab.onClick.AddListener(() => Show(AIMode.Untrained));
            pretrainedTab.onClick.AddListener(() => Show(AIMode.Pretrained));
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));
        }

        public void Show(AIMode mode)
        {
            gameObject.SetActive(true);

            ModelSaveData data = AISession.Store.ReadProgress(mode);
            List<RoundRecord> history = data != null ? data.history : new List<RoundRecord>();
            DrawBars(WinRateStats.RollingWinRate(history, Window));

            string modeName = mode == AIMode.Untrained ? "Eğitimsiz" : "Eğitimli";
            summaryText.text = history.Count == 0
                ? $"{modeName} yapay zeka henüz hiç tur oynamadı."
                : $"{modeName} yapay zeka: {history.Count} tur, kazanma oranı %{WinRateStats.OverallWinRate(history) * 100f:F0}, " +
                  $"son epsilon {history[history.Count - 1].epsilon:F2}";
        }

        private void DrawBars(List<float> rates)
        {
            foreach (GameObject bar in _bars) Destroy(bar);
            _bars.Clear();

            int start = Mathf.Max(0, rates.Count - MaxBars);
            float slot = 1f / MaxBars;
            for (int i = start; i < rates.Count; i++)
            {
                int x = i - start;
                var bar = new GameObject($"Bar_{i + 1}", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)bar.transform;
                rect.SetParent(chartArea, false);
                rect.anchorMin = new Vector2(x * slot, 0f);
                rect.anchorMax = new Vector2((x + 0.85f) * slot, rates[i]);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                bar.GetComponent<Image>().color = new Color(0.95f, 0.6f, 0.15f);
                _bars.Add(bar);
            }
        }
    }
}