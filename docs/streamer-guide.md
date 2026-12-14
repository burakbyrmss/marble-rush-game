# Streamer guide

How to run Marble Rush on a TikTok LIVE stream from a Windows PC.

## What you need

- Windows 10 or 11.
- The **TikFinity** desktop app, signed in to your TikTok account. Marble Rush reads chat and gifts from it.
- **TikTok LIVE Studio** or **OBS** to send the stream.
- The `Marble Rush` folder from the release. Keep every file in it together.

## 1. Start TikFinity

1. Open TikFinity and connect it to your LIVE. TikFinity must be running on **the same PC** as the game.
2. Leave TikFinity open while you stream. Marble Rush connects to it at `ws://localhost:21213/`.

## 2. Start Marble Rush

1. Run `Marble Rush.exe`. A portrait 9:16 window opens.
2. Look at the **window title**. Only you see it, because window capture does not record it:
   - `Marble Rush · LIVE ✓ · Race 3 · Lobby`: connected to TikFinity. You are ready.
   - `TikFinity connecting…` or `⚠ TikFinity DISCONNECTED`: TikFinity is not reachable. The game keeps racing, and it tries again every 5 seconds. Check that TikFinity is open and connected to your LIVE.
   - `Simulator`: the game is making up viewers for testing. Press **F1** and set **Canlı yayın verisi** ("live data source") to **TikFinity**. It takes effect at the next Lobby.
3. Resize the window to taste. The game always keeps the 9:16 frame and fills any spare space with black bars.

## 3. Capture the game

The stream shows the window at the size it has on your screen. A 608×1080 window, the default, fits a 1080p monitor.

- **Video:** add a **Window Capture** source for the `Marble Rush` window in TikTok LIVE Studio or OBS.
- **Sound:** window capture carries no sound. Add an **application audio** source for `Marble Rush.exe`, or capture your desktop audio.
- The game has no music, only sound effects, so TikTok does not mute it for copyrighted music. To add music, use TikTok's licensed library.

## 4. During the stream

- Viewers type **`katıl`** in chat to join the next race. Joining is free. Every marble is identical, and gifts only add cosmetic effects.
- Races run on their own: Lobby → Countdown → Race → Results → next Lobby.
- **F1** opens the settings. **It is visible on stream while it is open**, so close it again with F1.
  - Lobby, countdown, race limit and results lengths.
  - **Hediyeyle katılım** (Gift Join): off by default. When on, a gift also counts as `katıl`, with no priority.
  - **Canlı yayın verisi**: TikFinity or Simulator.
  - These settings take effect at the next Lobby. Until then the value shows in yellow.
  - **Ses seviyesi / Ses** (volume, sound on or off): take effect at once.
  - **Liderlik tablosu → Sıfırla**: clears the champions list. Press it twice within 3 seconds.
- The champions list ("Bu yayının şampiyonları") shows during the Lobby. It lasts across restarts until you reset it.

## Where the game keeps its files

`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Marble Rush\`

- `settings.json`: your F1 settings.
- `leaderboard.json`: the champions list.
- `Player.log`: the game's log. Attach it when reporting a problem.

Deleting `settings.json` restores the default settings. Deleting `leaderboard.json` is the same as resetting the champions list.

## Troubleshooting

| What you see | What to do |
|---|---|
| Title says `⚠ TikFinity DISCONNECTED` | Open TikFinity and connect it to your LIVE. The game reconnects by itself within 5 s. |
| Title says `LIVE ✓` but `katıl` does nothing | Check that viewers type `katıl` on its own. `katil` and `KATIL` also work, but a longer message such as `katıl hadi` does not join. If the race is full, they join the next one. |
| Title says `Simulator` | Press F1 and set **Canlı yayın verisi** to **TikFinity**. Wait for the next Lobby. |
| No sound on stream | Add an application audio source for `Marble Rush.exe`. Check the F1 volume and that **Ses** is **Açık** (on). |
| The settings panel is on stream | Press F1 to close it. |
