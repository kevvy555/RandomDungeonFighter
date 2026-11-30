using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class PhysicalDungeonBrowserTest
{
    [Test]
    public void IdenticalLocalDungeonIndicesAreDistinctAcrossBodies()
    {
        var a=Guid.NewGuid();
        var b=Guid.NewGuid();
        var first=PhysicalDungeonBrowser.ForBody(a,"First",Body("First dungeon",7),8).Single();
        var second=PhysicalDungeonBrowser.ForBody(b,"Second",Body("Second dungeon",19),8).Single();
        Assert.That(first.Id.DungeonIndex,Is.EqualTo(second.Id.DungeonIndex));
        Assert.That(first.Id,Is.Not.EqualTo(second.Id));
        Assert.That(first.Name,Is.EqualTo("First dungeon"));
        Assert.That(second.Name,Is.EqualTo("Second dungeon"));
        Assert.That(first.SurfaceEntry,Is.EqualTo(VoxelAddress.FromAbsolute(7,0,0,8).Center));
        Assert.That(second.SurfaceEntry,Is.EqualTo(VoxelAddress.FromAbsolute(19,0,0,8).Center));
    }

    [Test]
    public void SnapshotReflectsCanonicalObjectiveCompletionWithoutMutatingScenario()
    {
        var id=Guid.NewGuid();
        var body=Body("Orc lair",7);
        var scenario=body.DungeonScenarios[0];
        var initial=PhysicalDungeonBrowser.ForBody(id,"Body",body,8).Single();
        Assert.That(initial.State,Is.EqualTo(ObjectiveState.NotStarted));
        scenario.Objective.Activate();
        Assert.That(PhysicalDungeonBrowser.ForBody(id,"Body",body,8).Single().State,
            Is.EqualTo(ObjectiveState.InProgress));
        Assert.That(scenario.Objective.Complete(),Is.True);
        scenario.MarkCompleted();
        var completed=PhysicalDungeonBrowser.ForBody(id,"Body",body,8).Single();
        Assert.That(completed.State,Is.EqualTo(ObjectiveState.Completed));
        Assert.That(completed.IsCompleted,Is.True);
        Assert.That(initial.IsCompleted,Is.False);
        Assert.That(scenario.Objective.Complete(),Is.False);
    }

    [Test]
    public void MissingOrSolidInteriorEntranceCannotBeTracked()
    {
        var body=Body("Orc lair",7);
        body.UndoDug(6,0,0);
        Assert.That(PhysicalDungeonBrowser.ResolveEntrance(body,0,8),Is.Null);
        Assert.That(PhysicalDungeonBrowser.ResolveEntrance(body,99,8),Is.Null);
        Assert.That(PhysicalDungeonBrowser.ForBody(Guid.NewGuid(),"Body",body,8).Single().SurfaceEntry,Is.Null);
    }

    private static CelestialBodyState Body(string name,long entryX)
    {
        var body=new CelestialBodyState { DungeonLayout=new SphereDungeonLayout() };
        body.DungeonLayout.Dungeons.Add(new(0,2,3));
        body.DungeonScenarios.Add(0,new DungeonScenario(0,name,DungeonTheme.OrcLair,3,
            new DungeonObjective(ObjectiveType.KillBoss,5,"Defeat boss"),new Dictionary<int,RoomType>()));
        body.SetRoom(entryX-1,0,0);
        body.SetDungeonEntrance(0,entryX-1,0,0);
        body.AddSurfaceEntryPosition(Math.PI/2,0,entryX,0,0,0);
        return body;
    }
}
