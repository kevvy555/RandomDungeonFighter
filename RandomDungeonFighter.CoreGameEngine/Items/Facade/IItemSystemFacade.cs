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
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Snapshots;

namespace RandomDungeonFighter.CoreGameEngine.Items.Facade
{
    public interface IItemSystemFacade
    {
        CreateEmptyItemResult CreateEmptyItem(ItemPartComponent rootPart, SchemaVersion schema, DefinitionVersion defsVersion);
        AssemblyResult AttachPart(ItemInstance item, AttachPartRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);
        DetachResult Detach(ItemInstance item, EntityId detachRootPartId, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);
        AssemblyResult FinalizeItem(ItemInstance item, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        ItemDerivedStats ComputeDerived(ItemInstance item, ICreatureStats? wielder, IDefinitionStore defs);
        EncumbranceDerived ComputeEncumbrance(ICreatureStats character, IEnumerable<ItemInstance> items, IDefinitionStore defs);

        StressApplyResult ApplyImpact(ItemInstance item, ImpactRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        DurabilityWearResult ApplyDurabilityWear(ItemInstance item, DurabilityWearRequest request, IDefinitionStore defs);

        bool CanAffordStamina(ICreatureStats character, double amount);
        void DrainStamina(ICreatureStats character, double amount);
        void RegenerateStamina(ICreatureStats character, double deltaSeconds);

        PassiveMagicTickResult TickMagic(ItemInstance item, ICreatureStats wielder, PassiveMagicTickRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx);

        EffectsResult ApplyEffects(EffectsContext ctx, IDefinitionStore defs);

        ItemDto SaveItem(ItemInstance item);
        ItemInstance LoadItem(ItemDto dto);
        string SaveItemJson(ItemInstance item, bool indented = true);
        ItemInstance LoadItemJson(string json);

        CharacterSnapshotDto SaveCharacter(ICreatureStats character);
        ICreatureStats LoadCharacter(CharacterSnapshotDto dto);
    }
}
