using MarbleRush.Core.Configuration;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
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
        [SerializeField] GameSettings settings;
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

            if (settings == null)
            {
                Debug.LogWarning("[Bootstrap] No GameSettings asset assigned; using defaults.", this);
                settings = ScriptableObject.CreateInstance<GameSettings>();
            }

            var roster = new Roster(new FieldRules(settings.PlayerCap, settings.MinimumField));
            _cycle = new RaceCycle(
                new RaceCycleTimings(settings.LobbySeconds, settings.CountdownSeconds, settings.RaceTimeLimitSeconds, settings.ResultsSeconds),
                roster);

            // M1: the Simulator is the only Event Source. TikFinity arrives in M6.
            _simulator = new Simulator();
            _joinCommands = new JoinCommandHandler(_simulator, roster);

            gameObject.AddComponent<SimulatorHotkeys>().Bind(_simulator);
            gameObject.AddComponent<RaceDebugPanel>().Bind(_cycle, roster, SimulatorHotkeys.Legend);

            _cycle.Start();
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
