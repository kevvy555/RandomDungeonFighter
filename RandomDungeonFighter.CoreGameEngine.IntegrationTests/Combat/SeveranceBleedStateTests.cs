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
public class SeveranceBleedStateTests
{
    [Test]
    public void CommitSeveranceBleed_sets_part_and_BleedService_sees_rate()
    {
        var target = new CreatureEntity { Name = "t", SpeciesId = "test" };
        var arm = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.UpperArm,
            width: 1, height: 1, depth: 1, densityResolver: _ => 10.0)
        {
            BleedRateMultiplier = 2.0
        };
        target.SetBodyParts(new[] { arm });

        var defMat = new DefinitionId("mat_flesh");
        var species = new SpeciesDefinition("test", "T", new List<BodyPartSlotTemplate>(), defMat, 1, 2)
        {
            SeveranceBleedRates = new Dictionary<BodyPartType, float>
            {
                [BodyPartType.UpperArm] = 0.12f
            }
        };

        var svc = new SeveranceService(new EquipService());

        var report = svc.ProcessSeverance(target, arm, species);

        Assert.That(report, Is.Not.Null);
        Assert.That(report!.BleedRateApplied, Is.EqualTo(0.12).Within(1e-4));
        Assert.That(arm.AppliedSeveranceBleedLitresPerSec, Is.EqualTo(0.12).Within(1e-4));
        Assert.That(arm.IsSevered, Is.True);
        // 0.12 * 2.0 = 0.24 L/s; BleedService sums this field via ActiveBleedRate
        Assert.That(arm.ActiveBleedRate, Is.EqualTo(0.24).Within(1e-4));

        var bleed = new BleedService();
        var tick = bleed.Update(target, deltaSeconds: 1.0);
        Assert.That(tick.TotalBleedRate, Is.EqualTo(0.24).Within(1e-4));
    }

    [Test]
    public void Severed_no_species_data_uses_legacy_default_stump_rate()
    {
        var part = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Hand,
            1, 1, 1, _ => 1.0);
        part.IsSevered = true;
        part.AppliedSeveranceBleedLitresPerSec = 0.0;
        Assert.That(part.ActiveBleedRate, Is.EqualTo(0.05).Within(1e-4));
    }
}
