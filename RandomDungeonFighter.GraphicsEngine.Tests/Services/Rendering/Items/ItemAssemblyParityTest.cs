using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemAssemblyParityTest
{
    [Test]
    public void TryBuildItemLayout_TwoPartSword_MatchesLegacyHeadFormulas()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var item = ItemAssemblyTestFixture.CreateTwoPartSword();
        const int size = 128;

        Assert.That(ItemAssemblyTestFixture.TryComputeLegacyHeadLayout(item, defs, size, size, out var legacy), Is.True);
        Assert.That(ItemAssemblyLayout.TryBuildItemLayout(item, size, size, 1f, defs, out var entries), Is.True);
        Assert.That(entries.Count, Is.EqualTo(legacy.Count));
        Assert.That(entries.Count, Is.EqualTo(2));

        var legacySorted = legacy.OrderBy(p => p.ScreenY).ToList();
        var modernSorted = entries.OrderBy(e => e.ScreenY).ToList();

        for (var i = 0; i < legacySorted.Count; i++)
        {
            Assert.That(modernSorted[i].ScreenX, Is.EqualTo(legacySorted[i].ScreenX).Within(0.5f));
            Assert.That(modernSorted[i].ScreenY, Is.EqualTo(legacySorted[i].ScreenY).Within(0.5f));
            Assert.That(modernSorted[i].WidthPx, Is.EqualTo(legacySorted[i].WidthPx).Within(0.5f));
            Assert.That(modernSorted[i].HeightPx, Is.EqualTo(legacySorted[i].HeightPx).Within(0.5f));
        }
    }

    [Test]
    public void TryBuildItemLayout_TwoPartSword_PartPixelsLargerThanMinimum()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var item = ItemAssemblyTestFixture.CreateTwoPartSword();

        Assert.That(ItemAssemblyLayout.TryBuildItemLayout(item, 512, 512, 1f, defs, out var entries), Is.True);

        foreach (var e in entries)
        {
            Assert.That(e.WidthPx, Is.GreaterThan(4f));
            Assert.That(e.HeightPx, Is.GreaterThan(4f));
        }
    }

    [Test]
    public void TryBuildItemLayout_DrawOrder_StructuralBeforeFinishing()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var item = ItemAssemblyTestFixture.CreateTwoPartSword();

        Assert.That(ItemAssemblyLayout.TryBuildItemLayout(item, 256, 256, 1f, defs, out var entries), Is.True);
        Assert.That(entries.Count, Is.EqualTo(2));

        Assert.That(defs.TryGetPart(entries[0].Part.DefinitionId, out var first), Is.True);
        Assert.That(defs.TryGetPart(entries[1].Part.DefinitionId, out var second), Is.True);
        Assert.That(first.Category, Is.EqualTo(PartCategory.Structural));
        Assert.That(second.Category, Is.EqualTo(PartCategory.Finishing));
    }
}
