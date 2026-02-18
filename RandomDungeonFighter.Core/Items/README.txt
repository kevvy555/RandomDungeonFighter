RandomDungeonFighter.Core.Items - Initial Contracts + DTOs

Drop the /Items folder into your RandomDungeonFighter.Core project.

Key namespaces:
- RandomDungeonFighter.Core.Items.Definitions
- RandomDungeonFighter.Core.Items.Instances
- RandomDungeonFighter.Core.Items.Crafting
- RandomDungeonFighter.Core.Items.Validation
- RandomDungeonFighter.Core.Items.Derived
- RandomDungeonFighter.Core.Items.Simulation
- RandomDungeonFighter.Core.Items.Persistence (DTOs in .Persistence.Dto, mapping in .Persistence.Mapping)

Notes:
- DTOs are intended as your JSON schema layer.
- Domain instances are runtime objects.
- Mapping files provide deterministic ordering during save.


=== vNext Additions ===
- ItemAssemblyService (IItemAssemblyService implementation)
- ValidationService (IValidationService implementation)
- AssemblyGraphUtils (deterministic traversal helpers)
- CharacterInstance (minimal type required by IValidationService)


=== vNext6 Additions ===
- ItemMagicState runtime state
- Magic dependency tracking (IMagicDependencyService)
- Passive drain + collapse (IMagicCollapseService)
- Structural stress now marks joints magic-dependent when reinforcement is required


=== vNext7 Additions ===
- EffectsEngine (restrained deterministic implementation)
- Expanded EffectsContext (all approved scaling axes)
- EffectsContextBuilder helper
- StatusEffectMaintenance helper
- Fixed Definitions/PartDef.cs (AnchorDef restored)


=== vNext8 Additions ===
- Persistence DTOs for ItemInstance/Part/Connection/Status/Character snapshot
- IItemSerializer + ItemSerializer (System.Text.Json)
- PvPCombatSnapshotDto for host-authoritative sync
- ItemsSchemaInfo.CurrentSchemaVersion


=== vNext9 Additions ===
- IItemSystemFacade + ItemSystemFacade
- ItemSystemFacadeFactory.CreateDefault() for simple non-DI wiring
