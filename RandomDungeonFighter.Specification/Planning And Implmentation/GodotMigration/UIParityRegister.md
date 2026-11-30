# UI parity register (initial; all planned)

Native Control/Container scenes, shared Theme/StyleBoxFlat, consistent spacing/status colours, ASCII text. Reuse POC BodyDamage layout, which is static and must bind real state. Every screen has live data/actions/error states, resizing, keyboard focus, and no gameplay input leaking through modal UI. Capture baseline interactions during source audit; no new UI screenshots required during implementation.

| Existing source or UI function | Destination stories |
|---|---|
| MainMenuScene; CharacterCreationAndSelection | S42 |
| SettingsScene; MultiplayerLobbyScene | S43 |
| DungeonGenerationScene; ArenaSetupScene | S44 |
| DungeonGameScene HUD, menus, GameOverScene | S45 |
| InventoryPopupPanel; InventoryTableComponent; equipment | S46 |
| Attributes, stamina, blood, lifeforce, essence, encumbrance, weapon condition | S47 |
| POC.Godot BodyDamage / anatomy and organ inspection | S48 |
| Dungeon browser, objectives, inspection, completion overlay | S49 |
| LimbInspectorPanel, debug window/logs, control testing scenes | S50 |
| CraftingHubScene; PartLibraryScene | S51 |
| ProcessingScene | S52 |
| ForgeScene | S53 |
| PartAuthoringScene | S54 |
| AssemblyCanvasScene; TemplateBrowserScreen | S55 |
| SaveGameScene and resume/error states | S56 (route S45) |
| StatusBar, FancyLabel, AtlasSelectBox, AtlasTextButton, FineSlider, ImagePanel | S41 reusable native replacements |

Normal UI remains 2D; physical previews use embedded interactive 3D viewports. Dev-only retirement requires documented approval. Audit all nested controls, popups, keyboard shortcuts and routes in S02/S08/S59.

## Native implementation checkpoint
| Story | Status | Evidence / remaining scope |
|---|---|---|
| S41 | Implementation complete pending validation | Shared theme and native control factories mounted; validate visual consistency, accessibility, resizing and focus in Godot. |
| S42 | Implementation complete pending validation | Native main menu routes and character CRUD, isolated canonical 3D draft/selected anatomy and equipment preview, persistent selection and staged profile/item writes; layout/focus and storage failure recovery pending validation. |
| S44 | In progress | Generation options and celestial start; presets, 3D preview and arena open. |
| S45 | In progress | Live basic HUD, pause/save/game-over routing; inventory/advanced status/completion integration open. |
| S56 | In progress | Physical save/resume route and additive metadata; legacy spatial migration and comprehensive save parity open. |

No native runtime/build/test verification performed. 

## Character inspection and settings checkpoint
| Story | Status | Evidence / remaining scope |
|---|---|---|
| S43 | In progress | Native audio/display settings with persistent preferences; lobby and actual sound integration open. |
| S46 | In progress | Actual inventory item/material inspection and hand equip/unequip; physical drop/pickup, armour/containers, body-part items and delete parity open. |
| S47 | In progress (reopened by mid-migration audit) | Basic meters retained; restore canonical overall and per-part weapon condition, crafting skill, speed and toughness. |
| S48 | Implementation complete pending validation | Native three-column external anatomy and organ tab, actual selection and wounds; recorded laterality retained, ambiguous legacy sides not guessed. |
| S51 | In progress | Crafting hub and back-navigation; library/nested screens remain open. |

Native visual checks, responsive sizing, accessibility and end-to-end interactions remain unexecuted. No claim of screenshot equivalence or completed crafting.

## Mid-migration review checkpoint
Mid-migration audit: S47 is IN PROGRESS. Baseline UpdateWeaponConditionHud uses canonical overall condition and per-part bars, UpdateCharacterAttributesHud includes crafting skill/speed/toughness; current weakest-part summary and partial attributes do not meet parity. S53 Forge baseline contains only responsive shell and Back; preserve actual route, do not invent fabrication. See MidMigrationAudit.md and enhanced issues #48/#54.

## Post-audit parity repair
S47 implementation complete pending validation: canonical overall weapon condition/label and all real per-part durability, craft/speed/toughness, essence meter, low/broken warnings, Core-owned carry calculation. S53 implementation complete pending validation: real Forge shell and return route, no fabrication feature. Commits d7e5a3c, 031ad3c, 5cf3694, f09918b. Native visual checks deferred; text/colour warnings replace legacy flashing.

