using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class DungeonPopulationCoordinatorTest
{
    private static DungeonScenario Scenario(int index, int bossRoom)
        => new(index, "Dungeon", DungeonTheme.OrcLair, 1,
            new DungeonObjective(ObjectiveType.KillBoss, bossRoom, "Defeat boss"),
            new Dictionary<int, RoomType> { [bossRoom] = RoomType.Boss });

    [Test]
    public void EnteredObjectivesActivateOnceAndKeepEntryOrder()
    {
        var first = Scenario(0, 10);
        var second = Scenario(1, 20);
        var scenarios = new Dictionary<int, DungeonScenario> { [0] = first, [1] = second };
        var coordinator = new DungeonPopulationCoordinator();
        Assert.That(coordinator.Activate(scenarios, -1), Is.Null);
        coordinator.Activate(scenarios, 0);
        first.Objective.Complete();
        coordinator.Activate(scenarios, 1);
        coordinator.Activate(scenarios, 0);
        Assert.That(first.Objective.State, Is.EqualTo(ObjectiveState.Completed));
        Assert.That(second.Objective.State, Is.EqualTo(ObjectiveState.InProgress));
        Assert.That(coordinator.EnteredDungeonIndices, Is.EqualTo(new[] { 0, 1 }));
    }

    [Test]
    public void BossRoomMustBelongToCurrentLevel()
    {
        var scenario = Scenario(0, 10);
        var layout = new SphereDungeonLayout();
        layout.Rooms.Add(new SphereDungeonLayout.RoomInfo(10, 2, 0, 0, 3, SphereDungeonLayout.RoomShape.Square));
        Assert.That(DungeonPopulationCoordinator.FindBossRoom(scenario, layout, 1), Is.Null);
        Assert.That(DungeonPopulationCoordinator.FindBossRoom(scenario, layout, 2)?.Id, Is.EqualTo(10));
    }

    [Test]
    public void SwingTimersCannotFallBelowZero()
    {
        var monsters = new[] { new MonsterInstance { SwingTimer = 0.2f }, new MonsterInstance { SwingTimer = 1f } };
        DungeonPopulationCoordinator.AdvanceSwingTimers(monsters, 0.5f);
        Assert.That(monsters[0].SwingTimer, Is.Zero);
        Assert.That(monsters[1].SwingTimer, Is.EqualTo(0.5f));
    }
}
