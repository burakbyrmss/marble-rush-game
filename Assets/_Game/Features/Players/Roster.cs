using System;
using System.Collections.Generic;
using MarbleRush.Core.Events;

namespace MarbleRush.Features.Players
{
    /// <summary>What happened to one Join Command.</summary>
    public enum JoinOutcome
    {
        /// <summary>The viewer got a seat in the upcoming race.</summary>
        Seated,
        /// <summary>The viewer became a Pending Join for the next Lobby.</summary>
        Pending,
        /// <summary>The viewer already had a seat or a Pending Join; nothing changed.</summary>
        Ignored,
    }

    /// <summary>Field size rules (requirements §3).</summary>
    public readonly struct FieldRules
    {
        public int PlayerCap { get; }
        public int MinimumField { get; }

        public FieldRules(int playerCap, int minimumField)
        {
            if (playerCap < 1) throw new ArgumentOutOfRangeException(nameof(playerCap), "The Player Cap must be at least 1.");
            if (minimumField < 0) throw new ArgumentOutOfRangeException(nameof(minimumField));
            PlayerCap = playerCap;
            MinimumField = minimumField;
        }
    }

    /// <summary>
    /// Who races next: the seats of the upcoming race and the queue of Pending Joins
    /// (requirements §1–§3). Seats go first come, first served up to the Player Cap. Pending Joins
    /// enter the next Lobby ahead of new joins, in arrival order.
    /// </summary>
    public sealed class Roster
    {
        readonly FieldRules _rules;
        readonly List<Viewer> _seated = new List<Viewer>();
        readonly HashSet<string> _seatedIds = new HashSet<string>();
        readonly List<Viewer> _pending = new List<Viewer>();
        readonly HashSet<string> _pendingIds = new HashSet<string>();
        readonly List<RaceEntrant> _entrants = new List<RaceEntrant>();

        public Roster(FieldRules rules)
        {
            _rules = rules;
        }

        /// <summary>Raised for every Join Command handled, including ignored ones.</summary>
        public event Action<Viewer, JoinOutcome> JoinHandled;

        public FieldRules Rules => _rules;

        /// <summary>True while the Lobby is accepting seats.</summary>
        public bool IsLobbyOpen { get; private set; }

        /// <summary>Players of the upcoming race (while the Lobby is open) or the race being run (after it closes), in seating order.</summary>
        public IReadOnlyList<Viewer> Seated => _seated;

        /// <summary>Pending Joins in arrival order.</summary>
        public IReadOnlyList<Viewer> Pending => _pending;

        /// <summary>The marbles of the race being run, fixed when the Lobby closes: Players first, then House Marbles.</summary>
        public IReadOnlyList<RaceEntrant> Entrants => _entrants;

        public bool HasPlayers => _seated.Count > 0;

        /// <summary>Seated for the upcoming race (Lobby) or the race being run or just finished.</summary>
        public bool IsSeated(string userId) => _seatedIds.Contains(userId);

        public bool IsPending(string userId) => _pendingIds.Contains(userId);

        public JoinOutcome RequestJoin(Viewer viewer)
        {
            if (viewer == null) throw new ArgumentNullException(nameof(viewer));

            JoinOutcome outcome = Decide(viewer);
            switch (outcome)
            {
                case JoinOutcome.Seated:
                    Seat(viewer);
                    break;
                case JoinOutcome.Pending:
                    _pending.Add(viewer);
                    _pendingIds.Add(viewer.UserId);
                    break;
            }

            JoinHandled?.Invoke(viewer, outcome);
            return outcome;
        }

        JoinOutcome Decide(Viewer viewer)
        {
            if (_pendingIds.Contains(viewer.UserId))
                return JoinOutcome.Ignored;

            // Outside the Lobby a Join Command always means the next race, even from a current racer (§2).
            if (!IsLobbyOpen)
                return JoinOutcome.Pending;

            if (_seatedIds.Contains(viewer.UserId))
                return JoinOutcome.Ignored;

            return _seated.Count < _rules.PlayerCap ? JoinOutcome.Seated : JoinOutcome.Pending;
        }

        /// <summary>
        /// Starts a new Lobby: clears the previous race's seats, then seats Pending Joins in arrival order
        /// up to the Player Cap. Those left over stay pending, still in order.
        /// </summary>
        public void OpenLobby()
        {
            _seated.Clear();
            _seatedIds.Clear();
            _entrants.Clear();
            IsLobbyOpen = true;

            int promoted = Math.Min(_pending.Count, _rules.PlayerCap);
            for (int i = 0; i < promoted; i++)
            {
                _pendingIds.Remove(_pending[i].UserId);
                Seat(_pending[i]);
            }
            _pending.RemoveRange(0, promoted);
        }

        /// <summary>
        /// Closes the Lobby and fixes the race's <see cref="Entrants"/>: the seated Players, plus House Marbles
        /// up to the minimum field size.
        /// </summary>
        public IReadOnlyList<RaceEntrant> CloseLobby()
        {
            IsLobbyOpen = false;
            _entrants.Clear();

            foreach (Viewer viewer in _seated)
                _entrants.Add(RaceEntrant.ForPlayer(viewer));

            int houseMarbles = Math.Max(0, _rules.MinimumField - _seated.Count);
            for (int number = 1; number <= houseMarbles; number++)
                _entrants.Add(RaceEntrant.ForHouseMarble(number));

            return _entrants;
        }

        void Seat(Viewer viewer)
        {
            _seated.Add(viewer);
            _seatedIds.Add(viewer.UserId);
        }
    }
}
