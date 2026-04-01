# Character

**Status:** In Review
**Last Updated:** 2025-07-14

## Overview

A Character is a player-controlled actor and the player's avatar in the game world. Characters are persisted across sessions carrying health, lifeforce, stamina, inventory, equipment, and a raw material bag. Distinct from AI Agents by `CharacterKind.Player` and a richer data model.

Managed by `CharacterService` (CoreGameEngine). In-world presence is a lightweight `CharacterEntity` holding position and collision data only.

## Core Concepts

- **Race:** `CharacterRace` enum - Human, Elf, Dwarf. No mechanical differentiation found in code currently.
- **Class:** `CharacterClass` enum - Warrior, Wizard. No mechanical differentiation found in code currently.
- **Kind:** `CharacterKind.Player` - distinguishes from `Monster` kind used by agents.
- **Active character:** `CharacterService` tracks one `CurrentCharacter` per session.
- **Permadeath:** `IsDead` flag. Dead characters cannot be set as active.
- **CharacterEntity:** Lightweight in-world object (position + collision radius only). Created from Character via `WorldAdapter`.
- **CharacterInstance:** Minimal Items-subsystem projection for crafting/validation. Synced via `ToItemsCharacter()` / `UpdateFromItemsCharacter()`.

## Behaviour

### Creation
- `CharacterService.CreateAsync(name)` creates a character with `MaxHealth` randomised 50-150, `Health` = `MaxHealth`, `HealthRegenPerSecond` = 1f, `Kind` = Player, all other stats at defaults.
- Immediately persisted to the character store.

### Selection
- `CharacterSelectionController` manages the character list and UI state (Neutral / Create / Edit modes).
- First selection seeds `MaterialBag` if empty (iron/gold ingots, oak wood, ores - randomised MQ and Yield).
- First selection equips a short blade on a handle in `MainHand` if slot is empty.
- `CharacterService.SetCurrentCharacter()` activates a character for the session.

### Movement
- `CharacterMovement.Step()` moves the player each frame via `InputState`.**
- **Facing-angle mode** (dungeon): W/S = forward/backward along facing; Q/E = strafe. `FacingAngle` in radians, 0 = up (-Y), clockwise.
- **Legacy mode** (menus): arrow keys = cardinal movement.
- Applied via `SegmentWorld.MoveWithSlide()` - collision and slide resolved there.
- Speed (`speedTilesPerSecond`) is a call-site parameter, not stored on Character.

### Damage and Death
- Implements `IDamageable` (`DamageableKind.Character`).
- `ApplyDamage(amount)`: reduces Health; at 0 sets Health=0, IsActive=false, IsDead=true.
- `IsTargetable` = `IsActive && Health > 0`.
- `SurfaceHardness` resolved from `BodyMaterialId` via `IDefinitionStore` (material StructuralStrength). Falls back to Strength. Must call `ResolveSurfaceHardness(defs)` explicitly after construction.

### Lifeforce Regeneration
- `RegenerateLifeforceFromEssence(deltaSeconds)` consumes Essence to regen LifeforceCurrent up to LifeforceMax at LifeforceRegenPerSecond rate.

### Inventory and Equipment
- `Inventory` holds EntityId item references; actual `ItemInstance` objects live in `ItemStorageService`.
- `Equipment` manages slot-based items (`EquipmentSlot` enum, e.g. MainHand).
- All mutations go through `CommandDispatcher`: AddItemToInventoryCommand, RemoveItemFromInventoryCommand, StoreItemCommand, EquipItemCommand, UnequipItemCommand.

### Material Bag
- `MaterialBag` (List<MaterialStack>) holds raw mined resources before processing.
- `AddMaterial()` merges stacks with identical MaterialId, MQ, AND Yield. Different Yields stay separate.
- `RemoveMaterial()` decrements quantity; removes stack when <= 0.001.

### Persistence
- Serialised via `CharacterDto` to JSON through `ICharacterStore`.
- `SaveCurrentCharacterAsync()` upserts the current character in `CharactersDocument`.
- `DAL.Models.Characters.Character` (Guid Id + Name only) is a legacy web model - separate from the CoreGameEngine model.

## Data Model

### Character (CoreGameEngine/Models/Character.cs)

