using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.World;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class PhysicalEnvironmentImpactTest
{
    [TestCase(false,false)]
    [TestCase(true,false)]
    [TestCase(false,true)]
    [TestCase(true,true)]
    public void CanonicalSwingProducesTerrainImpactAndRejectsBrokenTool(bool broken,bool physicalCatalogue)
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try
        {
            var species=new SpeciesDefinitionStore();InitialSpeciesData.SeedAll(species);
            var anatomy=new SpeciesDefinitionService(species);
            var definitions=new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(),
                new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(path,"parts.json")),true),physicalCatalogue);
            var items=new ItemStorageService();var equip=new EquipService();
            var player=new ArenaCharacterFactory(species,definitions,items,equip).CreatePlayer(
                new ArenaConfig(PlayerStrength:physicalCatalogue?10:100,PlayerStaminaMax:physicalCatalogue?100:1000,PlayerWeaponArchetype:physicalCatalogue?"Short Sword":"Long Sword"),EntityId.New());
            var weapon=items.GetItem(player.MainHandItemId!.Value)!;
            Assert.That(weapon,Is.Not.Null);
            if(broken)weapon.LifecycleState=ItemLifecycleState.Broken;
            var session=CreateFixture(player.Id);
            var body=session.SphereDigStates.Single().Value;
            using var network=new MultiplayerManager();
            var controller=new GameSessionController(session,network);
            controller.RestoreSnapshot(session.LastControllerSnapshot!);
            controller.EnablePhysicalMovement(new WorldVolumeQueries(8,session.CreateVolume));
            var materials=new MaterialAggregationService();var derived=new DerivedStatsService(materials);
            var pipeline=new DamagePipelineService(new HitLocationService(),new WoundService(),new InjuryEffectService(),
                new InjuryEffectDefinitionService(),new CriticalInjuryService(new DeathTimerService()),anatomy,
                new DamageReportPool(),items);
            var combat=new CombatService(pipeline,new CombatOutcomeProcessor(new SeveranceService(equip),equip),
                rng:new Random(42),durabilityService:new DurabilityService(materials),defs:definitions,itemStorage:items);
            var physical=new PhysicalCombatSession(definitions,derived,anatomy,items,combat);
            physical.Reset(42);
            var stamina=player.StaminaCurrent;
            physical.RequestPlayerAttack(Vector3.UnitX);
            physical.Advance(controller,player,[],1,0);
            if(broken)
            {
                Assert.That(body.ResourceChunks,Is.Empty);
                Assert.That(body.Geometry.PartialDamage,Is.Empty);
                Assert.That(player.StaminaCurrent,Is.EqualTo(stamina));
                Assert.That(physical.LastAction,Does.Contain("broken"));
            }
            else if(physicalCatalogue)
            {
                Assert.That(physical.LastAction,Does.Contain("Terrain"));
                Assert.That(player.StaminaCurrent,Is.LessThan(stamina));
                Assert.That(body.Geometry.PartialDamage.Count+body.ResourceChunks.Count,Is.GreaterThan(0));
            }
            else
            {
                Assert.That(body.ResourceChunks.Count,Is.EqualTo(1),$"Action result: {physical.LastAction}");
                Assert.That(body.ResourceChunks[0].MaterialId,Is.EqualTo(new DefinitionId("mat_iron")));
                Assert.That(player.StaminaCurrent,Is.LessThan(stamina));
                Assert.That(body.ResourceChunks[0].Mass,Is.GreaterThan(0));
                Assert.That(physical.LastAction,Does.Contain("Terrain"));
            }
            var count=body.ResourceChunks.Count;
            physical.Advance(controller,player,[],2,2);
            Assert.That(body.ResourceChunks.Count,Is.EqualTo(count));
        }
        finally{Directory.Delete(path,true);}
    }

    private static GameSession CreateFixture(EntityId playerId)
    {
        const int size=8;
        var spatial=new SpatialManager(42){SegmentSizeTiles=size};
        var sphere=new SphereRegionShape(0,0,0,4);
        var region=new Region(Guid.NewGuid(),"Mining fixture",RegionType.CelestialBody,sphere.BoundingBox,42,shape:sphere);
        spatial.AddRootRegion(region);spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        body.SetRoom(0,0,0);body.SetMaterialId(1,0,0,new DefinitionId("mat_iron"));
        var start=VoxelAddress.FromAbsolute(0,0,0,size).Center;
        var map=new DensityMap(1,1);var tiles=new TileMap(1,1);
        var session=new GameSession(playerId,new SessionConfig(size,42,6,RoomCount:1),map,tiles,
            new TileLayer(),new SegmentWorld(map,new PlaceholderEntity(playerId,start)),
            [map],[tiles],[true],1,[[0]],42,[0],[true])
        {
            Spatial=spatial,LastControllerSnapshot=new ControllerSnapshot
            {
                Physical=new(start,PhysicalMovementContext.Underground,region.Id,0,0,0,0,0),
                UndergroundMode=true,SurfaceModeChecked=true
            }
        };
        session.SphereDigStates.Add(region.Id,body);
        return session;
    }
}
