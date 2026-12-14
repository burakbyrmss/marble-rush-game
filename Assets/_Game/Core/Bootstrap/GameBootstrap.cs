using System;
using System.IO;
using MarbleRush.Core.Configuration;
using MarbleRush.Core.Events;
using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Leaderboard;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using MarbleRush.Features.Tracks;
using MarbleRush.Integrations;
using MarbleRush.Presentation;
using TMPro;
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

        /// <summary>Turkish string table under a Resources folder (requirements §12a).</summary>
        const string StringTablePath = "Strings/tr";

        [SerializeField] GameSettings settings;
        [SerializeField] Track track;
        [SerializeField] Marble marblePrefab;
        [SerializeField] CameraRig cameraRig;
        [SerializeField] int targetFrameRate = 60;

        Simulator _simulator;
        TikFinitySource _tikFinity;
        LiveEventSwitch _events;
        RaceCycle _cycle;
        JoinCommandHandler _joinCommands;
        GiftRouter _gifts;
        SettingsService _settings;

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

            // Local files live in the per-user app data folder (%USERPROFILE%/AppData/LocalLow/<company>/<product>).
            string settingsPath = Path.Combine(Application.persistentDataPath, "settings.json");
            StreamerSettings saved = JsonFile.TryLoad(settingsPath, out StreamerSettings loaded) ? loaded : StreamerSettings.FromDefaults(settings);

            var roster = new Roster(new FieldRules(settings.PlayerCap, settings.MinimumField));
            _cycle = new RaceCycle(SettingsService.TimingsOf(saved), roster);
            _settings = new SettingsService(saved, _cycle, edited => JsonFile.Save(settingsPath, edited));
            _settings.Edited += ApplyAudio;
            ApplyAudio(_settings.Draft);

            // Both Event Sources exist; the switch forwards only the active one (§8). Game logic never sees which.
            _simulator = new Simulator();
            _tikFinity = CreateTikFinitySource();
            _events = new LiveEventSwitch(_simulator, _tikFinity);
            _joinCommands = new JoinCommandHandler(_events, roster);
            _gifts = new GiftRouter(_events, roster, _cycle,
                new GiftTierRules(settings.GiftMediumFromCoins, settings.GiftLargeFromCoins), _settings.Current.GiftJoin);
            _settings.Applied += applied =>
            {
                _gifts.GiftJoinEnabled = applied.GiftJoin;
                ActivateEventSource(applied.EventSource);
            };
            _tikFinity.StatusChanged += OnTikFinityStatus;
            ActivateEventSource(_settings.Current.EventSource);

            var leaderboard = new Leaderboard(new JsonFileLeaderboardStore(Path.Combine(Application.persistentDataPath, "leaderboard.json")));

            RaceDirector director = CreateRaceDirector(roster);
            CreatePresentation(roster, director, leaderboard);

            gameObject.AddComponent<SimulatorHotkeys>().Bind(_simulator, () => PickRacer(roster), () => _events.Active == _simulator);
            var performance = gameObject.AddComponent<PerformanceReport>();
            performance.Bind(_cycle);
            gameObject.AddComponent<RaceDebugPanel>().Bind(_cycle, roster, director, _gifts, performance, SourceStatus, SimulatorHotkeys.Legend);

            _cycle.PhaseChanged += _ => UpdateWindowTitle();
            _cycle.Start();
        }

        /// <summary>For the debug panel: which source is active and what the Simulator is doing.</summary>
        string SourceStatus()
        {
            if (_events.Active != _simulator)
                return $"Source: TikFinity ({_tikFinity.Status})";
            string soak = _simulator.IsSoaking ? "   SOAK RUNNING" : "";
            return $"Source: Simulator{soak}   bursts: {_simulator.BurstJoinsRemaining} joins, {_simulator.BurstGiftsRemaining} gifts";
        }

        TikFinitySource CreateTikFinitySource()
        {
            if (!Uri.TryCreate(settings.TikFinityUrl, UriKind.Absolute, out Uri url))
            {
                Debug.LogError($"[Bootstrap] GameSettings has an invalid TikFinity URL '{settings.TikFinityUrl}'; using ws://localhost:21213/.", this);
                url = new Uri("ws://localhost:21213/");
            }
            string capture = settings.CaptureTikFinityMessages
                ? Path.Combine(Application.persistentDataPath, "tikfinity-capture.log")
                : null;
            if (capture != null)
                Debug.Log($"[TikFinity] Capturing raw messages to {capture}");
            return new TikFinitySource(url, settings.ReconnectSeconds, capture);
        }

        /// <summary>Called at startup and when a new Lobby applies a changed setting.</summary>
        void ActivateEventSource(EventSourceKind kind)
        {
            if (kind == EventSourceKind.TikFinity)
            {
                _events.Activate(_tikFinity);
                _tikFinity.Start();
            }
            else
            {
                _events.Activate(_simulator);
                _tikFinity.Stop();
            }
            UpdateWindowTitle();
        }

        void OnTikFinityStatus(ConnectionStatus status)
        {
            Debug.Log($"[TikFinity] {status} ({_tikFinity.Url})");
            UpdateWindowTitle();
        }

        /// <summary>Streamer-only status lives in the title bar, which window capture does not record (§12).</summary>
        void UpdateWindowTitle()
        {
            string source;
            if (_events.Active == _simulator)
                source = "Simulator";
            else
                switch (_tikFinity.Status)
                {
                    case ConnectionStatus.Connected: source = "LIVE ✓"; break;
                    case ConnectionStatus.Disconnected: source = "⚠ TikFinity DISCONNECTED"; break;
                    default: source = "TikFinity connecting…"; break;
                }
            WindowTitle.Set($"Marble Rush · {source} · Race {_cycle.RaceNumber} · {_cycle.Phase}");
        }

        /// <summary>Master volume and mute apply at once (requirements §12b); they never disturb a race.</summary>
        static void ApplyAudio(StreamerSettings settings) => AudioListener.volume = settings.EffectiveVolume;

        void CreatePresentation(Roster roster, RaceDirector director, Leaderboard leaderboard)
        {
            var stringSource = Resources.Load<TextAsset>(StringTablePath);
            if (stringSource == null)
                Debug.LogError($"[Bootstrap] String table Resources/{StringTablePath} is missing.", this);
            StringTable strings = StringTable.Parse(stringSource != null ? stringSource.text : string.Empty);

            Camera camera = Camera.main;
            Canvas canvas = Ui.CreateCanvas("Stream Overlay", camera);
            RectTransform root = (RectTransform)canvas.transform;
            RectTransform labelLayer = Ui.Panel(root, "Name Labels", Vector2.zero, Vector2.one);
            RectTransform screens = Ui.Panel(root, "Screens", Vector2.zero, Vector2.one);

            var identities = new MarbleIdentities(strings, TMP_Settings.defaultFontAsset);
            if (director != null)
            {
                gameObject.AddComponent<MarbleIdentityView>().Bind(_cycle, director, identities, camera, labelLayer);
                gameObject.AddComponent<RaceAudio>().Bind(_cycle, director);
                gameObject.AddComponent<MarbleGiftEffects>().Bind(director, _gifts, identities);
                // Recorded with each Player's current Name Label, as shown on screen (§11).
                director.RaceRanked += ranking => leaderboard.RecordRace(ranking, identities.LabelOf);
                if (cameraRig != null)
                    gameObject.AddComponent<CameraDirector>().Bind(_cycle, director, cameraRig);
                else
                    Debug.LogError("[Bootstrap] Camera rig not assigned. Run Marble Rush > Build Track.", this);
            }
            gameObject.AddComponent<StreamOverlay>().Bind(_cycle, roster, director, strings, identities, screens);
            gameObject.AddComponent<GiftOverlay>().Bind(_gifts, strings, identities, root, settings.MaxGiftBanners, settings.GiftBannerSeconds);
            gameObject.AddComponent<GiftAudio>().Bind(_gifts);
            gameObject.AddComponent<LeaderboardPanel>().Bind(_cycle, leaderboard, strings, screens);
            gameObject.AddComponent<SettingsPanel>().Bind(_settings, leaderboard, strings, root); // Last: drawn over everything.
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

        /// <summary>A random Player of the current race, for Simulator gifts; null when nobody is racing.</summary>
        Viewer PickRacer(Roster roster)
        {
            if (_cycle.Phase == RacePhase.Results || roster.Seated.Count == 0)
                return null;
            return roster.Seated[UnityEngine.Random.Range(0, roster.Seated.Count)];
        }

        void Update()
        {
            float deltaSeconds = Time.deltaTime;
            _simulator.Tick(deltaSeconds);
            _tikFinity.Tick();
            _gifts.Tick(deltaSeconds);
            _cycle.Tick(deltaSeconds);
        }

        void OnDestroy()
        {
            _joinCommands?.Dispose();
            _gifts?.Dispose();
            _settings?.Dispose();
            _tikFinity?.Dispose(); // Stops the background connection when Play mode ends.
            _events?.Dispose();
        }
    }
}
