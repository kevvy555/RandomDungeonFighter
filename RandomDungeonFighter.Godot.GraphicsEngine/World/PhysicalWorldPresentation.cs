using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Animation;
using Godot;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Presentation-only world scene: coarse bodies, local meshes, entrances, camera and light.</summary>
public sealed class PhysicalWorldPresentation : IDisposable
{
    private readonly CelestialBodyRenderer _bodies;
    private readonly VoxelPatchRenderer _terrain;
    private readonly SurfaceEntryRenderer _entries;
    private readonly DoorPanelRenderer _doors;
    private readonly CreatureWorldRenderer _creatures;
    private readonly PhysicalDropRenderer _drops;
    private readonly PhysicalBloodRenderer _blood;
    private readonly GameSession _session;
    private readonly RemotePlayerRenderer _remotePlayers;
    private readonly WorldVolumeQueries _queries;
    private readonly TerrainChangeSubscription _changes;
    private readonly Camera3D _camera;
    private bool _underground;
    private bool _surface;
    private Vector3 _surfaceUp=Vector3.Up;
    private readonly FirstPersonEquipmentRenderer _firstPerson;
    private readonly Func<EntityId,PhysicalRigSnapshot?>? _resolvePose;
    private Vector3 _playerRenderPoint;
    private Vector3 _playerForward;
    private readonly AudioListener3D _listener=new();
    private readonly OmniLight3D _dungeonLight;
    private readonly global::Godot.Environment _environment;
    private readonly DirectionalLight3D _sun;
    private readonly MeshInstance3D _stars;
    private bool _disposed;
    private const int PatchRadius = 2;

    public WorldCameraControls CameraControls { get; } = new();
    public PhysicalRenderState RenderState {get;}=new();
    private readonly Node3D _environmentRoot=new(){Name="EnvironmentGeometry"};
    private readonly Node3D _remoteRoot=new(){Name="RemoteCreatures"};
    private readonly PhysicalDiagnosticsRenderer _diagnostics;

    public Node3D Root { get; } = new() { Name = "PhysicalWorld" };

    public PhysicalWorldPresentation(GameSession session, SpatialVolumeStream stream, RenderCoordinateMapper mapper,
        MaterialColorLookup? colors, ISpeciesDefinitionService? species = null,
        Func<EntityId, ItemInstance?>? resolveItem = null, Func<EntityId,PhysicalRigSnapshot?>? resolvePose = null,
        LegacyWorldTextures? worldTextures=null,LegacyCreatureTextures? creatureTextures=null)
    {
        _session=session;
        _resolvePose=resolvePose;
        var spatial = session.Spatial ?? throw new InvalidOperationException("Session has no spatial grid.");
        Root.AddChild(_environmentRoot);Root.AddChild(_remoteRoot);
        _diagnostics=new PhysicalDiagnosticsRenderer(Root);
        _bodies = new CelestialBodyRenderer(_environmentRoot,spatial,mapper);
        var palette = new TerrainMaterialPalette(colors,creatureTextures);
        _queries = stream.Queries;
        _remotePlayers = new RemotePlayerRenderer(_remoteRoot);
        _creatures = new CreatureWorldRenderer(Root, session, palette, species, resolveItem,resolvePose);
        _drops=new PhysicalDropRenderer(Root,palette,resolveItem);
        _blood=new PhysicalBloodRenderer(Root);
        _doors = new DoorPanelRenderer(_environmentRoot,session,palette);
        _terrain = new VoxelPatchRenderer(_environmentRoot,stream.GetVolume,palette.GetColor,worldTextures,spatial.MasterSeed);
        _entries = new SurfaceEntryRenderer(_environmentRoot,session,_bodies.Bodies,mapper.SegmentSize);
        _camera = new Camera3D { Near = .03f, Far = 100000f, Fov = 75, Current = true };
        Root.AddChild(_camera);
        _firstPerson=new FirstPersonEquipmentRenderer(_camera,palette,species,resolveItem,resolvePose);
        Root.AddChild(_listener);
        _listener.TreeEntered+=()=>_listener.CallDeferred("make_current");
        _environment = new global::Godot.Environment
        {
            BackgroundMode = global::Godot.Environment.BGMode.Color,
            BackgroundColor = Colors.Black,
            AmbientLightSource = global::Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(.65f,.7f,.8f),
            AmbientLightEnergy = .22f
        };
        Root.AddChild(new WorldEnvironment { Environment = _environment });
        _sun = new DirectionalLight3D { RotationDegrees = new Vector3(-45,-35,0), LightEnergy = 1.1f, ShadowEnabled = true };
        Root.AddChild(_sun);
        _dungeonLight = new OmniLight3D { LightEnergy = 1.15f, OmniRange = 8, ShadowEnabled = false };
        Root.AddChild(_dungeonLight);
        _stars = StarField.Create(spatial.MasterSeed,4096);
        Root.AddChild(_stars);
        _changes = new TerrainChangeSubscription(session.SphereDigStates.Values,mapper.SegmentSize,
            v=>_terrain.Invalidate(v,mapper.SegmentSize),_terrain.InvalidateAll);
    }

