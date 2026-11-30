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
    [Test]
    public void RestoredHeavyWeaponUsesMaterialDensityAndLossOfSupportInvalidatesGrip()
    {
        var character=new Character{Strength=10};
        var a=Hand(0);var b=Hand(1);
        character.SetBodyParts(new[]{a,b});
        var part=new ItemPartComponent(EntityId.New(),new("weapon"),new("iron"),50,50,
            Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),.3,.1,.1);
        var weapon=new ItemInstance(new SchemaVersion(1),default,EntityId.New(),part.PartId);
        weapon.Parts.Add(part.PartId,part);a.HeldItemId=weapon.ItemId;
        var service=new GripAssessmentService(_=>10000);
        var before=service.AssessEquipped(character,id=>id==weapon.ItemId?weapon:null);
        Assert.That(before!.Style,Is.EqualTo(GripStyle.TwoHandHeavy));
        Assert.That(before.ParticipatingHandIds,Is.EquivalentTo(new[]{a.ComponentId,b.ComponentId}));
        b.IsSevered=true;
        var after=service.AssessEquipped(character,id=>weapon);
        Assert.That(after,Is.Null);
        Assert.That(GripAssessmentService.Matches(before,after),Is.False);
    }

    [Test]
    public void CombatMassResolverDoesNotInterpretCatalogueUnitsAsMetres()
    {
        var character=new Character{Strength=10};
        var hand=Hand(0);character.SetBodyParts(new[]{hand});
        var part=new ItemPartComponent(EntityId.New(),new("blade"),new("iron"),50,50,
            Transform3D.Identity,new DurabilityState(1),new InstabilityState(0),35,150,1);
        var weapon=new ItemInstance(new SchemaVersion(1),default,EntityId.New(),part.PartId);
        weapon.Parts.Add(part.PartId,part);hand.HeldItemId=weapon.ItemId;
        var service=new GripAssessmentService(resolveWeaponMass:item=>item==weapon?4:1000);
        var grip=service.AssessEquipped(character,id=>weapon);
        Assert.That(grip!.Style,Is.EqualTo(GripStyle.OneHandLight));
        Assert.That(grip.ParticipatingHandIds,Is.EqualTo(new[]{hand.ComponentId}));
    }

    [Test]
    public void UnarmedGripUsesFreeHandAndMatchesOnlySameComponent()
    {
        var character=new Character();
        var a=Hand(0);var b=Hand(1);
        character.SetBodyParts(new[]{a,b});
        a.HeldItemId=EntityId.New();
        var service=new GripAssessmentService();
        var before=service.AssessUnarmed(character);
        Assert.That(before!.ParticipatingHandIds.Single(),Is.EqualTo(b.ComponentId));
        a.HeldItemId=null;b.IsSevered=true;
        Assert.That(GripAssessmentService.Matches(before,service.AssessUnarmed(character)),Is.False);
    }
    [Test]
    public void MultiArmGripTracksActualHoldingComponentsAndChangesWhenOneIsLost()
    {
        var character=new Character{Strength=10};
        var hands=new[]{Hand(0),Hand(1),Hand(2)};
        character.SetBodyParts(hands);
        var weapons=new[]{Weapon(2),Weapon(2),Weapon(2)};
        for(var i=0;i<hands.Length;i++)hands[i].HeldItemId=weapons[i].ItemId;
        var service=new GripAssessmentService();
        ItemInstance? Resolve(EntityId id)=>weapons.FirstOrDefault(w=>w.ItemId==id);
        var before=service.AssessEquipped(character,Resolve);
        Assert.That(before!.Style,Is.EqualTo(GripStyle.TripleWield));
        Assert.That(before.ParticipatingHandIds,Is.EquivalentTo(hands.Select(h=>h.ComponentId)));
        hands[2].IsSevered=true;
        var after=service.AssessEquipped(character,Resolve);
        Assert.That(after!.Style,Is.EqualTo(GripStyle.DualWield));
        Assert.That(GripAssessmentService.Matches(before,after),Is.False);
    }
}
