using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Providers;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Builds a temporary room using the same physical voxels and actor
/// coordinates as normal dungeon gameplay. Never publishes a global session.</summary>
public static class PhysicalArenaBuilder
{
    public static GameSession Build(ArenaConfig config,EntityId playerId,IReadOnlyList<MonsterInstance> opponents,
        PhysicalClearanceShape? playerShape=null,Func<MonsterInstance,PhysicalClearanceShape>? opponentShape=null,
        PhysicalAnatomyCalibration? calibration=null)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(opponents);
        if(config.RoomSize is <10 or >60||config.MonsterCount is <1 or >100||opponents.Count!=config.MonsterCount)
            throw new ArgumentException("Invalid arena room or opponent count.");
        if(calibration is not null&&(playerShape is not {Anatomy:not null}||opponentShape is null))
            throw new ArgumentException("Calibrated arena requires calibrated player and opponent clearance.");
        var size=SegmentSize.Default;
        var spatial=new SpatialManager(config.Seed){SegmentSizeTiles=size};
        var shape=new SphereRegionShape(.5,.5,.5,1.5);
        var region=new Region(Guid.NewGuid(),"Arena",RegionType.CelestialBody,shape.BoundingBox,config.Seed,shape:shape);
        spatial.AddRootRegion(region);
        spatial.RegisterContentProvider(RegionType.CelestialBody,new RockContentProvider(size));
        var body=new CelestialBodyState();
        var side=config.RoomSize;
        var roomId=body.NextStructureId();
        body.RegisterStructure(roomId,new StructureDisplayInfo("Arena room",[("Width",$"{side-2}"),("Length",$"{side-2}")]));
        for(var y=1;y<side-1;y++)
        for(var x=1;x<side-1;x++)
        for(var z=0;z<3;z++)
        {
            body.SetRoom(x,y,z);
            body.SetStructureId(x,y,z,roomId);
        }
        var center=side/2;
        var world=new WorldVolumeQueries(size,address=>new CelestialSegmentVolume(address,size,shape,body));
        var terrain=new TerrainMotionSolver(world);
        var position=SpawnPosition(center,center,size,terrain,playerShape);
        var session=GameSession.CreatePhysicalCarrier(playerId,new SessionConfig(size,config.Seed,5f,
            RoomCount:1,MinLevelCount:1,MaxLevelCount:1),spatial,position,isArena:true);
        session.LastControllerSnapshot=new ControllerSnapshot
        {
            Physical=new(position,PhysicalMovementContext.Underground,region.Id,0,0,0,0,0){MetresPerTile=calibration?.MetresPerTile},
            UndergroundMode=true,SurfaceModeChecked=true
        };
        session.SphereDigStates.Add(region.Id,body);
        PlaceOpponents(config,opponents,body,center,size,terrain,opponentShape,position,playerShape);
        return session;
    }

    private static SpatialCoordinate SpawnPosition(int x,int y,int size,TerrainMotionSolver terrain,PhysicalClearanceShape? clearance)
    {
        var cell=VoxelAddress.FromAbsolute(x,y,0,size);
        if(clearance is not { } shape)return cell.Center;
        var center=SpatialCoordinateMath.Translate(cell.Center,size,0,0,shape.HalfHeight-.5+.0001);
        if(!shape.CanOccupy(terrain,center))
            throw new InvalidOperationException("Arena spawn has insufficient anatomical clearance.");
        return center;
    }

    private static void PlaceOpponents(ArenaConfig config,IReadOnlyList<MonsterInstance> opponents,
        CelestialBodyState body,int center,int size,TerrainMotionSolver terrain,
        Func<MonsterInstance,PhysicalClearanceShape>? opponentShape,SpatialCoordinate player,PhysicalClearanceShape? playerShape)
    {
        var random=new Random(config.Seed+1000);
        var cells=new List<(int X,int Y)>();
        for(var y=1;y<config.RoomSize-1;y++)
        for(var x=1;x<config.RoomSize-1;x++)
            if((x-center)*(x-center)+(y-center)*(y-center)>=4)cells.Add((x,y));
        if(cells.Count<opponents.Count)
            throw new InvalidOperationException("Arena room is too small to place all opponents without overlap.");
        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(cells));
        // Stage every position before mutating opponents, so a failed candidate
        // cannot leave a partially placed arena roster.
        var staged=new List<(MonsterInstance Actor,SpatialCoordinate Position,PhysicalClearanceShape? Shape)>();
        for(var i=0;i<opponents.Count;i++)
        {
            var monster=opponents[i];var cell=cells[i];var clearance=opponentShape?.Invoke(monster);
            var position=SpawnPosition(cell.X,cell.Y,size,terrain,clearance);
            var actorShape=clearance??new PhysicalClearanceShape(PhysicalActorCollision.Radius(monster.CollisionRadius));
            if((clearance.HasValue||playerShape.HasValue||opponentShape is not null)&&
               (actorShape.Overlaps(PhysicalSight.Difference(position,player,size),playerShape??new PhysicalClearanceShape(.49f))||
                staged.Any(p=>p.Shape is { } other&&actorShape.Overlaps(PhysicalSight.Difference(position,p.Position,size),other))))
                throw new InvalidOperationException("Arena anatomical spawn positions overlap.");
            staged.Add((monster,position,actorShape));
        }
        foreach(var (monster,position,_) in staged)
        {
            monster.SetPhysicalLocation(position,0,0,size);
            monster.OriginRoomCenterX=center+.5f;monster.OriginRoomCenterY=center+.5f;
            monster.OriginRoomRadius=ArenaSessionBuilder.GetRoomRadius(config.RoomSize);
            body.Monsters.Add(monster);
        }
    }
}
