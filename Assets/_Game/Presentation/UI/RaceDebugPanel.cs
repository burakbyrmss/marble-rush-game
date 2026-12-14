using System;
using System.Collections.Generic;
using System.Text;
using MarbleRush.Core.Events;
using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Developer overlay: phase, timer, seats, Pending Joins, recent join outcomes, race progress and results.
    /// Drawn with IMGUI, which needs no scene setup. Developer tooling only: English, not in the string table.
    /// F2 shows or hides it; while it is open, F ends the Race phase early.
    /// </summary>
    public sealed class RaceDebugPanel : MonoBehaviour
    {
        const int RecentJoinCount = 8;
        const float ReferenceHeight = 1080f;

        readonly Queue<string> _recentJoins = new Queue<string>();
        readonly StringBuilder _text = new StringBuilder();
        RaceCycle _cycle;
        Roster _roster;
        RaceDirector _director;
        GiftRouter _gifts;
        PerformanceReport _performance;
        Func<string> _sourceStatus;
        string _help = string.Empty;
        bool _visible; // Hidden by default now that the stream overlay exists; F2 shows it.
        GUIStyle _style;

        /// <param name="director">May be null when the Track is missing; race details are then hidden.</param>
        /// <param name="sourceStatus">One line about the Event Source (e.g. soak running); may be null.</param>
        public void Bind(RaceCycle cycle, Roster roster, RaceDirector director, GiftRouter gifts, PerformanceReport performance,
            Func<string> sourceStatus, string extraHelp)
        {
            _performance = performance;
            _sourceStatus = sourceStatus;
            _gifts = gifts;
            _cycle = cycle;
            _roster = roster;
            _director = director;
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
            if (_visible && keyboard.fKey.wasPressedThisFrame) _cycle.FinishRace(); // Only with the panel open: never by accident on stream.
        }

        void OnGUI()
        {
            if (!_visible || _cycle == null)
                return;

            _style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 12, richText = false, wordWrap = false };

            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.Box(new Rect(8f, 8f, 330f, ReferenceHeight - 16f), BuildText(), _style);
        }

        string BuildText()
        {
            _text.Clear();
            _text.AppendLine($"RACE #{_cycle.RaceNumber}   {_cycle.Phase}   {Mathf.Max(0f, _cycle.TimeRemaining):0.0}s");
            _text.AppendLine($"Lobby open: {_roster.IsLobbyOpen}   Gift Join: {(_gifts != null && _gifts.GiftJoinEnabled ? "ON" : "off")}");
            _text.AppendLine($"Seated: {_roster.Seated.Count}/{_roster.Rules.PlayerCap}   Pending: {_roster.Pending.Count}");
            if (_performance != null)
                _text.AppendLine(_performance.Summary());
            string source = _sourceStatus?.Invoke();
            if (!string.IsNullOrEmpty(source))
                _text.AppendLine(source);
            AppendRace();
            _text.AppendLine();

            if (_cycle.Phase == RacePhase.Results && _director != null)
                AppendRanking();
            else if (_roster.Entrants.Count > 0)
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
            _text.AppendLine("C: next camera (until the next phase)");
            _text.AppendLine("F1: settings (Gift Join, cycle lengths, volume)");
            return _text.ToString();
        }

        void AppendRace()
        {
            if (_director == null || _cycle.Phase != RacePhase.Race)
                return;

            int nudges = 0;
            foreach (Marble marble in _director.MarblesInRace)
                nudges += marble.NudgesGiven;
            _text.AppendLine($"Race time: {_director.RaceTime:0.0}s   Finished: {_director.FinishedCount}/{_director.MarblesInRace.Count}   Nudges: {nudges}");
        }

        void AppendRanking()
        {
            _text.AppendLine($"RESULTS ({_director.LastRanking.Count})");
            foreach (RankedEntrant line in _director.LastRanking)
            {
                string status = line.IsDnf ? $"DNF {line.Progress:P0}" : "";
                _text.AppendLine($"  {line.Place,2}. {line.Entrant} {status}");
            }
        }
    }
}
