using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Doors;

[TestFixture]
public sealed class DoorInstanceTest
{
    [Test]
    public void IsBlocking_true_for_closed_opening_and_closing()
    {
        var door = new DoorInstance(EntityId.New()) { State = DoorState.Closed };
        Assert.That(door.IsBlocking, Is.True);

        door.State = DoorState.Opening;
        Assert.That(door.IsBlocking, Is.True);

        door.State = DoorState.Open;
        Assert.That(door.IsBlocking, Is.False);
    }

    [Test]
    public void ApplyDamage_destroys_door_at_zero_durability()
    {
        var door = new DoorInstance(EntityId.New())
        {
            Durability = 5,
            MaxDurability = 5,
            State = DoorState.Closed
        };

        var dealt = door.ApplyDamage(5);

        Assert.Multiple(() =>
        {
            Assert.That(dealt, Is.EqualTo(5));
            Assert.That(door.Durability, Is.EqualTo(0));
            Assert.That(door.State, Is.EqualTo(DoorState.Destroyed));
            Assert.That(door.IsAlive, Is.False);
            Assert.That(((IDamageable)door).IsTargetable, Is.False);
        });
    }

    [Test]
    public void ApplyDamage_ignored_when_destroyed()
    {
        var door = new DoorInstance(EntityId.New()) { State = DoorState.Destroyed };
        Assert.That(door.ApplyDamage(10), Is.EqualTo(0));
    }
}
