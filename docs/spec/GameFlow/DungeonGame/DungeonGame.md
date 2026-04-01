# Dungeon Game

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview
Main gameplay scene. Handles real-time exploration, combat, mining, item interaction, HUD rendering, multiplayer state, and all live game mechanics. The largest and most complex scene in the engine.

## Core Concepts
- **DungeonRenderer:** Custom Nez `Renderer` subclass that delegates all drawing to `DungeonGameScene.RenderDungeon(SpriteBatch)`. Renders at layer 0.
- **FloatingText:** Struct for floating combat/event text that drifts left or right and fades over 1 second.
- **DroppedPart:** Parts broken off weapons that land on the floor at a world tile position; right-click to pick up.
- **Tile Rendering:** Variable tile size (default 72px, range 1.2–200px), zoom via scroll wheel (`ZoomStep = 4f`). Optional tile variants (6 textures). `DungeonTileTextureManager` for themed textures.
- **Camera:** Smooth camera follow (`CameraSmoothing = 8f`), debug camera offset (free-pan with U/H/J/K), Z-layer navigation with T/G, reset with R.
- **HUD:** Stamina bar, Lifeforce bar, Encumbrance bar, Essence bar, Weapon Overall bar, Weapon Name label, Weapon Part bars (per-part health). All at `HudRenderLayer = 999`. Toggled via F12 for debug panel.
- **Weapon Swing Animation:** 0.25s duration, 90° arc. Render target caches equipped weapon texture.
- **Mining/Dig:** Cooldown-based digging (`currentDigInterval` driven by weapon stats, `0.15f` default). "No weapon" message throttled.
- **Monster System:** `MonsterService` + `MonsterRenderer`. Monsters spawned per depth level (`_monstersSpawnedForLevel`, `_lastSpawnedDepthLevel`).
- **Multiplayer:** `MultiplayerManager` injected; remote player states rendered.
- **Debug Window:** Toggled with `F12`. Shows tile coords, contour toggles, distance field, floor/wall visibility, debug layer, cell debug info, log window (50 entries).
- **Save/Crafting Access:** Optional `_onOpenCrafting` and `_onOpenSaveGame` callbacks; `SaveGameScene` opened via Esc key.

## Behaviour
1. On start, loads textures: floor, wall, broken rock stages (4), door, door-open, player, grass, snow, stairs, tile variants (6), `ForgeAtlas`.
2. Initializes HUD stage, resource bars, weapon display panel, character attributes labels.
3. Per-frame update: processes input (WASD movement, scroll zoom, mouse tile hover), runs combat swing timer, updates floating texts (drift + fade), updates monster service, updates multiplayer state, renders dungeon.
4. Esc key: opens `SaveGameScene` if `_onOpenSaveGame` is set.
5. F12: toggles debug window.
6. Right-click on dropped weapon: attempts pickup.
7. Depth level change: re-spawns monsters for new level if depth changed.
8. Surface/space mode: `_wasSurfaceOrSpace` flag tracks transitions between underground and surface/space segments.

## Data Model
| Field | Type | Notes |
|---|---|---|
| `_backToDungeonGen` | `Action` | Returns to dungeon generation |
| `_onOpenCrafting` | `Action?` | Opens crafting hub |
| `_onOpenSaveGame` | `Action?` | Opens save/pause scene |
| `_multiplayer` | `MultiplayerManager` | Injected networking manager |
| `_characterService` | `CharacterService` | Character state and item storage |
| `_sessionController` | `GameSessionController` | Session state (spatial, time, config) |
| `_world` | `SegmentWorld` | Spatial world representation |
| `_monsterService` | `MonsterService?` | Monster lifecycle management |
| `_tileSize` | `float` | 72f default; range [1.2, 200] |
| `_floatingTexts` | `List<FloatingText>` | Active floating text animations |
| `_droppedParts` | `List<DroppedPart>` | Broken weapon parts on dungeon floor |
| `_staminaBar`, `_lifeforceBar` etc. | `StatusBar?` | HUD resource bars |
| `_swingActive`, `_swingTimer` | `bool`, `float` | Weapon swing animation state |
| `_debugZOffset` | `int` | Debug Z layer inspection |
| `_debugCameraOffsetTiles` | `Vector2` | Free-pan debug camera offset |

## Rules & Constraints
- R1: Tile size clamped to [MinTileSize=1.2, MaxTileSize=200] on zoom.
- R2: Swing duration is 0.25s, arc is 90°. Only one swing active at a time.
- R3: Monster spawning is idempotent per depth level — `_lastSpawnedDepthLevel` guards re-spawning.
- R4: Dig cooldown uses weapon-derived `_currentDigInterval`; falls back to 0.15f if no weapon.
- R5: Debug camera is separate from gameplay camera and does not affect world simulation.
- R6: "No weapon" floating message is throttled via `_noWeaponMessageCooldown`.
- R7: Weapon display render target is cached by weapon `EntityId` and part count; only re-rendered on change.

## Open Questions
- OQ1: `_onOpenCrafting` is injected but the code path that calls it is not shown in the reviewed lines — unclear what triggers crafting access from within the dungeon.
- OQ2: `_showDebugInfo`, `_showDebugWarnings`, `_showDebugErrors` checkboxes exist but their filtering integration with the debug log was not fully reviewed.
- OQ3: Multiple renderer types (default + custom DungeonRenderer) — rendering order and layering with the HUD stage requires further review.

## Cross-References
- [Core Combat](../../Actor/Combat/CoreCombat/CoreCombat.md) — combat mechanics and damage
- [Agent AI](../../Actor/Agent/AgentAI/AgentAI.md) — monster behaviour
- [Mining](../../Location/Mining/Mining.md) — dig mechanics
- [WeaponMechanics](../../Actor/Combat/WeaponMechanics/WeaponMechanics.md) — swing animation, dig interval
- [SaveGame](../SaveGame/SaveGame.md) — pause/save access via Esc
- [CraftingHub](../CraftingHub/CraftingHub.md) — optional crafting access from dungeon
- [MultiplayerLobby](../MultiplayerLobby/MultiplayerLobby.md) — multiplayer state sync
- [GameFlow overview](../README.md) — navigation map
