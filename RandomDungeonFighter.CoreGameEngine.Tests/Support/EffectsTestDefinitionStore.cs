using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Support;

/// <summary>
/// Minimal <see cref="IDefinitionStore"/> with one part bound to test effects.
/// </summary>
internal sealed class EffectsTestDefinitionStore : IDefinitionStore
{
    public const string EffectHostPartId = "part_effect_host";
    public const string OnImpactDamageEffectId = "effect_on_impact_damage";
    public const string OnImpactStatusEffectId = "effect_on_impact_status";

    private readonly StubMaterialDefinitionService _materials = new();
    private readonly Dictionary<DefinitionId, EffectDef> _effects;
    private readonly Dictionary<DefinitionId, PartDef> _parts;

    public EffectsTestDefinitionStore()
    {
        _effects = new Dictionary<DefinitionId, EffectDef>
        {
            [new DefinitionId(OnImpactDamageEffectId)] = new EffectDef(
                new DefinitionId(OnImpactDamageEffectId),
                "On Impact Damage Boost",
                EffectCategory.DamageModifier,
                TriggerType.OnImpact,
                StackingRule.DoesNotStack,
                MaxStacks: 1,
                new EffectMagnitude(Flat: 10, Multiplier: 1.25, ArmorPenetration: 0, Elemental: null),
                Array.Empty<ScalingInput>(),
                ResourceCost: null,
                InstabilityImpact: null),
            [new DefinitionId(OnImpactStatusEffectId)] = new EffectDef(
                new DefinitionId(OnImpactStatusEffectId),
                "On Impact Slow",
                EffectCategory.Status,
                TriggerType.OnImpact,
                StackingRule.StackUpToN,
                MaxStacks: 3,
                new EffectMagnitude(0, 1, 0, null),
                Array.Empty<ScalingInput>(),
                ResourceCost: null,
                InstabilityImpact: null),
        };

        _parts = new Dictionary<DefinitionId, PartDef>
        {
            [new DefinitionId(EffectHostPartId)] = new PartDef(
                new DefinitionId(EffectHostPartId),
                "Effect Host",
                PartCategory.Finishing,
                DefaultWidth: 0.1,
                DefaultHeight: 0.1,
                DefaultDepth: 0.05,
                Anchors: Array.Empty<AnchorDef>(),
                Effects: new[]
                {
                    new EffectBinding(new DefinitionId(OnImpactDamageEffectId)),
                    new EffectBinding(new DefinitionId(OnImpactStatusEffectId)),
                },
                DefaultSprite: null,
                CombatDamageType: WeaponType.Piercing,
                ContactWeight: 1.0),
        };
    }

    public DefinitionVersion DefinitionVersion { get; } = new("test-effects-v1");
    public HardLimitsDef Limits { get; } = DefaultHardLimits.Create();

    public MaterialDef GetMaterial(DefinitionId id) =>
        _materials.GetMaterialById(id) ?? throw new InvalidOperationException($"Material {id.Value} not found");

    public PartDef GetPart(DefinitionId id) =>
        _parts.TryGetValue(id, out var part) ? part : throw new InvalidOperationException($"Part {id.Value} not found");

    public EffectDef GetEffect(DefinitionId id) =>
        _effects.TryGetValue(id, out var effect) ? effect : throw new InvalidOperationException($"Effect {id.Value} not found");

    public SkillDef GetSkill(DefinitionId id) => throw new NotSupportedException();
    public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotSupportedException();
    public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotSupportedException();

    public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
    {
        material = _materials.GetMaterialById(id);
        return material is not null;
    }

    public bool TryGetPart(DefinitionId id, out PartDef part) => _parts.TryGetValue(id, out part!);
    public bool TryGetEffect(DefinitionId id, out EffectDef effect) => _effects.TryGetValue(id, out effect!);
    public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = null!; return false; }
    public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = null!; return false; }
    public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = null!; return false; }

    public IReadOnlyList<MaterialDef> GetAllMaterials() => _materials.GetAllMaterials();
    public IReadOnlyList<PartDef> GetAllParts() => _parts.Values.ToList();
    public IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessingRecipeDef>();
    public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new NotSupportedException();
    public IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessType>();
}
