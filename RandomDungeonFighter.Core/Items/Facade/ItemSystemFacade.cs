using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Combat;
using RandomDungeonFighter.Core.Items.Crafting;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Derived;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Magic;
using RandomDungeonFighter.Core.Items.Persistence;
using RandomDungeonFighter.Core.Items.Persistence.Dto;
using RandomDungeonFighter.Core.Items.Simulation;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Facade
{
    public sealed class ItemSystemFacade : IItemSystemFacade
    {
        private readonly IItemAssemblyService _assembly;
        private readonly IDerivedStatsService _derived;
        private readonly IStructuralStressService _stress;
        private readonly IMagicCollapseService _magicTick;
        private readonly IEffectsEngine _effects;
        private readonly IItemSerializer _serializer;

        public ItemSystemFacade(
            IItemAssemblyService assembly,
            IDerivedStatsService derived,
            IStructuralStressService stress,
            IMagicCollapseService magicTick,
            IEffectsEngine effects,
            IItemSerializer serializer)
        {
            _assembly = assembly;
            _derived = derived;
            _stress = stress;
            _magicTick = magicTick;
            _effects = effects;
            _serializer = serializer;
        }

        public CreateEmptyItemResult CreateEmptyItem(PartInstance rootPart, SchemaVersion schema, DefinitionVersion defsVersion)
            => _assembly.CreateEmptyItem(rootPart, schema, defsVersion);

        public AssemblyResult AttachPart(ItemInstance item, AttachPartRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _assembly.Attach(item, request, defs, validation, ctx);

        public DetachResult Detach(ItemInstance item, EntityId detachRootPartId, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _assembly.Detach(item, detachRootPartId, defs, validation, ctx);

        public AssemblyResult FinalizeItem(ItemInstance item, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _assembly.Finalize(item, defs, validation, ctx);

        public ItemDerivedStats ComputeDerived(ItemInstance item, CharacterInstance? wielder, IDefinitionStore defs)
            => _derived.ComputeItem(item, wielder, defs);

        public EncumbranceDerived ComputeEncumbrance(CharacterInstance character, IEnumerable<ItemInstance> items, IDefinitionStore defs)
            => _derived.ComputeEncumbrance(character, items, defs);

        public StressApplyResult ApplyImpact(ItemInstance item, ImpactRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _stress.ApplyImpact(item, request, defs, validation, ctx);

        public PassiveMagicTickResult TickMagic(ItemInstance item, CharacterInstance wielder, PassiveMagicTickRequest request, IDefinitionStore defs, IValidationService validation, ValidationContext ctx)
            => _magicTick.TickPassiveMagic(item, wielder, request, defs, validation, ctx);

        public EffectsResult ApplyEffects(EffectsContext ctx, IDefinitionStore defs)
            => _effects.ApplyEffects(ctx, defs);

        public ItemInstanceDto SaveItem(ItemInstance item) => _serializer.ToDto(item);
        public ItemInstance LoadItem(ItemInstanceDto dto) => _serializer.FromDto(dto);

        public string SaveItemJson(ItemInstance item, bool indented = true)
            => _serializer.ToJson(_serializer.ToDto(item), indented);

        public ItemInstance LoadItemJson(string json)
        {
            var dto = _serializer.FromJson<ItemInstanceDto>(json);
            return _serializer.FromDto(dto);
        }

        public CharacterSnapshotDto SaveCharacter(CharacterInstance character) => _serializer.ToDto(character);
        public CharacterInstance LoadCharacter(CharacterSnapshotDto dto) => _serializer.FromDto(dto);
    }
}
