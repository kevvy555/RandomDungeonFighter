using System;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Assembly;

[TestFixture]
public sealed class WeaponAssemblyBoundsTest
{
    // ── TryGetUnionAabbPx ────────────────────────────────────────

    [Test]
    public void TryGetUnionAabbPx_nullItem_returnsFalse()
    {
        var result = WeaponAssemblyBounds.TryGetUnionAabbPx(null, out _, out _, out _, out _);
        Assert.That(result, Is.False);
    }

    [Test]
    public void TryGetUnionAabbPx_itemWithNoParts_returnsFalse()
    {
        var item = MakeEmptyItem();
        var result = WeaponAssemblyBounds.TryGetUnionAabbPx(item, out _, out _, out _, out _);
        Assert.That(result, Is.False);
    }

    [Test]
    public void TryGetUnionAabbPx_singleCenteredPart_returnsCorrectBounds()
    {
        var item = MakeEmptyItem();
        // Part at (0,0) with width=0.4, height=0.1 and scale=1 -> half-extents=(0.2, 0.05)
        var part = MakePart(cx: 0.0, cy: 0.0, width: 0.4, height: 0.1);
        item.Parts[part.PartId] = part;

        var result = WeaponAssemblyBounds.TryGetUnionAabbPx(item, out float minX, out float minY, out float maxX, out float maxY);

        Assert.That(result, Is.True);
        Assert.That(minX, Is.EqualTo(-0.2f).Within(1e-5f));
        Assert.That(maxX, Is.EqualTo(0.2f).Within(1e-5f));
        Assert.That(minY, Is.EqualTo(-0.05f).Within(1e-5f));
        Assert.That(maxY, Is.EqualTo(0.05f).Within(1e-5f));
    }

    [Test]
    public void TryGetUnionAabbPx_twoSeparatedParts_returnsUnionBounds()
    {
        var item = MakeEmptyItem();
        // Part A at (-1, 0), Part B at (1, 0), both 0.4x0.2
        var partA = MakePart(cx: -1.0, cy: 0.0, width: 0.4, height: 0.2);
        var partB = MakePart(cx: 1.0, cy: 0.0, width: 0.4, height: 0.2);
        item.Parts[partA.PartId] = partA;
        item.Parts[partB.PartId] = partB;

        var result = WeaponAssemblyBounds.TryGetUnionAabbPx(item, out float minX, out float minY, out float maxX, out float maxY);

        Assert.That(result, Is.True);
        Assert.That(minX, Is.EqualTo(-1.2f).Within(1e-5f));
        Assert.That(maxX, Is.EqualTo(1.2f).Within(1e-5f));
    }

    // ── GetLargestSpanPx ─────────────────────────────────────────

    [Test]
    public void GetLargestSpanPx_widerThanTall_returnsWidth()
    {
        var span = WeaponAssemblyBounds.GetLargestSpanPx(minX: 0f, minY: 0f, maxX: 2f, maxY: 1f);
        Assert.That(span, Is.EqualTo(2.0f).Within(1e-5f));
    }

    [Test]
    public void GetLargestSpanPx_tallerThanWide_returnsHeight()
    {
        var span = WeaponAssemblyBounds.GetLargestSpanPx(minX: 0f, minY: 0f, maxX: 1f, maxY: 3f);
        Assert.That(span, Is.EqualTo(3.0f).Within(1e-5f));
    }

    [Test]
    public void GetLargestSpanPx_squareBounds_returnsEitherDimension()
    {
        var span = WeaponAssemblyBounds.GetLargestSpanPx(minX: 0f, minY: 0f, maxX: 2f, maxY: 2f);
        Assert.That(span, Is.EqualTo(2.0f).Within(1e-5f));
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static ItemInstance MakeEmptyItem()
    {
        var itemId = EntityId.New();
        var rootId = EntityId.New();
        return new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1"), itemId, rootId);
    }

    private static ItemPartComponent MakePart(double cx, double cy, double width, double height)
    {
        var id = EntityId.New();
        var transform = new Transform3D(cx, cy, 0, 0, 1.0, 1.0, 1.0);
        return new ItemPartComponent(
            componentId: id,
            definitionId: new DefinitionId("def_part"),
            materialId: new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            transform: transform,
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: width,
            height: height,
            depth: 0.02);
    }
}
