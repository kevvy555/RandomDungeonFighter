using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

[TestFixture]
public sealed class CreatureEntityTest
{
    [Test]
    public void TryCommitDeath_FirstCall_SetsIsDeadDeathStateBackingHealthAndStaysActive()
    {
        var creature = new CreatureEntity { MaxHealth = 100f, IsActive = false };
        creature.SetBodyParts(new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        });

        var first = creature.TryCommitDeath("Test cause", clearActiveDeathTimers: true);

        Assert.That(first, Is.True);
        Assert.That(creature.IsDead, Is.True);
        Assert.That(creature.IsActive, Is.True);
        Assert.That(creature.DeathState, Is.Not.Null);
        Assert.That(creature.DeathState!.IsDead, Is.True);
        Assert.That(creature.DeathState.CauseOfDeath, Is.EqualTo("Test cause"));
    }

    [Test]
    public void TryCommitDeath_SecondCall_IsNoOpAndReturnsFalse()
    {
        var creature = new CreatureEntity { MaxHealth = 50f };
        Assert.That(creature.TryCommitDeath("A", clearActiveDeathTimers: true), Is.True);
        Assert.That(creature.TryCommitDeath("B", clearActiveDeathTimers: true), Is.False);
        Assert.That(creature.DeathState!.CauseOfDeath, Is.EqualTo("A"));
    }

    [Test]
    public void TryCommitDeath_Repairs_IsDeadWithoutDeathStateFlag()
    {
        var creature = new CreatureEntity { MaxHealth = 10f, IsDead = true };
        var committed = creature.TryCommitDeath("Repair", clearActiveDeathTimers: true);

        Assert.That(committed, Is.True);
        Assert.That(creature.DeathState, Is.Not.Null);
        Assert.That(creature.DeathState!.IsDead, Is.True);
        Assert.That(creature.IsActive, Is.True);
    }
}
