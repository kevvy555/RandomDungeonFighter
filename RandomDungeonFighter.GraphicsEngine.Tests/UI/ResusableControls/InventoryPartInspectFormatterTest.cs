using RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.ResusableControls;

[TestFixture]
public sealed class InventoryPartInspectFormatterTest
{
    [Test]
    public void BuildSections_EmptyItem_ReturnsPlaceholderSection()
    {
        var item = ItemAssemblyTestFixture.CreateEmptyItem();
        var sections = InventoryPartInspectFormatter.BuildSections(item, null);
        Assert.That(sections[0].Lines[0].Value, Is.EqualTo("None"));
    }

    [Test]
    public void BuildSections_WithDefinitions_IncludesMaterialAndCategory()
    {
        var defs = ItemAssemblyTestFixture.CreateDefinitionStore();
        var item = ItemAssemblyTestFixture.CreateTwoPartSword();
        var sections = InventoryPartInspectFormatter.BuildSections(item, defs);
        Assert.That(sections, Has.Count.EqualTo(2));
        Assert.That(sections[0].Lines.Any(l => l.Label == "Part category"), Is.True);
    }
}
