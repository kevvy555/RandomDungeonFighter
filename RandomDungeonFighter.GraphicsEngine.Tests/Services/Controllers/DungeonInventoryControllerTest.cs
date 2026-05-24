using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

[TestFixture]
public sealed class DungeonInventoryControllerTest
{
    [TestCase(MaterialCategoryGroup.LightLayer, "Cloth")]
    [TestCase(MaterialCategoryGroup.MediumLayer, "Leather")]
    [TestCase(MaterialCategoryGroup.HeavyLayer, "Metal")]
    [TestCase((MaterialCategoryGroup)999, "Metal")]
    public void MapWearCategoryGroup_maps_material_layers(MaterialCategoryGroup group, string expected)
    {
        Assert.That(DungeonInventoryController.MapWearCategoryGroup(group), Is.EqualTo(expected));
    }
}
