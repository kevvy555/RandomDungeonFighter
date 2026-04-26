using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Pipeline;

[TestFixture]
public class ArmourResolutionServiceTest
{
    private static DamagePacket Packet(
        double rawDamage,
        double strikeIntensity,
        double weaponSurfaceHardness,
        double weaponMass,
        double weaponContactVolume,
        WeaponType weaponType = WeaponType.Blunt) => new()
    {
        AttackerId = default,
        RawDamage = rawDamage,
        StrikeIntensity = strikeIntensity,
        WeaponSurfaceHardness = weaponSurfaceHardness,
        WeaponType = weaponType,
        WeaponMass = weaponMass,
        WeaponContactVolume = weaponContactVolume
    };

    private static ArmourPartCoverage Coverage(
        EntityId bodyPartId,
        EntityId itemPartId,
        float coveragePercent,
        float thicknessMm,
        float durability,
        float maxDurability,
        double structural,
        double matDurability,
        double armourMass,
        double armourVolume = 0.001)
        => new()
        {
            ItemPartId = itemPartId,
            BodyPartId = bodyPartId,
            CoveragePercent = coveragePercent,
            ThicknessAtPart = thicknessMm,
            ArmourVolumeAtPart = armourVolume,
            ArmourMassAtPart = armourMass,
            MaterialStructuralStrength = structural,
            MaterialDurability = matDurability,
            MaterialDensity = 7800,
            ProtectionRating = 0,
            WearResistance = 0,
            Durability = durability,
            MaxDurability = maxDurability
        };

    [Test]
    public void Resolve_DoesNotMutateCoverage_RecordsDurabilityDelta()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var coverage = Coverage(bodyPartId, itemPartId, 1f, 2f, 50f, 100f, 0.7, 0.8, 5.0);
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
        var damage = Packet(10.0, 1.0, 0.0, 1.0, 0.0002);
        var result = sut.Resolve(torso, damage, new List<ArmourWornLayer> { layer }, new Random(0));

