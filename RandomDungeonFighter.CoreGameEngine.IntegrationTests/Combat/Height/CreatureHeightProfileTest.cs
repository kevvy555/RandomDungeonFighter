using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Height;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Height;

[TestFixture]
public sealed class CreatureHeightProfileTest
{
    [Test]
    public void FromParts_empty_uses_reasonable_default_body_span()
    {
        var p = CreatureHeightProfile.FromParts(new List<BodyPartComponent>());
        Assert.That(p.BodyMaxMetres, Is.GreaterThan(p.BodyMinMetres));
    }
}
