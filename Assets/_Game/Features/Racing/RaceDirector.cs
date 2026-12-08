using System;
using System.Collections.Generic;
using MarbleRush.Core.Events;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Players;
using MarbleRush.Features.Tracks;
using UnityEngine;
using Random = System.Random;

namespace MarbleRush.Features.Racing
{
    /// <summary>
    /// Puts the Race Cycle on the Track: marbles appear at random Start Slots as Players join, House Marbles
    /// fill in at the Countdown, the gate opens for the Race, and every physics step follows each marble along the
    /// course, checking finishes, out-of-bounds marbles and stuck marbles, and picking the Leaders (requirements §5–§7).
    /// </summary>
    public sealed class RaceDirector : MonoBehaviour
    {
        const float ReleaseOffset = 0.02f;
        const float ReleaseSpin = 2f;
        const float NudgeUp = 1.0f;
        const float NudgeForward = 0.8f;
        const float NudgeSideways = 0.6f;
        const float TrackingWindow = 3f;  // How far along the path a marble can move between two physics steps, generously.

        readonly Dictionary<string, Marble> _playerMarbles = new Dictionary<string, Marble>();
        readonly Dictionary<Marble, int> _pathSegments = new Dictionary<Marble, int>();
        readonly Dictionary<Marble, float> _bestDistances = new Dictionary<Marble, float>();
        readonly List<MarbleOutcome> _outcomes = new List<MarbleOutcome>();
        readonly List<RaceStanding> _standings = new List<RaceStanding>();
        readonly List<int> _leaderIndices = new List<int>();
        readonly List<Marble> _leaders = new List<Marble>();

        RaceCycle _cycle;
        Roster _roster;
        Track _track;
        MarblePool _pool;
        Random _random;
        SlotAllocator _slots;
        float _raceTime;
        int _finishedCount;

        public IReadOnlyList<RankedEntrant> LastRanking { get; private set; } = Array.Empty<RankedEntrant>();

        /// <summary>Raised when a race's results are known.</summary>
        public event Action<IReadOnlyList<RankedEntrant>> RaceRanked;

        public float RaceTime => _raceTime;
        public int FinishedCount => _finishedCount;
        public Track Track => _track;
        public IReadOnlyList<Marble> MarblesInRace => _pool.InUse;

        /// <summary>Every pooled marble, in use or not.</summary>
        public IReadOnlyList<Marble> AllMarbles => _pool.All;

        /// <summary>The top marbles right now, best first (requirements §5). Empty outside the Race and Results.</summary>
        public IReadOnlyList<Marble> Leaders => _leaders;

        public void Bind(RaceCycle cycle, Roster roster, Track track, MarblePool pool, Random random)
        {
            _cycle = cycle;
            _roster = roster;
            _track = track;
            _pool = pool;
            _random = random;
            _slots = new SlotAllocator(track.SlotCount, random);

            _cycle.PhaseChanged += OnPhaseChanged;
            _roster.JoinHandled += OnJoinHandled;
        }

        void OnDestroy()
        {
            if (_cycle != null) _cycle.PhaseChanged -= OnPhaseChanged;
            if (_roster != null) _roster.JoinHandled -= OnJoinHandled;
        }

        void OnPhaseChanged(RacePhase phase)
        {
            switch (phase)
            {
                case RacePhase.Lobby: PrepareLobby(); break;
                case RacePhase.Countdown: FixEntrants(); break;
                case RacePhase.Race: StartRace(); break;
                case RacePhase.Results: RankRace(); break;
            }
        }

        void OnJoinHandled(Viewer viewer, JoinOutcome outcome)
        {
            if (outcome == JoinOutcome.Seated && _roster.IsLobbyOpen)
                PlacePlayer(viewer);
        }

        void PrepareLobby()
        {
            _pool.ReturnAll();
            _slots.Reset();
            _playerMarbles.Clear();
            _leaders.Clear();
            _track.SetGateClosed(true);

            // Pending Joins seated when the Lobby opened.
            foreach (Viewer viewer in _roster.Seated)
                PlacePlayer(viewer);
        }

