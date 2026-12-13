using System;
using MarbleRush.Features.Players;

namespace MarbleRush.Features.Racing
{
    public enum RacePhase
    {
        Lobby,
        Countdown,
        Race,
        Results,
    }

    /// <summary>Phase lengths in seconds (requirements §1).</summary>
    public readonly struct RaceCycleTimings
    {
        public float Lobby { get; }
        public float Countdown { get; }
        public float RaceTimeLimit { get; }
        public float Results { get; }

        public RaceCycleTimings(float lobby, float countdown, float raceTimeLimit, float results)
        {
            if (lobby <= 0f || countdown <= 0f || raceTimeLimit <= 0f || results <= 0f)
                throw new ArgumentOutOfRangeException(nameof(lobby), "Every phase must last longer than zero seconds.");
            Lobby = lobby;
            Countdown = countdown;
            RaceTimeLimit = raceTimeLimit;
            Results = results;
        }

        public float DurationOf(RacePhase phase) => phase switch
        {
            RacePhase.Lobby => Lobby,
            RacePhase.Countdown => Countdown,
            RacePhase.Race => RaceTimeLimit,
            RacePhase.Results => Results,
            _ => throw new ArgumentOutOfRangeException(nameof(phase)),
        };
    }

    /// <summary>
    /// The automatic loop Lobby → Countdown → Race → Results → Lobby (requirements §1).
    /// Time only moves through <see cref="Tick"/>, so the cycle runs the same in tests and in the game.
    /// </summary>
    public sealed class RaceCycle
    {
        RaceCycleTimings _timings;
        RaceCycleTimings? _nextTimings;
        readonly Roster _roster;
        bool _started;

        public RaceCycle(RaceCycleTimings timings, Roster roster)
        {
            _timings = timings;
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
        }

        /// <summary>Raised on entering a phase, including a new Lobby. Not raised when an empty Lobby starts over.</summary>
        public event Action<RacePhase> PhaseChanged;

        /// <summary>Raised when an empty Lobby runs out and starts over.</summary>
        public event Action LobbyRestarted;

        public RacePhase Phase { get; private set; }

        /// <summary>Seconds left in the current phase. For the Race phase this counts down to the time limit.</summary>
        public float TimeRemaining { get; private set; }

        /// <summary>The phase lengths in effect for the current Race Cycle.</summary>
        public RaceCycleTimings Timings => _timings;

        /// <summary>
        /// New phase lengths, used from the next Lobby on (requirements §12): the race being run is never disturbed.
        /// A later call before that Lobby replaces an earlier one.
        /// </summary>
        public void SetTimingsFromNextLobby(RaceCycleTimings timings) => _nextTimings = timings;

        /// <summary>Number of the race being joined (in the Lobby) or run. The first race is 1.</summary>
        public int RaceNumber { get; private set; }

        public void Start()
        {
            if (_started)
                throw new InvalidOperationException("The Race Cycle has already started.");
            _started = true;
            Enter(RacePhase.Lobby, 0f);
        }

        public void Tick(float deltaSeconds)
        {
            if (!_started || deltaSeconds <= 0f)
                return;

            TimeRemaining -= deltaSeconds;

            // A long frame can cross more than one phase: carry the overshoot into the next phase.
            while (TimeRemaining <= 0f)
                Advance(TimeRemaining);
        }

        /// <summary>Ends the Race phase early because every marble has finished. Ignored in other phases.</summary>
        public void FinishRace()
        {
            if (_started && Phase == RacePhase.Race)
                Enter(RacePhase.Results, 0f);
        }

        void Advance(float overshoot)
        {
            switch (Phase)
            {
                case RacePhase.Lobby when !_roster.HasPlayers:
                    ApplyNextTimings();
                    TimeRemaining = _timings.Lobby + overshoot;
                    LobbyRestarted?.Invoke();
                    break;
                case RacePhase.Lobby:
                    Enter(RacePhase.Countdown, overshoot);
                    break;
                case RacePhase.Countdown:
                    Enter(RacePhase.Race, overshoot);
                    break;
                case RacePhase.Race:
                    Enter(RacePhase.Results, overshoot);
                    break;
                case RacePhase.Results:
                    Enter(RacePhase.Lobby, overshoot);
                    break;
            }
        }

        void Enter(RacePhase phase, float overshoot)
        {
            switch (phase)
            {
                case RacePhase.Lobby:
                    ApplyNextTimings();
                    RaceNumber++;
                    _roster.OpenLobby();
                    break;
                case RacePhase.Countdown:
                    _roster.CloseLobby();
                    break;
            }

            Phase = phase;
            TimeRemaining = _timings.DurationOf(phase) + overshoot;
            PhaseChanged?.Invoke(phase);
        }

        void ApplyNextTimings()
        {
            if (_nextTimings.HasValue)
                _timings = _nextTimings.Value;
            _nextTimings = null;
        }
    }
}
