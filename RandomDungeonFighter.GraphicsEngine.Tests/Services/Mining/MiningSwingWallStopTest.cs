using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.GraphicsEngine.Services.Mining;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Mining;

[TestFixture]
public sealed class MiningSwingWallStopTest
{
    [Test]
    public void GetImpactPhase_overhead_differs_from_angled()
    {
        var overhead = MiningSwingWallStop.GetImpactPhase(AttackId.MiningOverhead);
        var angled = MiningSwingWallStop.GetImpactPhase(AttackId.MiningAngled);

        Assert.That(overhead, Is.Not.EqualTo(angled));
        Assert.That(overhead, Is.GreaterThan(0f));
    }

    [Test]
    public void ComputeWeaponLengthScaleForSwingContact_clamps_to_reasonable_range()
    {
        var scale = MiningSwingWallStop.ComputeWeaponLengthScaleForSwingContact(
            AttackId.MiningAngled,
            normalizedSwingTime01: 0.5f,
            liveForeshorteningScale: 0.2f);

        Assert.That(scale, Is.InRange(0.15f, 1.2f));
    }
}
