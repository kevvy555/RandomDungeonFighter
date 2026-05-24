using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat;

[TestFixture]
public sealed class EnvironmentalDamageServiceTest
{
    [Test]
    public void ApplyInstantDamage_throws_not_implemented()
    {
        var sut = new EnvironmentalDamageService();
        var target = new CreatureEntity();
        var part = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0);
        var packet = new DamagePacket { AttackerId = EntityId.New(), RawDamage = 10 };

        Assert.Throws<NotImplementedException>(() =>
            sut.ApplyInstantDamage(target, packet, part, new EnvironmentalSource { DamageTypeName = "Fall" }));
    }

    [Test]
    public void ApplyOverTimeDamage_throws_not_implemented()
    {
        var sut = new EnvironmentalDamageService();
        var target = new CreatureEntity();
        var part = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0);
        var packet = new DamagePacket { AttackerId = EntityId.New(), RawDamage = 5 };

        Assert.Throws<NotImplementedException>(() =>
            sut.ApplyOverTimeDamage(target, packet, part, new EnvironmentalSource { DamageTypeName = "Poison" },
                tickRateGameSeconds: 1.0));
    }
}
