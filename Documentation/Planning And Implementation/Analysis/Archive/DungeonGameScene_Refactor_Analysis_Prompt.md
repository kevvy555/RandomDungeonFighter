# DungeonGameScene Refactor Analysis Prompt

## Purpose

Analyse and produce an implementation plan for refactoring:

`RandomDungeonFighter.GraphicsEngine\Scenes\DungeonGameScene.cs`

This is the main gameplay scene for the dungeon crawler. It has grown large because it coordinates the core gameplay loop, rendering, HUD, combat presentation, monster updates, input, blood/effects, debug tooling, inventory, dungeon objectives, and scene/session state.

The goal is **not** to make the scene unrealistically tiny. The goal is to make it cleaner, easier to navigate, and harder for unrelated functionality to keep accumulating inside one file.

The current main file is approximately **5,037 lines**. There is already a separate partial file:

`RandomDungeonFighter.GraphicsEngine\Scenes\DungeonGameScene.Arena.cs`

That arena partial is around **500 lines**, but most gameplay responsibilities still remain in the main file.

---

## Refactor Goal

Produce an implementation plan that splits `DungeonGameScene.cs` into more logical sections and then, where sensible, extracts true controller/coordinator classes.

The first implementation phase should be low risk and preserve behaviour.

Preferred strategy:

1. **Phase 1:** split the existing class into partial files by responsibility.
2. **Phase 2:** extract real classes/controllers from the partials once the code is easier to navigate.
3. **Phase 3:** reduce scene-owned state by grouping runtime state into explicit context/runtime objects.

The scene should remain the high-level gameplay coordinator, but should not directly own every implementation detail.

---

# Current Method Map

## Support Types in the Same File

| Lines | Method | What it does |
|---:|---|---|
| 64-67 | `DungeonRenderer(...)` | Stores a reference to `DungeonGameScene` so Nez can delegate rendering back to the scene. |
| 69-73 | `DungeonRenderer.OnAddedToScene` | Creates the internal `SpriteBatch` used by the custom renderer. |
| 75-82 | `DungeonRenderer.Render` | Clears the screen and calls `DungeonGameScene.RenderDungeon`. |
| 84-88 | `DungeonRenderer.Unload` | Disposes the renderer-owned `SpriteBatch`. |
| 4650-4668 | `PlayerContext(...)` | Stores resolved player/world/dungeon context for shared arena/dungeon combat logic. |
| 4674-4680 | `PlayerContext.WorldToScreen` | Converts absolute world coordinates into screen coordinates using segment offset and camera. |

---

## Scene Lifecycle, Bootstrap, and Teardown

| Lines | Method | What it does |
|---:|---|---|
| 383-549 | `DungeonGameScene(...)` | Large constructor. Wires character services, material/mining services, combat pipeline, monster service, session controller, drop service, scenario events, world state, and spatial subscriptions. |
| 555-563 | `SyncPlayerCollisionFromCharacter` | Sets player collision bounds from current character torso/body parts, with radius fallback. |
| 565-575 | `Initialize` | Sets clear colour, adds renderers, and creates the bleed-particle screen camera. |
| 577-628 | `OnStart` | Initializes menu scene, sound service, UI atlas, fonts, and HUD. |
| 4101-4107 | `Unload` | Unsubscribes spatial events and monster/combat event handlers. |

---

## Main Frame Update and Input Routing

| Lines | Method | What it does |
|---:|---|---|
| 630-918 | `Update` | Main gameplay update loop. Handles arena freeze/end checks, input update, debug panel toggle, popup blocking, hover tiles, mining/doors, pickup, movement, animation, camera continuity, render toggles, stamina, monsters, death timers, corpse decay, scrap cleanup, HUD refresh, limb inspector, blood drain, floating text, and melee debug overlay. |
| 1178-1220 | `ProcessKeyboardToggles` | Handles render/debug/component visibility toggles and limb-inspector visibility hotkeys. |
| 1227-1258 | `ProcessLimbInspectorKeys` | Handles debug limb inspection controls: pitch, rotation, roll, reset selected, reset all. |
| 1260-1289 | `ProcessInventoryAndMenuKeys` | Toggles inventory/combat panel and routes crafting/save menu transitions while persisting session state. |
| 1291-1295 | `ProcessCameraAndZoom` | Applies mouse-wheel zoom unless popup or combat panel blocks it. |
| 1324-1402 | `ProcessMovementInput` | Handles Z/altitude/space movement, surface entry cycling, underground stair transitions, and debug camera/Z-slice controls. |
| 3968-3986 | `UpdateHoverTile` | Converts mouse screen position into hovered tile coordinates unless over HUD. |
| 3938-3948 | `TryCyclePlayerSwingType` | Uses mouse wheel to cycle selected melee swing type when allowed. |
| 3951-3957 | `CycleAttackIdForward` | Returns next attack type in forward order. |
| 3960-3966 | `CycleAttackIdBackward` | Returns previous attack type in reverse order. |

---

## Sound, Stamina, Animation, and Player Motion

