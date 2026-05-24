# Issue 02 — Player Weapon Pose Provider (Replace Graphics-Fed Delegates)

**Severity:** Medium  
**Refactor stage:** 2  
**Depends on:** None (can precede Issue 01 Phase 2)  
**Related:** Issue 05, Issue 08, [Weapon OBB tile collision](../../Analysis/WeaponObbTileCollision/weapon-obb-tile-collision.md)

---

## 1. Deep dive — current architecture

### Inverted dependency

`GameSessionController` exposes **settable** presentation hooks:

```400:414:RandomDungeonFighter.CoreGameEngine/Gameplay/Session/GameSessionController.cs
    public Func<ItemInstance?>? PlayerWeaponGetter { get; set; }
    public IDefinitionStore? WeaponCollisionDefs { get; set; }
    public (float X, float Y) PlayerHandTileOffset { get; set; }
```

Each frame, [DungeonGameScene.Update.cs](../../../../RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/Gameplay/DungeonGameScene.Update.cs) calls `UpdatePlayerHandTileOffset()` then `_sessionController.Update(...)`. Inside `Update`, when facing changes or movement runs, GSC invokes `PlayerWeaponGetter` and builds weapon OBBs using `WeaponWorldObbBuilder` with hand offset and `WeaponCollisionDefs`.

### Monster parity gap

`MonsterService` maintains `_monsterHandTileOffsets` dictionary updated from Graphics (`UpdateMonsterHandTileOffsets` in dungeon scene). Same pattern: Core simulation reads pose computed in render layer.

### Call sites (representative)

- GSC `Update` — rotation blocked if weapon OBB collides with tiles
- `CharacterMovement.Step` path — weapon clearance before slide
- Mining wall-stop uses grip world tiles from Graphics callback in `MiningSwingHandler`

### Design intent (historical)

Weapon collision must align with **animated grip position**, not logical player center. Until animation lived only in Graphics, Func injection was the minimal bridge.

---

## 2. Problem analysis

**Why it matters**

- Core **logically depends** on presentation frame order (offset must be set before `Update`).
- Headless tests must stub three unrelated properties.
- Multiplayer / replay need serialized pose snapshots, not live Funcs.

**Future failure modes**

- Desync when limb animation lags one frame behind collision.
- Duplicate pose math in mining handler vs session controller.

---

## 3. Target design

### Core interface (engine-agnostic)

```csharp
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

public readonly record struct PlayerWeaponPose(
    float HandTileOffsetX,
    float HandTileOffsetY,
    float FacingRadians,
    ItemInstance? EquippedWeapon,
    IReadOnlyList<WeaponCollisionDef>? CollisionDefs);

public interface IPlayerWeaponPoseProvider
{
    PlayerWeaponPose GetCurrentPose();
}
```

### Session usage

- `GameSessionController` ctor accepts `IPlayerWeaponPoseProvider?` (nullable for tests without weapons).
- Remove `PlayerWeaponGetter`, `WeaponCollisionDefs`, `PlayerHandTileOffset` public setters after migration.
- `MonsterService` accepts `IMonsterWeaponPoseProvider` or per-monster pose map updated via **snapshot** from same interface family.

### Graphics implementation

`DungeonPlayerWeaponPoseProvider` in `GraphicsEngine/Services/`:

- Reads `DungeonPlayerAttackState`, `CreatureLimbRenderer`, `CharacterService` equipped weapon
- Implements `GetCurrentPose()` — **only** place that knows animation/grip math
- Called once per frame **before** `_sessionController.Update` (same order as today)

### Optional: pose snapshot on InputState

For determinism tests, allow injecting `PlayerWeaponPose` into a test double provider without Graphics.

---

## 4. Implementation plan

1. Add `PlayerWeaponPose.cs`, `IPlayerWeaponPoseProvider.cs` in Core `Gameplay/Session/`.
2. Implement `DungeonPlayerWeaponPoseProvider` by moving logic from `DungeonGameScene.UpdatePlayerHandTileOffset` and weapon getter wiring in `DungeonGameScene.Bootstrap.cs`.
3. Inject provider into `GameSessionController` constructor; replace internal uses of Func/properties.
4. Add `NullPlayerWeaponPoseProvider` for tests (hand offset 0, no weapon).
5. Deprecate public setters — mark obsolete one commit, remove next.
6. Monster hand offsets: introduce `MonsterPoseSnapshot` built in Graphics, passed to `MonsterService.ApplyPoseSnapshot(IReadOnlyDictionary<EntityId, (float x, float y)>)` **or** tick provider interface.
7. Update `MiningSwingHandler` to use provider instead of duplicate grip callbacks where duplicated.

### Files to create

- Core: `IPlayerWeaponPoseProvider.cs`, `PlayerWeaponPose.cs`
- Graphics: `DungeonPlayerWeaponPoseProvider.cs`

### Files to modify

- `GameSessionController.cs`
- `DungeonGameScene.Update.cs`, `DungeonGameScene.Bootstrap.cs`
- `MonsterService.cs`
- `MiningSwingHandler.cs` (grip Func consolidation)

### Tests

- `PlayerWeaponPoseProviderTest` (Graphics): given mock limb state, pose matches expected tile offset
- Core movement test with `NullPlayerWeaponPoseProvider` vs stub weapon pose blocking movement

---

## 5. Acceptance criteria

- [ ] No `Func<ItemInstance?>` on `GameSessionController` for weapons.
- [ ] Single Graphics class implements `IPlayerWeaponPoseProvider`.
- [ ] Headless Core test can inject fake pose and assert OBB blocking behavior.
- [ ] Mining grip and movement grip use same provider instance per frame.

---

## 6. Risks

| Risk | Level | Note |
|------|-------|------|
| Wall-stop feel changes | Medium | Compare mining traces before/after |
| Monster melee reach | Medium | Validate hand offsets still applied underground |

**Change size:** Medium  
**Risk:** Medium
