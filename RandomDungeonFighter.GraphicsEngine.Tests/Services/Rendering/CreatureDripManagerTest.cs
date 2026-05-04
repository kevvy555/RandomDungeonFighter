using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class CreatureDripManagerTest
{
    [Test]
    public void GetCreatureDripPoolInitialBloodLitres_caps_extreme_bleed_rate()
    {
        var capped = CreatureDripManager.GetCreatureDripPoolInitialBloodLitres(50.0);
        Assert.That(capped, Is.EqualTo(0.75).Within(1e-9),
            "Stump-scale L/s must not produce limb-pool max radius like bleedRate*10 did");
    }

    [Test]
    public void GetCreatureDripPoolInitialBloodLitres_uses_bleed_window_and_floor()
    {
        Assert.That(CreatureDripManager.GetCreatureDripPoolInitialBloodLitres(0.0), Is.EqualTo(0.04).Within(1e-9));
        Assert.That(CreatureDripManager.GetCreatureDripPoolInitialBloodLitres(0.02), Is.EqualTo(0.05).Within(1e-9));
    }
}
