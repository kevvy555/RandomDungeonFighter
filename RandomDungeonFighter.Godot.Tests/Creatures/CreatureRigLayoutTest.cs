using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

namespace RandomDungeonFighter.Godot.Tests.Creatures;

public sealed class CreatureRigLayoutTest
{
    [Test]
    public void EverySeededSpeciesKeepsAllExternalPartIdsAndDimensions()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        Assert.That(store.AllSpecies.Count, Is.GreaterThan(1));
        foreach (var species in store.AllSpecies)
        {
            var parts = new SpeciesBodyGenerator().Generate(species, 42);
            var layout = CreatureRigLayout.Build(parts);
            Assert.That(layout.Parts.Select(p => p.Part.ComponentId),
                Is.EquivalentTo(parts.Where(p => !p.IsOrgan).Select(p => p.ComponentId)), species.SpeciesId);
            Assert.That(layout.LargestExtent, Is.GreaterThan(0));
            foreach (var part in layout.Parts)
            {
                Assert.That(part.Size.X, Is.EqualTo((float)part.Part.Width).Within(.0001f));
                if (part.ParentId is { } parent)
                    Assert.That(layout.Parts.Single(p => p.Part.ComponentId == parent).Part.PartType,
                        Is.EqualTo(AnatomicalHierarchy.GetParentType(part.Part.PartType)));
            }
        }
    }

    [Test]
    public void MultiHeadFacePartsAttachToTheirOwnHead()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.AllSpecies.Single(s => s.BodyPartSlots.Any(p => p.PartType == BodyPartType.Head && p.MinCount == 2));
        var layout = CreatureRigLayout.Build(new SpeciesBodyGenerator().Generate(species, 42));
        var heads = layout.Parts.Where(p => p.Part.PartType == BodyPartType.Head).ToArray();
        Assert.That(heads.Length, Is.EqualTo(2));
        foreach (var head in heads)
            Assert.That(layout.Parts.Count(p => p.ParentId == head.Part.ComponentId && p.Part.PartType == BodyPartType.Eye), Is.EqualTo(2));
        Assert.That(layout.Parts.Where(p => p.Part.PartType == BodyPartType.UpperLeg).Select(p => p.Pivot).Distinct().Count(), Is.EqualTo(4));
    }

    [Test]
    public void DigitsAttachWithoutOverlappingLocalPivots()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        foreach (var species in store.AllSpecies)
        {
            var parts = new SpeciesBodyGenerator().Generate(species, 42);
            var layout = CreatureRigLayout.Build(parts);
            foreach (var digits in layout.Parts.Where(p => p.Part.PartType is BodyPartType.Finger or BodyPartType.Toe)
                         .GroupBy(p => p.ParentId))
            {
                Assert.That(digits.Key, Is.Not.Null);
                Assert.That(digits.Select(p => p.Pivot).Distinct().Count(), Is.EqualTo(digits.Count()));
            }
        }
    }

    [Test]
    public void MissingLeftArmDoesNotReassignForearmOrRenumberRightArm()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.AllSpecies.First(s => s.BodyPartSlots.Any(p => p.PartType == BodyPartType.UpperArm && p.MinCount == 2));
        var parts = new SpeciesBodyGenerator().Generate(species, 42);
        parts.RemoveAll(p => p.PartType == BodyPartType.UpperArm && p.SideIndex == 0);
        var layout = CreatureRigLayout.Build(parts);
        var right = layout.Parts.Single(p => p.Part.PartType == BodyPartType.UpperArm);
        var leftForearm = layout.Parts.Single(p => p.Part.PartType == BodyPartType.LowerArm && p.Part.SideIndex == 0);
        var rightForearm = layout.Parts.Single(p => p.Part.PartType == BodyPartType.LowerArm && p.Part.SideIndex == 1);
        Assert.That(right.PoseIndex, Is.EqualTo(1));
        Assert.That(leftForearm.ParentId, Is.Null);
        Assert.That(rightForearm.ParentId, Is.EqualTo(right.Part.ComponentId));
    }

    [Test]
    public void MissingAnatomyDoesNotGenerateFakeBodyParts()
    {
        var layout = CreatureRigLayout.Build(Array.Empty<BodyPartComponent>());
        Assert.That(layout.Parts, Is.Empty);
        Assert.That(layout.LargestExtent, Is.Zero);
    }
}