| Lines | Method | What it does |
|---:|---|---|
| 1297-1322 | `ProcessSoundUpdate` | Updates sound service, listener position, and movement-based footstep sounds. |
| 1404-1412 | `ProcessStaminaRegen` | Regenerates stamina and lifeforce when not in dig cooldown. |
| 1020-1023 | `LerpPosture` | Interpolates between two posture modifiers for attack animation phases. |
| 1025-1026 | `BuildPlayerMeleeDebugRequest` | Debug wrapper returning the normal player melee combat request. |
| 1028-1041 | `ApplyPlayerWorldPositionFromAbsolute` | Converts absolute attack-runner position back into local world/player coordinates. |
| 1052-1088 | `ProcessPlayerAttackMotion` | Ticks active player melee animation runner, updates player pose, resolves impact frames, and ends completed swings. |
| 4966-4988 | `RecalculatePlayerGrip` | Reassesses equipped weapon grip and updates the player limb renderer. |
| 4994-5013 | `HandlePlayerAnimationEvent` | Plays player swing, impact, swing-end, and footstep sounds from animation events. |
| 5020-5036 | `HandleMonsterAnimationEvent` | Plays monster swing/footstep sounds from monster animation events. |

---

## Rendering and Camera / Render Path Coordination

| Lines | Method | What it does |
|---:|---|---|
| 1414-1553 | `RenderDungeon` | Main render coordinator. Ensures content, resolves debug map, updates camera, ticks draw-time particle effects, chooses space/debug/layer/contour/basic render path, and draws completion overlay. |
| 1555-1748 | `DrawContourMaskPath` | Uses stencil operations to draw contour-masked interior/exterior dungeon visuals, player, monsters, dropped limbs, debug overlays, and floating text. |
| 1750-1976 | `DrawBasicTilePath` | Draws normal tile rendering path for surface, underground, cross-section, player, monsters, pickups, blood, debug overlays, and floating text. |
| 3988-3991 | `GetPlayerLayer` | Gets current visual/debug layer based on player Z slice. |
| 3993-4035 | `DrawLayerDebugView` | Draws a specific debug layer with tile colours, player marker, and layer-specific info. |
| 3872-3880 | `DrawSeveredLimbs` | Draws active severed-limb projectile visuals. |
| 3882-3907 | `DrawCompletionOverlay` | Draws dungeon objective completion overlay with fading timer. |
| 3909-3936 | `DrawSwingModeOverlay` | Draws current selected melee swing mode text overlay. |
| 3867 | `DrawFloatingTexts` | Draws floating combat/status text. |

---

## HUD Construction and Debug UI Construction

| Lines | Method | What it does |
|---:|---|---|
| 1978-2366 | `SetupHud` | Very large HUD builder. Creates walk tuning panel, dungeon info panel, objective panel, leave-dungeon popup, dungeon browser, status panel, debug status panel, back button, debug window, limb inspector, inventory popup, and compact combat condition panel. |
| 2368-2465 | `SetupDebugWindow` | Builds the toggleable debug window with graphics/debug controls and diagnostic checkboxes. |
| 2467-2476 | `AddStatusRow` | Adds a basic label/value row to a table. |
| 2478-2483 | `AddStatusHeader` | Adds a section header to a status table. |
| 2485-2489 | `AddStatusInfo` | Adds static info/help text to a status table. |
| 2494-2498 | `CreateFancyLabel` | Creates a `FancyLabel` with default font/style settings. |
| 2503-2511 | `AddFancyStatusRow` | Adds a styled label/value row to a table. |
| 2516-2521 | `AddFancyStatusHeader` | Adds a styled section header to a table. |
| 2523-2560 | `AddWalkTuningSliderRow` | Adds a slider row for runtime animation tuning. |
| 2562-2567 | `UpdateToggleLabel` | Writes `ON`/`OFF` into a debug label. |
| 2569-2575 | `IsMouseOverHud` | Checks whether the current mouse position is over the HUD stage. |

---

## HUD Updates and Player Status Display

| Lines | Method | What it does |
|---:|---|---|
| 2577-2660 | `UpdateHudLabels` | Central HUD refresh. Updates debug labels, mode, dig count, status bars, weapon bars, attributes, debug log, and dungeon info HUD. |
| 3453-3474 | `UpdateCompactCombatConditionHud` | Builds combat condition snapshot and updates the compact body/blood condition panel. |
| 3476-3542 | `OnApplyBodyPartWoundAction` | Applies debug wound actions from the compact condition panel to selected body parts. |
| 3548-3569 | `UpdateStaminaHud` | Updates stamina bar value, label, colour, and flashing state. |
| 3571-3590 | `UpdateBloodHud` | Updates blood bar value, label, colour, and flashing state. |
| 3595-3615 | `UpdateLifeforceHud` | Updates lifeforce bar value, label, colour, and flashing state. |
| 3620-3669 | `UpdateEncumbranceHud` | Calculates carried mass, updates character carry fields, and refreshes encumbrance bar. |
| 3674-3692 | `UpdateEssenceHud` | Updates essence display using lifeforce max as reference scale. |
| 3697-3722 | `UpdateCharacterAttributesHud` | Updates strength, dexterity, intelligence, crafting, speed, toughness, and health labels. |
| 3728-3776 | `UpdateWeaponConditionHud` | Updates equipped weapon condition summary and delegates per-part bar rebuild/update. |
| 3781-3838 | `RebuildWeaponPartBars` | Creates/updates per-part weapon durability bars. |
| 3843-3847 | `ClearWeaponPartBars` | Clears weapon part bar UI. |
| 3858-3860 | `ShowFloatingMessage` | Spawns short-lived centred floating message. |
| 3862 | `UpdateFloatingTexts` | Updates floating text lifetimes. |

