using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Body;

[TestFixture]
public class BodyPartBloodVolumeTest
{
    [Test]
    public void BloodVolumeLitres_equals_mass_times_constant()
    {
        var part = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.UpperLeg,
            width: 0.15, height: 0.45, depth: 0.15,
            densityResolver: _ => 1050.0);

        var expectedMass = 0.15 * 0.45 * 0.15 * 1050.0;
        var expectedBlood = expectedMass * BloodState.BloodVolumePerKg;

        Assert.That(part.BloodVolumeLitres, Is.EqualTo(expectedBlood).Within(1e-6));
    }

    [Test]
    public void BloodVolumeLitres_is_zero_for_zero_volume_part()
    {
        var part = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.Finger,
            width: 0, height: 0, depth: 0);

        Assert.That(part.BloodVolumeLitres, Is.EqualTo(0.0));
    }

    [Test]
    public void Larger_part_has_more_blood_than_smaller()
    {
        var leg = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.UpperLeg,
            width: 0.15, height: 0.5, depth: 0.15,
            densityResolver: _ => 1050.0);

        var finger = new BodyPartComponent(
            EntityId.New(), new DefinitionId("flesh"), BodyPartType.Finger,
            width: 0.02, height: 0.06, depth: 0.02,
            densityResolver: _ => 1050.0);

        Assert.That(leg.BloodVolumeLitres, Is.GreaterThan(finger.BloodVolumeLitres));
    }
}