        void PlacePlayer(Viewer viewer)
        {
            if (_playerMarbles.ContainsKey(viewer.UserId))
                return;
            _playerMarbles[viewer.UserId] = Place(RaceEntrant.ForPlayer(viewer));
        }

        Marble Place(RaceEntrant entrant)
        {
            Marble marble = _pool.Take();
            marble.PlaceAtStart(entrant, _track.GetSlotPose(_slots.Take()));
            return marble;
        }

        void FixEntrants()
        {
            foreach (RaceEntrant entrant in _roster.Entrants)
            {
                if (entrant.IsHouseMarble)
                    Place(entrant);
                else if (_playerMarbles.TryGetValue(entrant.Viewer.UserId, out Marble marble))
                    marble.AssignEntrant(entrant);
                else
                    _playerMarbles[entrant.Viewer.UserId] = Place(entrant);
            }
            _track.RandomizeObstacles(_random);
        }

        void StartRace()
        {
            _raceTime = 0f;
            _finishedCount = 0;
            _pathSegments.Clear();
            _bestDistances.Clear();
            _track.SetGateClosed(false);

            foreach (Marble marble in _pool.InUse)
            {
                var offset = new Vector3(RandomRange(-ReleaseOffset, ReleaseOffset), 0f, RandomRange(-ReleaseOffset, ReleaseOffset));
                var spin = new Vector3(RandomRange(-ReleaseSpin, ReleaseSpin), RandomRange(-ReleaseSpin, ReleaseSpin), RandomRange(-ReleaseSpin, ReleaseSpin));
                marble.Release(offset, spin, _raceTime);
                _pathSegments[marble] = _track.Path.FindNearestSegment(marble.Position);
                _bestDistances[marble] = 0f;
            }
        }

        void FixedUpdate()
        {
            if (_cycle == null || _cycle.Phase != RacePhase.Race)
                return;

            _raceTime += Time.fixedDeltaTime;
            PathProgress path = _track.Path;

            foreach (Marble marble in _pool.InUse)
            {
                if (marble.IsFinished)
                    continue;

                int segment = path.Track(marble.Position, _pathSegments[marble], TrackingWindow, out float distance, out float offPath);

                if (_track.IsOutOfBounds(offPath))
                {
                    float best = _bestDistances[marble];
                    marble.Respawn(_track.GetRespawnPosition(best), _raceTime);
                    _pathSegments[marble] = path.SegmentAt(Mathf.Max(0f, best - 2f));
                    continue;
                }

                _pathSegments[marble] = segment;
                if (distance > _bestDistances[marble])
                    _bestDistances[marble] = distance;
                marble.RecordProgress(_track.ProgressOf(distance));

                if (distance >= _track.FinishDistance)
                    marble.MarkFinished(++_finishedCount);
                else if (marble.NeedsNudge(_raceTime))
                    marble.Nudge(RandomNudge(path.FrameAt(distance)));
            }

            UpdateLeaders();

            if (_pool.InUse.Count > 0 && _finishedCount == _pool.InUse.Count)
                _cycle.FinishRace();
        }

        void UpdateLeaders()
        {
            _standings.Clear();
            foreach (Marble marble in _pool.InUse)
                _standings.Add(new RaceStanding(marble.FinishOrder, marble.Progress));

            LeaderPicker.PickTop(_standings, LeaderPicker.LeaderCount, _leaderIndices);
            _leaders.Clear();
            foreach (int index in _leaderIndices)
                _leaders.Add(_pool.InUse[index]);
        }

        void RankRace()
        {
            _outcomes.Clear();
            foreach (Marble marble in _pool.InUse)
            {
                float progress = marble.IsFinished ? 1f : marble.Progress;
                _outcomes.Add(new MarbleOutcome(marble.Entrant, marble.FinishOrder, progress));
            }

            LastRanking = RaceRanking.Rank(_outcomes);
            RaceRanked?.Invoke(LastRanking);
        }

        /// <summary>A small push, up and forward along the course with some random sideways part (§7).</summary>
        Vector3 RandomNudge(PathFrame frame) =>
            frame.Up * NudgeUp + frame.Forward * NudgeForward + frame.Right * RandomRange(-NudgeSideways, NudgeSideways);

        float RandomRange(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
