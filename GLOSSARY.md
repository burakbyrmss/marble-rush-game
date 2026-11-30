# Marble Rush

An interactive 3D marble racing game for TikTok LIVE. Viewers join races for free through chat commands, and the races run in automatic, repeating cycles.

## Language

### Race flow

**Race Cycle**:
One complete, automatic loop of Lobby → Countdown → Race → Results, after which the next cycle begins with a new Lobby.
_Avoid_: Round, match, game

**Lobby**:
The phase of a Race Cycle when viewers can join the upcoming race.
_Avoid_: Waiting room, queue, pre-race

**Countdown**:
The short phase after the Lobby closes and before the start gate opens. No new joins are accepted for the current race.
_Avoid_: Pre-start

**Race**:
The phase when marbles roll down the track under physics until all of them finish or the race time limit runs out.
_Avoid_: Run, heat

**Results**:
The phase that shows the finishing order and podium of the race that just ended.
_Avoid_: Leaderboard (reserved for anything that spans many races), scoreboard

### Participation

**Join Command**:
The chat message a viewer sends to take part in the next race: `katıl`.
_Avoid_: Signup, register

**Player**:
A TikTok viewer who has joined a race and is represented by one marble.
_Avoid_: User, participant, racer

**Pending Join**:
A Join Command received outside the Lobby. It is carried over into the next Lobby.
_Avoid_: Late join, waitlist

**House Marble**:
A marble with no Player behind it, added to fill the field when there are too few Players. It is always labeled so it cannot be mistaken for a real viewer.
_Avoid_: Bot, NPC, dummy