        Assert.That(coverage.Durability, Is.EqualTo(50f));
        Assert.That(result.DurabilityDeltas, Has.Count.EqualTo(1));
        Assert.That(result.DurabilityDeltas[0].ArmourItemId, Is.EqualTo(itemId));
        Assert.That(result.DurabilityDeltas[0].DurabilityLoss, Is.GreaterThan(0.01f).And.LessThan(25f));
        Assert.That(result.BreakEntries, Is.Empty);
        Assert.That(result.DamageAfterArmour, Is.LessThan(10.0).And.GreaterThan(0.0));
    }

    [Test]
    public void Resolve_WhenDurabilityWouldReachZero_EmitsBreakWithRealItemAndMaterial()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var coverage = Coverage(bodyPartId, itemPartId, 1f, 3f, 0.5f, 100f, 0.9, 0.9, 8.0);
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
        var damage = Packet(50.0, 5.0, 0.5, 3.0, 0.001, WeaponType.Blunt);
        var result = sut.Resolve(torso, damage, new List<ArmourWornLayer> { layer }, new Random(0));

        Assert.That(coverage.Durability, Is.EqualTo(0.5f));
        Assert.That(result.BreakEntries, Has.Count.EqualTo(1));
        Assert.That(result.BreakEntries[0].BrokenPartId, Is.EqualTo(itemPartId));
        Assert.That(result.BreakEntries[0].ArmourItemId, Is.EqualTo(itemId));
        Assert.That(result.BreakEntries[0].MaterialId, Is.EqualTo(new DefinitionId("mat_steel")));
        Assert.That(result.BreakEntries[0].ExposedBodyParts, Does.Contain(bodyPartId));
    }

    [Test]
    public void Resolve_PartialCoverageBypass_NoDurabilityLoss_CountsBypass()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var coverage = Coverage(bodyPartId, itemPartId, 0.5f, 4f, 100f, 100f, 0.7, 0.8, 5.0);
        var layer = new ArmourWornLayer { ArmourItemId = itemId, MaterialId = new DefinitionId("mat_iron"), Coverage = coverage };
        var torso = new BodyPartComponent(
            bodyPartId, new DefinitionId("mat_flesh"), BodyPartType.Torso, 1, 1, 1, _ => 1000);

        var sut = new ArmourResolutionService();
        var damage = Packet(10, 1, 0, 1, 0.0002);

        int? bypassSeed = null;
        for (var s = 0; s < 100000; s++)
        {
            var rng = new Random(s);
            if (rng.NextDouble() > 0.5)
            {
                bypassSeed = s;
                break;
            }
        }

        Assert.That(bypassSeed, Is.Not.Null);
        var result = sut.Resolve(torso, damage, new List<ArmourWornLayer> { layer }, new Random(bypassSeed!.Value));

        Assert.That(result.PartialCoverageBypassCount, Is.EqualTo(1));
        Assert.That(result.DurabilityDeltas, Is.Empty);
        Assert.That(result.DamageAfterArmour, Is.EqualTo(10.0));
    }

    [Test]
    public void Resolve_ThickerArmour_AbsorbsMoreDamageThanThinner()
    {
        var bodyPartId = EntityId.New();
        var torso = new BodyPartComponent(
            bodyPartId, new DefinitionId("mat_flesh"), BodyPartType.Torso, 1, 1, 1, _ => 1000);
        var damage = Packet(20, 1, 0, 1, 0.0002);

        ArmourResolutionResult Thick() =>
            new ArmourResolutionService().Resolve(torso, damage,
                new List<ArmourWornLayer>
                {
                    new()
                    {
                        ArmourItemId = EntityId.New(),
                        MaterialId = new DefinitionId("mat_iron"),
                        Coverage = Coverage(bodyPartId, EntityId.New(), 1f, 5f, 100f, 100f, 0.7, 0.8, 10)
                    }
                }, new Random(1));

        ArmourResolutionResult Thin() =>
            new ArmourResolutionService().Resolve(torso, damage,
                new List<ArmourWornLayer>
                {
                    new()
                    {
                        ArmourItemId = EntityId.New(),
                        MaterialId = new DefinitionId("mat_iron"),
                        Coverage = Coverage(bodyPartId, EntityId.New(), 1f, 0.5f, 100f, 100f, 0.7, 0.8, 10)
                    }
                }, new Random(1));

        Assert.That(Thick().DamageAfterArmour, Is.LessThan(Thin().DamageAfterArmour));
    }

    [Test]
    public void Resolve_StrongerMaterial_AbsorbsMoreThanWeakerAtSameThickness()
    {
        var bodyPartId = EntityId.New();
        var torso = new BodyPartComponent(
            bodyPartId, new DefinitionId("mat_flesh"), BodyPartType.Torso, 1, 1, 1, _ => 1000);
        var damage = Packet(25, 1, 0, 1, 0.0002);

        var weak = new ArmourResolutionService().Resolve(torso, damage,
            new List<ArmourWornLayer>
            {
                new()
                {
                    ArmourItemId = EntityId.New(),
                    MaterialId = new DefinitionId("mat_cloth"),
                    Coverage = Coverage(bodyPartId, EntityId.New(), 1f, 2f, 100f, 100f, 0.05, 0.3, 2)
                }
            }, new Random(2));

        var strong = new ArmourResolutionService().Resolve(torso, damage,
            new List<ArmourWornLayer>
            {
                new()
                {
                    ArmourItemId = EntityId.New(),
                    MaterialId = new DefinitionId("mat_steel"),
                    Coverage = Coverage(bodyPartId, EntityId.New(), 1f, 2f, 100f, 100f, 0.9, 0.9, 2)
                }
            }, new Random(2));

        Assert.That(strong.DamageAfterArmour, Is.LessThan(weak.DamageAfterArmour));
    }

    [Test]
    public void Resolve_HeavierWeapon_CausesMoreDurabilityLossThanLight()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var coverage = Coverage(bodyPartId, itemPartId, 1f, 2f, 100f, 100f, 0.7, 0.8, 5);
        var layer = new ArmourWornLayer { ArmourItemId = itemId, MaterialId = new DefinitionId("mat_iron"), Coverage = coverage };
        var torso = new BodyPartComponent(
            bodyPartId, new DefinitionId("mat_flesh"), BodyPartType.Torso, 1, 1, 1, _ => 1000);
        var sut = new ArmourResolutionService();

        var light = sut.Resolve(torso, Packet(10, 1, 0, 0.5, 0.00005), new List<ArmourWornLayer> { layer }, new Random(3));
        coverage.Durability = 100f;
        var heavy = sut.Resolve(torso, Packet(10, 1, 0, 8.0, 0.001), new List<ArmourWornLayer> { layer }, new Random(3));

        Assert.That(heavy.DurabilityDeltas[0].DurabilityLoss, Is.GreaterThan(light.DurabilityDeltas[0].DurabilityLoss));
    }

    [Test]
    public void Resolve_HigherStrikeIntensity_CausesMoreDurabilityLoss()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var covA = Coverage(bodyPartId, itemPartId, 1f, 2f, 100f, 100f, 0.7, 0.8, 5);
        var covB = Coverage(bodyPartId, itemPartId, 1f, 2f, 100f, 100f, 0.7, 0.8, 5);
        var torso = new BodyPartComponent(
            bodyPartId, new DefinitionId("mat_flesh"), BodyPartType.Torso, 1, 1, 1, _ => 1000);
        var sut = new ArmourResolutionService();

        var low = sut.Resolve(torso, Packet(10, 0.5, 0, 1, 0.0002),
            new List<ArmourWornLayer> { new() { ArmourItemId = itemId, MaterialId = new DefinitionId("mat_iron"), Coverage = covA } },
            new Random(4));

        var high = sut.Resolve(torso, Packet(10, 5.0, 0, 1, 0.0002),
            new List<ArmourWornLayer> { new() { ArmourItemId = itemId, MaterialId = new DefinitionId("mat_iron"), Coverage = covB } },
            new Random(4));

        Assert.That(high.DurabilityDeltas[0].DurabilityLoss, Is.GreaterThan(low.DurabilityDeltas[0].DurabilityLoss));
    }

    [Test]
    public void Resolve_ZeroDurabilityLayer_SkipsProtectionAndWear()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();
        var coverage = Coverage(bodyPartId, itemPartId, 1f, 4f, 0f, 100f, 0.7, 0.8, 5);
        Assert.That(coverage.IsDestroyed, Is.True);
        var layer = new ArmourWornLayer { ArmourItemId = itemId, MaterialId = new DefinitionId("mat_iron"), Coverage = coverage };
        var torso = new BodyPartComponent(
            bodyPartId, new DefinitionId("mat_flesh"), BodyPartType.Torso, 1, 1, 1, _ => 1000);

        var result = new ArmourResolutionService().Resolve(
            torso, Packet(10, 1, 0, 1, 0.0002), new List<ArmourWornLayer> { layer }, new Random(0));

        Assert.That(result.DamageAfterArmour, Is.EqualTo(10.0));
        Assert.That(result.DurabilityDeltas, Is.Empty);
    }

    [Test]
    public void Resolve_TwoLayers_OuterFirst_ReducesBeforeInner()
    {
        var bodyPartId = EntityId.New();
        var outerPart = EntityId.New();
        var innerPart = EntityId.New();
        var outerItem = EntityId.New();
        var innerItem = EntityId.New();

        var outerCov = Coverage(bodyPartId, outerPart, 1f, 1f, 100f, 100f, 0.7, 0.8, 3);
        var innerCov = Coverage(bodyPartId, innerPart, 1f, 1f, 100f, 100f, 0.7, 0.8, 3);

        var layers = new List<ArmourWornLayer>
        {
            new() { ArmourItemId = innerItem, MaterialId = new DefinitionId("mat_iron"), Coverage = innerCov },
            new() { ArmourItemId = outerItem, MaterialId = new DefinitionId("mat_iron"), Coverage = outerCov }
        };

        var torso = new BodyPartComponent(
            bodyPartId, new DefinitionId("mat_flesh"), BodyPartType.Torso, 1, 1, 1, _ => 1000);

        var result = new ArmourResolutionService().Resolve(
            torso, Packet(30, 1, 0, 1, 0.0002), layers, new Random(5));

        Assert.That(result.DurabilityDeltas, Has.Count.EqualTo(2));
        Assert.That(result.DurabilityDeltas[0].ArmourItemId, Is.EqualTo(outerItem));
        Assert.That(result.DurabilityDeltas[1].ArmourItemId, Is.EqualTo(innerItem));
    }

    [Test]
    public void Resolve_MeterScaleArenaChestplate_DoesNotBreakInSingleTypicalHit()
    {
        var bodyPartId = EntityId.New();
        var itemPartId = EntityId.New();
        var itemId = EntityId.New();

        // Approximate arena chestplate coverage after meter-scale defaults.
        var chestplate = Coverage(
            bodyPartId,
            itemPartId,
            coveragePercent: 1f,
            thicknessMm: 4f,
            durability: 105f,
            maxDurability: 105f,
            structural: 0.7,
            matDurability: 0.8,
            armourMass: 2.6,
            armourVolume: 0.33);

        var layer = new ArmourWornLayer
        {
            ArmourItemId = itemId,
            MaterialId = new DefinitionId("mat_iron"),
            Coverage = chestplate
        };

        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.8,
            0.9,
            0.4,
            _ => 1000.0);

        // Typical mid-combat hit profile (not an extreme finisher).
        var packet = Packet(
            rawDamage: 18.0,
            strikeIntensity: 7.5,
            weaponSurfaceHardness: 0.35,
            weaponMass: 1.8,
            weaponContactVolume: 0.0002);

        var result = new ArmourResolutionService().Resolve(
            torso,
            packet,
            new List<ArmourWornLayer> { layer },
            new Random(13));

        Assert.Multiple(() =>
        {
            Assert.That(result.DurabilityDeltas, Has.Count.EqualTo(1));
            Assert.That(result.DurabilityDeltas[0].DurabilityLoss, Is.GreaterThan(0.0f).And.LessThan(105f));
            Assert.That(result.BreakEntries, Is.Empty);
        });
    }

    [Test]
    public void Resolve_BalanceSweep_WeaponAndArmourInputsProduceSensibleOrdering()
    {
        var bodyPartId = EntityId.New();
        var torso = new BodyPartComponent(
            bodyPartId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.8,
            0.9,
            0.4,
            _ => 1000.0);

        ArmourResolutionResult RunScenario(
            double rawDamage,
            double strikeIntensity,
            double weaponMass,
            double weaponContactVolume,
            double structural,
            double materialDurability,
            float maxDurability)
        {
            var coverage = Coverage(
                bodyPartId,
                EntityId.New(),
                coveragePercent: 1f,
                thicknessMm: 3f,
                durability: maxDurability,
                maxDurability: maxDurability,
                structural: structural,
                matDurability: materialDurability,
                armourMass: 2.0,
                armourVolume: 0.2);

            return new ArmourResolutionService().Resolve(
                torso,
                Packet(rawDamage, strikeIntensity, 0.2, weaponMass, weaponContactVolume),
                new List<ArmourWornLayer>
                {
                    new()
                    {
                        ArmourItemId = EntityId.New(),
                        MaterialId = new DefinitionId("mat_test"),
                        Coverage = coverage
                    }
                },
                new Random(23));
        }

        var weakWeaponStrongArmour = RunScenario(
            rawDamage: 8,
            strikeIntensity: 3,
            weaponMass: 0.6,
            weaponContactVolume: 0.00008,
            structural: 0.9,
            materialDurability: 0.9,
            maxDurability: 70f);

        var mediumWeaponMediumArmour = RunScenario(
            rawDamage: 18,
            strikeIntensity: 7,
            weaponMass: 1.8,
            weaponContactVolume: 0.0002,
            structural: 0.5,
            materialDurability: 0.6,
            maxDurability: 35f);

        var heavyWeaponWeakArmour = RunScenario(
            rawDamage: 35,
            strikeIntensity: 14,
            weaponMass: 4.0,
            weaponContactVolume: 0.0005,
            structural: 0.2,
            materialDurability: 0.3,
            maxDurability: 15f);

        TestContext.WriteLine(
            $"weak/strong: wear={weakWeaponStrongArmour.DurabilityDeltas[0].DurabilityLoss:F3}, postDamage={weakWeaponStrongArmour.DamageAfterArmour:F3}");
        TestContext.WriteLine(
            $"medium/medium: wear={mediumWeaponMediumArmour.DurabilityDeltas[0].DurabilityLoss:F3}, postDamage={mediumWeaponMediumArmour.DamageAfterArmour:F3}");
        TestContext.WriteLine(
            $"heavy/weak: wear={heavyWeaponWeakArmour.DurabilityDeltas[0].DurabilityLoss:F3}, postDamage={heavyWeaponWeakArmour.DamageAfterArmour:F3}");

        Assert.Multiple(() =>
        {
            Assert.That(mediumWeaponMediumArmour.DurabilityDeltas[0].DurabilityLoss,
                Is.GreaterThan(weakWeaponStrongArmour.DurabilityDeltas[0].DurabilityLoss));
            Assert.That(heavyWeaponWeakArmour.DurabilityDeltas[0].DurabilityLoss,
                Is.GreaterThanOrEqualTo(mediumWeaponMediumArmour.DurabilityDeltas[0].DurabilityLoss));

            Assert.That(mediumWeaponMediumArmour.DamageAfterArmour, Is.GreaterThan(weakWeaponStrongArmour.DamageAfterArmour));
            Assert.That(heavyWeaponWeakArmour.DamageAfterArmour, Is.GreaterThan(mediumWeaponMediumArmour.DamageAfterArmour));
        });
    }
}
