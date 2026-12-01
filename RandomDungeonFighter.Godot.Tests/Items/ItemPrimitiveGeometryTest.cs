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

    [Test]
    public void EquippedStarterWeaponUsesWorldScaleForEveryPartAndOffset()
    {
        var handle = Part(Transform3D.Identity);
        handle.Width = 15; handle.Height = 60; handle.Depth = 1;
        var blade = Part(new Transform3D(0, -54, 5, 0, 1, 1, 1));
        blade.Width = 30; blade.Height = 80; blade.Depth = 1;
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), handle.PartId);
        item.Parts[handle.PartId] = handle;
        item.Parts[blade.PartId] = blade;

        var geometry = ItemPrimitiveGeometry.ForHeldItem(item, ItemPrimitiveGeometry.EquippedAssemblyScale);
        var grip = geometry.Single(g => g.PartId == handle.PartId);
        var edge = geometry.Single(g => g.PartId == blade.PartId);
        Assert.That(grip.Center, Is.EqualTo(Vector3.Zero));
        Assert.That(grip.Size.Y, Is.EqualTo(.3f).Within(.0001f));
        Assert.That(edge.Size.X, Is.EqualTo(.15f).Within(.0001f));
        Assert.That(edge.Size.Y, Is.EqualTo(.4f).Within(.0001f));
        Assert.That(edge.Size.Z, Is.EqualTo(.005f).Within(.0001f));
        Assert.That(edge.Center.Y, Is.EqualTo(.27f).Within(.0001f));
        Assert.That(edge.Center.Z, Is.EqualTo(.025f).Within(.0001f));
        Assert.That(handle.Height, Is.EqualTo(60));
        Assert.That(blade.Transform.Y, Is.EqualTo(-54));
    }

    [Test]
    public void EquippedConversionPrecedesClampingAndPreservesWornOrigin()
    {
        var part = Part(new Transform3D(15, 20, 30, 90, 1, 2, 1));
        part.Height = 150;
        var geometry = ItemPrimitiveGeometry.FromPart(part, part.Transform, ItemPrimitiveGeometry.EquippedAssemblyScale);
        Assert.That(geometry.Center, Is.EqualTo(Vector3.Zero));
        Assert.That(geometry.Size.Y, Is.EqualTo(1.5f).Within(.0001f));
        Assert.That(geometry.RotationRadians, Is.EqualTo(-MathF.PI / 2).Within(.0001f));
    }
}
