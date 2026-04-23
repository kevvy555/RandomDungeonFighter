using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Pipeline;

[TestFixture]
public class ArmourResolutionServiceTest
{
    [Test]
    public void Resolve_DoesNotMutateCoverage_RecordsDurabilityDelta()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var coverage = new ArmourPartCoverage
        {
            ItemPartId = itemPartId,
            BodyPartId = bodyPartId,
            CoveragePercent = 1f,
            ThicknessAtPart = 0.001f,
            Durability = 50f,
            MaxDurability = 100f
        };
        var layer = new ArmourWornLayer
        {
            ArmourItemId = itemId,
            MaterialId = new DefinitionId("mat_iron"),
            Coverage = coverage
        };
        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            1.0,
            1.0,
            1.0,
            _ => 1000.0);

        var sut = new ArmourResolutionService();
        var result = sut.Resolve(
            torso,
            rawDamage: 10.0,
            strikeIntensity: 1.0,
            weaponSurfaceHardness: 0.0,
            new List<ArmourWornLayer> { layer },
            new Random(0));

        Assert.That(coverage.Durability, Is.EqualTo(50f));
        Assert.That(result.DurabilityDeltas, Has.Count.EqualTo(1));
        Assert.That(result.DurabilityDeltas[0].ArmourItemId, Is.EqualTo(itemId));
        Assert.That(result.DurabilityDeltas[0].ItemPartId, Is.EqualTo(itemPartId));
        Assert.That(result.DurabilityDeltas[0].BodyPartId, Is.EqualTo(bodyPartId));
        Assert.That(result.DurabilityDeltas[0].DurabilityLoss, Is.EqualTo(0.1f).Within(0.0001f));
        Assert.That(result.BreakEntries, Is.Empty);
    }

    [Test]
    public void Resolve_WhenDurabilityWouldReachZero_EmitsBreakWithRealItemAndMaterial()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var coverage = new ArmourPartCoverage
        {
            ItemPartId = itemPartId,
            BodyPartId = bodyPartId,
            CoveragePercent = 1f,
            ThicknessAtPart = 0.001f,
            Durability = 0.15f,
            MaxDurability = 100f
        };
        var layer = new ArmourWornLayer
        {
            ArmourItemId = itemId,
            MaterialId = new DefinitionId("mat_steel"),
            Coverage = coverage
        };
        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            1.0,
            1.0,
            1.0,
            _ => 1000.0);

        var sut = new ArmourResolutionService();
        var result = sut.Resolve(
            torso,
            rawDamage: 10.0,
            strikeIntensity: 2.0,
            weaponSurfaceHardness: 0.0,
            new List<ArmourWornLayer> { layer },
            new Random(0));

        Assert.That(coverage.Durability, Is.EqualTo(0.15f));
        Assert.That(result.BreakEntries, Has.Count.EqualTo(1));
        Assert.That(result.BreakEntries[0].BrokenPartId, Is.EqualTo(itemPartId));
        Assert.That(result.BreakEntries[0].ArmourItemId, Is.EqualTo(itemId));
        Assert.That(result.BreakEntries[0].MaterialId, Is.EqualTo(new DefinitionId("mat_steel")));
        Assert.That(result.BreakEntries[0].ExposedBodyParts, Does.Contain(bodyPartId));
    }
}
