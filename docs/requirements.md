# Marble Rush: MVP Requirements

Decisions settled during the requirements interview. Terms in **bold** are defined in [GLOSSARY.md](../GLOSSARY.md).

## 1. Race Cycle

The game runs **Race Cycles** automatically, with no input from the streamer:

| Phase | Default length | Notes |
|---|---|---|
| **Lobby** | 60 s | Viewers join with the **Join Command** `katıl`. |
| **Countdown** | 5 s | Joining for the current race is closed. |
| **Race** | Ends when all marbles finish, or at the 90 s time limit | Physics-driven. |
| **Results** | 12 s | Finishing order and podium. |

After Results, a new Lobby starts.

- A Join Command received during Countdown, Race or Results becomes a **Pending Join**. It is moved into the next Lobby, and an on-screen note confirms it to the viewer.
- When there are too few **Players**, **House Marbles** fill the field. They are always clearly labeled as not being real viewers.
- **Empty Lobby:** if the Lobby timer runs out with no Players, the Lobby starts over. A race never runs with House Marbles only.
- All phase lengths are configurable.

## 2. Join Command matching

A chat message counts as the **Join Command** when, after normalizing, the whole message equals `katil`. Normalizing means:

1. Trim surrounding whitespace.
2. Strip one optional leading `!`.
3. Lowercase, and treat `ı`, `i`, `I` and `İ` as the same letter.

| Message | Joins? |
|---|---|
| `katıl`, `Katıl`, `KATIL`, `katil`, `!katıl`, `  katıl  ` | Yes |
| `katıl hadi`, `katil kim?`, `katıll` | No |

- During the Lobby, a viewer who already has a seat or a Pending Join and sends the Join Command again is ignored silently: one viewer gets one marble per race.
- Outside the Lobby, a Join Command always means the *next* race. This includes Players in the race being run: they become Pending Joins, unless they already are one. Seats never carry over to the next race automatically.
- The help text on screen during the Lobby reads: "Type **katıl** to join."

## 3. Field size and overflow

- **Player cap:** 30 Players per race (configurable). Seats go first come, first served.
- **Overflow:** a Join Command that arrives after the cap is reached becomes a **Pending Join**. Pending Joins enter the next Lobby first, in the order they arrived, so no viewer is turned away twice.
- The Lobby always runs its full length, even when it is full.
- **Minimum field:** when fewer than 8 Players have joined (configurable), **House Marbles** fill the field up to 8.
- Open question for runtime testing: confirm that 30 stays readable and physically stable on the first track.

## 4. Player identity and name labels

- **Identity:** a viewer is identified by their TikTok `userId`. This key enforces one marble per viewer per race and orders Pending Joins.
- **Name label:** the text shown above a marble.
  1. Start from the viewer's `nickname`.
  2. Remove characters the font cannot draw, including color emoji.
  3. Collapse whitespace, and cut to 14 characters with a trailing `…`.
  4. If nothing is left, use `@username` instead.
- The font must cover all Turkish characters: ç ğ ı İ ö ş ü, plus their capitals.
- Color emoji in labels are out of MVP scope.
- Two marbles may show the same label. This is acceptable because results are symbolic.
- **No in-game name moderation.** Name Labels show the viewer's TikTok name as described above, relying on TikTok's own name policies. The game has no blocklist, masking or ban list. This is an accepted risk.

## 5. Track and camera

- **True 3D:** marbles roll freely in all three dimensions down a 3D **Track** (ramps, banked turns, drops, rails, moving obstacles, finish funnel). Nothing locks them to a plane. See [ADR-0002](adr/0002-3d-course-with-camera-system.md).
- **Progress** is the distance along the Track's centerline, not just height, because a 3D course can turn, climb and double back.
- **Cameras:** the race is shown through automatic cameras that the streamer never steers by hand:
  - **Follow Camera:** moves smoothly to keep the **Leaders** (the top 3 marbles by Progress) in frame.
  - **Cinematic Shots:** wide-angle, cinematic points of view on the course.
  - **Open:** which camera is live at which moment (the shot switching rules) is decided later.
- **Consequence:** a Player's marble is not always on screen during the race. Name Labels and the Results screen remain the way every Player finds their result.
- **Course shape (MVP):** one long descending run on a single path, wide enough for 30 marbles to bunch and overtake:
  1. start gate on a hilltop platform,
  2. wide banked switchbacks down a slope,
  3. a spiral around a tower,
  4. an obstacle section (spinners, bumpers),
  5. a jump or drop onto a lower deck,
  6. a funnel into the Finish Line.

  Rails keep marbles on the Track. Forking paths are a later track variant, once their fairness can be checked.
