using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Simulation;

[TestFixture]
public sealed class EffectsEngineTest
{
    [Test]
    public void ApplyEffects_OnImpact_applies_damage_modifier_for_bound_effect()
    {
        var defs = new EffectsTestDefinitionStore();
        var engine = new EffectsEngine();
        var item = CreateItemWithEffectHost(defs);
        var source = new MinimalCreatureStats(EntityId.New()) { LifeforceMax = 100 };
        var target = new MinimalCreatureStats(EntityId.New());
        var ctx = new EffectsContext(
            Trigger: TriggerType.OnImpact,
            Tick: 1,
            SourceItem: item,
            SourceCharacter: source,
            TargetCharacter: target,
            ContactPartId: item.RootPartId,
            BaseDamage: 100,
            StrikeIntensity: 1,
            AmplificationMagnitude: 0,
            EdgeMass: 0,
            Leverage: 0,
            InstabilityLevel: 0,
            HandlingRatio: 1,
            ComplexityScore: 0,
            MaterialQuality: 50,
            AssemblyQuality: 50);

        var result = engine.ApplyEffects(ctx, defs);

        Assert.Multiple(() =>
        {
            // Flat 10 + (BaseDamage * 1.25 - BaseDamage) = 35 for BaseDamage 100.
            Assert.That(result.DamageModifierDelta, Is.EqualTo(35).Within(1e-6),
                "Damage modifier flat and multiplier should increase effective damage.");
            Assert.That(result.Events.Any(e => e.EventType == "EFFECT_ELEMENTAL_OVERLAY"), Is.False);
        });
    }

    [Test]
    public void ApplyEffects_OnImpact_ignores_effects_with_different_trigger()
    {
        var defs = new EffectsTestDefinitionStore();
        var engine = new EffectsEngine();
        var item = CreateItemWithEffectHost(defs);
        var ctx = new EffectsContext(
            Trigger: TriggerType.Passive,
            Tick: 1,
            SourceItem: item,
            SourceCharacter: new MinimalCreatureStats(EntityId.New()),
            TargetCharacter: new MinimalCreatureStats(EntityId.New()),
            ContactPartId: item.RootPartId,
            BaseDamage: 100,
            StrikeIntensity: 0,
            AmplificationMagnitude: 0,
            EdgeMass: 0,
            Leverage: 0,
            InstabilityLevel: 0,
            HandlingRatio: 1,
            ComplexityScore: 0,
            MaterialQuality: 50,
            AssemblyQuality: 50);

        var result = engine.ApplyEffects(ctx, defs);

        Assert.That(result.DamageModifierDelta, Is.EqualTo(0));
        Assert.That(result.StatusChanges, Is.Empty);
    }

    [Test]
    public void ApplyEffects_OnImpact_applies_status_from_bound_effect()
    {
        var defs = new EffectsTestDefinitionStore();
        var engine = new EffectsEngine();
        var item = CreateItemWithEffectHost(defs);
        var targetId = EntityId.New();
        var ctx = new EffectsContext(
            Trigger: TriggerType.OnImpact,
            Tick: 2,
            SourceItem: item,
            SourceCharacter: new MinimalCreatureStats(EntityId.New()),
            TargetCharacter: new MinimalCreatureStats(targetId),
            ContactPartId: item.RootPartId,
            BaseDamage: 0,
            StrikeIntensity: 0,
            AmplificationMagnitude: 0,
            EdgeMass: 0,
            Leverage: 0,
            InstabilityLevel: 0,
            HandlingRatio: 1,
            ComplexityScore: 0,
            MaterialQuality: 50,
            AssemblyQuality: 50);

        var result = engine.ApplyEffects(ctx, defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.StatusChanges, Has.Count.EqualTo(1));
            Assert.That(result.StatusChanges[0].TargetId, Is.EqualTo(targetId));
            Assert.That(result.Events.Any(e => e.EventType == "STATUS_APPLIED"), Is.True);
        });
    }

    private static ItemInstance CreateItemWithEffectHost(EffectsTestDefinitionStore defs)
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root,
            new DefinitionId(EffectsTestDefinitionStore.EffectHostPartId),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);
        return item;
    }
}
