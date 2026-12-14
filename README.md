# Marble Rush

An original 3D physics marble-racing game for TikTok LIVE. Viewers type **`katıl`** in chat to get a marble in the next race. Races run in automatic cycles, every marble is physically identical, and results are symbolic. Gifts trigger cosmetic effects only.

- **Platform:** Windows desktop, portrait 9:16 (renders at 1080×1920)
- **Engine:** Unity 6 (6000.6), URP, C#
- **Live events:** [TikFinity](https://tikfinity.zerody.one/) desktop app, running on the same PC
- **Backend:** none in the MVP. ASP.NET Core / PostgreSQL / React come later, in separate repos.

## Docs

- [GLOSSARY.md](GLOSSARY.md): the domain vocabulary
- [docs/requirements.md](docs/requirements.md): settled product and technical decisions
- [docs/milestones.md](docs/milestones.md): the MVP milestone plan and acceptance criteria
- [docs/adr/](docs/adr/): architecture decision records

## Getting started

1. Open the folder in Unity Hub with Unity **6000.6.11f1**.
2. Open the main scene under `Assets/_Game/Scenes/` (created in milestone M0).
3. Press Play. In development, the **Simulator** event source generates fake joins and gifts, so no TikTok stream is needed. Press **F2** for the debug panel and its hotkeys, **F1** for the streamer settings.
4. To try the TikFinity path without a stream, run `python tools/fake-tikfinity.py` and switch **Canlı yayın verisi** to TikFinity in F1 (it applies at the next Lobby).

Streamers: see [docs/streamer-guide.md](docs/streamer-guide.md).
