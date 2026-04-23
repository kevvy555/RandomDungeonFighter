using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class VitalOrganFatalityTest
{
    [Test]
    public void IsOrganNonViable_DefaultThreshold_OnlyZeroHealth()
    {
        var def = new OrganDefinition { FailureOrganHealthMax = 0f };
        Assert.That(VitalOrganFatality.IsOrganNonViable(0.01f, def), Is.False);
        Assert.That(VitalOrganFatality.IsOrganNonViable(0f, def), Is.True);
    }

    [Test]
    public void IsOrganNonViable_WithBrainThreshold()
    {
        var def = new OrganDefinition { FailureOrganHealthMax = 0.35f };
        Assert.That(VitalOrganFatality.IsOrganNonViable(0.36f, def), Is.False);
        Assert.That(VitalOrganFatality.IsOrganNonViable(0.35f, def), Is.True);
    }

    [Test]
    public void TryGetDefinition_ReturnsFirstMatch()
    {
        var species = InitialSpeciesData.Human.Definition;
        var brain = VitalOrganFatality.TryGetDefinition(species, BodyPartType.Brain);
        Assert.That(brain, Is.Not.Null);
        Assert.That(brain!.FailureOrganHealthMax, Is.EqualTo(0.35f).Within(0.001f));
    }
}