---

## Dungeon Info, Objective, and Browser HUD

| Lines | Method | What it does |
|---:|---|---|
| 2667-2767 | `UpdateDungeonInfoHud` | Shows/hides and updates surface dungeon panel, underground objective panel, leave popup, and browser panel. |
| 2773-2814 | `RefreshDungeonBrowserButtons` | Rebuilds surface dungeon browser buttons when dungeon entry count changes. |
| 2820-2837 | `OnDungeonObjectiveCompleted` | Starts completion overlay and updates objective tracking when a dungeon objective completes. |

---

## Inventory, Equipment, Drops, and Pickups

| Lines | Method | What it does |
|---:|---|---|
| 2851-2857 | `ResolvePlayerSpeciesId` | Resolves current character species ID with `"player"` fallback. |
| 2859-2868 | `GetPlayerDropContext` | Creates a drop context at the current player position. |
| 2870-2883 | `GetOrCreateDropService` | Gets or creates `WorldDropService` using monster/dig-state sinks. |
| 2885-2908 | `GetWornInventoryItems` | Builds list of currently equipped/worn inventory items. |
| 2910-2931 | `DropInventoryItemAsync` | Drops a selected inventory item into the world and refreshes inventory popup. |
| 2933-2948 | `DropInventoryMaterialAsync` | Drops a selected carried material/resource summary into the world. |
| 2950-2970 | `DropInventoryBodyPartAsync` | Drops a picked-up limb/body part from inventory onto the floor. |
| 2972-2991 | `IsInventoryItemEquipped` | Checks whether an inventory item is currently equipped/worn. |
| 2993-3086 | `EquipInventoryItemAsync` | Equips/wears an item, updates character ownership/equipment, refreshes grip and popup state. |
| 3088-3110 | `UnequipInventoryItemAsync` | Unequips/wears off an item and refreshes grip/popup state. |
| 3112-3128 | `ResolveWearMaterialCategory` | Resolves wearable material category from item definition/material data. |

---

## Debug Log and Debug Overlays

| Lines | Method | What it does |
|---:|---|---|
| 924-950 | `UpdateMeleeHitboxDebugOverlayForFrame` | Keeps melee debug hitbox geometry aligned during active attack motion. |
| 3130-3167 | `RefreshDebugLog` | Refreshes visible debug log labels from current debug log entries. |
| 3169-3177 | `IsSeverityVisible` | Checks whether a debug log severity should currently be displayed. |
| 4037-4055 | `GetDebugLayerInfo` | Builds textual debug layer information for the debug HUD. |
| 4210-4228 | `SpawnArenaParticleProbe` | Debug-spawns a particle/blood probe at clicked arena/world position. |

---

## Content Loading and Renderer / Service Wiring

| Lines | Method | What it does |
|---:|---|---|
| 3179-3426 | `EnsureLoadedContent` | Huge lazy initializer. Creates pixel texture, fonts, renderers, debug overlay, mining/door/pickup handlers, tile textures, player/monster renderers, severed limb manager, blood pool manager, tile renderer, and event callbacks. |
| 3428-3446 | `TryLoadTexture` | Attempts to load a texture asset and logs warning on failure. |
| 3448-3451 | `GetPlayerTexture` | Loads fallback player texture. |

---

## Spatial / Session Events

| Lines | Method | What it does |
|---:|---|---|
| 4061-4070 | `SubscribeSpatialEvents` | Subscribes scene handlers to spatial world events. |
| 4072-4081 | `UnsubscribeSpatialEvents` | Unsubscribes scene handlers from spatial world events. |
| 4083-4086 | `OnSegmentStateChanged` | Logs segment state changes. |
| 4088-4091 | `OnEntitySegmentChanged` | Logs entity segment movement. |
| 4093-4099 | `OnRegionBoundaryCrossed` | Logs region boundary transitions. |

---

## Blood, Wounds, Particles, and Visual Feedback

| Lines | Method | What it does |
|---:|---|---|
| 4113-4136 | `TickLimbBloodDrain` | Advances severed-limb blood drain and updates/removes related blood drip emitters. |
| 4144-4172 | `TickCreatureDrips` | Updates wound drip particles for player and monsters using current render origin. |
| 4178-4204 | `ConsumeHitBursts` | Converts queued combat hit bursts into visual blood/particle effects. |
| 4234-4293 | `TickPlayerBleed` | Advances player bleeding, creates blood splatter/drip snapshots, and stores player bleed rendering state. |
| 4295-4322 | `ResolveBleedSourcePart` | Chooses the best source body part for bleeding visuals, preferring parent/root parts. |

