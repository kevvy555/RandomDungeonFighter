using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Arena;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.Arena;

[TestFixture]
public sealed class ArenaSetupScenePolicyTest
{
    [Test]
    public void BuildToggleKey_encodes_side_or_wildcard()
    {
        Assert.That(ArenaSetupScenePolicy.BuildToggleKey(BodyPartType.Torso, null, "Metal"), Is.EqualTo("Torso:*:Metal"));
        Assert.That(ArenaSetupScenePolicy.BuildToggleKey(BodyPartType.Hand, 1, "Cloth"), Is.EqualTo("Hand:1:Cloth"));
    }

    [Test]
    public void BuildLayerSelectionsFromToggles_includes_enabled_layers_only()
    {
        var toggles = new Dictionary<string, bool>(StringComparer.Ordinal);
        ArenaSetupScenePolicy.ApplyDefaultArmourSelections(toggles);
        var selections = ArenaSetupScenePolicy.BuildLayerSelectionsFromToggles(toggles);
        Assert.That(selections, Is.Not.Empty);
        Assert.That(selections.Values.Any(v => v.Metal), Is.True);
    }

    [Test]
    public void BuildArenaSessionConfig_uses_room_and_monster_counts()
    {
        var cfg = ArenaSetupScenePolicy.BuildArenaSessionConfig(42, 24, 3);
        Assert.That(cfg.Seed, Is.EqualTo(42));
        Assert.That(cfg.MinRoomSize, Is.EqualTo(24));
        Assert.That(cfg.MaxMonstersPerRoom, Is.EqualTo(3));
    }

    [TestCase(ArenaSeedMode.Reuse, 10, 10)]
    [TestCase(ArenaSeedMode.Increment, 10, 11)]
    public void ResolveNextSeed(ArenaSeedMode mode, int current, int expected) =>
        Assert.That(ArenaSetupScenePolicy.ResolveNextSeed(current, mode), Is.EqualTo(expected));
}
