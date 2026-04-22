# Analysis 3 — Why Doesn't the Player Bleed or Lose Limbs?

## Short Answer

The Core wound and bleed systems are **fully wired for the player** and work correctly. The player does bleed. The player's limbs do get marked as severed internally. The gap is entirely in `DungeonGameScene.cs` — after a monster attack resolves, nobody reads `character.RecentlySeveredParts`, so no visual limb-fly-off projectile is ever spawned.

---

## What Already Works

| Feature | Status | Where It Is Wired |
|---|---|---|
| Player is generated with body parts | Working | `CharacterSelectionController.GenerateBodyParts` → `character.SetBodyParts()` |
| Damage routes through the wound system | Working | `CreatureEntity.ApplyDamage` → `WoundService.ApplyWound` (when body parts exist) |
| Wounds accumulate and escalate | Working | `WoundService`: Scratch → Cut → DeepWound → Severed |
| Bleeding drains blood per tick | Working | `_playerBleedService.Update(character, deltaTime)` runs every frame in `DungeonGameScene` |
| Death from blood loss | Working | `BleedService` kills creature when blood reaches zero |
| Severed parts tracked on the character | Working | `CreatureEntity._recentlySeveredParts` is populated by `ApplyDamage` |
| Blood splatters at player position on hit | Working | `DungeonGameScene` lines ~2975–2985 add splatters after `character.ApplyDamage` |

---

## The Single Gap — Monster Attack Handler Does Not Spawn Limb Projectiles

Compare the two combat code paths:

### Player Attacks Monster (works fully)

```
MonsterService.TryPlayerAttackMonster()
  → monster.ApplyDamage(damage)
  → collects monster.RecentlySeveredParts
  → returns SeveredParts list in AttackMonsterResult
  → DungeonGameScene.TryPlayerAttackMonster()
      → foreach severed part: _severedLimbMgr.Spawn(...)
      → limb flies through the air
      → OnLanded: DroppedLimb added to floor
```

### Monster Attacks Player (broken)

```
character.ApplyDamage(damage)
  → WoundService fires
  → wounds accumulate
  → parts may be severed
  → character.RecentlySeveredParts gets populated
  → ❌ DungeonGameScene never reads character.RecentlySeveredParts
  → ❌ No SeveredLimbProjectile is ever spawned
  → The part silently disappears
```

The monster attack handler in `DungeonGameScene` (around line 2985) calls `character.ApplyDamage(damage)` and then adds blood splatters — but it never checks whether a limb was severed.

---

## Wound Severity Thresholds (for reference)

From `WoundService.cs`:

| Severity | Threshold |
|---|---|
| Scratch | Damage < 10% of part max HP |
| Cut | Damage < 30% of part max HP |
| DeepWound | Damage >= 30% of part max HP |
| Severed | Single hit >= 5000% of part max HP, or two DeepWounds on the same part |

A normal monster attack at the default damage values will typically produce Cuts and DeepWounds. Actual severance currently requires either extreme damage or accumulation of two DeepWounds.

---

## What Needs to Change

### Fix 1 — Spawn Visual Limb Projectiles When Player Parts Are Severed

In `DungeonGameScene`, after `character.ApplyDamage(damage)` in the monster attack handler, add the same check that exists for monster deaths:

```csharp
// After: character.ApplyDamage(damage)
// Add:
var playerSevered = character.RecentlySeveredParts;
if (playerSevered is { Count: > 0 })
{
    var playerSeg = _world.Player.Position.Segment;
    var playerSegSize = _sessionController.Session.Config.SegmentSizeTiles;
    var playerAbsX = (float)(playerSeg.SegX * playerSegSize + _world.Player.X);
    var playerAbsY = (float)(playerSeg.SegY * playerSegSize + _world.Player.Y);

    // Direction: away from the attacking monster toward the player's edge
    // (opposite to monster->player direction)
    var dirX = playerAbsX - attacker.WorldX;
    var dirY = playerAbsY - attacker.WorldY;
    var dirLen = MathF.Sqrt(dirX * dirX + dirY * dirY);
    if (dirLen > 0.01f) { dirX /= dirLen; dirY /= dirLen; }
    else { dirX = 1f; dirY = 0f; }

    var playerScreenX = _world.Player.X * _tileSize - _cameraPx.X;
    var playerScreenY = _world.Player.Y * _tileSize - _cameraPx.Y;

    foreach (var limb in playerSevered)
    {
        _severedLimbMgr.Spawn(
            playerScreenX, playerScreenY,
            limb.PartType, limb.Mass, limb.DamageDealt,
            dirX, dirY,
            playerAbsX, playerAbsY,
            depthLevel, character.DungeonIndex,
            _tileSize);

        _floatingTextMgr.Spawn($"{limb.PartType} severed!",
            new Vector2(playerScreenX, playerScreenY - 20f), lifetime: 1.5f);
    }
}
```

### Fix 2 — Add a Bleeding Trail for the Player

Monsters emit a blood decal trail every 0.25 seconds in `MonsterService`. The player bleeds silently — health ticks down but no blood trail appears. Adding a similar trail makes the system feel consistent and gives the player visual feedback that they are losing blood:

```csharp
// In DungeonGameScene Update, after _playerBleedService.Update(character, deltaTime)
if (character.IsBleedingActively)
{
    _playerBleedTrailTimer -= deltaTime;
    if (_playerBleedTrailTimer <= 0f)
    {
        _playerBleedTrailTimer = 0.25f;
        _monsterService?.AddBloodSplatter(playerAbsX, playerAbsY, depthLevel, dungeonIndex);
    }
}
```

### Fix 3 — Consider Gameplay Balance Tuning

Player limb loss is mechanically severe and currently set to the same thresholds as monsters. Options to consider before enabling:

| Approach | Effect |
|---|---|
| Raise severed threshold for player | Harder to lose limbs (more forgiving) |
| Add limb loss notification UI | Clear feedback when a limb is lost |
| Add a "shock" stagger state | Brief movement penalty instead of instant loss |
| Allow limb reattachment (long-term) | Via healing magic, crafting, or a surgeon NPC |

---

## Summary

The player wound and bleed pipeline is complete and correct at the Core level. One missing block of code in `DungeonGameScene`'s monster attack handler — a `foreach` over `character.RecentlySeveredParts` mirroring what already exists for monsters — is all that is needed to make player limb loss fully functional visually. Everything else (wound tracking, blood drain, death from blood loss) is already live.