- **MVP:** one hand-built Track. Track rotation is a later milestone.
- **Target race length:** 30–60 s, with about 40–50 s aimed for on this course. The 90 s time limit from §1 is a safety net.

### Marble appearance

- **Player Color:** each Player's marble gets one of about 16 bright, high-contrast colors. The Name Label is tinted to match.
  - The color comes from a hash of the viewer's `userId`, so a regular viewer keeps the same color across races and streams.
  - If two Players in one race would share a color, the later one moves to the next free color. When the palette runs out, colors repeat.
- **House Marbles:** matte grey, a color reserved for them, and labeled `EV 1`, `EV 2`, …
- **Join pulse:** a newly seated marble pulses briefly at its Start Slot, so the viewer can spot it.
- All marbles share one material with a per-marble color override.
- Patterned skins come after the MVP.

## 6. Fairness and race variety

- Every marble has identical physical properties: mass, radius, friction, bounciness and drag. No gift or command can change them.
- **Start slots** are assigned by a random shuffle each race, never by join order.
- Each marble gets a tiny random position offset and a tiny random initial spin at the start.
- Moving obstacles start each race at a random phase.
- Races are not replayable, and exact reproducibility is not a goal.
- **After the MVP:** an editor tool that simulates hundreds of races with House Marbles only, to check that no Start Slot wins much more often than the others.

## 7. Stuck, lost and unfinished marbles

- **Stuck:** if a marble moves less than a small threshold distance for 3 s, it gets a small random **Nudge**. After 3 Nudges in one race, no more are given, and the marble stays where it is.
- **Out of bounds:** a marble more than 3 units from the Track's centerline has left the Track. It respawns on the centerline 2 units behind the best Progress it reached, so falling off costs time but does not send it back to the start. The same rule applies to every marble. Marbles use continuous collision detection so they rarely pass through walls.
- **Time limit:** marbles still racing when the time limit runs out are **DNF**. In Results they are placed after every finisher, ordered by **Progress**, the furthest point down the Track each one reached.
- All thresholds are configurable.

## 8. Live event intake

- Game logic reacts only to the game's own **Live Events** (`ChatReceived`, `GiftReceived`, …). It never reads TikFinity's message format directly.
- An **Event Source** produces Live Events. The active source is chosen in the F1 panel (§12) and changes at the next Lobby. The `GameSettings` asset sets the first-run choice: TikFinity in a release.
  - **Simulator** (built first, in milestone 1): hotkeys that generate fake joins and gifts. It includes load bursts, e.g. 100 joins in one second. Its hotkeys do nothing while TikFinity is the active source, so a stray key press on a real stream can never fake a join.
  - **TikFinity source:** connects to TikFinity's local WebSocket on the same PC (`ws://localhost:21213/` by default, set in `GameSettings`) and translates its messages into Live Events.
- **Disconnects:** the TikFinity source reconnects automatically (every 5 s by default), and the Race Cycle keeps running. The status (`LIVE ✓`, `TikFinity connecting…`, `⚠ TikFinity DISCONNECTED`) is shown in the window title only, never in the stream layout.
- **TikFinity's format.** TikFinity does not publish a schema. It forwards TikTok-Live-Connector events as `{"event": ..., "data": {...}}`. The game reads:
  - `chat`: `userId`, `uniqueId` (the @username), `nickname`, `comment`;
  - `gift`: the same sender fields plus `giftId`, `giftName`, `diamondCount` (coins per gift), `repeatCount` (running total of the streak), `repeatEnd` and `giftType`. Only `giftType` 1 gifts can streak; any other gift is complete in one message.
  - Numbers and strings are accepted interchangeably. `userId` keeps all 19 digits, since a double would round it and merge viewers. When `userId` is missing, the @username stands in. Every other event is ignored.
- **Checking the format:** with *Capture TikFinity Messages* on in `GameSettings`, every raw message is appended to `tikfinity-capture.log` in the app data folder (max 2 MB). The file holds viewer names and ids, so it is off by default and stays off on real streams. `tools/fake-tikfinity.py` imitates TikFinity locally for testing without a stream.

