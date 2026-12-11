using System.Collections.Generic;
using System.Text;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using TMPro;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// The on-stream screens of the Race Cycle: the Lobby prompt and timer, the Countdown, the Results with the
    /// Podium, and notes for Pending Joins (requirements §1, §2, §11). All text comes from the string table.
    /// </summary>
    public sealed class StreamOverlay : MonoBehaviour
    {
        const float GoSeconds = 1f;
        const float PendingNoteSeconds = 3f;
        const int PendingNoteLines = 3;
        const int ListedPlaces = 10;
        static readonly Color Backdrop = new Color(0.05f, 0.06f, 0.12f, 0.82f);

        readonly Queue<(string text, float shownAt)> _pendingNotes = new Queue<(string, float)>();
        readonly StringBuilder _builder = new StringBuilder();

        RaceCycle _cycle;
        Roster _roster;
        RaceDirector _director;
        StringTable _strings;
        MarbleIdentities _identities;

        RectTransform _lobby;
        TextMeshProUGUI _lobbyPrompt;
        TextMeshProUGUI _lobbyStatus;
        TextMeshProUGUI _countdown;
        RectTransform _results;
        TextMeshProUGUI _resultsHeadline;
        TextMeshProUGUI[] _podium;
        TextMeshProUGUI _placesList;
        TextMeshProUGUI _summary;
        TextMeshProUGUI _pendingText;

        int _shownSeconds = -1;
        int _shownSeated = -1;
        float _raceStartedAt = float.NegativeInfinity;
        int _pendingOverflow;
        float _pendingOverflowAt;

        public void Bind(RaceCycle cycle, Roster roster, RaceDirector director, StringTable strings, MarbleIdentities identities, RectTransform root)
        {
            _cycle = cycle;
            _roster = roster;
            _director = director;
            _strings = strings;
            _identities = identities;

            BuildLobby(root);
            BuildCountdown(root);
            BuildResults(root);
            _pendingText = Ui.Text(root, "Pending Joins", 34f, TextAlignmentOptions.Center, new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.32f));

            _cycle.PhaseChanged += OnPhaseChanged;
            _roster.JoinHandled += OnJoinHandled;
            if (_director != null)
                _director.RaceRanked += ShowResults;

            OnPhaseChanged(_cycle.Phase);
        }

        void OnDestroy()
        {
            if (_cycle != null) _cycle.PhaseChanged -= OnPhaseChanged;
            if (_roster != null) _roster.JoinHandled -= OnJoinHandled;
            if (_director != null) _director.RaceRanked -= ShowResults;
        }

        void BuildLobby(RectTransform root)
        {
            _lobby = Ui.Panel(root, "Lobby", new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.71f), Backdrop);
            _lobbyPrompt = Ui.Text(_lobby, "Prompt", 58f, TextAlignmentOptions.Center, new Vector2(0f, 0.5f), new Vector2(1f, 1f));
            _lobbyPrompt.text = _strings.Get(TextKeys.LobbyPrompt);
            _lobbyStatus = Ui.Text(_lobby, "Status", 40f, TextAlignmentOptions.Center, new Vector2(0f, 0f), new Vector2(1f, 0.5f));
        }

        void BuildCountdown(RectTransform root)
        {
            _countdown = Ui.Text(root, "Countdown", 260f, TextAlignmentOptions.Center, new Vector2(0f, 0.4f), new Vector2(1f, 0.62f));
            _countdown.fontStyle = FontStyles.Bold;
        }

        void BuildResults(RectTransform root)
        {
            _results = Ui.Panel(root, "Results", new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.88f), Backdrop);

            TextMeshProUGUI title = Ui.Text(_results, "Title", 80f, TextAlignmentOptions.Center, new Vector2(0f, 0.88f), new Vector2(1f, 0.98f));
            title.text = _strings.Get(TextKeys.ResultsTitle);
            title.fontStyle = FontStyles.Bold;

            _resultsHeadline = Ui.Text(_results, "Headline", 46f, TextAlignmentOptions.Center, new Vector2(0f, 0.81f), new Vector2(1f, 0.88f));

            // Podium: 2nd on the left, 1st raised in the middle, 3rd on the right.
            _podium = new[]
            {
                Ui.Text(_results, "Podium 1", 54f, TextAlignmentOptions.Center, new Vector2(0.34f, 0.6f), new Vector2(0.66f, 0.8f)),
                Ui.Text(_results, "Podium 2", 42f, TextAlignmentOptions.Center, new Vector2(0.02f, 0.54f), new Vector2(0.34f, 0.72f)),
                Ui.Text(_results, "Podium 3", 42f, TextAlignmentOptions.Center, new Vector2(0.66f, 0.54f), new Vector2(0.98f, 0.72f)),
            };

            _placesList = Ui.Text(_results, "Places", 38f, TextAlignmentOptions.TopLeft, new Vector2(0.12f, 0.1f), new Vector2(0.95f, 0.52f));
            _summary = Ui.Text(_results, "Summary", 36f, TextAlignmentOptions.Center, new Vector2(0f, 0.01f), new Vector2(1f, 0.08f));
        }

        void OnPhaseChanged(RacePhase phase)
        {
            _lobby.gameObject.SetActive(phase == RacePhase.Lobby);
            _results.gameObject.SetActive(phase == RacePhase.Results);
            _countdown.gameObject.SetActive(phase == RacePhase.Countdown || phase == RacePhase.Race);
            _shownSeconds = -1;
            _shownSeated = -1;

            if (phase == RacePhase.Race)
            {
                _raceStartedAt = Time.time;
                _countdown.text = _strings.Get(TextKeys.CountdownGo);
            }
        }

        void OnJoinHandled(Viewer viewer, JoinOutcome outcome)
        {
            if (outcome != JoinOutcome.Pending)
                return;

            if (_pendingNotes.Count < PendingNoteLines)
            {
                string label = _identities.LabelOf(RaceEntrant.ForPlayer(viewer));
                _pendingNotes.Enqueue((_strings.Format(TextKeys.PendingJoin, Escape(label)), Time.time));
            }
            else
            {
                _pendingOverflow++;
                _pendingOverflowAt = Time.time;
            }
            RefreshPendingNotes();
        }

        void Update()
        {
            if (_cycle == null)
                return;

            switch (_cycle.Phase)
            {
                case RacePhase.Lobby: RefreshLobby(); break;
                case RacePhase.Countdown: RefreshCountdown(); break;
                case RacePhase.Race:
                    if (Time.time - _raceStartedAt > GoSeconds && _countdown.gameObject.activeSelf)
                        _countdown.gameObject.SetActive(false);
                    break;
            }

            bool expired = false;
            while (_pendingNotes.Count > 0 && Time.time - _pendingNotes.Peek().shownAt > PendingNoteSeconds)
            {
                _pendingNotes.Dequeue();
                expired = true;
            }
            if (_pendingOverflow > 0 && Time.time - _pendingOverflowAt > PendingNoteSeconds)
            {
                _pendingOverflow = 0;
                expired = true;
            }
            if (expired)
                RefreshPendingNotes();
        }

        void RefreshLobby()
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, _cycle.TimeRemaining));
            int seated = _roster.Seated.Count;
            if (seconds == _shownSeconds && seated == _shownSeated)
                return;

            _shownSeconds = seconds;
            _shownSeated = seated;
            _lobbyStatus.text = seated == 0
                ? _strings.Get(TextKeys.LobbyWaiting)
                : _strings.Format(TextKeys.LobbyStartsIn, seconds) + "   ·   " + _strings.Format(TextKeys.LobbyPlayers, seated, _roster.Rules.PlayerCap);
        }

        void RefreshCountdown()
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, _cycle.TimeRemaining));
            if (seconds == _shownSeconds)
                return;
            _shownSeconds = seconds;
            _countdown.text = seconds.ToString();
        }

        void RefreshPendingNotes()
        {
            _builder.Clear();
            foreach ((string text, float _) in _pendingNotes)
                _builder.AppendLine(text);
            if (_pendingOverflow > 0)
                _builder.AppendLine(_strings.Format(TextKeys.PendingJoinMore, _pendingOverflow));
            _pendingText.text = _builder.ToString();
        }

        void ShowResults(IReadOnlyList<RankedEntrant> ranking)
        {
            for (int i = 0; i < _podium.Length; i++)
                _podium[i].text = i < ranking.Count ? PodiumLine(ranking[i]) : string.Empty;

            _resultsHeadline.text = ranking.Count > 0 && ranking[0].Entrant.IsHouseMarble ? _strings.Get(TextKeys.ResultsHouseWins) : string.Empty;

            _builder.Clear();
            int dnf = 0;
            foreach (RankedEntrant line in ranking)
            {
                if (line.IsDnf) dnf++;
                if (line.Place <= _podium.Length || line.Place > ListedPlaces)
                    continue;
                _builder.Append(line.Place).Append(". ").Append(Colored(line.Entrant));
                if (line.IsDnf)
                    _builder.Append("  <size=70%><color=#AAAAAA>").Append(_strings.Get(TextKeys.ResultsDnf)).Append("</color></size>");
                _builder.AppendLine();
            }
            _placesList.text = _builder.ToString();
            _summary.text = _strings.Format(TextKeys.ResultsSummary, ranking.Count, dnf);
        }

        string PodiumLine(RankedEntrant line) => $"<size=160%><b>{line.Place}</b></size>\n{Colored(line.Entrant)}";

        string Colored(RaceEntrant entrant) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(_identities.ColorOf(entrant))}>{Escape(_identities.LabelOf(entrant))}</color>";

        /// <summary>Viewer names must not be able to inject TextMeshPro rich-text tags.</summary>
        static string Escape(string text) => "<noparse>" + text.Replace("</noparse>", "") + "</noparse>";
    }
}
