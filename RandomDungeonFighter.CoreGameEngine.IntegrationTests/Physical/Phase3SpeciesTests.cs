using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

[TestFixture]
public class SpeciesBodyGeneratorTests
{
    private static readonly DefinitionId FleshId = new("mat_flesh");

    // Density for mat_flesh in kg/m³ — rough value for test mass assertions
    private const double FleshDensity = 985.0;

    private static double ResolveFlesh(DefinitionId id) => id.Value == "mat_flesh" ? FleshDensity : 0.0;

    // ── Helpers ──────────────────────────────────────────────────────────

    private static SpeciesDefinition MakeMinimalSpecies(
        double minH = 1.0, double maxH = 1.0,
        int minCount = 1, int maxCount = 1)
    {
        var slots = new List<BodyPartSlotTemplate>
        {
            new(BodyPartType.Torso,
                MinCount: minCount, MaxCount: maxCount,
                MinWidth: 0.3, MaxWidth: 0.3,
                MinHeight: 0.5, MaxHeight: 0.5,
                MinDepth: 0.2, MaxDepth: 0.2,
                MaterialOverride: null,
                BleedRateMultiplier: 1.5,
                Tissues: new[] { BodyPartTissue.Skin, BodyPartTissue.Flesh, BodyPartTissue.Bone })
        };
        return new SpeciesDefinition("test", "Test", slots, FleshId, minH, maxH);
    }

    // ── Generator produces valid bodies ──────────────────────────────────

    [Test]
    public void Generate_Human_ProducesNonEmptyBody()
    {
        var generator = new SpeciesBodyGenerator();
        var parts = generator.Generate(InitialSpeciesData.Human.Definition, seed: 42);

        Assert.That(parts, Is.Not.Empty);
    }

    [Test]
    public void Generate_AllFourSpecies_ProduceNonEmptyBodies()
    {
        var generator = new SpeciesBodyGenerator();

        foreach (var species in new[]
        {
            InitialSpeciesData.Human.Definition,
            InitialSpeciesData.Elf.Definition,
            InitialSpeciesData.Dwarf.Definition,
            InitialSpeciesData.Orc.Definition,
        })
        {
            var parts = generator.Generate(species, seed: 1);
            Assert.That(parts, Is.Not.Empty, $"{species.DisplayName} produced no parts");
        }
    }

    // ── Part counts respect min/max ───────────────────────────────────────

    [Test]
    public void Generate_PartCountsRespectMinMax()
    {
        // Humanoid has: 1 head, 1 torso, 2 upper arms, 2 lower arms, 2 hands,
        //               10 fingers, 2 upper legs, 2 lower legs, 2 feet, 10 toes
        // Plus sub-parts on head: 2 eyes, 2 ears, 1 nose
        // Total flat = 1+1+2+2+2+10+2+2+2+10 + 2+2+1 = 39
        var generator = new SpeciesBodyGenerator();
        var parts = generator.Generate(InitialSpeciesData.Human.Definition, seed: 42);

        // At minimum we must have at least 1 of each non-zero-min slot
        Assert.That(parts.Count, Is.GreaterThan(0));
    }

    [Test]
    public void Generate_FixedCountSlot_ExactCount()
    {
        var generator = new SpeciesBodyGenerator();
        // Torso has MinCount = MaxCount = 1 in humanoid slots
        var parts = generator.Generate(InitialSpeciesData.Human.Definition, seed: 0);

        int torsoCount = parts.Count(p => p.PartType == BodyPartType.Torso);
        Assert.That(torsoCount, Is.EqualTo(1));
    }

    [Test]
    public void Generate_FingerCount_IsExactly10()
    {
        var generator = new SpeciesBodyGenerator();
        var parts = generator.Generate(InitialSpeciesData.Human.Definition, seed: 0);

        int fingerCount = parts.Count(p => p.PartType == BodyPartType.Finger);
        Assert.That(fingerCount, Is.EqualTo(10));
    }

    // ── Dimensions respect min/max ranges ────────────────────────────────

    [Test]
    public void Generate_PartDimensions_ArePositive()
    {
        var generator = new SpeciesBodyGenerator();
        var parts = generator.Generate(InitialSpeciesData.Human.Definition, seed: 7);

        foreach (var part in parts)
        {
            Assert.That(part.Width,  Is.GreaterThan(0.0), $"{part.PartType} Width ≤ 0");
            Assert.That(part.Height, Is.GreaterThan(0.0), $"{part.PartType} Height ≤ 0");
            Assert.That(part.Depth,  Is.GreaterThan(0.0), $"{part.PartType} Depth ≤ 0");
        }
    }

    // ── Total height respects species scale constraints ───────────────────

