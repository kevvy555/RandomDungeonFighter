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
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistance.Snapshots;

namespace RandomDungeonFighter.CoreGameEngine.Items.Facade
{
    /// <summary>
    /// Thin orchestration layer: exposes a minimal, stable API surface for gameplay and tooling.
    /// It delegates to the underlying services; it does not change gameplay rules.
    /// </summary>
    public interface IItemSystemFacade
    {
        // Assembly lifecycle
        CreateEmptyItemResult CreateEmptyItem(ItemPartComponent rootPart, SchemaVersion schema, DefinitionVersion defsVersion);
        AssemblyResult AttachPart(ItemInstance item, AttachPartRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);
        DetachResult Detach(ItemInstance item, EntityId detachRootPartId, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);
        AssemblyResult FinalizeItem(ItemInstance item, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        // Query / derived
        ItemDerivedStats ComputeDerived(ItemInstance item, ICreatureStats? wielder, IDefinitionStore defs);
        EncumbranceDerived ComputeEncumbrance(ICreatureStats character, IEnumerable<ItemInstance> items, IDefinitionStore defs);

        // Combat / stress (legacy single-service access)
        StressApplyResult ApplyImpact(ItemInstance item, ImpactRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        // Combat resolution (character-vs-character)
        AttackResult ResolveAttack(AttackContext ctx, IDefinitionStore defs, IValidationService validation);

        // Combat resolution (universal — IDamageable target)
        UniversalAttackResult ResolveUniversalAttack(UniversalAttackContext ctx, IDefinitionStore defs);

        // Durability
        DurabilityWearResult ApplyDurabilityWear(ItemInstance item, DurabilityWearRequest request, IDefinitionStore defs);

        // Stamina
        bool CanAffordStamina(ICreatureStats character, double amount);
        void DrainStamina(ICreatureStats character, double amount);
        void RegenerateStamina(ICreatureStats character, double deltaSeconds);

        // Magic tick
        PassiveMagicTickResult TickMagic(ItemInstance item, ICreatureStats wielder, PassiveMagicTickRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        // Effects
        EffectsResult ApplyEffects(EffectsContext ctx, IDefinitionStore defs);

        // Persistence
        ItemDto SaveItem(ItemInstance item);
        ItemInstance LoadItem(ItemDto dto);
        string SaveItemJson(ItemInstance item, bool indented = true);
        ItemInstance LoadItemJson(string json);

        CharacterSnapshotDto SaveCharacter(ICreatureStats character);
        ICreatureStats LoadCharacter(CharacterSnapshotDto dto);
    }
}