---

## Monster Update and Combat Flow

| Lines | Method | What it does |
|---:|---|---|
| 4328-4517 | `UpdateMonsters` | Spawns/updates monsters, resolves monster/player attack timing, updates monster AI/animation, handles arena/dungeon context, and processes monster melee runners. |
| 4523-4588 | `ProcessFreeRoamPlayerMelee` | Starts player melee attack: stamina cost, cooldown, sound, attack animation runner, swing animation, and corpse hit resolution. |
| 4594-4601 | `TryPlayerAttackMonster` | Chooses arena or dungeon context and delegates to shared player-vs-monster logic. |
| 4609-4616 | `TryPlayerAttackCorpse` | Chooses arena or dungeon context and delegates to shared corpse attack logic. |
| 4687-4710 | `TryGetDungeonContext` | Resolves player absolute position, Z/depth, dungeon index, geometry, doors, and dig state. |
| 4716-4721 | `GetArenaContext` | Builds arena-mode player combat context. |
| 4729-4752 | `ApplyMonsterAttacksToPlayer` | Starts monster attack motion runners and plays initial monster swing sound. |
| 4754-4781 | `BuildMonsterMeleeAttackRequest` | Converts monster attack motion tick into a combat request for core melee resolution. |
| 4783-4816 | `ProcessMonsterMeleeRunners` | Ticks active monster melee attack runners and resolves impact frames. |
| 4818-4896 | `ApplyMonsterMeleeStrikeFeedback` | Applies monster-hit presentation: sounds, floating text, knockback, severed limbs, and death interception. |
| 4902-4911 | `TryPlayerAttackMonsterCore` | Resolves player melee against nearest living monster and applies feedback. |
| 4917-4957 | `TryPlayerAttackCorpseCore` | Damages/destroys corpse, spawns floating text, and scatters corpse resource chunks. |
| 952-1018 | `BuildPlayerMeleeCombatRequest` | Builds player melee attack request from current character, weapon/hand state, swing geometry, posture, context, and exclusion list. |
| 1043-1050 | `GetPlayerCombatContextResolved` | Gets arena or dungeon player combat context with arena fallback. |
| 1091-1176 | `ApplyPlayerMeleeResolveFeedback` | Applies player-hit presentation: sounds, floating text, severed limbs, knockback, weapon cache invalidation, and last outcome storage. |
| 2839-2849 | `OnCombatResolved` | Receives combat pipeline outcome and logs/debugs it. |

---

# Key Architectural Findings

## 1. `DungeonGameScene` has too many responsibilities

The class currently acts as:

- scene lifecycle owner
- composition root
- main update loop
- input router
- rendering coordinator
- low-level render path owner
- HUD builder
- HUD updater
- combat presenter
- monster update controller
- inventory/equipment bridge
- drop coordinator
- blood/effects controller
- debug window builder
- debug overlay updater
- spatial event logger
- dungeon objective/browser controller

This is why the class keeps growing. A main gameplay scene naturally coordinates many things, but the direct implementation details should be pushed into focused controllers/coordinators.

---

## 2. The constructor is doing too much runtime system construction

The constructor currently builds and wires a large amount of runtime state:

- character services
- material services
- mining services
- combat pipeline
- monster service
- body damage services
- session controller
- drop service
- scenario events
- world state
- spatial event subscriptions

This should move into a builder/factory/composition helper.

Possible names:

- `DungeonGameplayServices`
- `DungeonCombatServices`
- `DungeonMonsterRuntime`
- `DungeonSceneCompositionRoot`
- `DungeonSceneRuntimeFactory`

The constructor should mostly assign dependencies and request a runtime/service bundle.

---

## 3. `Update` should become a sequence of named subsystem calls

`Update` is currently almost 300 lines. It already calls some helper methods, but still contains many inline behaviours.

It mixes:

- arena fight-end checks
- input update
- popup blocking
- HUD hit testing
- debug toggles
- hover tile logic
- mining
- door interaction
- pickup
- movement
- attack motion
- camera correction
- renderer toggles
- stamina regen
- monster updates
- death timers
- corpse decay
- scrap cleanup
- HUD refresh
- limb inspector updates
- blood drain
- floating texts
- debug hitboxes

The end-state should look more like:

```csharp
public override void Update()
{
    base.Update();

    if (_gameplayUpdate.UpdateFightEndOverlay())
        return;

    _frameInput.Update();
    _gameClock.Update(Time.DeltaTime);

    _sceneInput.UpdateMenusAndPanels();
    _sceneInput.UpdateWorldInteractions();
    _playerController.UpdateMovement();
    _playerCombatController.UpdateAttackMotion();

    _monsterController.Update();
    _creatureConditionController.Update();
    _effectsController.Update();
    _hudController.Update();

    _frameState.EndFrame();
}
```

This exact code is only a shape suggestion. The implementation plan should decide the correct class names and boundaries based on the existing code.

---

## 4. Rendering is partly split, but render path ownership is still too high-detail inside the scene

There are already separate rendering classes, such as:

