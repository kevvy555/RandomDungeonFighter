# Multi-item pickup and floor fixes

## Scope

- Align severed-limb blood drain with scattered `PlacedObject` position (not pre-scatter ballistic coords).
- Per-part floor weapon hit tests (`FloorDropItemPartHitTest`).
- Dungeon key `PartDef`, spawn dimensions, and sprite variant rendering.
- Generic corpse multi-pickup via `IPickupChoiceProvider` + `MultiItemPickupPopup`.
- Armour auto-wear uses `ArmourPartEquipBinding` / `WearableOnBodyParts`, not torso-first order.

## Core

| Area | Files |
|------|--------|
| Pickup choice model | `PickupChoiceEntry`, `PickupChoiceMenu`, `PickupChoiceContext`, `IPickupChoiceProvider` |
| Corpse provider | `CorpsePickupChoiceProvider` |
| Corpse world target | `CorpseLootPickupTarget` returns `NotInRange` (Graphics popup owns acquisition) |
| Weapon hit | `FloorDropItemPartHitTest`, `PlacedItemPickupTarget` |
| Key mass / def | `StubPartDefinitionService` (`key`), `MonsterService` key dims |
| Armour slot | `WorldItemPickupService.TryResolveArmourTargetBodyPart` |

## Graphics

| Area | Files |
|------|--------|
| Popup | `MultiItemPickupPopup` |
| Coordinator | `PickupChoiceCoordinator` |
| Wiring | `ItemPickupHandler`, `DungeonHudController`, `DungeonGameScene.Update` |
| Key sprites | `ItemPartFlatSpritePathResolver`, `ItemPartSpriteResolver.SetItemTagsForBake` |

## UX rules

- One loot entry: immediate pickup, no popup.
- Two or more: popup at click; row click, Take All, close on mouse leave bounds.

## Tests

- `FloorDropItemPartHitTestTest`
- `CorpsePickupChoiceProviderTest`
- `DungeonKeyMassTest`
- `ItemPartFlatSpritePathResolverKeyTest`
- `WorldItemPickupServiceTest.TryAcquireItem_EquipsGreaveOnUpperLeg_NotTorso`
- `FloorDropDisplayMetricsTest` (key minimum floor size)
- `ItemVisualCacheKeyTest` (KeyGraphic tag hashing)
- `PlayerMeleeSwingEligibilityTest`
- `SeveredLimbDisplaySizeTest`, `SeveredLimbLaunchPhysicsTest`

## Gore / floor render order (manual)

1. Sever a limb: blood pool draws under the landed part sprite.
2. Move the player: limb drip particles stay on the part, not on the player.
3. Limb lands only on walkable tiles (not inside rock).
