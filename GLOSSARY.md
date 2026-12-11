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

**Track**:
The 3D course that marbles roll down, from the start gate to the Finish Line.
_Avoid_: Level, map, course

**Leaders**:
The top 3 marbles in the current race, ranked by Progress (or finishing order once they finish).
_Avoid_: Top three, front runners

**Follow Camera**:
The automatic camera that moves smoothly to keep the Leaders in frame during the Race.
_Avoid_: Chase cam, tracking camera

**Cinematic Shot**:
An automatic, wide-angle point of view on the Track, used for dramatic views of the race.
_Avoid_: Cutscene, replay, POV cam

**Start Slot**:
One of the positions behind the start gate where a marble waits for the Race to begin. Slots are assigned randomly each race.
_Avoid_: Grid position, spawn point

**Finish Line**:
The point where a marble's finishing position is recorded.
_Avoid_: Goal, end zone

**Nudge**:
A small random push that frees a stuck marble. A marble can get only a limited number per race.
_Avoid_: Kick, boost (a boost would imply an advantage)

**Progress**:
How far along the Track's path a marble has reached. It ranks marbles that did not finish, and decides the Leaders.
_Avoid_: Distance, checkpoint

**DNF**:
"Did not finish": a marble still on the Track when the race time limit runs out.
_Avoid_: Timeout, eliminated

**Podium**:
The top three finishers of a race, shown prominently in Results.
_Avoid_: Winners' circle, top three

**Leaderboard**:
The running record of wins and podium finishes per viewer across races. It lasts until the streamer resets it.
_Avoid_: Ranking, hall of fame, high scores

### Participation

**Join Command**:
The chat message a viewer sends to take part in the next race: `katıl`.
_Avoid_: Signup, register

**Viewer**:
A person watching the TikTok LIVE stream. A Viewer becomes a Player by joining a race.
_Avoid_: User, follower, audience member

**Player**:
A TikTok viewer who has joined a race and is represented by one marble.
_Avoid_: User, participant, racer

**Name Label**:
The text shown above a marble that names its Player. It is the viewer's TikTok nickname, cleaned up and shortened, or their @username when the nickname cannot be shown.
_Avoid_: Tag, nameplate, username (that is the TikTok handle specifically)

**Pending Join**:
A Join Command that could not get a seat in the current race, either because it arrived outside the Lobby or because the race was full. It enters the next Lobby ahead of new joins.
_Avoid_: Late join, waitlist

**Player Color**:
The color of a Player's marble. It is derived from their TikTok identity, so it stays the same across races.
_Avoid_: Skin, team color

**Player Cap**:
The maximum number of Players in one race.
_Avoid_: Max players, slots

**House Marble**:
A marble with no Player behind it, added to fill the field when there are too few Players. It is always labeled so it cannot be mistaken for a real viewer.
_Avoid_: Bot, NPC, dummy

### Live input

**Live Event**:
Something a viewer did on the TikTok LIVE stream, such as sending a chat message or a gift, in the game's own terms.
_Avoid_: Message, webhook, packet

**Event Source**:
Where Live Events come from: the real stream through TikFinity, or the Simulator.
_Avoid_: Connector, provider, client

**Simulator**:
The Event Source used in development. It produces fake viewers, joins and gifts.
_Avoid_: Mock, fake stream, test mode

### Gifts

**Gift Streak**:
A run of the same gift sent repeatedly by one viewer, treated as a single gift with a count.
_Avoid_: Combo, repeat

**Gift Tier**:
The size class of a gift (Small, Medium or Large), based on its total coin value. It decides how big the cosmetic effect is.
_Avoid_: Gift level, rarity

**Gift Join**:
An optional mode, off by default, in which a viewer's gift counts as their Join Command. It never grants priority or any advantage.
_Avoid_: Paid entry, VIP join

**Supporter**:
A viewer who sends a gift. Being a Supporter is optional, purely cosmetic, and never affects the race.
_Avoid_: Donor, payer, VIP
