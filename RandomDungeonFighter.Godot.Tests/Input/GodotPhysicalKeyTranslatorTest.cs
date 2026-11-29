using Godot;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.Godot.Game.Input;

namespace RandomDungeonFighter.Godot.Tests.Input;

public sealed class GodotPhysicalKeyTranslatorTest
{
    [Test]
    public void AllCanonicalKeysHaveAUniquePhysicalMappingExceptShiftLocations()
    {
        var keys = Enum.GetValues<Key>();
        var mapped = keys.Select(key => GodotPhysicalKeyTranslator.Translate(key)).Where(x => x.HasValue).ToHashSet();
        mapped.Add(GodotPhysicalKeyTranslator.Translate(Key.Shift, KeyLocation.Right));
        foreach (var key in Enum.GetValues<GameKey>())
            Assert.That(mapped.Contains(key), Is.True, $"Missing mapping for {key}");
    }

    [Test]
    public void DigitAndModifierMappingsMatchLegacyKeyContracts()
    {
        Assert.That(GodotPhysicalKeyTranslator.Translate((Key)'3'), Is.EqualTo(GameKey.D3));
        Assert.That(GodotPhysicalKeyTranslator.Translate(Key.Shift, KeyLocation.Left), Is.EqualTo(GameKey.LeftShift));
        Assert.That(GodotPhysicalKeyTranslator.Translate(Key.Shift, KeyLocation.Right), Is.EqualTo(GameKey.RightShift));
    }
}
