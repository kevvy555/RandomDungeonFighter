# 24 - Multiplayer

Random Dungeon Fighter has a local network multiplayer prototype. It can announce a game on the
local network, accept connections from other copies of the game, show a shared lobby, and share
player positions between connected players. It is a prototype in the strict sense: the transport
and the lobby exist and work, but the path from lobby to a shared game session is not connected,
and no gameplay other than position is shared. This document describes exactly what is present,
exactly what is not, and where the flow breaks.

## 1. Scope of the prototype

| Capability | Status |
|---|---|
| Hosting a game on the local network | Present |
| Announcing a hosted game by network broadcast | Present |
| Listening for other people's announcements | Implemented but never switched on |
| Joining a game by direct connection | Present |
| Shared lobby with a live player list | Present |
| Starting a shared game from the lobby | Broken, see section 8 |
| Sharing player positions during play | Present |
| Sharing anything else during play | Not present |
| Internet or relay play | Not present, local network only |
| Dedicated server | Not present, the host is a player |

## 2. Network layout

| Property | Value |
|---|---|
| Announcement channel | UDP broadcast |
| Announcement port | 54545 |
| Announcement interval | Once per second |
| Announcement target | The local network broadcast address |
| Game channel | TCP |
| Default game port | 54546 |
| Message format | One JSON object per line, newline terminated, UTF-8 |
| Topology | Star. Every client connects to the host; clients never talk to each other |
| Address discovery | The joining client uses the source address of the announcement packet |

An announcement contains five fields: the game identifier, the host name, the current player
count, the maximum player count, and the game port. A received announcement is stored with the
time it arrived and the sender's address.

## 3. Player limits and identity

| Property | Value |
|---|---|
| Default maximum players | 4 |
| Maximum players when hosting from the lobby | 4 (the lobby always requests 4) |
| Minimum players | 1, the host counts as a player |
| Host slot | The host occupies one of the four slots |
| Local player identity | A fresh random identifier generated when the game starts |
| Local player name | Defaults to "Player", replaced by the selected character's name on hosting or joining |
| Game identifier | A fresh random identifier generated each time a game is hosted |

The player count in the announcement is the live count, so a full game still announces itself and
still appears in other players' game lists, shown as 4/4.

## 4. Hosting

Hosting is started from the lobby with the **Host Game** button. In order:

1. Any existing networking is torn down.
2. A new game identifier is generated and the maximum player count is set to 4.
3. The host's own name is set to the selected character's name.
4. The host adds itself to the player list at position 0, 0.
5. A TCP listener is opened on port 54546 for any local address.
6. A broadcast socket is opened.
7. Two background loops start: one accepting incoming connections, one broadcasting an
   announcement every second.

The host remains in the lobby. The lobby action buttons swap from **Host Game** and **Join Game**
to a single **Leave Game** button.

The host also passes a session configuration into the hosting call, but the lobby passes nothing
at all and the value is never read, so the hosted game has no agreed world settings.

## 5. Discovery

The listening half of discovery is fully implemented: a socket bound to port 54545 that parses
incoming announcements, records the sender address, and keeps a table of games keyed by game
identifier. Entries older than **5 seconds** are dropped, so a host that stops broadcasting
disappears from the list within five seconds.

The lobby refreshes the available games list every **2 seconds**, and that refresh also runs the
5 second expiry sweep.

**Discovery listening is never started.** Nothing in the game ever opens the listening socket, so
the discovered games table is always empty, the Available Games panel always reads "No games
available", and the Join Game button can never find anything to join. Hosts do broadcast
correctly; nobody is listening.

## 6. Joining

Joining is triggered by the **Join Game** button, which acts on the currently selected entry in
the Available Games list. In order:

1. If already hosting or already connected, the request is ignored.
2. Any existing networking is torn down.
3. The local player name is set to the selected character's name.
4. A TCP connection is opened to the host address and port from the announcement.
5. A join request carrying the local player identifier and name is sent.
6. A background read loop starts.

The host handles the join request as follows:

| Condition | Host behaviour |
|---|---|
| Player list is already at the maximum | The request is silently dropped; no reply is sent |
| Otherwise | The player is added, given a starting position of 0, 0, and the connection is remembered |

On acceptance the host sends the new client an acceptance message containing the game identifier,
the complete player list and the maximum player count, and then broadcasts a lobby update
containing the same player list to every connected client.

## 7. The lobby

The lobby is a single screen with a title, a status line, a help line reading "Select a character,
then host or join a game", and two panels side by side.

| Panel | Minimum width | Contents |
|---|---|---|
| Select Character | 400 | Every saved character, shown as name, race and class. The selected row is yellow, all others white |
| Available Games and Players | 500 | Available Games list (minimum height 150), the action buttons, then the Players list (minimum height 100) |

