using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.GraphicsEngine.Items;

namespace RandomDungeonFighter.Godot.Tests.Items;

public sealed class ItemPrimitiveGeometryTest
{
    private static ItemPartComponent Part(Transform3D transform, double condition = 1)
        => new(EntityId.New(), new DefinitionId("part"), new DefinitionId("mat_iron"), 50, 50, transform,
            new DurabilityState(condition), new InstabilityState(0), .2, .4, .1);

    [Test]
    public void AllThreeAssemblyAxesAndPartScaleAreRetained()
    {
        var part = Part(new Transform3D(3, 4, 5, 90, 2, 3, 4));
        var geometry = ItemPrimitiveGeometry.FromPart(part, new Transform3D(1, 2, 3, 0, 1, 1, 1));
        Assert.That(geometry.PartId, Is.EqualTo(part.PartId));
        Assert.That(geometry.Center, Is.EqualTo(new Vector3(2,-2,2)));
        Assert.That(geometry.Size.X, Is.EqualTo(.4f).Within(.0001));
        Assert.That(geometry.Size.Y, Is.EqualTo(1.2f).Within(.0001));
        Assert.That(geometry.Size.Z, Is.EqualTo(.4f).Within(.0001));
        Assert.That(geometry.RotationRadians, Is.EqualTo(-MathF.PI/2).Within(.0001));
    }

    [Test]
    public void HeldAssemblyUsesActualRootAndOmitsDestroyedParts()
    {
        var root = Part(new Transform3D(4, 7, 9, 0, 1, 1, 1));
        var blade = Part(new Transform3D(4, 6, 9.5, 0, 1, 1, 1));
        var destroyed = Part(Transform3D.Identity, 0);
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), root.PartId);
        foreach (var part in new[] { root, blade, destroyed }) item.Parts[part.PartId] = part;
        var geometry = ItemPrimitiveGeometry.ForHeldItem(item);
        Assert.That(geometry.Count, Is.EqualTo(2));
        Assert.That(geometry.Single(g => g.PartId == root.PartId).Center, Is.EqualTo(Vector3.Zero));
        Assert.That(geometry.Single(g => g.PartId == blade.PartId).Center, Is.EqualTo(new Vector3(0,1,.5f)));
        item.Parts.Remove(root.PartId);
        Assert.That(ItemPrimitiveGeometry.ForHeldItem(item), Is.Empty);
    }
}
