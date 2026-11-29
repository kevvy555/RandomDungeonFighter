using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Arena;

[TestFixture]
public sealed class ArenaArmourSetupPolicyTest
{
    [Test]
    public void BuildToggleKey_encodes_side_or_wildcard()
    {
        Assert.That(ArenaArmourSetupPolicy.BuildToggleKey(BodyPartType.Torso, null, "Metal"), Is.EqualTo("Torso:*:Metal"));
        Assert.That(ArenaArmourSetupPolicy.BuildToggleKey(BodyPartType.Hand, 1, "Cloth"), Is.EqualTo("Hand:1:Cloth"));
    }

    [Test]
    public void BuildLayerSelectionsFromToggles_includes_enabled_layers_only()
    {
        var toggles = new Dictionary<string, bool>(StringComparer.Ordinal);
        ArenaArmourSetupPolicy.ApplyDefaultArmourSelections(toggles);
        var selections = ArenaArmourSetupPolicy.BuildLayerSelectionsFromToggles(toggles);
        Assert.That(selections, Is.Not.Empty);
        Assert.That(selections.Values.Any(v => v.Metal), Is.True);
    }
}
