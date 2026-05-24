using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;
using RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemAssemblyDrawOrderTest
{
    [Test]
    public void SortByCategory_StructuralBeforeFinishingBeforeAugment()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var item = ItemAssemblyTestFixture.CreateTwoPartSword();
        Assert.That(ItemAssemblyLayout.TryBuildItemLayout(item, 128, 128, 0.9f, defs, out var entries), Is.True);

        var mutable = entries.ToList();
        ItemAssemblyDrawOrder.SortByCategory(mutable, defs);
        entries = mutable;

        var categories = entries
            .Select(e => defs.TryGetPart(e.Part.DefinitionId, out var d) ? d.Category : PartCategory.Structural)
            .ToList();
        Assert.That(categories[0], Is.EqualTo(PartCategory.Structural));
        Assert.That(categories[1], Is.EqualTo(PartCategory.Finishing));
    }
}