- `DungeonTileRenderer`
- `MonsterRenderer`
- `SpaceRenderer`
- `DebugOverlayRenderer`

This is good.

However, `DungeonGameScene` still owns large render methods:

- `RenderDungeon`
- `DrawBasicTilePath`
- `DrawContourMaskPath`
- `DrawLayerDebugView`

The scene should probably keep the top-level render entry point because `DungeonRenderer` delegates into it, but most detailed render path logic should move into a render coordinator.

Suggested extraction:

- `DungeonRenderCoordinator`
- `DungeonRenderPathController`
- or extend existing renderer classes if more appropriate

The coordinator should own draw ordering and render path selection. The scene should only provide state/context and call into it.

---

## 5. HUD code is the clearest immediate extraction target

`SetupHud` alone is almost 400 lines and builds many unrelated UI areas.

HUD responsibilities include:

- walk tuning panel
- dungeon info panel
- objective panel
- leave dungeon popup
- dungeon browser
- status panel
- debug status panel
- back button
- debug window
- limb inspector
- inventory popup
- compact combat condition panel
- stamina/blood/lifeforce/encumbrance/essence bars
- weapon condition bars
- debug log labels

This should be split into focused HUD controllers.

Suggested classes:

- `DungeonHudController`
- `CharacterStatusHudController`
- `WeaponConditionHudController`
- `DungeonObjectiveHudController`
- `DungeonDebugHudController`
- `InventoryPopupCoordinator`
- `CombatConditionHudController`
- `AnimationTuningHudController`

The implementation plan should decide whether to create all of these immediately or start with a single `DungeonHudController` and then split internally.

---

## 6. Combat presentation is duplicated between player and monster attacks

The following methods overlap heavily in responsibility:

- `ApplyPlayerMeleeResolveFeedback`
- `ApplyMonsterMeleeStrikeFeedback`

Both handle:

- sound selection
- floating combat text
- outcome display
- hit/miss/sever/killed messages
- knockback
- severed limb visuals
- death interception
- world-to-screen conversion
- visual/audio combat feedback

The core combat service is already separate, but the presentation layer is still scene-owned and duplicated.

Suggested extraction:

- `CreatureCombatPresentationController`
- `MeleeFeedbackPresenter`
- `SeveredLimbFeedbackSpawner`

The extracted layer should support both:

- player attacking monster
- monster attacking player

The implementation plan should identify duplicated branches and suggest a shared presentation request/result model if needed.

---

## 7. HUD update mutates gameplay/domain state

`UpdateEncumbranceHud` recalculates carried mass and assigns values back onto the character:

```csharp
character.MaxCarryMass = character.Strength * 5.0;
character.CurrentCarryMass = totalMass;
```

This is problematic because a HUD refresh should not be responsible for gameplay/domain state mutation.

Recommended direction:

- Move carry mass calculation into a character stats/update service.
- HUD should only read a snapshot/view-model.
- Refactor carefully to avoid changing gameplay behaviour.

---

## 8. `EnsureLoadedContent` is not just content loading

`EnsureLoadedContent` currently creates and wires:

- pixel texture
- fonts
- `SpaceRenderer`
- `DebugOverlayRenderer`
- `MiningSwingHandler`
- `DoorInteractionHandler`
- `ItemPickupHandler`
- tile textures
- `CharacterBodyRenderer`
- `CreatureLimbRenderer`
- `MonsterRenderer`
- `SeveredLimbManager`
- `BloodPoolManager`
- `DungeonTileTextureManager`
- `DungeonTileRenderer`
- severed limb landing callbacks

This is scene assembly, not just lazy content loading.

Suggested extraction:

- `DungeonSceneContentLoader`
- `DungeonSceneRuntimeFactory`
- `DungeonRendererFactory`
- `DungeonInteractionFactory`

At minimum, split the method into smaller private methods first.

---

## 9. Input is partially abstracted but still leaks direct keyboard/mouse handling

The class already uses `_input` and `InputAction`, which is good.

However, raw `KeyboardState`, `MouseState`, mouse button checks, wheel checks, and HUD-blocking checks are spread across update methods.

Suggested extraction:

- `DungeonFrameInput`
- `DungeonWorldInteractionController`
- `DungeonMovementInputController`
- `DungeonDebugInputController`
- `DungeonMenuInputController`

The scene can still provide/update the frame input, but interaction behaviour should live outside the main update method.

---

## 10. Objective text/state formatting is duplicated

`UpdateDungeonInfoHud` formats objective state text and colours in more than one place.

Suggested helper:

```csharp
private static string FormatObjectiveState(ObjectiveState state)
private static Color GetObjectiveStateColor(ObjectiveState state)
```

This is a small issue, but it shows the HUD code wants a proper controller/view-model.

---

## 11. Drop/resource ownership is unclear

The scene knows about many storage paths:

- `_fallbackDroppedResourceChunks`
- `_fallbackPlacedObjects`
- `_droppedParts`
- `_droppedLimbs`
- `_droppedWeaponTextures`
- `WorldDropService`
- `MonsterService.DroppedItems`
- `digState.ResourceChunks`
- `digState.PlacedObjects`

