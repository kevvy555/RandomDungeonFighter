# Mining Swing OBB Trigger

Removes the hover-tile guard from underground mining so that players mine by facing and swinging, matching how combat weapon OBB collision works.

---

## Problem

`ProcessDigSwing` (MiningSwingHandler) required `hoverTile is { } digTarget` to execute the swing body — for both underground and surface modes.

In underground mode `CollectMiningContacts` already ignores the hover tile. It builds weapon OBBs from the player's position and facing angle using `WeaponMeleeHitboxBuilder`, then tests those OBBs against solid dig tiles via `ObbCollision2D.Intersects`. The hover tile played no part in underground contact detection.

After the weapon-wall collision system was added, weapons can no longer pass through walls. This means a player cannot position the mouse cursor over a tile on the far side of a wall — the old hover-tile trigger therefore permanently blocked underground mining.

---

## Root Cause

```csharp
// Before fix — blocks underground mining whenever cursor is not over a tile:
if (!_isMouseOverHud() && hoverTile is { } digTarget)
{
    var contactResolution = CollectMiningContacts(swingCtx, underground, digTarget);
```

The underground branch of `CollectMiningContacts` discards `digTarget` immediately and enters the OBB path. The guard was incorrect for underground mode.

---

## Fix

```csharp
// After fix — underground only needs mouse not over HUD:
var canSwing = !_isMouseOverHud() && (underground || hoverTile.HasValue);
if (canSwing)
{
    var digTarget = hoverTile.GetValueOrDefault();
    var contactResolution = CollectMiningContacts(swingCtx, underground, digTarget);
```

- Underground mode: swings whenever the mouse is not over the HUD. The OBB geometry determines which tiles are hit.
- Surface mode: still requires the cursor to be over a tile — the surface branch uses `digTarget` directly to create its single tile contact.

---

## Files Changed

| File | Change |
|------|--------|
| `RandomDungeonFighter.GraphicsEngine/Services/Handlers/MiningSwingHandler.cs` | Split hover-tile guard by mode in `ProcessDigSwing` |
| `RandomDungeonFighter.GraphicsEngine.Tests/Services/Handlers/MiningSwingHandlerTest.cs` | Two new tests: OBB path hits tile without hover tile; OBB path returns empty on open space |

---

## What Did Not Change

- `CollectMiningContacts` — underground OBB path was already correct
- `DungeonInteractionController` — passes nullable `hoverTile` through unchanged
- `DungeonMeleeCombatController` — combat swing path untouched
- Surface mining — still requires hover tile (used directly in surface contact branch)
- `WeaponMeleeHitboxBuilder` and `ObbCollision2D` — no changes

---

## Underground Mining Data Flow (after fix)

```
Mouse held (left button)
  -> ProcessDigSwing(mouse, underground=true, hoverTile=null-or-anything)
    -> canSwing = !isMouseOverHud && (underground=true || ...)  => true
    -> PrepareSwingContext  => builds weapon + character state
    -> CollectMiningContacts(ctx, underground=true, default)
        -> WeaponMeleeHitboxBuilder.BuildFromWeaponParts(weapon, grip, facing, reach, ...)
        -> for each hitbox: ObbCollision2D.Intersects(hitbox, solidTile)
        -> returns MiningContactResolution with list of hit tile contacts
    -> ExecuteOrchestratedSwing => damage, part wear, weapon events
    -> per contact: TryDigVoxelAt => mine the tile
    -> HandleMineResult => floating text, erosion mask, material deposit
```
