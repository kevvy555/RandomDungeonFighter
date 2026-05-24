using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Animation;

[TestFixture]
public sealed class GripCalculatorTest
{
    private GripCalculator _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new GripCalculator();

    [Test]
    public void DetermineGrip_no_hands_returns_none()
    {
        var stats = new MinimalCreatureStats(EntityId.New()) { Strength = 50, MaxCarryMass = 100 };
        var style = _sut.DetermineGrip(stats, Array.Empty<BodyPartComponent>(), weaponMass: 1f);
        Assert.That(style, Is.EqualTo(GripStyle.None));
    }

    [Test]
    public void DetermineGrip_light_weapon_one_handed_light()
    {
        var hand = MakeHand(sideIndex: 0);
        var stats = new MinimalCreatureStats(EntityId.New()) { Strength = 50, MaxCarryMass = 100 };
        var style = _sut.DetermineGrip(stats, new[] { hand }, weaponMass: 2f);
        Assert.That(style, Is.EqualTo(GripStyle.OneHandLight));
    }

    [Test]
    public void DetermineGrip_heavy_weapon_two_hands_when_available()
    {
        var hands = new[] { MakeHand(0), MakeHand(1) };
        var stats = new MinimalCreatureStats(EntityId.New()) { Strength = 50, MaxCarryMass = 100 };
        var style = _sut.DetermineGrip(stats, hands, weaponMass: 55f);
        Assert.That(style, Is.EqualTo(GripStyle.TwoHandHeavy));
    }

    [Test]
    public void AssignGrips_two_hand_style_splits_dominant_and_support()
    {
        var hands = new[] { MakeHand(0), MakeHand(1) };
        var stats = new MinimalCreatureStats(EntityId.New()) { MaxCarryMass = 100 };
        var grips = _sut.AssignGrips(stats, hands, weaponCount: 1, GripStyle.TwoHandHeavy);

        Assert.That(grips, Has.Count.EqualTo(2));
        Assert.That(grips[0].GripStrength, Is.EqualTo(0.6f).Within(1e-5f));
        Assert.That(grips[1].GripStrength, Is.EqualTo(0.4f).Within(1e-5f));
    }

    [Test]
    public void DetermineMultiWeaponGrip_two_light_weapons_dual_wield()
    {
        var hands = new[] { MakeHand(0), MakeHand(1) };
        var stats = new MinimalCreatureStats(EntityId.New()) { MaxCarryMass = 100 };
        var style = _sut.DetermineMultiWeaponGrip(stats, hands, new[] { 2f, 3f });
        Assert.That(style, Is.EqualTo(GripStyle.DualWield));
    }

    private static BodyPartComponent MakeHand(int sideIndex) =>
        new(EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Hand,
            0.08, 0.12, 0.04, _ => 1050.0) { SideIndex = sideIndex };
}
