# MVP Milestones

Every milestone ends with a code review and a Play-mode check, following the verification steps listed for it. Section references (§) point to [requirements.md](requirements.md).

## M0: Foundations
- Folder layout and assembly definitions (§13), an empty Composition Root, one scene.
- Portrait 9:16 window settings (§12).
- A TextMeshPro font asset that covers Turkish (§4).
- At least one EditMode test that passes.

- Editor setup menu, **Marble Rush**: *Apply Player Settings* and *Create Main Scene*.
- `tools/compile-check.py`: compiles all assemblies from the terminal, enforcing asmdef references.

**Verify:** the app opens as a 9:16 window and shows `Katıl ğüşİöç ĞÜŞIÖÇ` correctly. Resizing the window keeps the frame 9:16, with black bars around it. Test Runner is green in both EditMode and PlayMode.

## M1: Race Cycle + Simulator (no physics)
- The Race Cycle state machine (§1).
- Join Command matching (§2).
- Seats, Player Cap, Pending Joins and House Marble fill-up (§3).
- Player identity (§4).
- Live Events and the Simulator (§8).
- A plain debug panel showing phase, timer and roster.

- A GameSettings asset (Assets > Create > Marble Rush > Game Settings) assigned to the Bootstrap.

**Verify:** Simulator hotkeys add joiners, phases loop on their own, and overflow and late joins carry into the next Lobby. An empty Lobby starts over. EditMode tests cover §1–§3 and the 200-join burst acceptance criterion.

## M2: Track + marble physics
- One Track (§5).
- Start gate, random Start Slots and obstacle phases (§6).
- Finish Line and ranking.
- Nudges, out-of-bounds respawn, and DNF ranked by Progress (§7).

- Marbles are pooled: created once at startup and reused every race.
- Editor menu **Marble Rush > Build Track** generates the Track, marble prefab and materials, and wires the Bootstrap.

**Verify:** 30 marbles race to the finish, stuck marbles get freed, and no race freezes past its time limit. The fairness tests (identical physics on every pooled marble) pass in the Test Runner.

## M2b: 3D course + cameras
Replaces M2's flat board, which locked marbles to a plane, with a true 3D course (§5, ADR-0002). M2's race logic, Nudges, ranking, pooling and M3's overlay are kept.
- A 3D Track built on a Unity Splines centerline, with the track surface and rails generated as meshes along it. Marbles are free in all axes, out of bounds is a 3D volume, and Progress is the distance along the spline (§5, §7, §13).
- Cinemachine 3 cameras.
- A Follow Camera that smoothly keeps the Leaders in frame (Cinemachine target group).
- At least one Cinematic Shot, plus a placeholder rule for which camera is live until the switching rules are decided: the start area during Lobby and Countdown, the Follow Camera during the Race, the finish area during Results.

**Verify:** marbles race down the 3D course with no plane lock, the Follow Camera stays smooth on the top 3, Progress-based Leaders are correct on turns, and Name Labels stay readable from every camera.

## M3: Stream presentation
- Name Labels (§4), Player Colors, grey House Marbles and the join pulse (§5).
- The Lobby, Countdown and Results screens, including the Podium (§11).
- The "Type katıl" prompt (§2).
- Status in the window title (§12).
- Race sound effects: gate, countdown, finish, Podium and throttled collisions (§12b).

- Pending Join notes on screen (§1).

**Verify:** a full Race Cycle looks ready to broadcast at the default window size. Labels stay upright and follow their marbles, colors match between marble, label and Results, and the Countdown, gate, finishes and Podium are audible.

## M4: Gifts
- Gift Streaks, Gift Tiers, marble effects and celebrations, and the banner queue (§9).
- The Gift Join setting (§10).
- Gift chimes by tier (§12b).

**Verify:** Simulator gifts of each tier show the right effect, a spam burst gets merged, and Gift Join behaves as specified when on and when off.

