using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public class SeveranceBloodSubtractionTest
{
    [Test]
    public void ProcessSeverance_subtracts_limb_blood_from_creature()
    {
        var target = new CreatureEntity { Name = "t", SpeciesId = "test" };

        var torso = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.Torso,
            width: 0.3, height: 0.5, depth: 0.25,
            densityResolver: _ => 1050.0);

        var arm = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.UpperArm,
            width: 0.1, height: 0.3, depth: 0.1,
            densityResolver: _ => 1050.0);

        target.SetBodyParts(new[] { torso, arm });

        var initialBlood = target.Blood.CurrentVolume;
        var armBlood = arm.BloodVolumeLitres;
        Assert.That(armBlood, Is.GreaterThan(0.0), "Arm should have non-zero blood");

        var defMat = new DefinitionId("flesh");
        var species = new SpeciesDefinition("test", "T", new List<BodyPartSlotTemplate>(), defMat, 1, 2);
        var svc = new SeveranceService(new EquipService());

        var report = svc.ProcessSeverance(target, arm, species);

        Assert.That(report, Is.Not.Null);
        Assert.That(report!.BloodVolumeRemovedLitres, Is.EqualTo(armBlood).Within(1e-6));
        Assert.That(target.Blood.CurrentVolume,
            Is.EqualTo(initialBlood - armBlood).Within(1e-6),
            "Creature blood should decrease by the severed limb's blood volume");
    }

    [Test]
    public void ProcessSeverance_clamps_blood_to_zero()
    {
        var target = new CreatureEntity { Name = "t", SpeciesId = "test" };

        var arm = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.UpperArm,
            width: 0.1, height: 0.3, depth: 0.1,
            densityResolver: _ => 1050.0);

        target.SetBodyParts(new[] { arm });
        target.Blood.CurrentVolume = 0.001;

        var defMat = new DefinitionId("flesh");
        var species = new SpeciesDefinition("test", "T", new List<BodyPartSlotTemplate>(), defMat, 1, 2);
        var svc = new SeveranceService(new EquipService());

        svc.ProcessSeverance(target, arm, species);

        Assert.That(target.Blood.CurrentVolume, Is.EqualTo(0.0));
    }

    [Test]
    public void Report_carries_blood_color()
    {
        var target = new CreatureEntity { Name = "t", SpeciesId = "test" };

        var arm = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.UpperArm,
            width: 0.1, height: 0.3, depth: 0.1,
            densityResolver: _ => 1050.0);

        target.SetBodyParts(new[] { arm });
        target.Blood.BloodColorPacked = 0x00FF00FF;

        var defMat = new DefinitionId("flesh");
        var species = new SpeciesDefinition("test", "T", new List<BodyPartSlotTemplate>(), defMat, 1, 2);
        var svc = new SeveranceService(new EquipService());

        var report = svc.ProcessSeverance(target, arm, species);

        Assert.That(report!.BloodColorPacked, Is.EqualTo(0x00FF00FFu));
    }
}