Some of this may be necessary because arena and dungeon modes differ, but the scene currently understands too much about how drops are stored and resolved.

Suggested extraction:

- `DungeonDropCoordinator`
- `WorldDropPresentationController`
- `InventoryDropCoordinator`

The implementation plan should identify which collections are true scene state and which should be owned by a drop service/controller.

---

# Recommended Phase 1: Partial File Split

First split `DungeonGameScene` into partial files without changing behaviour.

This makes the code navigable and reduces risk.

Suggested files:

```text
DungeonGameScene.cs
DungeonGameScene.Bootstrap.cs
DungeonGameScene.Update.cs
DungeonGameScene.Rendering.cs
DungeonGameScene.Hud.cs
DungeonGameScene.Inventory.cs
DungeonGameScene.Combat.cs
DungeonGameScene.Monsters.cs
DungeonGameScene.BloodEffects.cs
DungeonGameScene.Debug.cs
DungeonGameScene.SpatialEvents.cs
DungeonGameScene.Animation.cs
DungeonGameScene.Arena.cs
```

## Suggested method moves

### `DungeonGameScene.Rendering.cs`

Move:

- `RenderDungeon`
- `DrawContourMaskPath`
- `DrawBasicTilePath`
- `DrawLayerDebugView`
- `GetPlayerLayer`
- `GetDebugLayerInfo` if tightly coupled to render/debug layer display
- `DrawSeveredLimbs`
- `DrawCompletionOverlay`
- `DrawSwingModeOverlay`
- `DrawFloatingTexts`

### `DungeonGameScene.Hud.cs`

Move:

- `SetupHud`
- `SetupDebugWindow`
- `AddStatusRow`
- `AddStatusHeader`
- `AddStatusInfo`
- `CreateFancyLabel`
- `AddFancyStatusRow`
- `AddFancyStatusHeader`
- `AddWalkTuningSliderRow`
- `UpdateToggleLabel`
- `IsMouseOverHud`
- `UpdateHudLabels`
- `UpdateDungeonInfoHud`
- `RefreshDungeonBrowserButtons`
- `OnDungeonObjectiveCompleted`
- `UpdateCompactCombatConditionHud`
- `OnApplyBodyPartWoundAction`
- `UpdateStaminaHud`
- `UpdateBloodHud`
- `UpdateLifeforceHud`
- `UpdateEncumbranceHud`
- `UpdateEssenceHud`
- `UpdateCharacterAttributesHud`
- `UpdateWeaponConditionHud`
- `RebuildWeaponPartBars`
- `ClearWeaponPartBars`

### `DungeonGameScene.Inventory.cs`

Move:

- `ResolvePlayerSpeciesId`
- `GetPlayerDropContext`
- `GetOrCreateDropService`
- `GetWornInventoryItems`
- `DropInventoryItemAsync`
- `DropInventoryMaterialAsync`
- `DropInventoryBodyPartAsync`
- `IsInventoryItemEquipped`
- `EquipInventoryItemAsync`
- `UnequipInventoryItemAsync`
- `ResolveWearMaterialCategory`

### `DungeonGameScene.Combat.cs`

Move:

- `BuildPlayerMeleeCombatRequest`
- `BuildPlayerMeleeDebugRequest`
- `GetPlayerCombatContextResolved`
- `ApplyPlayerWorldPositionFromAbsolute`
- `ProcessPlayerAttackMotion`
- `ApplyPlayerMeleeResolveFeedback`
- `OnCombatResolved`
- `ProcessFreeRoamPlayerMelee`
- `TryPlayerAttackMonster`
- `TryPlayerAttackCorpse`
- `TryGetDungeonContext`
- `GetArenaContext`
- `ApplyMonsterAttacksToPlayer`
- `BuildMonsterMeleeAttackRequest`
- `ProcessMonsterMeleeRunners`
- `ApplyMonsterMeleeStrikeFeedback`
- `TryPlayerAttackMonsterCore`
- `TryPlayerAttackCorpseCore`
- `RecalculatePlayerGrip`

### `DungeonGameScene.Monsters.cs`

Move:

- `UpdateMonsters`

Depending on the chosen boundary, monster attack runner methods may stay in `Combat` or move here. The implementation plan should decide.

### `DungeonGameScene.BloodEffects.cs`

Move:

- `TickLimbBloodDrain`
- `TickCreatureDrips`
- `ConsumeHitBursts`
- `SpawnArenaParticleProbe`
- `TickPlayerBleed`
- `ResolveBleedSourcePart`

### `DungeonGameScene.Debug.cs`

Move:

- `UpdateMeleeHitboxDebugOverlayForFrame`
- `RefreshDebugLog`
- `IsSeverityVisible`
- `GetDebugLayerInfo` if not moved to rendering
- debug toggle methods if preferred

### `DungeonGameScene.Update.cs`

Move:

- `Update`
- `ProcessKeyboardToggles`
- `ProcessLimbInspectorKeys`
- `ProcessInventoryAndMenuKeys`
- `ProcessCameraAndZoom`
- `ProcessSoundUpdate`
- `ProcessMovementInput`
- `ProcessStaminaRegen`
- `UpdateHoverTile`
- `TryCyclePlayerSwingType`
- `CycleAttackIdForward`
- `CycleAttackIdBackward`