| Property | Type | Default | Notes |
|----------|------|---------|-------|
| `Id` | EntityId | - | Stable identity |
| `Name` | string | - | Player-given name |
| `Race` | CharacterRace | Human | Human, Elf, Dwarf |
| `Class` | CharacterClass | Warrior | Warrior, Wizard |
| `Kind` | CharacterKind | Player | Distinguishes from Monster |
| `BaseDamage` | float | 25f | Base melee damage |
| `Health` | float | =MaxHealth | Set at creation |
| `MaxHealth` | float | Rng 50-150 | Randomised at creation |
| `HealthRegenPerSecond` | float | 1f | Regen rate |
| `IsDead` | bool | false | Permadeath flag |
| `IsActive` | bool | - | Set false on death |
| `BodyMaterialId` | DefinitionId | mat_flesh | Drives SurfaceHardness |
| `VisionRange` | float | 20f | Tiles |
| `VisionArcDegrees` | float | 120f | FOV cone |
| `FacingAngle` | float | 0f | Radians, 0=up, CW |
| `LifeforceCurrent` | double | 100.0 | Current magical energy |
| `LifeforceMax` | double | 100.0 | Max magical energy |
| `LifeforceRegenPerSecond` | double | 1.0 | Fuelled by Essence |
| `StaminaCurrent` | double | 100.0 | Current stamina |
| `StaminaMax` | double | 100.0 | Max stamina |
| `StaminaRegenPerSecond` | double | 5.0 | Stamina regen rate |
| `Essence` | double | 0.0 | Consumed to regen Lifeforce |
| `CurrentCarryMass` | double | 0.0 | Encumbrance |
| `MaxCarryMass` | double | 100.0 | Max carry |
| `Strength` | double | 10.0 | SurfaceHardness fallback |
| `Dexterity` | double | 10.0 | - |
| `Intelligence` | double | 10.0 | - |
| `CraftingSkill` | double | 5.0 | - |
| `Inventory` | Inventory | new() | Item ID references |
| `Equipment` | Equipment | new() | Slot-based equipped items |
| `MaterialBag` | IReadOnlyList<MaterialStack> | empty | Raw mined resources |

### CharacterEntity (CoreGameEngine/World/CharacterEntity.cs)

| Property | Type | Default | Notes |
|----------|------|---------|-------|
| `Id` | EntityId | - | Matches Character.Id |
| `Position` | SpatialCoordinate | - | Segment address + local offset |
| `X`, `Y` | float | - | Local position delegates |
| `CollisionRadius` | float | 0.35f | Collision system |

### CharacterInstance (Items subsystem projection)

Minimal bridge for crafting/validation. Fields: Lifeforce, Stamina, Essence, Encumbrance, Strength, Dexterity, Intelligence, CraftingSkill. Synced from Character before items operations; synced back after.

## Rules & Constraints

- Dead characters (`IsDead = true`) cannot be set as the active character.
- `ApplyDamage` is a no-op if `!IsTargetable` or `amount <= 0`.
- Lifeforce regen only occurs when `Essence > 0` and `LifeforceCurrent < LifeforceMax`.
- Material stack merging requires identical MaterialId, MQ, AND Yield — different Yields stay separate.
- MaxHealth is randomised (50-150) at creation — no race/class modifier applied in code currently.
- BaseDamage (25f default) is stored on Character but the damage formula lives in the combat system.
- `ResolveSurfaceHardness(defs)` must be called explicitly after construction — not automatic.

## Open Questions

- **Race/Class mechanics:** Stored but no mechanical differentiation found in code. Stat modifiers or ability unlocks planned?
- **Health regen tick:** `HealthRegenPerSecond` stored but no tick application found in Character.cs or CharacterService. Where is it applied?
- **Stamina regen tick:** Same question for `StaminaRegenPerSecond`.
- **Movement speed:** Not stored on Character — passed as a call-site parameter. Where is the authoritative value defined?
- **`IsActive` declaration:** Used in `IsTargetable` and set on death but not visible in Character.cs property list — likely on a base class.
- **DTO forward-compat fields:** `CharacterDto.Attributes.MagicalAttribute` and `CharacterDto.Crafting.Aptitudes` have no matching Character fields. Placeholders or planned features?

## Cross-References

- [Inventory](../Inventory/Inventory.md) - inventory and equipment slots
- [Core Combat](../Combat/CoreCombat/CoreCombat.md) - damage, BaseDamage, SurfaceHardness
- [Lifeforce](../../Magic/Lifeforce/Lifeforce.md) - lifeforce and Essence system
- [AgentAI](../Agent/AgentAI/AgentAI.md) - contrast with AI-controlled actors
- [Spawning](../Agent/Spawning/Spawning.md) - CharacterEntity world entry
- [Segment](../../Location/Region/Segment/Segment.md) - SpatialCoordinate and SegmentWorld
