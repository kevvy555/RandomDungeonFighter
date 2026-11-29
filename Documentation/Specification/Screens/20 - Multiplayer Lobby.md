# 20 - Multiplayer Lobby

The Multiplayer Lobby is where a player picks a character, then either hosts a game on the
local network or joins one that has been found on it, and sees who else is in the session
before the dungeon is configured and started. It is reached from the "New Multiplayer Game"
entry on the main menu and is the only multiplayer facing screen in the game.

## 1. Entry and exit

| Direction | Trigger | Goes to |
|---|---|---|
| In | "New Multiplayer Game" on the main menu | Multiplayer Lobby |
| Out | "Back" button | Main menu. Any hosted or joined session is left running |
| Out | "Configure & Start" button | The Universe and Dungeon Generation screen for the selected character |

There is no other exit and no keyboard shortcut. "Leave Game" does not leave the screen; it
only ends the network session.

## 2. Layout

The title "MULTIPLAYER LOBBY" is centred at the top in the largest font. Directly under it
is a light grey status line, and under that a grey instruction line reading "Select a
character, then host or join a game".

Below the header the screen is split into two side by side panels, both bordered and both
full height. The left panel is at least 400 pixels wide and holds the character list. The
right panel is at least 500 pixels wide and holds the games, the network buttons and the
player list.

The left panel is headed "Select Character" in gold, with a scrolling list of characters
under it filling the rest of the panel.

The right panel runs top to bottom: the gold heading "Available Games", a scrolling list of
discovered games at least 150 pixels tall, then a left aligned row of network buttons, then
the gold heading "Players", then a scrolling list of connected players at least 100 pixels
tall.

A button bar runs across the bottom of the screen with "Back" on the far left and
"Configure & Start" on the far right.

## 3. Elements

| Element | Type | Content / source | Behaviour |
|---|---|---|---|
| "MULTIPLAYER LOBBY" | Title text | Fixed | Static |
| Status line | Text, light grey | Character loading state | Reads "Loading characters..." while the roster is being read, then "Ready" when at least one character was found, or "No characters found - create one in Character Selection" when the roster is empty, or "Error loading characters: <reason>" on failure. Refreshed every two seconds |
| Instruction line | Text, grey | Fixed | Reads "Select a character, then host or join a game" |
| "Select Character" | Panel heading | Fixed | Static |
| Character list | Scrolling list of clickable rows | The saved character roster | Each row reads "> <name> (<race> <class>)". The selected row is drawn in yellow, the others in white. Clicking a row selects that character |
| "Available Games" | Panel heading | Fixed | Static |
| Games list | Scrolling list of clickable rows | Games discovered on the local network | Each row reads "> <host name> (<players>/<maximum>)". The selected row is drawn in yellow. Clicking a row selects that game as the join target. Refreshed every two seconds, and entries that have not broadcast for five seconds are dropped |
| "Host Game" | Button | Fixed | Only shown when not connected. Starts hosting with a maximum of 4 players, using the selected character's name as the host name, and begins broadcasting the game on the network |
| "Join Game" | Button | Fixed | Only shown when not connected. Connects to the selected game in the list using the selected character's name |
| "Leave Game" | Button | Fixed | Only shown while hosting or connected. Tells the other side the player is leaving and shuts the connection down. The button row then reverts to "Host Game" and "Join Game" |
| "Players" | Panel heading | Fixed | Static |
| Player list | Scrolling list of text rows | Players currently in the session | One row per player showing a bullet and the player name. Refreshed every two seconds |
| "Back" | Button | Fixed | Returns to the main menu |
| "Configure & Start" | Button | Fixed | Opens the Universe and Dungeon Generation screen for the selected character |

There is no ready toggle, no host only start control, no lobby chat, no game name field, no
maximum player control, no password field and no manual address entry.

## 4. User actions