### `DungeonGameScene.Animation.cs`

Move:

- `LerpPosture`
- `HandlePlayerAnimationEvent`
- `HandleMonsterAnimationEvent`

Some animation methods may remain in combat if they are only melee-specific.

### `DungeonGameScene.Bootstrap.cs`

Move:

- constructor helper setup sections if extracted
- `Initialize`
- `OnStart`
- `SyncPlayerCollisionFromCharacter`
- `EnsureLoadedContent`
- `TryLoadTexture`
- `GetPlayerTexture`
- `Unload`

The actual constructor may remain in `DungeonGameScene.cs`, but large construction sections should be moved into private helper methods in `Bootstrap`.

### `DungeonGameScene.SpatialEvents.cs`

Move:

- `SubscribeSpatialEvents`
- `UnsubscribeSpatialEvents`
- `OnSegmentStateChanged`
- `OnEntitySegmentChanged`
- `OnRegionBoundaryCrossed`

---

# Recommended Phase 2: Extract Real Classes

After the partial split compiles and behaviour is stable, start extracting real classes.

## Extraction Priority

| Priority | Extract | Why |
|---:|---|---|
| 1 | `DungeonHudController` | Biggest low-risk improvement. Removes setup and update UI bloat. |
| 2 | `DungeonContentLoader` / `DungeonSceneRuntimeFactory` | Reduces constructor and `EnsureLoadedContent` complexity. |
| 3 | `DungeonInteractionController` | Pulls mouse/door/mining/pickup/surface-click logic out of `Update`. |
| 4 | `DungeonCombatPresentationController` | Removes duplicated player/monster feedback and severed limb presentation. |
| 5 | `DungeonMonsterController` | Pulls monster spawning/update/attack scheduling out of the scene. |
| 6 | `DungeonRenderCoordinator` | Moves render path selection and draw ordering out of the scene. |
| 7 | `CreatureConditionEffectsController` | Owns bleeding, drips, hit bursts, blood pools, and limb blood drain. |

---

## Suggested Class Responsibilities

### `DungeonHudController`

Owns:

- HUD construction
- HUD refresh
- status bars
- dungeon info/objective panels
- debug window
- debug log display
- inventory popup wiring if not split separately
- compact combat condition panel
- visibility and panel state

Should not:

- mutate gameplay state
- calculate carried mass as authoritative state
- own combat logic
- own inventory/equipment domain behaviour

---

### `DungeonInteractionController`

Owns:

- world click routing
- mining click routing
- door click routing
- pickup click routing
- surface dungeon entry click routing
- popup/HUD blocking checks
- mouse world position conversion if appropriate

Should not:

- update monsters
- update HUD directly except through events/result flags
- perform rendering

---

### `DungeonCombatPresentationController`

Owns:

- player melee feedback
- monster melee feedback
- hit/miss/sever/killed text
- hit sounds
- impact sounds
- knockback feedback
- severed limb visual spawning
- weapon durability cache invalidation triggers if this remains presentation-adjacent

Should depend on:

- combat results
- world-to-screen conversion service or delegate
- floating text service
- sound service
- severed limb manager

Should not:

- perform core damage calculations
- decide combat hit outcome
- update monster AI

---

### `DungeonMonsterController`

Owns:

- spawning monsters for dungeon/arena mode
- updating monster movement/AI
- deciding when monsters attack
- starting monster melee attack runners
- ticking active monster attack runners if not owned by combat controller

Should not:

- construct HUD
- perform rendering directly
- contain player inventory logic

---

### `DungeonRenderCoordinator`

Owns:

- render path choice
- render order
- contour mask rendering path
- basic tile rendering path
- layer debug rendering
- player/monster/dropped limb draw ordering
- hand-off to tile/player/monster/effects renderers

Should not:

- load content
- mutate gameplay state
- update monsters

---

### `CreatureConditionEffectsController`

Owns:

- player bleeding visual updates
- limb blood drain
- creature wound drip particles
- hit burst consumption
- blood pool snapshots
- particle probe debug spawning if kept close to effects

Should not:

- calculate combat outcomes
- apply wounds from UI
- update HUD directly

---

### `DungeonSceneRuntimeFactory`

Owns:

- service construction
- renderer construction or renderer factory calls
- content-dependent runtime setup
- event/callback wiring
- lazy initialization currently in `EnsureLoadedContent`

Should produce a runtime object or bundle used by the scene.

---

# Recommended Phase 3: Group Scene State

The scene currently has too many private fields. After extraction, group state into explicit runtime/context objects.

Suggested objects:

```csharp
DungeonSceneRuntime
DungeonRenderRuntime
DungeonHudRuntime
DungeonCombatRuntime
DungeonEffectRuntime
DungeonInputRuntime
```

The final scene should only hold major coordinators and core world/session references.

Possible final shape:

```csharp
private DungeonSceneRuntime _runtime;
private DungeonRenderCoordinator _rendering;
private DungeonHudController _hud;
private DungeonInteractionController _interactions;
private DungeonCombatPresentationController _combatPresentation;
private DungeonMonsterController _monsters;
private DungeonEffectsController _effects;
```

