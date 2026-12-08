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
    /// fill in at the Countdown, the gate opens for the Race, and every physics step checks finishes,
    /// out-of-bounds marbles and stuck marbles (requirements §5–§7).
    /// </summary>
    public sealed class RaceDirector : MonoBehaviour
    {
        const float ReleaseOffset = 0.02f;
        const float ReleaseSpin = 2f;
        const float NudgeStrength = 1.5f;

        readonly Dictionary<string, Marble> _playerMarbles = new Dictionary<string, Marble>();
        readonly List<MarbleOutcome> _outcomes = new List<MarbleOutcome>();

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
        public IReadOnlyList<Marble> MarblesInRace => _pool.InUse;

        /// <summary>Every pooled marble, in use or not.</summary>
        public IReadOnlyList<Marble> AllMarbles => _pool.All;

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
            marble.PlaceAtStart(entrant, _track.GetSlotPosition(_slots.Take()));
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
            _track.SetGateClosed(false);

            foreach (Marble marble in _pool.InUse)
            {
                var offset = new Vector2(RandomRange(-ReleaseOffset, ReleaseOffset), RandomRange(-ReleaseOffset, ReleaseOffset));
                marble.Release(offset, RandomRange(-ReleaseSpin, ReleaseSpin), _raceTime);
            }
        }

        void FixedUpdate()
        {
            if (_cycle == null || _cycle.Phase != RacePhase.Race)
                return;

            _raceTime += Time.fixedDeltaTime;

            foreach (Marble marble in _pool.InUse)
            {
                if (marble.IsFinished)
                    continue;

                marble.RecordProgress();
                Vector2 position = marble.Position;

                if (position.y < _track.FinishLineY && !_track.IsOutOfBounds(position))
                    marble.MarkFinished(++_finishedCount);
                else if (_track.IsOutOfBounds(position))
                    marble.Respawn(_track.GetRespawnPosition(_random), _raceTime);
                else if (marble.NeedsNudge(_raceTime))
                    marble.Nudge(RandomNudge());
            }

            if (_pool.InUse.Count > 0 && _finishedCount == _pool.InUse.Count)
                _cycle.FinishRace();
        }

        void RankRace()
        {
            _outcomes.Clear();
            foreach (Marble marble in _pool.InUse)
            {
                float progress = marble.IsFinished ? 1f : _track.ProgressOf(marble.LowestY);
                _outcomes.Add(new MarbleOutcome(marble.Entrant, marble.FinishOrder, progress));
            }

            LastRanking = RaceRanking.Rank(_outcomes);
            RaceRanked?.Invoke(LastRanking);
        }

        /// <summary>A small push, mostly upward, in a random direction (§7).</summary>
        Vector2 RandomNudge()
        {
            float angle = RandomRange(30f, 150f) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * NudgeStrength;
        }

        float RandomRange(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
