using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Animation;

[TestFixture]
public sealed class GripAssessmentServiceTest
{
    [Test]
    public void Assess_null_weapon_returns_null()
    {
        var creature = CreatureWithHands();
        var sut = new GripAssessmentService();

        Assert.That(sut.Assess(creature, weapon: null), Is.Null);
    }

    [Test]
    public void Assess_creature_without_hands_returns_null()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        });
        var weapon = BuildLightWeapon(StubDefinitions.CreateStore());
        var sut = new GripAssessmentService();

        Assert.That(sut.Assess(creature, weapon), Is.Null);
    }

    [Test]
    public void Assess_light_weapon_on_two_handed_creature_returns_grip()
    {
        var creature = CreatureWithHands();
        var defs = StubDefinitions.CreateStore();
        var weapon = BuildLightWeapon(defs);
        var sut = new GripAssessmentService();

        var assessment = sut.Assess(creature, weapon);

        Assert.Multiple(() =>
        {
            Assert.That(assessment, Is.Not.Null);
            Assert.That(assessment!.Style, Is.Not.EqualTo(GripStyle.None));
            Assert.That(assessment.ParticipatingHandSideIndexes, Is.Not.Empty);
        });
    }

    private static CreatureEntity CreatureWithHands()
    {
        var creature = new CreatureEntity
        {
            MaxHealth = 100f,
            Strength = 50,
            MaxCarryMass = 100
        };
        creature.SetBodyParts(new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Hand, 0.08, 0.12, 0.04, _ => 1050.0) { SideIndex = 0 },
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Hand, 0.08, 0.12, 0.04, _ => 1050.0) { SideIndex = 1 },
        });
        return creature;
    }

    private static ItemInstance BuildLightWeapon(IDefinitionStore defs)
    {
        var rootId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootId);
        item.Parts[rootId] = new ItemPartComponent(
            rootId, new DefinitionId("finish_blade_short"), new DefinitionId("mat_iron"),
            mq: 50, aq: 50, Transform3D.Identity,
            new DurabilityState(1), new InstabilityState(0), 0.05, 0.02, 0.01);
        return item;
    }
}