---

# Desired Final Shape

`DungeonGameScene` should remain the main gameplay scene, but only as the top-level coordinator.

Target structure:

```text
DungeonGameScene
├── lifecycle: Initialize / OnStart / Update / RenderDungeon / Unload
├── owns session/world references
├── delegates input to DungeonInteractionController
├── delegates HUD to DungeonHudController
├── delegates combat presentation to DungeonCombatPresentationController
├── delegates monsters to DungeonMonsterController
├── delegates blood/effects to DungeonEffectsController
└── delegates rendering paths to DungeonRenderCoordinator
```

---

# Implementation Plan Requirements for the AI

Produce an implementation plan before making changes.

The implementation plan should include:

1. Current file structure analysis.
2. Recommended partial-file split.
3. Exact methods to move into each new partial.
4. Any namespace or using changes required.
5. A low-risk order of operations.
6. Compile/test checkpoints after each phase.
7. Behavioural regression risks.
8. Areas where true class extraction is safe now.
9. Areas where only partial split should be done first.
10. A final target architecture diagram or bullet outline.
11. A list of files expected to be created/modified.
12. Acceptance criteria.

Do not start by rewriting gameplay behaviour.

Do not change formulas, combat rules, monster AI, rendering output, input bindings, or HUD behaviour unless required to make the refactor compile.

---

# Suggested Implementation Order

## Step 1: Create partial files only

Create the suggested partial files and move methods without changing logic.

Acceptance criteria:

- Project compiles.
- `DungeonGameScene` behaviour is unchanged.
- No rendering output changes.
- No input binding changes.
- No combat logic changes.
- No HUD layout changes.

---

## Step 2: Extract HUD setup/update

Move HUD construction and update logic into `DungeonHudController` or a small set of HUD controller classes.

Acceptance criteria:

- Scene no longer directly owns most HUD setup code.
- HUD output remains visually identical.
- Existing debug window still works.
- Inventory popup still works.
- Compact combat condition panel still works.
- Status bars still update correctly.

---

## Step 3: Extract content/runtime setup

Split `EnsureLoadedContent` and constructor setup into focused runtime factory/loading methods.

Acceptance criteria:

- All textures/fonts/renderers still load.
- Player, monster, tile, blood, and debug renderers still appear.
- No null-reference regressions.
- Event callbacks still fire.

---

## Step 4: Extract interaction routing

Move mining, door, pickup, dungeon entry, and HUD-blocked click logic into an interaction controller.

Acceptance criteria:

- Mining still works.
- Door interactions still work.
- Item pickup still works.
- Surface dungeon entry still works.
- HUD/popup blocking still prevents world interactions when expected.

---

## Step 5: Extract combat presentation

Move duplicated player/monster melee feedback into a shared combat presentation layer.

Acceptance criteria:

- Player attacks still produce the same feedback.
- Monster attacks still produce the same feedback.
- Severed limb visuals still spawn.
- Floating damage text still appears.
- Hit/miss/death sounds still play.
- Knockback still behaves the same.
- Combat results remain unchanged.

---

## Step 6: Extract monster controller

Move monster update/spawning/attack scheduling out of the scene.

Acceptance criteria:

- Monsters still spawn in correct modes.
- Monsters still move/update.
- Monsters still attack the player.
- Arena and dungeon modes still both work.
- Monster melee runners still resolve hits at the correct animation frames.

---

## Step 7: Extract effects controller

Move bleeding, wound drips, blood pools, hit bursts, and limb blood drain into an effects controller.

Acceptance criteria:

- Player bleeding still renders.
- Wound drip particles still render.
- Severed limb blood drain still works.
- Hit bursts still create correct visual effects.
- Blood pools still appear/update correctly.

---

## Step 8: Extract render coordinator

Move render path selection and large render methods out of the scene.

Acceptance criteria:

- Basic tile render path is unchanged.
- Contour mask render path is unchanged.
- Debug layer view is unchanged.
- Player/monster/debris/blood/floating-text draw order is unchanged.
- Space/debug renderer paths still work.

---

# General Acceptance Criteria

The refactor is successful when:

- `DungeonGameScene.cs` is much smaller and mainly coordinates lifecycle/update/render delegation.
- Large functionality is grouped by responsibility.
- No gameplay behaviour changes unintentionally.
- No HUD layout changes unintentionally.
- No rendering order changes unintentionally.
- No combat outcome changes unintentionally.
- No input binding changes unintentionally.
- The project compiles after each phase.
- The scene is easier to navigate and future feature code has obvious homes.
- New responsibilities are named clearly enough that future code is less likely to be dumped into the main scene file.

---

# Important Notes

This is the main gameplay scene, so some coordination complexity is unavoidable.

Do not over-engineer the first pass.

The first pass should prioritise:

1. clear partial split
2. compile stability
3. zero behaviour change
4. cleaner boundaries for future extraction

Only after the partial split is stable should true class extraction happen.

Avoid making a huge risky rewrite in one step.
