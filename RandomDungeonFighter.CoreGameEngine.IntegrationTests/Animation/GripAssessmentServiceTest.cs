using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class GripAssessmentServiceTest
{
    private static BodyPartComponent Hand(int side) => new(EntityId.New(), new DefinitionId("Hand"),
        BodyPartType.Hand, .1, .2, .1) { SideIndex = side };

    private static ItemInstance Weapon(double mass)
    {
        var id = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), id);
        item.Parts[id] = new ItemPartComponent(id, new DefinitionId("blade"), new DefinitionId("mat_iron"),
            50, 50, Transform3D.Identity, new DurabilityState(1), new InstabilityState(0),
            1, 1, 1, _ => mass);
        return item;
    }

    [Test]
    public void GripUsesActualHoldingHandNotFirstAnatomicalHand()
    {
        var character = new Character { Strength = 10 };
        var left = Hand(0);
        var right = Hand(1);
        character.SetBodyParts(new[] { left, right });
        var weapon = Weapon(2);
        right.HeldItemId = weapon.ItemId;
        var grip = new GripAssessmentService().AssessEquipped(character, _ => weapon);
        Assert.That(grip!.Style, Is.EqualTo(GripStyle.OneHandLight));
        Assert.That(grip.ParticipatingHandIds, Is.EqualTo(new[] { right.ComponentId }));
        Assert.That(left.HeldItemId, Is.Null);
    }

    [Test]
    public void HeavyWeaponRecruitsFreeHandButNeverUnrelatedOccupiedHand()
    {
        var character = new Character { Strength = 10 };
        var left = Hand(0);
        var right = Hand(1);
        character.SetBodyParts(new[] { left, right });
        var weapon = Weapon(30);
        right.HeldItemId = weapon.ItemId;
        var service = new GripAssessmentService();
        var grip = service.AssessEquipped(character, id => id == weapon.ItemId ? weapon : null);
        Assert.That(grip!.Style, Is.EqualTo(GripStyle.TwoHandHeavy));
        Assert.That(grip.ParticipatingHandIds, Is.EqualTo(new[] { right.ComponentId, left.ComponentId }));
        left.HeldItemId = EntityId.New();
        Assert.That(service.AssessEquipped(character, id => id == weapon.ItemId ? weapon : null), Is.Null);
    }
}
