using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class SeveranceServiceTest
{
    [Test]
    public void ProcessSeverance_UpperArm_DetachedChainBloodIsSummed()
    {
        var target = new CreatureEntity { Name = "t", SpeciesId = "test" };
        var torso = BuildPart(BodyPartType.Torso, side: 0, width: 0.5, height: 0.7, depth: 0.3);
        var upperArm = BuildPart(BodyPartType.UpperArm, side: 0, width: 0.12, height: 0.3, depth: 0.12);
        var lowerArm = BuildPart(BodyPartType.LowerArm, side: 0, width: 0.1, height: 0.28, depth: 0.1);
        var hand = BuildPart(BodyPartType.Hand, side: 0, width: 0.09, height: 0.12, depth: 0.04);
        var finger = BuildPart(BodyPartType.Finger, side: 0, width: 0.02, height: 0.07, depth: 0.02);
        target.SetBodyParts(new[] { torso, upperArm, lowerArm, hand, finger });

        var initialBlood = target.Blood.CurrentVolume;
        var expectedDetachedBlood =
            upperArm.BloodVolumeLitres +
            lowerArm.BloodVolumeLitres +
            hand.BloodVolumeLitres +
            finger.BloodVolumeLitres;

        var species = BuildSpecies("test");
        var svc = new SeveranceService(new EquipService());
        var report = svc.ProcessSeverance(target, upperArm, species);

        Assert.That(report, Is.Not.Null);
        Assert.That(report!.DetachedParts.Count, Is.EqualTo(4));
        Assert.That(report.BloodVolumeRemovedLitres, Is.EqualTo(expectedDetachedBlood).Within(1e-6));
        Assert.That(target.Blood.CurrentVolume, Is.EqualTo(initialBlood - expectedDetachedBlood).Within(1e-6));
    }

    [Test]
    public void ProcessSeverance_UpperArm_UsesDataDrivenCompositeDisplayName()
    {
        var target = new CreatureEntity { Name = "t", SpeciesId = "test" };
        var upperArm = BuildPart(BodyPartType.UpperArm, side: 0, width: 0.12, height: 0.3, depth: 0.12);
        var lowerArm = BuildPart(BodyPartType.LowerArm, side: 0, width: 0.1, height: 0.28, depth: 0.1);
        var hand = BuildPart(BodyPartType.Hand, side: 0, width: 0.09, height: 0.12, depth: 0.04);
        var finger = BuildPart(BodyPartType.Finger, side: 0, width: 0.02, height: 0.07, depth: 0.02);
        target.SetBodyParts(new[] { upperArm, lowerArm, hand, finger });

        var species = BuildSpecies("test");
        var svc = new SeveranceService(new EquipService());
        var report = svc.ProcessSeverance(target, upperArm, species);

        Assert.That(report?.CreatedPlacedObject, Is.Not.Null);
        Assert.That(report!.CreatedPlacedObject!.DisplayName, Is.EqualTo("Severed Full Arm"));
        Assert.That(report.CreatedPlacedObject.Mass, Is.GreaterThan((float)upperArm.Mass));
    }

    private static SpeciesDefinition BuildSpecies(string speciesId)
    {
        return new SpeciesDefinition(
            SpeciesId: speciesId,
            DisplayName: "Test",
            BodyPartSlots: new List<BodyPartSlotTemplate>(),
            DefaultBodyMaterialId: new DefinitionId("mat_flesh"),
            MinTotalHeight: 1.0,
            MaxTotalHeight: 2.0)
        {
            DetachedLimbGroups = new List<DetachedLimbGroupDefinition>
            {
                new(
                    GroupId: "full_arm",
                    DisplayName: "Full Arm",
                    RootPartType: BodyPartType.UpperArm,
                    IncludedPartTypes: new[] { BodyPartType.UpperArm, BodyPartType.LowerArm, BodyPartType.Hand, BodyPartType.Finger }),
            }
        };
    }

    private static BodyPartComponent BuildPart(BodyPartType type, int side, double width, double height, double depth)
    {
        var part = new BodyPartComponent(
            componentId: EntityId.New(),
            definitionId: new DefinitionId(type.ToString()),
            partType: type,
            width: width,
            height: height,
            depth: depth,
            densityResolver: _ => 1050.0)
        {
            SideIndex = side
        };
        part.MaterialId = new DefinitionId("mat_flesh");
        return part;
    }
}

