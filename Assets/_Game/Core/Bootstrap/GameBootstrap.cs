using System;
using MarbleRush.Core.Configuration;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using MarbleRush.Features.Tracks;
using MarbleRush.Integrations;
using MarbleRush.Presentation;
using UnityEngine;

namespace MarbleRush.Bootstrap
{
    /// <summary>
    /// The Composition Root: the one place that creates the game's objects and wires them together.
    /// It also drives time: every frame it ticks the Event Source and the Race Cycle.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>100 physics steps per second keeps fast marbles stable on thin pegs.</summary>
        const float PhysicsStepSeconds = 0.01f;

        /// <summary>Movement smaller than this (world units, ~half a marble) counts as standing still.</summary>
        const float StuckDistance = 0.15f;

        [SerializeField] GameSettings settings;
        [SerializeField] Track track;
        [SerializeField] Marble marblePrefab;
        [SerializeField] int targetFrameRate = 60;

        Simulator _simulator;
        RaceCycle _cycle;
        JoinCommandHandler _joinCommands;

        void Awake()
        {
            // The game must keep running while the streamer focuses OBS or TikTok LIVE Studio.
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Time.fixedDeltaTime = PhysicsStepSeconds;

            if (settings == null)
            {
                Debug.LogWarning("[Bootstrap] No GameSettings asset assigned; using defaults.", this);
                settings = ScriptableObject.CreateInstance<GameSettings>();
            }

            var roster = new Roster(new FieldRules(settings.PlayerCap, settings.MinimumField));
            _cycle = new RaceCycle(
                new RaceCycleTimings(settings.LobbySeconds, settings.CountdownSeconds, settings.RaceTimeLimitSeconds, settings.ResultsSeconds),
                roster);

            // The Simulator is the only Event Source until TikFinity arrives in M6.
            _simulator = new Simulator();
            _joinCommands = new JoinCommandHandler(_simulator, roster);

            RaceDirector director = CreateRaceDirector(roster);

            gameObject.AddComponent<SimulatorHotkeys>().Bind(_simulator);
            gameObject.AddComponent<RaceDebugPanel>().Bind(_cycle, roster, director, SimulatorHotkeys.Legend);

            _cycle.Start();
        }

        RaceDirector CreateRaceDirector(Roster roster)
        {
            if (track == null || marblePrefab == null)
            {
                Debug.LogError("[Bootstrap] Track or Marble prefab not assigned. Run Marble Rush > Build Track.", this);
                return null;
            }

            int marbleCount = Math.Max(settings.PlayerCap, settings.MinimumField);
            if (marbleCount > track.SlotCount)
            {
                Debug.LogError($"[Bootstrap] The track has {track.SlotCount} Start Slots but the field can reach {marbleCount} marbles. Lower the Player Cap or the minimum field in GameSettings.", this);
                return null;
            }

            var marblesRoot = new GameObject("Marbles").transform;
            var pool = new MarblePool(marblePrefab, marblesRoot, marbleCount,
                new StuckRules(settings.StuckSeconds, StuckDistance, settings.MaxNudges));

            RaceDirector director = gameObject.AddComponent<RaceDirector>();
            director.Bind(_cycle, roster, track, pool, new System.Random());
            return director;
        }

        void Update()
        {
            float deltaSeconds = Time.deltaTime;
            _simulator.Tick(deltaSeconds);
            _cycle.Tick(deltaSeconds);
        }

        void OnDestroy() => _joinCommands?.Dispose();
    }
}
