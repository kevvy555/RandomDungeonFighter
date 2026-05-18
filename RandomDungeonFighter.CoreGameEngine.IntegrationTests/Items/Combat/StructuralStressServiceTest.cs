using System;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Magic;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Combat;

[TestFixture]
public sealed class StructuralStressServiceTest
{
    private static StubDefinitionStore CreateDefs()
        => new(new StubPartDefinitionService(), new StubMaterialDefinitionService());

    [Test]
    public void ApplyImpact_UsesForcedContact_NotRandomJoint()
    {
        var defs = CreateDefs();
        var (item, rootId, headId) = BuildPickaxe(defs);
        var stress = CreateStressService(defs);
        var wielderId = EntityId.New();
        var ctx = new ValidationContext(GameMode.PvE, defs.DefinitionVersion, defs.Limits, ValidationScope.Runtime);

        var request = new ImpactRequest(
            wielderId, item.ItemId,
            100, 100, 0,
            StrikeIntensity: 1.0,
            TargetHardnessMultiplier: 0.3,
            ContactSelectionRoll: 99999,
            IsHeavyStrike: false,
            ContactPartId: headId,
            WielderStrength: 50,
            ImpactMode: WeaponImpactMode.Mining);

        var result = stress.ApplyImpact(item, request, defs, new ValidationService(), ctx);

        Assert.That(result.Resolution.ContactPartId, Is.EqualTo(headId));
        var jointKey = ConnectionKey.Of(item.Connections.First(c => c.ChildPartId.Equals(headId)));
        Assert.That(item.StressState.ConnectionStress.ContainsKey(jointKey), Is.True);
    }

    [Test]
    public void ApplyImpact_AccumulatesDamage_BeforeDetach()
    {
        var defs = CreateDefs();
        var tuning = new CombatTuning { JointCapacityScale = 1000, MiningJointDamageScale = 0.0024 };
        var (item, _, headId) = BuildPickaxe(defs);
        var stress = CreateStressService(defs, tuning);
        var wielderId = EntityId.New();
        var ctx = new ValidationContext(GameMode.PvE, defs.DefinitionVersion, defs.Limits, ValidationScope.Runtime);

        var request = new ImpactRequest(
            wielderId, item.ItemId,
            100, 100, 0,
            StrikeIntensity: 1.0,
            TargetHardnessMultiplier: 0.3,
            ContactSelectionRoll: 0,
            IsHeavyStrike: false,
            ContactPartId: headId,
            WielderStrength: 50,
            ImpactMode: WeaponImpactMode.Mining);

        var r1 = stress.ApplyImpact(item, request, defs, new ValidationService(), ctx);
        Assert.That(r1.Resolution.JointFailed, Is.False);

        var jointKey = ConnectionKey.Of(item.Connections.First(c => c.ChildPartId.Equals(headId)));
        var afterOne = r1.Item.StressState.ConnectionStress[jointKey];
        Assert.That(afterOne, Is.GreaterThan(0));

        var r2 = stress.ApplyImpact(r1.Item, request, defs, new ValidationService(), ctx);
        Assert.That(r2.Item.StressState.ConnectionStress[jointKey], Is.GreaterThan(afterOne));
    }

    [Test]
    public void ConnectionStress_RoundTripsThroughItemDto()
    {
        var defs = CreateDefs();
        var (item, _, headId) = BuildPickaxe(defs);
        var key = ConnectionKey.Of(item.Connections.First(c => c.ChildPartId.Equals(headId)));
        item.StressState.ConnectionStress[key] = 42.5;

        var dto = item.ToDto();
        var restored = dto.ToDomain(defs);

        Assert.That(restored.StressState.ConnectionStress[key], Is.EqualTo(42.5).Within(1e-6));
    }

    private static StructuralStressService CreateStressService(IDefinitionStore defs, CombatTuning? tuning = null)
    {
        var materials = new MaterialAggregationService();
        var derived = new DerivedStatsService(materials);
        var impact = new CombatContactPartSelector();
        var detach = new DetachmentService();
        var lifeforce = new LifeforceService();
        var reinforce = new MagicalReinforcementService(materials, lifeforce);
        var dep = new MagicDependencyService();
        return new StructuralStressService(impact, derived, materials, detach, reinforce, dep, tuning);
    }

    private static (ItemInstance item, EntityId rootId, EntityId headId) BuildPickaxe(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var headId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);

        item.Parts[rootId] = new ItemPartComponent(
            rootId, new DefinitionId("part_root"), new DefinitionId("mat_wood_oak"),
            mq: 50, aq: 50,
            Transform3D.Identity,
            new DurabilityState(1), new InstabilityState(0),
            width: 0.1, height: 0.1, depth: 0.1);

        item.Parts[headId] = new ItemPartComponent(
            headId, new DefinitionId("part_child"), new DefinitionId("mat_iron"),
            mq: 50, aq: 50,
            new Transform3D(0, 1, 0, 0, 1, 1, 1),
            new DurabilityState(1), new InstabilityState(0),
            width: 0.1, height: 0.1, depth: 0.1);

        item.Connections.Add(new ConnectionInstance(rootId, headId, AnchorKind.Major, "slot0"));
        return (item, rootId, headId);
    }
}
