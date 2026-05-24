using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat;

[TestFixture]
public sealed class WeaponPenetrationConfigTest
{
    [Test]
    public void Defaults_includes_all_standard_weapon_types()
    {
        Assert.Multiple(() =>
        {
            Assert.That(WeaponPenetrationConfig.Defaults, Does.ContainKey(WeaponType.Piercing));
            Assert.That(WeaponPenetrationConfig.Defaults, Does.ContainKey(WeaponType.Slashing));
            Assert.That(WeaponPenetrationConfig.Defaults, Does.ContainKey(WeaponType.Blunt));
        });
    }

    [Test]
    public void Piercing_has_higher_penetration_than_slashing()
    {
        var piercing = WeaponPenetrationConfig.Defaults[WeaponType.Piercing].PenetrationModifier;
        var slashing = WeaponPenetrationConfig.Defaults[WeaponType.Slashing].PenetrationModifier;
        Assert.That(piercing, Is.GreaterThan(slashing));
    }
}
