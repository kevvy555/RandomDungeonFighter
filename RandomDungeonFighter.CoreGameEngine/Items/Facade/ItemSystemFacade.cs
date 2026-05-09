using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Snapshots;

namespace RandomDungeonFighter.CoreGameEngine.Items.Facade
{
    public sealed class ItemSystemFacade : IItemSystemFacade
    {
        private readonly IItemAssemblyService _assembly;
        private readonly IDerivedStatsService _derived;
        private readonly IStructuralStressService _stress;
        private readonly IMagicCollapseService _magicTick;
        private readonly IEffectsEngine _effects;
        private readonly IItemSerializer _serializer;
        private readonly ICombatResolutionService _combat;
        private readonly IDurabilityService _durability;
        private readonly IStaminaService _stamina;

        public ItemSystemFacade(
            IItemAssemblyService assembly,
            IDerivedStatsService derived,
            IStructuralStressService stress,
            IMagicCollapseService magicTick,
            IEffectsEngine effects,
            IItemSerializer serializer,
            ICombatResolutionService combat,
            IDurabilityService durability,
            IStaminaService stamina)
        {
            _assembly = assembly;
            _derived = derived;
            _stress = stress;
            _magicTick = magicTick;
            _effects = effects;
            _serializer = serializer;
            _combat = combat;
            _durability = durability;
            _stamina = stamina;
        }

        public CreateEmptyItemResult CreateEmptyItem(ItemPartComponent rootPart, SchemaVersion schema, DefinitionVersion defsVersion)
            => _assembly.CreateEmptyItem(rootPart, schema, defsVersion);

        public AssemblyResult AttachPart(ItemInstance item, AttachPartRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _assembly.Attach(item, request, defs, validation, ctx);

        public DetachResult Detach(ItemInstance item, EntityId detachRootPartId, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _assembly.Detach(item, detachRootPartId, defs, validation, ctx);

        public AssemblyResult FinalizeItem(ItemInstance item, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _assembly.Finalize(item, defs, validation, ctx);

        public ItemDerivedStats ComputeDerived(ItemInstance item, ICreatureStats? wielder, IDefinitionStore defs)
            => _derived.ComputeItem(item, wielder, defs);

        public EncumbranceDerived ComputeEncumbrance(ICreatureStats character, IEnumerable<ItemInstance> items, IDefinitionStore defs)
            => _derived.ComputeEncumbrance(character, items, defs);

        public StressApplyResult ApplyImpact(ItemInstance item, ImpactRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _stress.ApplyImpact(item, request, defs, validation, ctx);

        public AttackResult ResolveAttack(AttackContext ctx, IDefinitionStore defs, IValidationService validation)
            => _combat.ResolveAttack(ctx, defs, validation);

        public UniversalAttackResult ResolveUniversalAttack(UniversalAttackContext ctx, IDefinitionStore defs)
            => _combat.ResolveUniversalAttack(ctx, defs);

        public DurabilityWearResult ApplyDurabilityWear(ItemInstance item, DurabilityWearRequest request, IDefinitionStore defs)
            => _durability.ApplyWear(item, request, defs);

        public bool CanAffordStamina(ICreatureStats character, double amount)
            => _stamina.CanAfford(character, amount);

        public void DrainStamina(ICreatureStats character, double amount)
            => _stamina.Drain(character, amount);

        public void RegenerateStamina(ICreatureStats character, double deltaSeconds)
            => _stamina.Regenerate(character, deltaSeconds);

        public PassiveMagicTickResult TickMagic(ItemInstance item, ICreatureStats wielder, PassiveMagicTickRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _magicTick.TickPassiveMagic(item, wielder, request, defs, validation, ctx);

        public EffectsResult ApplyEffects(EffectsContext ctx, IDefinitionStore defs)
            => _effects.ApplyEffects(ctx, defs);

        public ItemDto SaveItem(ItemInstance item) => _serializer.ToDto(item);
        public ItemInstance LoadItem(ItemDto dto) => _serializer.FromDto(dto);

        public string SaveItemJson(ItemInstance item, bool indented = true)
            => _serializer.ToJson(_serializer.ToDto(item), indented);

        public ItemInstance LoadItemJson(string json)
        {
            var dto = _serializer.FromJson<ItemDto>(json);
            return _serializer.FromDto(dto);
        }

        public CharacterSnapshotDto SaveCharacter(ICreatureStats character) => _serializer.ToDto(character);
        public ICreatureStats LoadCharacter(CharacterSnapshotDto dto) => _serializer.FromDto(dto);
    }
}
