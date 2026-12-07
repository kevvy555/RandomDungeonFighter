using Godot;
using MineIT.WorldGeneration.Coordinates.CubeSphere;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    private readonly LabSurfaceStreamer _surfaceStream=new();
    private bool _streamEnabled=true;
    private double _predictionSeconds=6;
    private int _streamWorkers=2,_streamAttaches=1,_originRebases;
    private Vector3 _streamIntent;
    private string _streamWarning="";
    public string StreamingDiagnostics=>$"Surface resident {_surfaceStream.ResidentCount} / requested {_surfaceStream.Requested}\n"+
        $"Jobs {_surfaceStream.Pending} | retiring {_surfaceStream.Retiring} | attached {_surfaceStream.Completed}\n"+
        $"Cancelled {_surfaceStream.Cancelled} | failed {_surfaceStream.Failed} | rebases {_originRebases}\n"+
        $"Last attach {_surfaceStream.LastAttachMs:F1} ms"+(_streamWarning.Length>0?"\n"+_streamWarning:"");
    public void SetStreaming(bool enabled){_streamEnabled=enabled;if(!enabled)_surfaceStream.Suspend();}
    public void SetPredictionSeconds(double seconds)=>_predictionSeconds=Math.Clamp(seconds,0,30);
    public void SetStreamWorkers(double workers)=>_streamWorkers=Math.Clamp((int)workers,1,4);
    public void SetStreamAttaches(double attaches)=>_streamAttaches=Math.Clamp((int)attaches,1,3);

    private void AdoptSurfaceStream()
    {
        if(_surface is not null&&_display is not null&&_session is not null&&_materials is not null)
            _surfaceStream.Adopt(_session,_surface,_display,_materials);
    }

    private void TickSurfaceStream()
    {
        _surfaceStream.Reap();
        if(!_streamEnabled||Busy||_benchmarkRemaining>0||_mode!="Surface"||!_surfaceStream.Active||_session is null||FlightActive&&!ManualFlight)return;
        if(!HasFocus()&&_character is null)_streamIntent=Vector3.Zero;
        var frame=ActorFrame();var local=ManualFlight&&ShipLocalPosition is { } ship?ship:_character?.Position??_focus;
        var position=frame.ToWorld(Physical(local));
        var velocity=ManualFlight?_flight!.Motion.Velocity:frame.East*_streamIntent.X+frame.Up*_streamIntent.Y+frame.North*_streamIntent.Z;
        if(ManualFlight){var direction=new Vector3(-MathF.Sin(_shipYaw),0,-MathF.Cos(_shipYaw))*Axis(Key.W,Key.S)+new Vector3(MathF.Cos(_shipYaw),0,-MathF.Sin(_shipYaw))*Axis(Key.D,Key.A);velocity=(frame.East*direction.X+frame.North*direction.Z)*_manualSpeed;}
        bool changed=false;
        try
        {
            changed=_surfaceStream.Tick(position,velocity,_windowRadius,_predictionSeconds,_streamWorkers,_streamAttaches,_showWater,
                (key,error)=>{_streamWarning="Chunk "+key+" failed: "+error.Message;GD.PushWarning(_streamWarning);});
            if(changed)
            {
                _surface=_surfaceStream.Snapshot();
                SetGroupVisibility(_display!,"world-lab-trees",_showTrees);SetGroupVisibility(_display!,"world-lab-rocks",_showRocks);
            }
            if(new Vector2(local.X,local.Z).Length()>500)
            {
                var address=PlanetCoordinates.ToSurface(position,_session.World.Planet.RadiusMeters);
                RebaseStream(address with {ElevationMeters=_anchor.ElevationMeters});
            }
        }
        finally{if(_wireframe&&changed)_terrainWireframe.Apply(_display,true);}
    }

    private bool CanStepSurface(Vector3 proposed)
    {
        if(_mode=="Sparse excavation"&&_sparseVolume is not null)return CanStepSparse(proposed);
        if(!_streamEnabled||_mode!="Surface"||!_surfaceStream.Active)return true;
        var world=ActorFrame().ToWorld(Physical(proposed));
        var address=PlanetCoordinates.ToSurface(world,_session!.World.Planet.RadiusMeters);
        var saved=_session.Ledger.NearestEditedSite(ActivePlanetId,address);
        if(!_session.Ledger.UsesSparse(ActivePlanetId)&&saved is not null&&_session.Ledger.DistanceToSite(ActivePlanetId,address,saved)<CompatibilitySiteSeparation/2)
        {
            _streamWarning="Saved excavation ahead; select its site in the lab until sparse seams are integrated.";
            return false;
        }
        bool ready=_surfaceStream.Ready(world);
        if(!ready)_streamWarning="Waiting for terrain ahead; movement constrained.";
        else if(_streamWarning.StartsWith("Waiting"))_streamWarning="";
        return ready;
    }

    private void RebaseStream(CubeSphereSurfaceAddress address)
    {
        var old=ActorFrame();var next=new LocalPlanetFrame(ActivePlanetId,_session!.World.Planet.RadiusMeters,address);
        RebaseLocalState(old,next);
        _surfaceStream.Rebase(address);_anchor=address;_surface=_surfaceStream.Snapshot();_originRebases++;
        if(_ship is not null&&ShipLocalPosition is { } ship)_ship.Position=ship;
        if(ManualFlight)PresentShip();else UpdateCamera();
    }

    private void RebaseLocalState(LocalPlanetFrame old,LocalPlanetFrame next)
    {
        Vector3 Point(Vector3 p)=>WorldLabMesh.Render(next.ToLocal(old.ToWorld(Physical(p))));
        Vector3 Direction(Vector3 p)
        {
            var world=old.East*p.X+old.Up*p.Y+old.North*p.Z;
            return WorldLabMesh.Render(new(Vector3D.Dot(world,next.East),Vector3D.Dot(world,next.Up),Vector3D.Dot(world,next.North)));
        }
        var camera=Point(_camera.Position);
        _focus=Point(_focus);
        var offset=camera-_focus;_distance=Math.Max(.5f,offset.Length());
        _yaw=MathF.Atan2(offset.X,offset.Z);_pitch=MathF.Asin(Math.Clamp(offset.Y/_distance,-1f,1f));
        if(_character is not null)
        {
            var aim=Direction(Aim).Normalized();_lookYaw=MathF.Atan2(aim.X,-aim.Z);_lookPitch=MathF.Asin(Math.Clamp(aim.Y,-1f,1f));
            _character.Position=Point(_character.Position);_character.Velocity=Direction(_character.Velocity);
            if(_characterMoveTarget is { } target){var moved=Point(new(target.X,0,target.Y));_characterMoveTarget=new(moved.X,moved.Z);}
        }
        _streamIntent=Direction(_streamIntent);
    }
}