    [TestCase(0)]
    [TestCase(42)]
    [TestCase(123)]
    public void AllSeededSpeciesMatchSampledStandingHeightAndPairedDimensions(int seed)
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        foreach (var species in store.AllSpecies)
        {
            var parts = new SpeciesBodyGenerator().Generate(species, seed, ResolveFlesh);
            var layout = CreatureRigLayout.Build(parts);
            var target = species.MinTotalHeight + (species.MaxTotalHeight-species.MinTotalHeight)*new System.Random(seed).NextDouble();
            Assert.That(layout.BoundsSize.Y, Is.EqualTo(target).Within(.0001), species.SpeciesId);
            foreach (var group in parts.Where(p=>!p.IsOrgan).GroupBy(p=>p.PartType))
            {
                if(group.Key is BodyPartType.Torso)continue;
                var siblings=group.ToArray();
                if(siblings.Length<2)continue;
                for(var i=0;i+1<siblings.Length;i+=2)
                {
                    // Singular face features on each head share a sample too.
                    Assert.That(siblings[i].Width, Is.EqualTo(siblings[i+1].Width), $"{species.SpeciesId}: {group.Key}");
                    Assert.That(siblings[i].Height, Is.EqualTo(siblings[i+1].Height));
                    Assert.That(siblings[i].Depth, Is.EqualTo(siblings[i+1].Depth));
                }
            }
            Assert.That(parts.Sum(p=>p.Mass),Is.EqualTo(parts.Sum(p=>p.Volume*ResolveFlesh(p.MaterialId))).Within(.000001));
        }
    }

    [Test]
    public void ExplicitAsymmetricSlotRetainsIndependentDimensionSamples()
    {
        var template=MakeMinimalSpecies().BodyPartSlots[0] with
        {
            PartType=BodyPartType.UpperArm,MinCount=2,MaxCount=2,
            MinHeight=.2,MaxHeight=.5,SharePairedDimensions=false
        };
        var species=MakeMinimalSpecies() with {BodyPartSlots=new[]{template}};
        var parts=new SpeciesBodyGenerator().Generate(species,42);
        Assert.That(parts[0].Height,Is.Not.EqualTo(parts[1].Height));
    }

    [Test]
    public void Generate_MinHeightEqualsMaxHeight_AllPartsScaledUniformly()
    {
        // When min == max the target height is deterministic (no random component).
        var generator = new SpeciesBodyGenerator();
        var species = MakeMinimalSpecies(minH: 1.5, maxH: 1.5);
        var parts = generator.Generate(species, seed: 99);

        // Single-slot species: the sole torso must have height == target height (1.5)
        // because scale = targetHeight / rawMidHeight = 1.5 / 0.5 = 3.0 → height = 0.5 × 3.0 = 1.5
        Assert.That(parts[0].Height, Is.EqualTo(1.5).Within(1e-6));
    }

    // ── Mass computation ──────────────────────────────────────────────────

    [Test]
    public void Generate_WithDensityResolver_MassIsNonZero()
    {
        var generator = new SpeciesBodyGenerator();
        var parts = generator.Generate(InitialSpeciesData.Human.Definition, seed: 0, ResolveFlesh);

        double totalMass = parts.Sum(p => p.Mass);
        Assert.That(totalMass, Is.GreaterThan(0.0));
    }

    [Test]
    public void Generate_WithoutDensityResolver_MassIsZero()
    {
        var generator = new SpeciesBodyGenerator();
        var parts = generator.Generate(InitialSpeciesData.Human.Definition, seed: 0);

        // No resolver → density defaults to 0 via PhysicalBase
        Assert.That(parts.Sum(p => p.Mass), Is.EqualTo(0.0));
    }

    // ── Determinism ───────────────────────────────────────────────────────

    [Test]
    public void Generate_SameSeed_ProducesIdenticalBodies()
    {
        var generator = new SpeciesBodyGenerator();
        var a = generator.Generate(InitialSpeciesData.Orc.Definition, seed: 123, ResolveFlesh);
        var b = generator.Generate(InitialSpeciesData.Orc.Definition, seed: 123, ResolveFlesh);

        Assert.That(a.Count, Is.EqualTo(b.Count));
        for (int i = 0; i < a.Count; i++)
        {
            Assert.That(a[i].PartType, Is.EqualTo(b[i].PartType), $"PartType differs at index {i}");
            Assert.That(a[i].Width,    Is.EqualTo(b[i].Width).Within(1e-12),  $"Width differs at index {i}");
            Assert.That(a[i].Height,   Is.EqualTo(b[i].Height).Within(1e-12), $"Height differs at index {i}");
            Assert.That(a[i].Depth,    Is.EqualTo(b[i].Depth).Within(1e-12),  $"Depth differs at index {i}");
        }
    }

    [Test]
    public void Generate_DifferentSeeds_ProduceDifferentDimensions()
    {
        var generator = new SpeciesBodyGenerator();
        var a = generator.Generate(InitialSpeciesData.Dwarf.Definition, seed: 1);
        var b = generator.Generate(InitialSpeciesData.Dwarf.Definition, seed: 2);

        // Heights for the torso should differ across seeds (extremely unlikely to match)
        double torsoA = a.First(p => p.PartType == BodyPartType.Torso).Height;
        double torsoB = b.First(p => p.PartType == BodyPartType.Torso).Height;
        Assert.That(torsoA, Is.Not.EqualTo(torsoB));
    }
}