| Action | Input | Result |
|---|---|---|
| Select a character | Click a row in the character list | That row turns yellow and its character becomes the one used for hosting, joining and starting |
| Select a game | Click a row in the games list | That row turns yellow and becomes the join target |
| Host | Click "Host Game" | The player becomes a host for up to 4 players, appears in the player list, and the game is broadcast on the local network. The button row changes to a single "Leave Game" |
| Join | Click "Join Game" | The player connects to the selected game. The button row changes to a single "Leave Game" |
| Leave the session | Click "Leave Game" | The session ends, the player list empties and the button row reverts to "Host Game" and "Join Game". The screen stays open |
| Start | Click "Configure & Start" | The Universe and Dungeon Generation screen opens for the selected character |
| Leave the screen | Click "Back" | The main menu opens |

## 5. Dynamic content and states

The character roster is read from storage in the background as soon as the screen opens. The
character list shows "Loading..." until it arrives.

Every two seconds the screen refreshes the discovered games list, the player list, the status
line and the network button row. Nothing else refreshes on a timer, so the character list only
redraws when the player clicks it.

The network button row has exactly two states. Not connected shows "Host Game" and "Join
Game" side by side. Hosting or connected shows a single "Leave Game".

Discovered games carry the host name and the current and maximum player counts, and expire
five seconds after the last broadcast is heard, so a host that shuts down disappears from
other players' lists within about seven seconds.

## 6. Validation, errors and empty states

Nothing on this screen is blocked or validated. Every button can be pressed at any time,
including with no character selected and no game selected.

Empty and error states:

- Character list, while loading: a single grey line reading "Loading...".
- Character list, roster empty: a single grey line reading "No characters found - create one
  first". The line uses a non ASCII dash character.
- Character list, roster failed to load: the list stays on "Loading..." and the reason
  appears in the status line as "Error loading characters: <reason>".
- Games list, nothing found: a single grey line reading "No games available".
- Player list, nobody connected: a single grey line reading "No players connected".

Pressing "Join Game" with nothing in the games list does nothing at all and shows no message.
Pressing "Host Game" or "Configure & Start" with no character selected proceeds anyway, using
the fallback host name "Player" and an empty character reference.

## 7. Gaps and inconsistencies

- The host start path is broken. Pressing "Configure & Start" as the host only moves the host
  to the Universe and Dungeon Generation screen and then into the dungeon on their own. No
  start message is ever sent to the players who joined, so from their side nothing happens:
  they sit in the lobby with the host still listed in the player list, waiting for a game
  that will never begin. There is no separate host only start control and no indication to
  the joined players that the host has left.
- The joining side is equally incomplete. Even if a start message were sent, nothing on the
  client acts on it, so a received start would still not move a joined player into a game.
- The games list can never populate. Network discovery listening is never switched on
  anywhere in the game, so although a host does broadcast its game, no other client is
  listening for those broadcasts. In practice "Available Games" always reads "No games
  available" and "Join Game" can never do anything.
- "Join Game" fires and forgets: the connection attempt is started but the screen refreshes
  the player list and buttons immediately, before the connection has completed, and a failed
  connection is never reported to the player.
- There is no ready state. The screen requested by the lobby flow has no per player ready
  toggle and no indication of who has finished picking a character.
- "Configure & Start" is available to every player, not just the host, and is available with
  no character selected, in which case dungeon generation is entered with an empty character
  reference.
- "Leave Game" does not return to the main menu or clear the selected game, so its label is
  ambiguous next to "Back".
- The lobby offers no control over the maximum player count; hosting is always fixed at 4.
- Selecting a different character after hosting has started does not change the host name
  that was broadcast.
- The character list only redraws when clicked, so a roster that finishes loading after the
  screen opens can leave the list showing "Loading..." until the player clicks it, even
  though the status line already reads "Ready".
- The empty roster message uses a non ASCII dash and the player list uses a non ASCII bullet
  character, both of which fall outside the project's ASCII only rule for interface text.
