# Game Over

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Displayed when the player's character dies. Shows a "YOU DIED" heading and a "Return to Menu" button. Accepts keyboard shortcuts for dismissal.

## Core Concepts
- **Dark Red Theme:** `ClearColor = new Color(20, 0, 0)`. Heading uses `Color.DarkRed` with shadow `new Color(80, 0, 0)`.
- **FancyLabel:** The "YOU DIED" heading uses `FancyLabel` with a shadow offset. The sub-message uses smaller shadow.
- **Keyboard Shortcuts:** Both `Enter` and `Escape` trigger `_returnToMenu` in addition to the button click.
- **Single Action:** Only one callback — `Action returnToMenu` — navigates back to main menu.

## Behaviour
1. `Initialize()` sets `ClearColor = new Color(20, 0, 0)`, adds `DefaultRenderer`, calls `InitializeMenuScene(ClearColor)`.
2. Creates a full-screen centered `Table`.
3. If `Fonts.Count > 4`: adds "YOU DIED" `FancyLabel` (DarkRed, shadow Color(80,0,0), offset (3,3)), padded 40px below.
4. If `Fonts.Count > 1`: adds "Your journey has ended..." `FancyLabel` (Gray, shadow Color(40,40,40), offset (2,2)), padded 60px below.
5. Adds "Return to Menu" `AtlasTextButton` with min 300×60 size.
6. `Update()` checks for `Keys.Enter` or `Keys.Escape` presses each frame and calls `_returnToMenu()`.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_returnToMenu` | `Action` | Navigation callback to main menu |
| `ClearColor` | `Color` | `new Color(20, 0, 0)` — dark red background |

## Rules & Constraints
- R1: "YOU DIED" heading only renders if `Fonts.Count > 4`; scene still works without it (graceful degradation).
- R2: Sub-message only renders if `Fonts.Count > 1`.
- R3: Both keyboard (Enter/Escape) and button click trigger return to menu.
- R4: No death summary data (score, kill count, level reached) is currently shown — scene is minimal.

## Open Questions
- OQ1: `Fonts` is indexed by position (index 4, index 1) — the font loading order/source is not documented here. If font loading changes, the wrong fonts could be used.
- OQ2: No death statistics are displayed (time survived, monsters killed, depth reached). Is this intentional for v1?

## Cross-References
- [Character](../../Actor/Character/Character.md) — character death (`IsDead`) triggers navigation to this scene
- [MainMenu](../MainMenu/MainMenu.md) — return destination
- [GameFlow overview](../README.md) — navigation map
