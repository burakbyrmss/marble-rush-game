using System.Collections.Generic;
using System.Text;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Developer overlay for milestone M1: phase, timer, seats, Pending Joins and recent join outcomes.
    /// Drawn with IMGUI, which needs no scene setup. Developer tooling only: English, not in the string table.
    /// F2 hides it; F ends the Race phase early (stands in for "all marbles finished" until M2).
    /// </summary>
    public sealed class RaceDebugPanel : MonoBehaviour
    {
        const int RecentJoinCount = 8;
        const float ReferenceHeight = 1080f;

        readonly Queue<string> _recentJoins = new Queue<string>();
        readonly StringBuilder _text = new StringBuilder();
        RaceCycle _cycle;
        Roster _roster;
        string _help = string.Empty;
        bool _visible = true;
        GUIStyle _style;

        public void Bind(RaceCycle cycle, Roster roster, string extraHelp)
        {
            _cycle = cycle;
            _roster = roster;
            _help = extraHelp ?? string.Empty;
            _roster.JoinHandled += OnJoinHandled;
            _cycle.LobbyRestarted += OnLobbyRestarted;
        }

        void OnDestroy()
        {
            if (_roster != null) _roster.JoinHandled -= OnJoinHandled;
            if (_cycle != null) _cycle.LobbyRestarted -= OnLobbyRestarted;
        }

        void OnJoinHandled(Viewer viewer, JoinOutcome outcome) => Remember($"{outcome,-7} {viewer}");

        void OnLobbyRestarted() => Remember("Lobby empty: starting over");

        void Remember(string line)
        {
            _recentJoins.Enqueue(line);
            while (_recentJoins.Count > RecentJoinCount)
                _recentJoins.Dequeue();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || _cycle == null)
                return;

            if (keyboard.f2Key.wasPressedThisFrame) _visible = !_visible;
            if (keyboard.fKey.wasPressedThisFrame) _cycle.FinishRace();
        }

        void OnGUI()
        {
            if (!_visible || _cycle == null)
                return;

            _style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14, richText = false, wordWrap = false };

            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.Box(new Rect(8f, 8f, 420f, ReferenceHeight - 16f), BuildText(), _style);
        }

        string BuildText()
        {
            _text.Clear();
            _text.AppendLine($"RACE #{_cycle.RaceNumber}   {_cycle.Phase}   {Mathf.Max(0f, _cycle.TimeRemaining):0.0}s");
            _text.AppendLine($"Lobby open: {_roster.IsLobbyOpen}");
            _text.AppendLine($"Seated: {_roster.Seated.Count}/{_roster.Rules.PlayerCap}   Pending: {_roster.Pending.Count}");
            _text.AppendLine();

            if (_roster.Entrants.Count > 0)
            {
                _text.AppendLine($"ENTRANTS ({_roster.Entrants.Count})");
                foreach (RaceEntrant entrant in _roster.Entrants)
                    _text.AppendLine("  " + entrant);
            }
            else
            {
                _text.AppendLine($"SEATED ({_roster.Seated.Count})");
                foreach (Viewer viewer in _roster.Seated)
                    _text.AppendLine("  " + viewer);
            }

            _text.AppendLine();
            _text.AppendLine("RECENT JOINS");
            foreach (string line in _recentJoins)
                _text.AppendLine("  " + line);

            _text.AppendLine();
            _text.AppendLine("KEYS");
            _text.AppendLine(_help);
            _text.AppendLine("F: finish race now   F2: hide panel");
            return _text.ToString();
        }
    }
}