| Element | Empty state text |
|---|---|
| Character list, still loading | "Loading..." |
| Character list, none exist | "No characters found - create one first" |
| Available Games | "No games available" |
| Players | "No players connected" |

Available game rows are formatted as the host name followed by the current and maximum player
counts, for example "MyHero (2/4)".

| Status line value | When |
|---|---|
| "Loading characters..." | On entry, until the character list resolves |
| "Ready" | Characters loaded and at least one exists |
| "No characters found - create one in Character Selection" | Characters loaded but the list is empty |
| "Error loading characters: {reason}" | The character list failed to load |

Buttons:

| Button | Shown when | Size | Action |
|---|---|---|---|
| Host Game | Not connected | 140 x 45 | Start hosting with a 4 player maximum |
| Join Game | Not connected | 140 x 45 | Connect to the selected available game |
| Leave Game | Connected or hosting | 140 x 45 | Announce departure and tear down networking |
| Back | Always | 200 x 60 | Return to the main menu |
| Configure & Start | Always | 300 x 60 | Open dungeon generation with the selected character |

The lobby refreshes the game list, the player list, the status line and the action buttons every
**2 seconds**. The character list is only built once on entry and when a row is clicked.

## 8. Starting a game - the broken path

**Configure & Start does not start a multiplayer game.** It opens the single player dungeon
generation screen for the selected character and nothing else. The message that tells connected
clients to begin is never sent.

The symptom a tester sees:

1. Player A hosts. The lobby shows Player A in the Players list and switches to Leave Game.
2. Player B joins (only possible by working around the discovery gap described in section 5).
   Both lobbies now show both players.
3. Player A presses Configure & Start.
4. Player A alone moves to dungeon generation and then into a normal single player dungeon.
5. Player B is left sitting in the lobby with no indication that anything happened. Player B's
   player list still shows both players, because the host never left.
6. Player A's game is now broadcasting position updates that Player B receives and stores, but
   Player B is not in a game and never draws them.
7. Player A's world is generated from Player A's dungeon generation choices. Player B never
   receives them, so even if Player B were to start a game the two worlds would be different.

The machinery for the correct behaviour exists. There is a start message that carries the game
identifier and the full session configuration, a broadcast of that message to every client, and a
game-started notification raised on both the host and each client. None of it is ever triggered:
the start call is never made from the lobby, and nothing anywhere subscribes to the game-started
notification. Both halves of the handshake are dead.

There is a second, smaller failure on the same path. The host is still listening and still
broadcasting after moving to dungeon generation, and the lobby does not tear networking down on
Back either, so the host continues to advertise a joinable game it has already left.

## 9. What is synchronised during play

Exactly one thing is shared: **player position**.

| Field | Sent |
|---|---|
| Player identifier | Yes |
| X within the current segment | Yes |
| Y within the current segment | Yes |
| Segment X, Segment Y, Segment Z | Yes, defaulting to 0 |

| Property | Value |
|---|---|
| Send trigger | Every movement update, which is every frame |
| Effective rate | Frame rate, typically 60 messages per second per player |
| Throttling | None |
| Interpolation or smoothing | None |
| Prediction or reconciliation | None |
| Acknowledgement or reliability layer | None beyond TCP ordering |
| Compression or binary packing | None; each update is a full JSON object |

Routing:

| Sender | Path |
|---|---|
| Host | Broadcast directly to every connected client |
| Client | Sent to the host, which stores it and re-broadcasts it to every other client, excluding the original sender |

Rendering of other players:

| Property | Value |
|---|---|
| Drawn as | The player sprite, tinted light blue |
| Fallback when no sprite is loaded | A solid cornflower blue square |
| Size | The same body size as the local player, derived from tile size and creature sprite scale |
| Position used | The segment-local X and Y only |
| Facing, animation, held weapon, armour | Not drawn |
| Own player filtered out | Yes, by identifier |

Because only the segment-local X and Y are used when drawing, and the segment address in the
message is ignored, a remote player standing in a different segment is drawn as though they were
in the local segment, at the wrong place, with no indication that they are elsewhere.

## 10. What is not synchronised

Everything except position. Each machine simulates its own copy of the world independently.

| System | Shared |
|---|---|
| World generation and dungeon layout | No |
| Monsters: spawning, health, AI, death | No |
| Combat: swings, hits, damage, wounds, severance | No |
| Player health, blood, stamina, wounds | No |
| Player facing and animation state | No |
| Inventory, equipment, weapon condition | No |
| Items dropped, picked up or crafted | No |
| Digging and terrain modification | No |
| Doors opened, closed, locked or destroyed | No |
| Corpses, blood, severed limbs | No |
| Game clock and time of day | No |
| Chat or voice | No |
| Save state | No |

