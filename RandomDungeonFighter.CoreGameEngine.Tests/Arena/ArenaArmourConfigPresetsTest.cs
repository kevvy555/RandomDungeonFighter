using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Arena;

[TestFixture]
public sealed class ArenaArmourConfigPresetsTest
{
    [Test]
    public void None_has_no_armour_layers()
    {
        Assert.That(ArenaArmourConfig.None.HasAnyArmour, Is.False);
        Assert.That(ArenaArmourConfig.None.GetLayersForPart(BodyPartType.Torso, 0), Is.Empty);
    }

    [Test]
    public void StarterClothing_has_cloth_on_torso_and_leather_only_on_feet()
    {
        var cfg = ArenaArmourConfig.StarterClothing;
        var torso = cfg.GetLayersForPart(BodyPartType.Torso, 0);
        Assert.That(torso.Select(t => t.LayerLabel), Is.EqualTo(new[] { "Cloth" }));

        var foot = cfg.GetLayersForPart(BodyPartType.Foot, 0);
        Assert.That(foot.Select(t => t.LayerLabel), Is.EqualTo(new[] { "Cloth", "Leather" }));

        Assert.That(cfg.GetLayersForPart(BodyPartType.Head, 0), Is.Empty);
        Assert.That(cfg.GetLayersForPart(BodyPartType.Hand, 0), Is.Empty);
        Assert.That(cfg.HasAnyArmour, Is.True);
    }

    [Test]
    public void FullPlate_torso_has_three_layers()
    {
        var layers = ArenaArmourConfig.FullPlate.GetLayersForPart(BodyPartType.Torso, 0);
        Assert.That(layers.Select(l => l.LayerLabel), Is.EqualTo(new[] { "Cloth", "Leather", "Metal" }));
    }

    [Test]
    public void GetLayersForPart_falls_back_to_any_side_key()
    {
        var config = new ArenaArmourConfig(
            LayerSelections: new Dictionary<string, ArenaArmourLayerSelection>(StringComparer.Ordinal)
            {
                [ArenaArmourConfig.BuildSelectionKey(BodyPartType.Torso, null)] =
                    new ArenaArmourLayerSelection(Cloth: true)
            });

        var left = config.GetLayersForPart(BodyPartType.Torso, 0);
        var right = config.GetLayersForPart(BodyPartType.Torso, 1);
        Assert.That(left.Select(l => l.LayerLabel), Is.EqualTo(new[] { "Cloth" }));
        Assert.That(right.Select(l => l.LayerLabel), Is.EqualTo(new[] { "Cloth" }));
    }
}
