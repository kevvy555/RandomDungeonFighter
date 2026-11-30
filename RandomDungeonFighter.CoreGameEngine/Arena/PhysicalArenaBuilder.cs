using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.World;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Builds a temporary room using the same physical voxels and actor
/// coordinates as normal dungeon gameplay. Never publishes a global session.</summary>
public static class PhysicalArenaBuilder
{
    public static GameSession Build(ArenaConfig config,EntityId playerId,IReadOnlyList<MonsterInstance> opponents)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(opponents);
        if(config.RoomSize is <10 or >60||config.MonsterCount is <1 or >100||opponents.Count!=config.MonsterCount)
            throw new ArgumentException("Invalid arena room or opponent count.");
        var size=SegmentSize.Default;
        var spatial=new SpatialManager(config.Seed){SegmentSizeTiles=size};
        var shape=new SphereRegionShape(.5,.5,.5,1.5);
        var region=new Region(Guid.NewGuid(),"Arena",RegionType.CelestialBody,shape.BoundingBox,config.Seed,shape:shape);
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        var side=config.RoomSize;
        for(var y=1;y<side-1;y++)
        for(var x=1;x<side-1;x++)
        for(var z=0;z<3;z++)
            body.SetRoom(x,y,z);
        var center=side/2;
        var position=new SpatialCoordinate(0,0,0,center+.5f,center+.5f,.5f);
        // The controller still requires a compatibility SegmentWorld, but no
        // planar arena map, collision or simulation is generated or consulted.
        var map=new DensityMap(1,1);
        var tiles=new TileMap(1,1);
        var player=new PlaceholderEntity(playerId,position);
        var world=new SegmentWorld(map,player);
        var session=new GameSession(playerId,new SessionConfig(size,config.Seed,5f,RoomCount:1,
            MinLevelCount:1,MaxLevelCount:1),map,tiles,new TileLayer(),world,
            [map],[tiles],[true],1,[[0]],config.Seed,[0],[true])
        {
            Spatial=spatial,
            IsArena=true,
            LastControllerSnapshot=new ControllerSnapshot
            {
                Physical=new(position,PhysicalMovementContext.Underground,region.Id,0,0,0,0,0),
                UndergroundMode=true,SurfaceModeChecked=true
            }
        };
        session.SphereDigStates.Add(region.Id,body);
        PlaceOpponents(config,opponents,body,center,size);
        return session;
    }

    private static void PlaceOpponents(ArenaConfig config,IReadOnlyList<MonsterInstance> opponents,
        CelestialBodyState body,int center,int size)
    {
        var random=new Random(config.Seed+1000);
        var cells=new List<(int X,int Y)>();
        for(var y=1;y<config.RoomSize-1;y++)
        for(var x=1;x<config.RoomSize-1;x++)
            if((x-center)*(x-center)+(y-center)*(y-center)>=4)cells.Add((x,y));
        if(cells.Count<opponents.Count)
            throw new InvalidOperationException("Arena room is too small to place all opponents without overlap.");
        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(cells));
        for(var i=0;i<opponents.Count;i++)
        {
            var monster=opponents[i];var cell=cells[i];
            monster.SetPhysicalLocation(new SpatialCoordinate(0,0,0,cell.X+.5f,cell.Y+.5f,.5f),0,0,size);
            monster.OriginRoomCenterX=center+.5f;monster.OriginRoomCenterY=center+.5f;
            monster.OriginRoomRadius=ArenaSessionBuilder.GetRoomRadius(config.RoomSize);
            body.Monsters.Add(monster);
        }
    }
}
