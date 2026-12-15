using System.Text;
using Game.AI;
using Game.AI.Persistence;
using Game.Core;
using Game.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Training
{
    /// <summary>Text summary of the running training session, refreshed twice per real second.</summary>
    public sealed class TrainingHUD : MonoBehaviour
    {
        private const float RefreshInterval = 0.5f;

        [SerializeField] private RoundManager round;
        [SerializeField] private Text text;

        private static float s_nextRefresh;
        private readonly StringBuilder _sb = new StringBuilder(512);

        private void OnEnable() => s_nextRefresh = 0f;

        private void Update()
        {
            // Real time on purpose: the game clock runs many times faster here.
            if (Time.realtimeSinceStartup < s_nextRefresh) return;
            s_nextRefresh = Time.realtimeSinceStartup + RefreshInterval;

            DQNAgent agent = AISession.Agent;
            TrainingStore store = TrainingManager.Store;
            if (agent == null || store == null || round.Clock == null) return;

            _sb.Clear();
            _sb.Append("<b>EĞİTİM</b>   Tur ").Append(agent.RoundsPlayed + 1)
               .Append("   (bu oturum: ").Append(TrainingManager.SessionRounds).Append(" tur, ")
               .Append((TrainingManager.SessionSeconds / 60f).ToString("F1")).Append(" dk)\n");
            _sb.Append("Skor   YZ ").Append(round.Scores.Get(ChefSide.Opponent))
               .Append(" - Bot ").Append(round.Scores.Get(ChefSide.Player))
               .Append("   Kalan: ").Append(Mathf.CeilToInt(round.Clock.Remaining)).Append(" sn\n");
            _sb.Append("Son ").Append(store.Window).Append(" tur: kazanma %")
               .Append((TrainingStore.WinRate(agent.History, store.Window) * 100f).ToString("F0"))
               .Append(", ortalama fark ")
               .Append(TrainingStore.AverageScoreDifference(agent.History, store.Window).ToString("F1")).Append('\n');
            _sb.Append("En iyi model: ")
               .Append(float.IsNegativeInfinity(store.BestAverage) ? "henüz yok" : store.BestAverage.ToString("F1"));
            _sb.Append("   Epsilon: ").Append(agent.Epsilon.ToString("F2"))
               .Append("   Kayıp: ").Append(agent.LastLoss.ToString("F4"));
            text.text = _sb.ToString();
        }
    }
}
