using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.Godot.Game.Application;
using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.Tests.Application;

[NonParallelizable]
public sealed class ArenaRuntimeTest
{
    private string _root=null!;
    private GameDataCatalog _catalog=null!;
    [SetUp]
    public void SetUp()
    {
        _root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        var species=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(species);
        _catalog=new GameDataCatalog(new GameDefinitionsStorage(Path.Combine(_root,"definitions.json")),
            GameDataSeeder.CreateSeedDocument(),
            new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(_root,"parts.json")),true),
            species,new SpeciesDefinitionService(species),new InjuryEffectDefinitionService());
    }
    [TearDown] public void TearDown()=>Directory.Delete(_root,true);

    [Test]
    public void FightEquipmentAndWorldAreIsolatedAndAbandonExportsExactlyOneLog()
    {
        var prior=GameSessionStore.Current;
        var config=new ArenaConfig(Seed:21,MonsterCount:2,PlayerStrength:17,PlayerStaminaMax:150);
        using(var arena=new ArenaRuntime(config,_catalog,new CraftingServices(),new GameSettings(),_root))
        {
            Assert.That(GameSessionStore.Current,Is.SameAs(prior));
            Assert.That(arena.Player.Strength,Is.EqualTo(17));
            Assert.That(arena.Player.StaminaMax,Is.EqualTo(150));
            Assert.That(arena.Items.GetItem(arena.Player.MainHandItemId!.Value),Is.Not.Null);
            Assert.That(arena.Controller.CurrentDigState!.Monsters.Count,Is.EqualTo(2));
            arena.Abandon();arena.Abandon();
            Assert.That(arena.Fight.Outcome,Is.EqualTo("ABANDONED"));
            Assert.That(arena.Controller.IsPlaying,Is.False);
            Assert.That(arena.LogError,Is.Null);
            Assert.That(File.Exists(arena.LogPath),Is.True);
            using var doc=JsonDocument.Parse(File.ReadAllText(arena.LogPath!));
            Assert.That(doc.RootElement.GetProperty("Outcome").GetString(),Is.EqualTo("ABANDONED"));
            Assert.That(doc.RootElement.GetProperty("Config").GetProperty("Seed").GetInt32(),Is.EqualTo(21));
        }
        Assert.That(Directory.GetFiles(_root,"arena_*.json").Length,Is.EqualTo(1));
        Assert.That(GameSessionStore.Current,Is.SameAs(prior));
    }

    [Test]
    public void RepeatCreatesFreshItemsAndPlayerRatherThanReusingDamagedInstances()
    {
        var config=new ArenaConfig(Seed:11,SeedMode:ArenaSeedMode.Reuse,MonsterCount:1);
        using var first=new ArenaRuntime(config,_catalog,new CraftingServices(),new GameSettings(),_root);
        var id=first.Player.Id;
        var item=first.Player.MainHandItemId;
        first.Player.StaminaCurrent=0;
        first.Abandon();
        using var next=new ArenaRuntime(first.Fight.NextConfig(),_catalog,new CraftingServices(),new GameSettings(),_root);
        Assert.That(next.Player.Id,Is.Not.EqualTo(id));
        Assert.That(next.Player.MainHandItemId,Is.Not.EqualTo(item));
        Assert.That(next.Items.GetItem(item!.Value),Is.Null);
        Assert.That(next.Player.StaminaCurrent,Is.EqualTo(config.PlayerStaminaMax));
        Assert.That(next.Fight.Outcome,Is.Null);
    }

    [Test]
    public void ExplicitCalibrationFlowsThroughArenaMovementAiAndPoseAndCannotBeSilentlyChanged()
    {
        var calibration=new PhysicalAnatomyCalibration(3);
        using var arena=new ArenaRuntime(new ArenaConfig(Seed:21,MonsterCount:1),_catalog,
            new CraftingServices(),new GameSettings(),_root,calibration);
        var controller=arena.Controller;
        Assert.That(controller.AnatomyCalibration,Is.SameAs(calibration));
        Assert.That(controller.PhysicalClearance,Is.EqualTo(calibration.StandingShape(arena.Player)));
        var monster=controller.CurrentDigState!.Monsters.Single();
        Assert.That(controller.ResolveMonsterClearance(monster),Is.EqualTo(calibration.StandingShape(monster)));
        arena.Advance(InputState.None,.05f);
        Assert.That(arena.Frame.GetPose(arena.Player.Id)?.Scale,Is.EqualTo(calibration.TilesPerMetre));
        Assert.That(arena.Frame.GetPose(monster.Id)?.Scale,Is.EqualTo(calibration.TilesPerMetre));
        controller.SaveSnapshot();
        var saved=controller.Session.LastControllerSnapshot!.Physical!;
        Assert.That(saved.MetresPerTile,Is.EqualTo(3));
        Assert.Throws<InvalidOperationException>(()=>PhysicalCalibrationTransition.Prepare(controller.Session,
            arena.World.Stream.Queries,saved,null,null));
        var restored=PhysicalCalibrationTransition.Prepare(controller.Session,arena.World.Stream.Queries,saved,
            calibration,controller.PhysicalClearance.Anatomy);
        Assert.That(restored,Is.EqualTo(saved));
    }
}
