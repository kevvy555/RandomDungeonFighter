using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Facade
{
    /// <summary>
    /// Thin orchestration layer: exposes a minimal, stable API surface for gameplay and tooling.
    /// It delegates to the underlying services; it does not change gameplay rules.
    /// </summary>
    public interface IItemSystemFacade
    {
        // Assembly lifecycle
        CreateEmptyItemResult CreateEmptyItem(PartInstance rootPart, SchemaVersion schema, DefinitionVersion defsVersion);
        AssemblyResult AttachPart(ItemInstance item, AttachPartRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);
        DetachResult Detach(ItemInstance item, EntityId detachRootPartId, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);
        AssemblyResult FinalizeItem(ItemInstance item, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        // Query / derived
        ItemDerivedStats ComputeDerived(ItemInstance item, CharacterInstance? wielder, IDefinitionStore defs);
        EncumbranceDerived ComputeEncumbrance(CharacterInstance character, IEnumerable<ItemInstance> items, IDefinitionStore defs);

        // Combat / stress
        StressApplyResult ApplyImpact(ItemInstance item, ImpactRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        // Magic tick
        PassiveMagicTickResult TickMagic(ItemInstance item, CharacterInstance wielder, PassiveMagicTickRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        // Effects
        EffectsResult ApplyEffects(EffectsContext ctx, IDefinitionStore defs);

        // Persistence
        ItemInstanceDto SaveItem(ItemInstance item);
        ItemInstance LoadItem(ItemInstanceDto dto);
        string SaveItemJson(ItemInstance item, bool indented = true);
        ItemInstance LoadItemJson(string json);

        CharacterSnapshotDto SaveCharacter(CharacterInstance character);
        CharacterInstance LoadCharacter(CharacterSnapshotDto dto);
    }
}