## 9. Gifts (cosmetic only)

Gifts never change physics, Start Slots or results.

- **Gift streaks:** a repeated-gift streak counts as one gift. Its value is the total coins across the streak.
  - A streak ends when the Event Source marks it ended, or after 3 s with no new gift in it, in case the end message is lost.
  - For a Player in the current race, the marble effect starts with the first gift and upgrades live as the streak's total crosses a tier, e.g. a rose streak goes from sparkle to trail at 10 coins.
  - For anyone else, the banner or celebration appears once the streak ends, sized by its final total.
  - Whether the sender is racing is decided when the streak starts, after Gift Join (§10) has had its chance to seat them. During Results nobody is racing, so the last race's Players count as spectators.
- **Gift Tier**, set by that total:

| Tier | Coins | Sender is a Player in the current race | Sender is not racing |
|---|---|---|---|
| Small | 1–9 | Sparkle burst on their marble (2 s) | Small thank-you banner |
| Medium | 10–99 | Colored trail for the rest of the race | Banner + confetti |
| Large | 100+ | Aura + trail + short spotlight callout | Full-screen celebration (3 s) |

- **Duration:** effects last until the end of the current race. A Player who gifts during the Lobby shows the effect at the start line, and it lasts through that race. Nothing carries over between races.
- **Banner queue:** at most a few banners show at once (3 by default, 4 s each). Any extra are merged into a "+N more gifts" banner, which stays up until 4 s after the latest merged gift.
- A Large gift from a spectator while a celebration is already on screen shows as a banner with confetti instead, so celebrations never queue up.
- Tier limits and effects live in a settings asset (ScriptableObject).
- Gift-specific effects (e.g. a unique effect per gift) come after the MVP.

## 10. Gift Join (off by default)

- **Gift Join** is a streamer setting: "Gifts also count as joins". It is **off** by default.
- When it is on, a gift from a viewer who has not joined yet counts exactly like a Join Command. The usual rules apply: during the Lobby the viewer gets a seat, and outside the Lobby or when the race is full the gift becomes a Pending Join.
- A Gift Join gives **no** priority, no extra marbles and no advantage over a free join.
- Paid priority and gift-only entry are permanently out of scope. See [ADR-0001](adr/0001-no-paid-advantage.md).

## 11. Results and Leaderboard

**Results screen (12 s):**
- A **Podium** for 1st–3rd with large Name Labels.
- A compact list of places 4–10.
- A summary line, e.g. "30 racers · 2 DNF".
- House Marbles appear in the order but are visibly marked. If a House Marble wins, the Podium reads "Ev kazandı!" ("House wins!"). The 🏠 is left out because color emoji are out of MVP scope (§4).

**Leaderboard:**
- Counts **wins** and **podium finishes** per viewer, keyed by `userId`. A win is also a podium finish. Only marbles that crossed the Finish Line count: if every marble is DNF, nobody wins.
- Each entry stores only `userId`, the latest Name Label, and the two counts.
- Saved to a local JSON file, so it survives app restarts.
- The streamer can reset it from the settings.
- Shown during the Lobby as "🏆 Bu yayının şampiyonları" (top 5 by wins).
- House Marbles are never recorded.
- Reached only through a small storage interface, so the planned ASP.NET backend can replace the local file without changes to game logic.

## 12. Window, capture and streamer controls

- **Rendering:** the game always renders at a fixed 1080×1920 and scales to the window.
- **Window:** resizable. The default size is 608×1080, which fits a 1080p monitor. The 9:16 frame is enforced inside the window: if the window has any other shape, the frame stays 9:16, centered, with black bars around it. Alt+Enter fullscreen is disabled.
- **Capture:** the streamer captures the window with Window Capture in OBS or TikTok LIVE Studio. The stream resolution then equals the window's size on screen.
- **Streamer status:** shown only in the window title, which window capture does not record. Examples: `Marble Rush · LIVE ✓ · Race 14` and `Marble Rush · ⚠ TikFinity DISCONNECTED`. No streamer-only status is drawn inside the game view.
- **Settings panel:** toggled with `F1` and drawn over the game, so it is visible on stream while open. It holds cycle lengths, Gift Join, master volume and mute, the Leaderboard reset, and (from the TikFinity milestone) the active Event Source.
  - Cycle lengths and Gift Join apply from the next Lobby, and the current Race Cycle continues undisturbed. Pending values are shown in yellow.
  - Volume and mute apply at once, since they never disturb a race.
  - The Leaderboard reset asks for a second press within 3 s.
  - Settings are saved to `settings.json` in the app's data folder and survive restarts. The `GameSettings` asset only supplies first-run defaults.