## Native LAN lobby/settings checkpoint
S43 implementation complete pending validation: actual character/game/player lists, discovery, host/join/leave, configure/start, waiting/error and return routes; selected character retained across host configuration. Existing audio/display settings and truthful legacy inert difficulty/tooltips labels. Native remote player representation retains generic blue marker, using actual XYZ; no invented remote anatomy. Actual settings application, LAN workflow, layout, focus and playback (S40) remain validation work.

## Live diagnostics checkpoint (2026-11-30)

S50 progressed: native walk reference speed, stride and bob sliders/reset target the live Core frame in campaign and arena, not a preview-only state. Additional legacy diagnostic mappings (including layer/visibility and LOS displays) remain open. Native layout/focus and runtime verification deferred under D10. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/42a2b51d702e453e3f52dc5e4fd887ad183924c7...40375e7fac30879bd808604c21e677fe064656d8).

## HUD and render inspection checkpoint (2026-11-30)

S45: context-sensitive help/coordinates, +/X speed, R/G surface-entry cycling, wheel zoom and Enter/Escape game-over route; actual cause when available. Session reattachment preserves runtime speed/entry selection, not camera yet. S50: F1-F9 master/individual render modes, canonical actor/door/stack/LOS/combat inspection and voxel slice; D1 face contours, D2 slice, D5/D6/D8 floor/interior/exterior visibility, D7 bounded point clearance. Interior walls default visible; sprite/stencil-specific views adapted to 3D, not exact equivalents. Structure/cell detail, camera restoration, full baseline audit and runtime/native verification remain. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/e76b3a2647e87efacdc1450552805bc99bf736c5...3c0edf60265df00836f37456df58f68d8ddb6c3a).

## HUD and diagnostic completion checkpoint (2026-11-30)
S45 and S50 implementation complete pending validation. Canonical location HUD, actual entrance prompt, camera orientation/zoom and diagnostics visibility across campaign menus; input reset/transition guard. Existing nod action, isolated nod/kick playback and resident cell details including real partial durability complement prior F1-F9/D1-D8 and walk tuning. Runtime camera state is not a disk setting; old planar stencil/distance-field views intentionally adapted to 3D. Native layout/focus/performance/runtime checks remain. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/27ab82453e763924dd88e7b58bba78270fac57b7...6ddf97e36308beb3864b0093a58bcdff01b2cb82).


## Generation entry parity repair (2026-11-30)
Baseline two actions (Start Game and Explore Planet) now both appear in native generation. Direct game start is initial placement in an actual supported room of the same connected celestial world, not a separate planar game; both buttons disabled during generation, clear failure surfaced. Native sizing, focus, direct entry and LAN startup require validation. Legacy AABB topology distinction tracked under S12/S59. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/0c3c9439400fc14b67791aca5e609bdf6e2fb629...8c6b9239f3908aa3f88fdc2f8d9e0209e0d6b0b0).


## Terminal screen and floor blood parity repair (2026-11-30)
GameOverScreen is native UI only; application observes real terminal save progress and errors, retry enabled after failure, menu/keyboard return and normal window close gated until success. Earlier saved world is preserved but cannot revive dead/deleted profile. Blood/floor visibility controls now affect world-floor deposits as well as existing creature/corpse visuals. Native focus, retry, close, layout and blood visibility checks deferred. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/9c047687fbb6918c5b60983211a4f980ead4da05...d0d7da179bfe92e4849e8097df5002731fa7c8f2).


## Final native route and workshop audit
All 21 declared game-flow screens registered exactly once. ScreenRoutes.RequireCompleteRegistration guards future omissions; outgoing mount identity clears before transition. Restored baseline ProcessingScene F1–F9 diagnostic label and assembly Delete/R/T shortcuts via existing draft commands. Native key repeat replaces frame-rate rotation; processing background drawing was disabled in baseline. Native layout/keyboard focus/hold behavior requires validation; no gameplay rules added. See FinalParityMatrix.md. [Changes](https://github.com/kevvy555/RandomDungeonFighter/compare/1451efd079bf44d1e05c8bbe50faa6db085284fb...60a6dad3a3335d6b869b2b6428decdc3d00d7aad).
