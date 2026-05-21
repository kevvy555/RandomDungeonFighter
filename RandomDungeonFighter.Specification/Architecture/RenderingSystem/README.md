# Rendering System Deep Dive

This folder documents the runtime rendering architecture in `RandomDungeonFighter.GraphicsEngine` starting from the gameplay scene and the actual world render path, not just the original high-level sketch.

## Runtime entry points

- `DungeonGameScene.Initialize()` registers `DungeonRenderer` for world drawing and `ScreenSpaceRenderer` for HUD and particle layers.
- `DungeonRenderer.Render()` clears the back buffer and calls `DungeonGameScene.RenderDungeon(SpriteBatch)`.
- `DungeonGameScene.RenderDungeon()` lazily initializes renderer dependencies and delegates to `DungeonRenderCoordinator.Render(SpriteBatch)`.
- `DungeonGameScene.Update()` is part of the render pipeline because it mutates camera zoom, world references, animation state, effect queues, and HUD state consumed on the next frame.

## Document map

- `ClassRelationships.md` - full class ownership and dependency diagram.
- `DFD.md` - end-to-end data flow across update, orchestration, world rendering, and screen-space rendering.
- `SequenceDiagram.md` - bootstrap and frame render sequences.
- `Audit.md` - DRY, SOLID, and consolidation audit.
- `High/README.md` - implementation-ready packages for the highest-priority rendering findings.
- `Medium/README.md` - implementation-ready packages for medium-severity architecture issues.
- `Low/README.md` - implementation-ready packages for lower-severity follow-up work.
- `Systems/FrameOrchestration.md` - coordinator, camera, and render-path selection.
- `Systems/EnvironmentAndTileRendering.md` - dungeon tiles, stairs, neighbor segments, contour masks, and floor holes.
- `Systems/CreatureAndMonsterRendering.md` - player limbs, monster bodies, corpses, health bars, and remote players.
- `Systems/ItemEquipmentAndFloorDropRendering.md` - item baking, held equipment, floor drops, placed objects, and pickup-linked visuals.
- `Systems/GoreAndCombatFeedbackRendering.md` - blood pools, drip emitters, severed limbs, hit bursts, floating text, and wound lines.
- `Systems/SpaceAndSurfaceRendering.md` - space mode, surface departure transition, stars, planet discs, and labels.
- `Systems/DebugAndInteractionRendering.md` - debug overlays, door rendering, mining raycast debug, and end-of-frame world overlays.
- `Systems/HudAndScreenSpaceRendering.md` - HUD stage composition, compact panels, inventory popups, and the separate screen-space render path.

## Scope notes

- World-space rendering is the primary scope.
- HUD and screen-space drawing are included because they are architectural bypass paths around the main world coordinator.
- Crafting and authoring scenes are treated as outliers in the audit, not as first-class dungeon render systems.