- **After the MVP:** Spout output, for full-resolution capture in OBS whatever the window size.

## 12a. Language

- **On-screen text is Turkish.** Every visible string comes from one string table, keyed like `lobby.prompt`, and is never written literally into scripts. The table is a plain `key = value` text file (`Presentation/UI/Resources/Strings/tr.txt`). Adding a language later means adding one more file.
- Viewer names are always shown as plain text, never interpreted as formatting tags.
- Code, identifiers, logs, docs and commit messages are in English. The domain terms come from GLOSSARY.md.
- Gift names are shown as TikFinity delivers them, often in English. An optional mapping (e.g. `Rose → Gül`) comes after the MVP.

## 12b. Audio

- **Sound effects only.** The game ships no music, to avoid copyright muting on TikTok LIVE. A streamer who wants music adds it through TikTok's licensed library, outside the game.
- **Sounds:**
  - gate opening, countdown beeps, finish chime and Podium fanfare,
  - gift chimes scaled by Gift Tier,
  - marble collision clicks, capped to a few per frame and scaled by impact speed.
- In the MVP every sound is synthesized in code at startup, so the game ships no third-party audio and nothing needs a license. Any recorded sound added later must be CC0 or royalty-free, with its source and license recorded under `Assets/ThirdParty/`.
- Master volume and mute are in the F1 settings.
- The streamer captures game audio with an application-audio source. Window Capture carries no sound.

## 13. Code structure

```
Assets/
├── _Game/
│   ├── Core/            Bootstrap (Composition Root), Configuration (ScriptableObjects), Events (Live Events, game events)
│   ├── Features/        Racing, Marbles, Players, Tracks, Cosmetics, Leaderboard
│   ├── Integrations/    TikFinity, Simulator   (Event Sources)
│   ├── Presentation/    UI, Camera, Audio, VFX
│   ├── Shared/
│   ├── Editor/          editor-only tooling (Marble Rush menu)
│   ├── Scenes/
│   └── Tests/           EditMode, PlayMode
└── ThirdParty/          imported assets and plugins, never edited
```

- **Game rules are plain C#:** each feature's rules (Race Cycle, Join Command matching, seating and Pending Joins, Gift Tier, ranking, Leaderboard) live in classes that do not depend on scene objects, and EditMode tests cover them. MonoBehaviours are thin views and adapters.
- **One Composition Root** in `Core/Bootstrap` builds the object graph and wires it together.
- **No DI framework, and no ECS/DOTS.**
- **Communication:** plain C# events (observer pattern).
- **UI:** uGUI + TextMeshPro. UI Toolkit is optional, and only for the F1 settings panel.
- **Unity packages for the 3D course:** **Splines** holds the Track's centerline (editable in the Scene view). The track surface and rails are generated as meshes along it, and Progress is read from it. **Cinemachine 3** runs every camera: the Follow Camera's target group of Leaders, the Cinematic Shots, and blends between them. Both are used only behind the game's own `Track` and camera-director classes.
- **Seams for later replacement:** `ILiveEventSource` (TikFinity / Simulator) and `ILeaderboardStore` (local JSON file, later the backend API).
- The `Integrations/Simulator` folder is named after the glossary term Simulator, not "Mock".

**Assembly definitions:**

| Assembly | Folder | References |
|---|---|---|
| `Game.Shared` | `Shared/` | none |
| `Game.Core` | `Core/Configuration`, `Core/Events` | Shared |
| `Game.Features` | `Features/` | Core, Shared |
| `Game.Integrations` | `Integrations/` | Core, Shared |
| `Game.Presentation` | `Presentation/` | Features, Core, Shared |
| `Game.Bootstrap` | `Core/Bootstrap/` | everything: the Composition Root only |
| `Game.Editor` | `Editor/` | Bootstrap, Presentation, Features, Shared. Editor only |
| `Game.Tests.EditMode` / `.PlayMode` | `Tests/` | whatever they test |

Dependencies point one way. Features never reference Presentation or Integrations. Cross-feature references inside `Game.Features` are a review concern, not compile-enforced. A feature can be split into its own assembly later if it grows.