## M5: Leaderboard + settings
- The local Leaderboard store and its Lobby display (§11).
- The F1 settings panel, with changes applied from the next Lobby (§12), including master volume and mute (§12b). The Event Source choice joins the panel in M6.

**Verify:** wins persist across app restarts, the reset works, and settings changes take effect at the next Lobby.

## M6: TikFinity + release
- The TikFinity Event Source with reconnect (§8). This needs the WebSocket details captured from TikFinity first.
- The Event Source choice (Simulator / TikFinity) in the F1 panel (§8, §12).
- A Windows build, with `GameSettings` restored to the spec defaults (§1, §3). Development uses shorter phases. A development `settings.json` overrides the asset, so delete it (or use the F1 panel) before checking the defaults.
- A streamer setup guide: window capture, application audio capture, TikFinity.

**Verify:** a real `katıl` sent from a phone on a test stream puts a marble in the race, and pulling the TikFinity connection shows the disconnected status, then recovers.

## MVP acceptance criteria

The MVP is done when every milestone is verified **and** all of the following hold.

**Target machine:** Ryzen 5 5600X, RTX 3060 Ti, 16 GB RAM. This is the development PC, assumed to also be the streaming PC.

| Area | Criterion |
|---|---|
| Soak | 3 h of continuous running with the Simulator generating steady joins and gifts. No crash, no frozen race, and no steady growth in memory. |
| Performance | 60 FPS with 30 marbles and all effects active, at 1080×1920, while OBS or TikTok LIVE Studio runs on the same machine. |
| Join burst | 200 Join Commands in 1 s: 30 seated, the rest become Pending Joins, none lost, and never below 30 FPS. |
| Gift burst | 100 gifts in 5 s never exceed the configured banner maximum. |
| Disconnect | With TikFinity killed and restarted mid-race, the race continues and the source reconnects within 10 s. |
| Fairness | Every marble has identical physics properties, confirmed by an automated test. Gifts affect visuals only. |
| Turkish | All Turkish characters render. `KATIL`, `katil` and `!Katıl` all join. |
| Live test | One real 30-minute TikTok LIVE test stream with real viewers: no crash and no stuck cycle. |

These imply two pieces of work:
- Timed load scripts in the Simulator (M1 for joins, M4 for gifts).
- Marbles reused across races rather than recreated each race (object pooling), planned for M2.

**How to run each check** (Simulator active, F2 debug panel open for the figures):

| Criterion | How |
|---|---|
| Soak | Press **S** to start steady traffic (about 0.4 joins/s, 0.15 gifts/s and chat, from 400 regular viewers). Leave it for 3 h. Every 5 min, `Player.log` gets a `[Performance]` line with uptime, race number, FPS (lowest in that interval), managed memory and its change since start. Pass: races keep advancing, and managed memory levels off instead of climbing line after line. |
| Performance | Run a release build next to OBS or TikTok LIVE Studio at 1080×1920, press **3** (+50 joins), and send gifts with **G/H/J**. Read `fps` and `lowest` in the debug panel. |
| Join burst | Press **4** (200 joins in 1 s) during a Lobby. The panel shows 30 seated, 170 pending, and the FPS. `AcceptanceTests` checks the counts. |
| Gift burst | Press **Shift+K** (100 gifts in 5 s). Never more than 3 banners plus "+N". `AcceptanceTests` checks the limit. |
| Disconnect | With TikFinity active, kill TikFinity (or `drop` in `tools/fake-tikfinity.py`) mid-race, then restart it. The title shows DISCONNECTED, then `LIVE ✓` within 10 s (retry every 5 s). |
| Fairness | `MarbleFairnessTests` in the Unity Test Runner. |
| Turkish | Look at the Lobby, Results and F1 text. `JoinCommandTests` covers `KATIL`, `katil` and `!Katıl`. |
| Live test | One real 30-minute stream following `docs/streamer-guide.md`. |

## After the MVP
Track rotation, the fairness check tool, Spout output, emoji in labels, gift-specific effects, and the backend (separate repos).
