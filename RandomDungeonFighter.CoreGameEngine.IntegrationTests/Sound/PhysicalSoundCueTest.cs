using RandomDungeonFighter.CoreGameEngine.Sound;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Sound;

public sealed class PhysicalSoundCueTest
{
    [Test]
    public void FootstepsAccumulateActualTravelAndRetainRemainder()
    {
        var cadence=new PhysicalFootstepCadence();
        Assert.That(cadence.Advance(.3,true),Is.False);
        Assert.That(cadence.Advance(.3,true),Is.True);
        Assert.That(cadence.Advance(.51,true),Is.True);
    }

    [TestCase(0,true)]
    [TestCase(.5,false)]
    [TestCase(10,true)]
    [TestCase(double.NaN,true)]
    public void InvalidStationaryAirborneOrTeleportMotionResetsCadence(double distance,bool grounded)
    {
        var cadence=new PhysicalFootstepCadence();
        cadence.Advance(.5,true);
        Assert.That(cadence.Advance(distance,grounded),Is.False);
        Assert.That(cadence.Advance(.1,true),Is.False);
    }
}
