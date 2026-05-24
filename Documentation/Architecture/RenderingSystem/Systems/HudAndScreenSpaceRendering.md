# HUD And Screen-Space Rendering

## Scope

This system renders the gameplay HUD, inventory popups, compact combat panels, debug windows, and screen-space particle layers that bypass the main world coordinator.

## Main classes

- `DungeonHudController`
- `ScreenSpaceRenderer`
- Nez `Stage`
- `CompactCombatConditionPanel`
- Inventory and reusable UI controls under `UI/`

## Rendered outputs

- HUD bars and weapon status
- Inventory popup and equipment widgets
- Compact combat condition panel
- Debug window and debug status panel
- Screen-space particle layers rendered through Nez

## How it works

- `DungeonGameScene.Initialize()` registers `ScreenSpaceRenderer` separately from the world `DungeonRenderer`.
- `DungeonHudController.SetupHudUi()` builds the Nez `Stage`, reusable controls, inventory popup, debug windows, and compact condition panels.
- `DungeonHudController.UpdateHud()` refreshes values from game state and scene callbacks each frame.
- Nez renders the HUD stage and selected particle layers independently from `DungeonRenderCoordinator`.

## Data Flow Diagram

```mermaid
flowchart TD
    CharacterSvc[CharacterService]
    Session[GameSessionController]
    CombatSvc[CombatService and definition services]
    RenderState[ComponentRenderState]
    SceneCallbacks[Scene delegates and inventory actions]
    HudCtrl[DungeonHudController]
    StageNode[Nez Stage]
    Panels[Status bars, inventory popup, compact condition panel, debug window]
    ScreenRenderer[ScreenSpaceRenderer]
    ParticleLayers[Nez particle entities]
    BackBuffer[Back buffer]

    CharacterSvc --> HudCtrl
    Session --> HudCtrl
    CombatSvc --> HudCtrl
    RenderState --> HudCtrl
    SceneCallbacks --> HudCtrl
    HudCtrl --> StageNode
    HudCtrl --> Panels
    Panels --> StageNode
    StageNode --> ScreenRenderer
    ParticleLayers --> ScreenRenderer
    ScreenRenderer --> BackBuffer
```

## Sequence Diagram

```mermaid
sequenceDiagram
    participant Scene as DungeonGameScene
    participant Hud as DungeonHudController
    participant Stage as Nez Stage
    participant Screen as ScreenSpaceRenderer

    Scene->>Hud: SetupHudUi(stage, skin, styles, atlas)
    loop each update
        Scene->>Hud: UpdateHud()
        Hud->>Hud: Refresh bars, inventory state, compact panels, and debug widgets
    end
    Screen->>Stage: Draw HUD widgets
    Screen->>Screen: Draw particle layers
```

## Audit notes

- `DungeonHudController` owns too many responsibilities: state queries, widget construction, inventory actions, debug state, and compact panel composition.
- The HUD is rendered on a separate screen-space path, so world render order and HUD render order are coordinated only implicitly through renderer registration.
- The large callback surface injected into HUD setup is a clear maintainability and testability risk.