    public Vector2? ProjectFeedback(SpatialCoordinate position,RenderCoordinateMapper mapper)
    {
        var point=mapper.ToRender(position)+Vector3.Up*.25f*mapper.UnitsPerTile;
        if(_camera.IsPositionBehind(point))return null;
        return _camera.UnprojectPosition(point);
    }

    public System.Numerics.Vector3 AimDirection(Vector2 cursor,float? capturedHeading=null)
    {
        var ray=_camera.ProjectRayNormal(cursor);
        if(_underground&&capturedHeading.HasValue)
            ray=WorldCameraPose.LookDirection(capturedHeading.Value,CameraControls.LookPitch);
        else if(_surface&&capturedHeading.HasValue&&CameraControls.FirstPerson)
            ray=WorldCameraPose.SurfaceLookDirection(_surfaceUp,capturedHeading.Value,CameraControls.LookPitch);
        else if(_underground&&!CameraControls.FirstPerson)
            ray=WorldCameraPose.UndergroundAim(_camera.ProjectRayOrigin(cursor),ray,_playerRenderPoint,_playerForward);
        var direction=RenderCoordinateMapper.DirectionToCore(ray);
        return new(direction.X,direction.Y,direction.Z);
    }

    public void Refresh(PhysicalPlayerView player, RenderCoordinateMapper mapper, CreatureEntity? character = null,
        CreatureMotionFrame frame = default, IEnumerable<RandomDungeonFighter.CoreGameEngine.Networking.PlayerState>? remotePlayers = null)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        var nearest = (player.BodyId is { } bodyId ? _bodies.Bodies.FirstOrDefault(b => b.Id == bodyId) : null)
            ?? _bodies.Bodies.OrderBy(b=>Math.Abs(b.SurfaceDistance(player.Position,mapper.SegmentSize))).FirstOrDefault();
        _environmentRoot.Visible=RenderState.Environment!=ComponentRenderMode.Invisible;
        _remoteRoot.Visible=RenderState.Creatures!=ComponentRenderMode.Invisible;
        _bodies.SetDebug(RenderState.Environment==ComponentRenderMode.Debug);
        _terrain.SetDebug(RenderState.Environment==ComponentRenderMode.Debug);
        _underground=player.Context==PhysicalMovementContext.Underground;
        _playerRenderPoint=mapper.ToRender(player.Position);
        _playerForward=new Vector3(MathF.Sin(player.FacingAngle),0,MathF.Cos(player.FacingAngle));
        var cell=VoxelAddress.FromPosition(player.Position,mapper.SegmentSize);
        _surface=player.Context==PhysicalMovementContext.Surface;
        _surfaceUp=_surface&&nearest is not null?WorldCameraPose.SurfaceUp(_playerRenderPoint,nearest.RenderCenter(mapper)):Vector3.Up;
        var firstPerson=(_underground||_surface&&nearest is not null)&&CameraControls.FirstPerson;
        (long Segment,int Local)? upperLayer=_underground&&!firstPerson?(cell.Segment.SegZ,cell.Z):null;
        _terrain.SetOptions(new(RenderState.ShowFloor,RenderState.ShowInteriorWalls,RenderState.ShowExteriorWalls),
            RenderState.ShowContours,upperLayer);
        _bodies.SetExteriorVisible(RenderState.ShowExteriorWalls&&!_underground);
        _creatures.RenderState=RenderState;
        _firstPerson.RenderState=RenderState;
        _bodies.UpdateOrigin(mapper);
        var local = _underground || _bodies.Bodies.Any(b=>b.SurfaceDistance(player.Position,mapper.SegmentSize)<16);
        if (local)
        {
            _terrain.Update(player.Position,mapper,PatchRadius);
            var patch = VoxelPatch.Containing(VoxelAddress.FromPosition(player.Position,mapper.SegmentSize),mapper.SegmentSize);
            var middle = SpatialCoordinateMath.Translate(patch.Origin,mapper.SegmentSize,4,4,4);
            // Keep the distant shell until the local patch window is built, then cut exactly that window.
            _bodies.SetLocalWindow(mapper,_terrain.IsWindowBuilt?middle:null,(PatchRadius*2+1)*VoxelPatch.Size/2f);
        }
        else
        {
            if (_terrain.BuiltCount>0) _terrain.Clear();
            _bodies.SetLocalWindow(mapper,null,0);
        }
        _entries.Update(player,mapper);
        _doors.Update(player.Position,mapper,upperLayer);
        _creatures.Refresh(player, character, mapper, nearest, frame, _queries,upperLayer,!firstPerson);
        var activeState=player.BodyId is { } activeBody?_session.GetDigState(activeBody):null;
        _drops.Refresh(activeState,player.Position,mapper,upperLayer);
        _blood.Refresh(activeState,player.Position,mapper,_queries,RenderState.Blood,RenderState.ShowFloor,upperLayer);
        _remotePlayers.Refresh(player.Position, mapper, remotePlayers ?? Array.Empty<RandomDungeonFighter.CoreGameEngine.Networking.PlayerState>());
        var snapshot=character is null?null:_resolvePose?.Invoke(character.Id);
        var cinematic=CameraControls.Cinematic&&!firstPerson&&(_underground||_surface);
        var pose = cinematic
            ?CameraControls.Orbit(WorldCameraPose.ActorFrame(player,mapper,nearest),mapper.UnitsPerTile)
            :CameraControls.Apply(WorldCameraPose.Resolve(player,mapper,nearest,firstPerson,CameraControls.LookPitch,snapshot));
        _camera.Fov = cinematic?75:CameraControls.FieldOfView;
        _camera.LookAtFromPosition(pose.Position,pose.Target,pose.Up);
        _firstPerson.Refresh(character,firstPerson,mapper.UnitsPerTile,
            firstPerson?WorldCameraPose.ActorFrame(player,mapper,nearest):null,snapshot);
        _listener.GlobalTransform=new global::Godot.Transform3D(_camera.GlobalTransform.Basis,mapper.ToRender(player.Position));
        _stars.Position = pose.Position;
        _stars.Visible = player.Context != PhysicalMovementContext.Underground;
        _sun.Visible = player.Context != PhysicalMovementContext.Underground;
        _dungeonLight.Visible = player.Context == PhysicalMovementContext.Underground;
        // Keep the source in the occupied physical cell, independent of debug camera offsets.
        _dungeonLight.Position = mapper.ToRender(player.Position)+Vector3.Up*.35f*mapper.UnitsPerTile;
        _dungeonLight.OmniRange=8*mapper.UnitsPerTile;
        _environment.AmbientLightEnergy=player.Context==PhysicalMovementContext.Underground?.38f:.22f;
    }

    public void UpdateDiagnostics(GameSessionController controller,RenderCoordinateMapper mapper,double seconds)
        =>_diagnostics.Update(controller,_queries,mapper,RenderState,seconds);

    public void Dispose()
    {
        if (_disposed) return;
        _changes.Dispose();
        _terrain.Clear();
        _creatures.Clear();
        _firstPerson.Clear();
        _drops.Clear();
        _blood.Clear();
        _remotePlayers.Clear();
        _disposed = true;
    }
}
