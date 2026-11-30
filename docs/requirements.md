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

- A viewer who has already joined the current race and sends the Join Command again is ignored silently: one viewer gets one marble per race.
- The help text on screen during the Lobby reads: "Type **katıl** to join."