The practical consequence: two connected players see each other as blue markers moving around
their own private dungeons. Nothing one player does is visible to the other.

## 11. Leaving and disconnection

| Event | Behaviour |
|---|---|
| Client presses Leave Game | Sends a departure message, then tears down its own networking |
| Host receives a departure message | Removes the player from the player list, the position table and the connection table, then broadcasts an updated player list to everyone remaining |
| Host presses Leave Game | Broadcasts a departure message to every client, then tears down its own networking |
| Client receives any departure message | Immediately tears down its own networking, regardless of who left |
| Client connection drops or errors | The client tears down its own networking |
| A client's connection drops on the host side | The host closes that socket only |

Tearing down networking cancels the background loops, closes the listening socket, the broadcast
socket, the server connection and every client connection, and clears the player list, the
position table and the connection table.

Two disconnection defects follow from the table above:

- **A dropped client leaves a ghost.** When the host's read loop for a client fails, it closes the
  socket but does not remove that player from the player list, the position table or the
  connection table. The player stays in everyone's Players list forever, the announced player
  count stays inflated, and the slot is never freed. With a 4 player maximum, four crashed clients
  permanently fill the game.
- **A departure message is not attributed.** A client that receives a departure message tears down
  its own connection without checking who left. Since the host is the only party that broadcasts
  departure messages this currently only fires on host shutdown, which is arguably correct, but it
  means the message carries a player identifier that is never read.

## 12. Current limitations, honestly stated

| Limitation | Effect |
|---|---|
| Discovery listening is never started | The Available Games list is permanently empty; joining is impossible through the user interface |
| Configure & Start never starts a multiplayer game | The host drops into single player; clients are stranded in the lobby |
| Nothing subscribes to the game-started notification | Even if the start message were sent, no client would act on it |
| The session configuration passed when hosting is discarded | Hosts and clients could not agree on a world even if the handshake worked |
| Only position is shared | There is no shared gameplay at all |
| No world seed exchange | Every participant generates a different dungeon |
| Position updates are sent every frame with no throttle | Roughly 60 JSON messages per second per player; this will not scale |
| Segment address is transmitted but ignored when drawing | Remote players in other segments are drawn in the wrong place |
| A full game silently ignores join requests | The joining client waits forever with no error and no timeout |
| Fixed port with no fallback | If port 54546 is already in use, hosting fails |
| Dropped clients are never cleaned up | Ghost players accumulate and consume slots |
| No reconnection | A dropped client must be restarted |
| No host migration | If the host leaves, the game ends for everyone |
| No authentication or validation | Any machine on the network can join and send any position |
| No chat, no ping display, no player readiness | The lobby is presentation only |
| Leaving the lobby does not stop hosting | The host keeps advertising a game it is no longer in |

## Gaps and inconsistencies

### Declared but never executed

| Item | Status |
|---|---|
| Discovery listening | Fully implemented, never started from anywhere in the game |
| The start-game broadcast | Fully implemented, never called from anywhere in the game |
| The game-started notification raised on host and client | Raised in code, but nothing subscribes to it, so it does nothing on either side |
| The session configuration parameter on hosting | Accepted and then never read |
| The player identifier inside a departure message | Sent, but the receiving client ignores it and disconnects unconditionally |
| The two-argument position update (plain X and Y with no segment) | Only used as a fallback when the world has no spatial context, which does not occur during normal play |
| The segment address on a position update | Transmitted, but the renderer uses only the local X and Y |

### Configuration inconsistencies

- The maximum player count exists as a parameter with a default of 4, but the lobby always passes
  4 explicitly, so the parameter can never be anything else through the user interface.
- The game port exists as a parameter with a default of 54546, but nothing ever passes a different
  value, so two hosts cannot run on the same machine and a port conflict has no workaround.
- The announcement interval (1 second) and the entry expiry (5 seconds) allow up to four missed
  announcements before a host is dropped, but the lobby only refreshes every 2 seconds, so a host
  can linger in the list for up to 7 seconds after it stops broadcasting.

### Structural issues

- The join action is fired without waiting for it to finish and without reporting failure, so a
  failed connection produces no message in the lobby. The status line continues to read "Ready".
- Joining a full game produces no rejection message, so the client sits connected but never
  accepted, with no timeout.
- Hosting does not check whether the port is free before opening the listener.
- The lobby tears nothing down when leaving by Back or by Configure & Start, so networking outlives
  the screen that created it.
- Remote players are drawn without any depth, dungeon or segment filtering, so a remote player is
  drawn regardless of which level or dungeon they are actually in.
