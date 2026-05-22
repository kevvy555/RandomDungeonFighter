using RandomDungeonFighter.CoreGameEngine.Items.Materials;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Materials;

[TestFixture]
public sealed class MaterialCategoryGroupExtensionsTest
{
    [Test]
    public void SlotCost_and_LayerOrder_match_enum_values()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MaterialCategoryGroup.LightLayer.SlotCost(), Is.EqualTo(1));
            Assert.That(MaterialCategoryGroup.MediumLayer.SlotCost(), Is.EqualTo(2));
            Assert.That(MaterialCategoryGroup.HeavyLayer.SlotCost(), Is.EqualTo(3));
            Assert.That(MaterialCategoryGroup.LightLayer.LayerOrder(), Is.LessThan(MaterialCategoryGroup.HeavyLayer.LayerOrder()));
        });
    }
}
