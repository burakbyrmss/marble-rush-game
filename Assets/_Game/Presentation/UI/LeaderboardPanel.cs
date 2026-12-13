using System.Text;
using MarbleRush.Features.Leaderboard;
using MarbleRush.Features.Racing;
using TMPro;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// "Bu yayının şampiyonları" ("This stream's champions"): the top 5 of the Leaderboard by wins, shown during the
    /// Lobby (requirements §11). The 🏆 is left out because color emoji are out of MVP scope (§4). Hidden while the
    /// Leaderboard is empty.
    /// </summary>
    public sealed class LeaderboardPanel : MonoBehaviour
    {
        const int Shown = 5;
        static readonly Color Backdrop = new Color(0.05f, 0.06f, 0.12f, 0.82f);

        readonly StringBuilder _builder = new StringBuilder();
        RaceCycle _cycle;
        Leaderboard _leaderboard;
        StringTable _strings;
        RectTransform _panel;
        TextMeshProUGUI _lines;

        public void Bind(RaceCycle cycle, Leaderboard leaderboard, StringTable strings, RectTransform root)
        {
            _cycle = cycle;
            _leaderboard = leaderboard;
            _strings = strings;

            _panel = Ui.Panel(root, "Leaderboard", new Vector2(0.08f, 0.33f), new Vector2(0.92f, 0.54f), Backdrop);
            TextMeshProUGUI title = Ui.Text(_panel, "Title", 46f, TextAlignmentOptions.Center, new Vector2(0f, 0.8f), new Vector2(1f, 0.97f));
            title.text = _strings.Get(TextKeys.LeaderboardTitle);
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(1f, 0.84f, 0.29f);
            _lines = Ui.Text(_panel, "Entries", 38f, TextAlignmentOptions.TopLeft, new Vector2(0.06f, 0.03f), new Vector2(0.96f, 0.78f));
            _lines.lineSpacing = 8f;

            _cycle.PhaseChanged += OnPhaseChanged;
            _leaderboard.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (_cycle != null) _cycle.PhaseChanged -= OnPhaseChanged;
            if (_leaderboard != null) _leaderboard.Changed -= Refresh;
        }

        void OnPhaseChanged(RacePhase phase) => Refresh();

        void Refresh()
        {
            _panel.gameObject.SetActive(_cycle.Phase == RacePhase.Lobby && _leaderboard.Count > 0);
            if (!_panel.gameObject.activeSelf)
                return;

            _builder.Clear();
            int place = 1;
            foreach (LeaderboardEntry entry in _leaderboard.Top(Shown))
            {
                _builder.Append("<b>").Append(place++).Append(".</b> ").Append(Ui.NoParse(entry.Name))
                    .Append("  <size=72%><color=#B8BCC8>")
                    .Append(_strings.Format(TextKeys.LeaderboardLine, entry.Wins, entry.Podiums))
                    .AppendLine("</color></size>");
            }
            _lines.text = _builder.ToString();
        }
    }
}
