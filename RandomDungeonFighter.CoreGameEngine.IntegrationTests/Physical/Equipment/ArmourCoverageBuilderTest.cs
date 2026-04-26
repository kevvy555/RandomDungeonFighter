using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Equipment;

[TestFixture]
public class ArmourCoverageBuilderTest
{
    [Test]
    public void BuildCoverage_VolumeRatio_Clamped_AndThicknessInMillimetres()
    {
        var partSvc = new StubPartDefinitionService();
        var matSvc = new StubMaterialDefinitionService();
        var defs = new StubDefinitionStore(partSvc, matSvc);
        var builder = new ArmourCoverageBuilder(defs);

        var rootPartId = EntityId.New();
        var bodyPartId = EntityId.New();

        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, EntityId.New(), rootPartId);
        item.Parts[rootPartId] = new ItemPartComponent(
            rootPartId,
            new DefinitionId("armour_boot"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 12,
            height: 15,
            depth: 25,
            densityResolver: id => matSvc.GetMaterialById(id)!.BaseProps.Density);

        var bodyPart = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Foot,
            width: 0.2,
            height: 0.2,
            depth: 0.2,
            densityResolver: _ => 1000.0);

        var ok = builder.BuildCoverage(item, bodyPart);
        Assert.That(ok, Is.True);
        Assert.That(item.ArmourCoverage, Is.Not.Null.And.Count.EqualTo(1));

        var cov = item.ArmourCoverage![0];
        var bootVol = 0.18 * 0.11 * 0.40;
        var bodyVol = 0.2 * 0.2 * 0.2;
        var expected = ArmourCoverageBuilder.ComputeCoveragePercent(bootVol, bodyVol);
        Assert.That(cov.CoveragePercent, Is.EqualTo(expected).Within(0.0001f));

        Assert.That(cov.ThicknessAtPart, Is.GreaterThanOrEqualTo(ArmourThickness.MinimumMillimetres).And.LessThan(10f));
        Assert.That(cov.ArmourVolumeAtPart, Is.EqualTo(bootVol).Within(1e-6));
        Assert.That(cov.ArmourMassAtPart, Is.GreaterThan(0));
        Assert.That(cov.MaterialStructuralStrength, Is.GreaterThan(0));
        Assert.That(cov.MaxDurability, Is.GreaterThan(0));
    }

    [Test]
    public void ComputeCoveragePercent_UsesMinimumBodyVolumeDenominator()
    {
        var armourVol = 0.00005;
        var ratio = ArmourCoverageBuilder.ComputeCoveragePercent(armourVol, 0.00002);
        var denom = System.Math.Max(0.00002, ArmourCoverageBuilder.MinimumBodyPartVolume);
        var expected = (float)System.Math.Clamp(armourVol / denom, 0.0, 1.0);
        Assert.That(ratio, Is.EqualTo(expected).Within(1e-5f));
    }

    [Test]
    public void BuildCoverage_UsesLayerMinimumDurabilityFloors()
    {
        var partSvc = new StubPartDefinitionService();
        var matSvc = new StubMaterialDefinitionService();
        var defs = new StubDefinitionStore(partSvc, matSvc);
        var builder = new ArmourCoverageBuilder(defs);

        static ItemInstance BuildArmourItem(
            DefinitionVersion defVersion,
            DefinitionId armourDefId,
            DefinitionId materialId)
        {
            var rootPartId = EntityId.New();
            var item = new ItemInstance(new SchemaVersion(1), defVersion, EntityId.New(), rootPartId);
            item.Parts[rootPartId] = new ItemPartComponent(
                rootPartId,
                armourDefId,
                materialId,
                mq: 50,
                aq: 50,
                Transform3D.Identity,
                new DurabilityState(1.0),
                new InstabilityState(0),
                width: 0.18,
                height: 0.43,
                depth: 0.18,
                densityResolver: _ => 1.0);
            return item;
        }

        var bodyPart = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.LowerArm,
            width: 0.12,
            height: 0.25,
            depth: 0.12,
            densityResolver: _ => 1000.0);

        var cloth = BuildArmourItem(defs.DefinitionVersion, new DefinitionId("armour_gauntlet"), new DefinitionId("mat_cloth"));
        var leather = BuildArmourItem(defs.DefinitionVersion, new DefinitionId("armour_gauntlet"), new DefinitionId("mat_leather"));
        var metal = BuildArmourItem(defs.DefinitionVersion, new DefinitionId("armour_gauntlet"), new DefinitionId("mat_iron"));

        Assert.That(builder.BuildCoverage(cloth, bodyPart), Is.True);
        Assert.That(builder.BuildCoverage(leather, bodyPart), Is.True);
        Assert.That(builder.BuildCoverage(metal, bodyPart), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(cloth.ArmourCoverage![0].MaxDurability, Is.GreaterThanOrEqualTo(15f));
            Assert.That(leather.ArmourCoverage![0].MaxDurability, Is.GreaterThanOrEqualTo(35f));
            Assert.That(metal.ArmourCoverage![0].MaxDurability, Is.GreaterThanOrEqualTo(70f));
        });
    }
}
