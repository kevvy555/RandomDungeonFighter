# Issue 09 — Unified Pointer Input

**Severity:** Low–Medium  
**Refactor stage:** 2  
**Depends on:** None  
**Related:** Issue 10, `DungeonKeyMap` (Core)

---

## 1. Deep dive — current architecture

### Keyboard (good)

- Bindings: [DungeonKeyMap.cs](../../../../RandomDungeonFighter.CoreGameEngine/Input/DungeonKeyMap.cs)
- Adapter: [NezInputActionSource.cs](../../../../RandomDungeonFighter.GraphicsEngine/Services/GameInput/NezInputActionSource.cs) maps `GameKey` → XNA `Keys`
- Consumption: `DungeonInputController` → `InputState` for `GameSessionController`

### Mouse (inconsistent)

- [DungeonGameScene.Update.cs](../../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Update.cs): `Mouse.GetState()` for scroll, hover, HUD hit tests
- [DungeonInteractionController.cs](../../../../RandomDungeonFighter.GraphicsEngine/Services/Contollers/DungeonInteractionController.cs): `ButtonState`, tile picking, routes to mining/pickup/doors
- [ViewportMouseInput.cs](../../../../RandomDungeonFighter.GraphicsEngine/Services/GameInput/ViewportMouseInput.cs) — partial viewport math, not used everywhere

### Test coverage

`DungeonInteractionControllerTest` tests static `ShouldRoute*` methods — good pattern for pure routing without device.

---

## 2. Problem analysis

**Why it matters**

- Rebinding mouse buttons requires searching scene + controller.
- Automated tests cannot inject pointer without MonoGame.
- Viewport/camera transform duplicated for pick vs UI hit test.

**Future failure modes**

- Wrong tile picked under zoom/pan
- Touch/controller support requires another copy of routing

---

## 3. Target design

### Core abstractions

```csharp
public readonly record struct PointerState(
    int ScreenX, int ScreenY,
    bool PrimaryPressed, bool PrimaryJustPressed,
    bool SecondaryPressed,
    int ScrollDelta);

public interface IPointerInputSource
{
    PointerState GetPointerState();
    bool TryScreenToWorldTile(PointerState pointer, out int tileX, out int tileY);
}
```

### Graphics implementation

`NezPointerInputSource` uses camera from `DungeonRenderCoordinator`, centralizes transform.

### Consumption

- `DungeonInteractionController` depends on `IPointerInputSource` only.
- Scene update removes direct `Mouse.GetState` except inside adapter.

---

## 4. Implementation plan

1. Add Core types under `Input/`.
2. Implement `NezPointerInputSource` wrapping MonoGame mouse + coordinator camera.
3. Refactor `DungeonInteractionController` ctor to take interface.
4. Refactor `DungeonGameScene.Update` scroll/hover to use same instance.
5. Add `FakePointerInputSource` in Graphics tests for click routing tests.

---

## 5. Acceptance criteria

- [ ] Single class reads `Mouse.GetState` for dungeon gameplay.
- [ ] `DungeonInteractionControllerTest` can drive fake pointer without MonoGame host.
- [ ] Scroll zoom and tile pick share same screen→world transform.

---

## 6. Risks

**Change size:** Medium | **Risk:** Low
