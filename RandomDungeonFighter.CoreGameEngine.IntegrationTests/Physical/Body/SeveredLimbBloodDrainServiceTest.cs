using System;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Body;

[TestFixture]
public class SeveredLimbBloodDrainServiceTest
{
    private static SeveredLimbBloodDrain MakeDrain(double bloodLitres) => new()
    {
        LimbObjectId = Guid.NewGuid(),
        InitialBloodLitres = bloodLitres,
        RemainingBloodLitres = bloodLitres,
        WorldX = 10f,
        WorldY = 20f,
        DepthLevel = 0,
        DungeonIndex = 0,
        BloodColorPacked = 0xFF0000FF
    };

    [Test]
    public void Update_drains_blood_exponentially()
    {
        var svc = new SeveredLimbBloodDrainService();
        var drain = MakeDrain(1.0);
        svc.AddDrain(drain);

        var results = svc.Update(1.0);

        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].LitresLostThisTick, Is.GreaterThan(0.0));
        Assert.That(drain.RemainingBloodLitres, Is.LessThan(1.0));
    }

    [Test]
    public void Drain_rate_decreases_over_time()
    {
        var svc = new SeveredLimbBloodDrainService();
        var drain = MakeDrain(1.0);
        svc.AddDrain(drain);

        var r1 = svc.Update(1.0);
        var firstLoss = r1[0].LitresLostThisTick;

        var r2 = svc.Update(1.0);
        var secondLoss = r2[0].LitresLostThisTick;

        Assert.That(secondLoss, Is.LessThan(firstLoss),
            "Second tick should drain less than first (exponential decay)");
    }

    [Test]
    public void Leg_drains_longer_than_finger()
    {
        var legBlood = 0.15 * 0.45 * 0.15 * 1050.0 * 0.07;
        var fingerBlood = 0.02 * 0.06 * 0.02 * 1050.0 * 0.07;

        var legDrain = MakeDrain(legBlood);
        var fingerDrain = MakeDrain(fingerBlood);

        var legSvc = new SeveredLimbBloodDrainService();
        legSvc.AddDrain(legDrain);

        var fingerSvc = new SeveredLimbBloodDrainService();
        fingerSvc.AddDrain(fingerDrain);

        var legTicks = 0;
        while (!legDrain.IsExhausted && legTicks < 10000)
        {
            legSvc.Update(0.1);
            legTicks++;
        }

        var fingerTicks = 0;
        while (!fingerDrain.IsExhausted && fingerTicks < 10000)
        {
            fingerSvc.Update(0.1);
            fingerTicks++;
        }

        Assert.That(legTicks, Is.GreaterThan(fingerTicks),
            "Leg should take more ticks to drain than finger");
    }

    [Test]
    public void Exhausted_drain_is_removed_on_next_update()
    {
        var svc = new SeveredLimbBloodDrainService();
        var drain = MakeDrain(0.0001);
        svc.AddDrain(drain);

        for (var i = 0; i < 100; i++)
            svc.Update(1.0);

        Assert.That(svc.ActiveDrains, Is.Empty);
    }

    [Test]
    public void TotalDrainedLitres_accumulates()
    {
        var svc = new SeveredLimbBloodDrainService();
        var drain = MakeDrain(0.5);
        svc.AddDrain(drain);

        svc.Update(1.0);
        svc.Update(1.0);

        Assert.That(drain.TotalDrainedLitres, Is.GreaterThan(0.0));
        Assert.That(drain.TotalDrainedLitres + drain.RemainingBloodLitres,
            Is.EqualTo(0.5).Within(1e-6),
            "Drained + remaining should equal initial");
    }
}