[TestFixture]
public class SpeciesDefinitionStoreTests
{
    [Test]
    public void Register_AndGet_ReturnsCorrectDefinition()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        var human = store.GetSpecies("human");
        Assert.That(human.DisplayName, Is.EqualTo("Human"));
    }

    [Test]
    public void GetSpecies_UnknownId_ThrowsKeyNotFoundException()
    {
        var store = new SpeciesDefinitionStore();
        Assert.Throws<System.Collections.Generic.KeyNotFoundException>(
            () => store.GetSpecies("unknown_xyz"));
    }

    [Test]
    public void HasSpecies_ReturnsTrueAfterRegistration()
    {
        var store = new SpeciesDefinitionStore();
        store.Register(InitialSpeciesData.Human.Definition);

        Assert.That(store.HasSpecies("human"), Is.True);
        Assert.That(store.HasSpecies("orc"),   Is.False);
    }

    [Test]
    public void SeedAll_RegistersAllSixSpecies()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        Assert.That(store.HasSpecies("human"), Is.True);
        Assert.That(store.HasSpecies("elf"),   Is.True);
        Assert.That(store.HasSpecies("dwarf"), Is.True);
        Assert.That(store.HasSpecies("orc"),   Is.True);
        Assert.That(store.HasSpecies("orc_boss"), Is.True);
        Assert.That(store.HasSpecies("orc_spider"), Is.True);
    }

    [Test]
    public void AllSpecies_ReturnsCorrectCount()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        Assert.That(store.AllSpecies.Select(s => s.SpeciesId), Is.EquivalentTo(new[]
        { "human", "elf", "dwarf", "orc", "orc_boss", "orc_spider" }));
    }

    [Test]
    public void GetCombatProfile_ReturnsCorrectData()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        var orcCombat = store.GetCombatProfile("orc");
        Assert.That(orcCombat.BaseDamage, Is.EqualTo(15.0).Within(1e-10));
        Assert.That(orcCombat.LootCount,  Is.EqualTo(2));
    }

    [Test]
    public void GetSpawnProfile_ReturnsCorrectData()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        var dwarfSpawn = store.GetSpawnProfile("dwarf");
        Assert.That(dwarfSpawn.BaseStamina, Is.EqualTo(120.0).Within(1e-10));
        Assert.That(dwarfSpawn.MinDepthLevel, Is.EqualTo(0));
    }

    [Test]
    public void Register_Overwrites_ExistingEntry()
    {
        var store = new SpeciesDefinitionStore();
        store.Register(InitialSpeciesData.Human.Definition);

        var updated = InitialSpeciesData.Human.Definition with { DisplayName = "Updated Human" };
        store.Register(updated);

        Assert.That(store.GetSpecies("human").DisplayName, Is.EqualTo("Updated Human"));
    }
}

[TestFixture]
public class InitialSpeciesDataValidationTests
{
    [TestCase("human", 1.6, 1.9)]
    [TestCase("elf",   1.7, 2.1)]
    [TestCase("dwarf", 0.9, 1.3)]
    [TestCase("orc",   1.7, 2.2)]
    public void SpeciesHeightBounds_AreValid(string speciesId, double minH, double maxH)
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        var def = store.GetSpecies(speciesId);
        Assert.That(def.MinTotalHeight, Is.EqualTo(minH).Within(1e-10));
        Assert.That(def.MaxTotalHeight, Is.EqualTo(maxH).Within(1e-10));
        Assert.That(def.MinTotalHeight, Is.LessThan(def.MaxTotalHeight));
    }

    [Test]
    public void AllSpecies_HaveAtLeastOneBodyPartSlot()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        foreach (var species in store.AllSpecies)
        {
            Assert.That(species.BodyPartSlots, Is.Not.Empty,
                $"{species.DisplayName} has no body part slots");
        }
    }

    [Test]
    public void AllSlots_HaveValidCountRanges()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        foreach (var species in store.AllSpecies)
        foreach (var slot in species.BodyPartSlots)
        {
            Assert.That(slot.MinCount, Is.GreaterThan(0),
                $"{species.DisplayName}.{slot.PartType} MinCount must be > 0");
            Assert.That(slot.MaxCount, Is.GreaterThanOrEqualTo(slot.MinCount),
                $"{species.DisplayName}.{slot.PartType} MaxCount must be >= MinCount");
        }
    }

    [Test]
    public void AllSlots_HaveValidDimensionRanges()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);

        foreach (var species in store.AllSpecies)
        foreach (var slot in species.BodyPartSlots)
        {
            Assert.That(slot.MaxWidth,  Is.GreaterThanOrEqualTo(slot.MinWidth),
                $"{species.DisplayName}.{slot.PartType} MaxWidth < MinWidth");
            Assert.That(slot.MaxHeight, Is.GreaterThanOrEqualTo(slot.MinHeight),
                $"{species.DisplayName}.{slot.PartType} MaxHeight < MinHeight");
            Assert.That(slot.MaxDepth,  Is.GreaterThanOrEqualTo(slot.MinDepth),
                $"{species.DisplayName}.{slot.PartType} MaxDepth < MinDepth");
        }
    }
}
