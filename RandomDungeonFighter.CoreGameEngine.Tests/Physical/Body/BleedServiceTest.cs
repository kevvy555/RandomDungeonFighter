using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical.Body;

[TestFixture]
public sealed class BleedServiceTest
{
    private BleedService _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new BleedService();

    [Test]
    public void Update_zero_delta_returns_no_loss()
    {
        var creature = CreateCreatureWithBleed(bloodVolume: 4.0, totalBlood: 5.0);
        var before = creature.Blood.CurrentVolume;

        var result = _sut.Update(creature, 0.0);

        Assert.Multiple(() =>
        {
            Assert.That(result.BloodLost, Is.EqualTo(0.0));
            Assert.That(creature.Blood.CurrentVolume, Is.EqualTo(before));
            Assert.That(result.DeathOccurred, Is.False);
        });
    }

    [Test]
    public void Update_drains_blood_proportional_to_bleed_rate()
    {
        var creature = CreateCreatureWithBleed(bloodVolume: 10.0, totalBlood: 10.0);

        var expectedRate = creature.BodyParts[0].ActiveBleedRate;
        var result = _sut.Update(creature, 1.5);

        Assert.That(result.BloodLost, Is.EqualTo(expectedRate * 1.5).Within(1e-9));
        Assert.That(creature.Blood.CurrentVolume, Is.EqualTo(10.0 - expectedRate * 1.5).Within(1e-9));
        Assert.That(result.TotalBleedRate, Is.EqualTo(expectedRate).Within(1e-9));
    }

    [Test]
    public void Update_lethal_loss_commits_death()
    {
        var part = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0);
        part.DeepWoundCount = 20;
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(new[] { part });
        creature.Blood.TotalVolume = 1.0;
        creature.Blood.CurrentVolume = 0.01;

        var result = _sut.Update(creature, 10.0);

        Assert.That(result.DeathOccurred, Is.True);
        Assert.That(creature.IsDead, Is.True);
    }

    private static CreatureEntity CreateCreatureWithBleed(double bloodVolume, double totalBlood)
    {
        var part = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.UpperArm, 0.2, 0.3, 0.1, _ => 1000.0);
        part.CutCount = 2;
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(new[] { part });
        creature.Blood.TotalVolume = totalBlood;
        creature.Blood.CurrentVolume = bloodVolume;
        return creature;
    }
}
