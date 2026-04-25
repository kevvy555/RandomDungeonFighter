using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Arena;

[TestFixture]
public sealed class ArenaArmourConfigTest
{
    [Test]
    public void GetLayersForPart_UsesSideSpecificSelection()
    {
        var config = new ArenaArmourConfig(
            ClothMaterialId: "mat_cloth",
            LeatherMaterialId: "mat_leather",
            MetalMaterialId: "mat_iron",
            LayerSelections: new Dictionary<string, ArenaArmourLayerSelection>
            {
                [ArenaArmourConfig.BuildSelectionKey(BodyPartType.UpperArm, 0)] =
                    new ArenaArmourLayerSelection(Cloth: true),
                [ArenaArmourConfig.BuildSelectionKey(BodyPartType.UpperArm, 1)] =
                    new ArenaArmourLayerSelection(Metal: true)
            });

        var left = config.GetLayersForPart(BodyPartType.UpperArm, 0);
        var right = config.GetLayersForPart(BodyPartType.UpperArm, 1);

        Assert.That(left.Count, Is.EqualTo(1));
        Assert.That(left[0].LayerLabel, Is.EqualTo("Cloth"));
        Assert.That(right.Count, Is.EqualTo(1));
        Assert.That(right[0].LayerLabel, Is.EqualTo("Metal"));
    }

    [Test]
    public void HasAnyArmour_TrueWhenAnySelectionEnabled()
    {
        var config = new ArenaArmourConfig(
            LayerSelections: new Dictionary<string, ArenaArmourLayerSelection>
            {
                [ArenaArmourConfig.BuildSelectionKey(BodyPartType.Torso, null)] =
                    new ArenaArmourLayerSelection(Leather: true)
            });

        Assert.That(config.HasAnyArmour, Is.True);
    }
}
