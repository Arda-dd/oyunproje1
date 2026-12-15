using System.Text;
using Game.AI;
using Game.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Corner panel: live Q-value of each action as a bar, epsilon, round number and training stats.
    /// Rows are created at runtime so the scene only needs the panel root.
    /// </summary>
    public sealed class AIPanel : MonoBehaviour
    {
        [SerializeField] private OpponentController opponent;
        [SerializeField] private RectTransform rowsRoot;
        [SerializeField] private Text infoText;
        [SerializeField] private float rowHeight = 26f;

        private static readonly Color BarColor = new Color(0.3f, 0.75f, 0.85f);
        private static readonly Color ChosenColor = new Color(1f, 0.8f, 0.2f);

        private readonly Image[] _fills = new Image[OpponentActions.Count];
        private readonly Text[] _values = new Text[OpponentActions.Count];
        private readonly StringBuilder _sb = new StringBuilder(256);

        private void Awake()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < OpponentActions.Count; i++)
                CreateRow(i, ((OpponentAction)i).ToString(), font);
        }

        private void CreateRow(int index, string label, Font font)
        {
            var row = new GameObject($"Row_{label}", typeof(RectTransform));
            var rowRect = (RectTransform)row.transform;
            rowRect.SetParent(rowsRoot, false);
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = new Vector2(0f, -index * rowHeight);
            rowRect.sizeDelta = new Vector2(0f, rowHeight - 4f);

            MakeText(row.transform, "Label", label, font, TextAnchor.MiddleLeft, 0f, 0.42f);

            var background = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            var bgRect = (RectTransform)background.transform;
            bgRect.SetParent(row.transform, false);
            Place(bgRect, 0.43f, 0.80f);
            background.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRect = (RectTransform)fill.transform;
            fillRect.SetParent(bgRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0.5f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            _fills[index] = fill.GetComponent<Image>();
            _fills[index].color = BarColor;

            _values[index] = MakeText(row.transform, "Value", "0.00", font, TextAnchor.MiddleRight, 0.81f, 1f);
        }

        private static Text MakeText(Transform parent, string name, string text, Font font, TextAnchor anchor, float xMin, float xMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Place(rect, xMin, xMax);
            var label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = 17;
            label.alignment = anchor;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }

        private static void Place(RectTransform rect, float xMin, float xMax)
        {
            rect.anchorMin = new Vector2(xMin, 0f);
            rect.anchorMax = new Vector2(xMax, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            DQNAgent agent = opponent != null ? opponent.Agent : null;
            if (agent == null)
            {
                infoText.text = "Rastgele beyin (DQN kapalı)";
                return;
            }

            var q = agent.LastQValues;
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < q.Count; i++)
            {
                min = Mathf.Min(min, q[i]);
                max = Mathf.Max(max, q[i]);
            }
            float range = max - min;
            int chosen = (int)opponent.LastAction;

            for (int i = 0; i < q.Count; i++)
            {
                float t = range > 1e-6f ? (q[i] - min) / range : 0.5f;
                RectTransform fillRect = _fills[i].rectTransform;
                fillRect.anchorMax = new Vector2(Mathf.Max(0.02f, t), 1f);
                _fills[i].color = i == chosen ? ChosenColor : BarColor;
                _values[i].text = q[i].ToString("F2");
            }

            SabotageCooldowns cd = opponent.Sabotage != null ? opponent.Sabotage.Cooldowns : null;
            _sb.Clear();
            _sb.Append("Epsilon: ").Append(agent.Epsilon.ToString("F3"))
               .Append("    Tur: ").Append(agent.RoundsPlayed + 1)
               .Append(agent.LastActionWasRandom ? "    (keşif)" : "    (model)").Append('\n');
            _sb.Append("Eğitim adımı: ").Append(agent.TrainSteps)
               .Append("   Loss: ").Append(float.IsNaN(agent.LastLoss) ? "-" : agent.LastLoss.ToString("F4")).Append('\n');
            _sb.Append("Bellek: ").Append(agent.Replay.Count)
               .Append("   Tur ödülü: ").Append(opponent.Rewards != null ? opponent.Rewards.RoundTotal.ToString("F2") : "-");
            if (cd != null)
            {
                _sb.Append("\nCD  Un ").Append(cd.Remaining(SabotageType.FlourThrow).ToString("F0"))
                   .Append("  Dondur ").Append(cd.Remaining(SabotageType.Freeze).ToString("F0"))
                   .Append("  Yağ ").Append(cd.Remaining(SabotageType.OilSpill).ToString("F0"))
                   .Append("  Çal ").Append(cd.Remaining(SabotageType.StealIngredient).ToString("F0"))
                   .Append("  Ters ").Append(cd.Remaining(SabotageType.ReverseControls).ToString("F0"))
                   .Append("  Işık ").Append(cd.Remaining(SabotageType.LightsOut).ToString("F0"));
            }
            infoText.text = _sb.ToString();
        }
    }
}
