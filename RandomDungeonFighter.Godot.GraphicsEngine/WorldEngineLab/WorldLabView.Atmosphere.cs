using Godot;
using WorldEngine.Motion;
using WorldEngine.Spatial;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    private double _manualSpeed=100;
    private double _manualRetry;
    private bool _manualLanding;
    private WorldEngine.Terrain.BodyVolumeEditIndex? _manualIndex;
    private WorldEngine.Generation.WorldLaboratorySession? _manualIndexSession;
    public bool ManualFlight=>_flight?.Phase==LabFlightPhase.Atmospheric;
    public bool CanManualTakeoff=>CanLaunch&&_mode is "Surface" or "Sparse excavation";
    public bool CanManualLand=>ManualFlight&&!Busy&&_surface is not null;
    public void SetManualSpeed(double speed)=>_manualSpeed=Math.Clamp(speed,10,500);
    public void ManualTakeoff()
    {
        if(!CanManualTakeoff)return;
        _flight!.BeginAtmospheric();_manualLanding=false;GrabFocus();
        Publish("Manual flight: WASD moves relative to camera, E rises, Q descends, right drag orbits, wheel zooms.");
    }
    public void RequestManualLand(){if(CanManualLand)_manualLanding=true;}

    private void StepAtmospheric(float delta)
    {
        if(_flight is null||_session is null||_surface is null||delta<=0)return;
        var frame=ActorFrame();
        var local=WorldLabMesh.Render(frame.ToLocal(_flight.Motion.Position));
        if(_manualLanding)
        {
            _manualLanding=false;
            if(!TryPad(local.X,local.Z,out var pad))
            {Publish("Landing refused: no dry level clear pad directly below. Move to another site.");return;}
            // Only a vertical descent to the checked local pad; no teleport.
            if(local.Y<pad.Y){Publish("Rise above the landing pad first.");return;}
            _flight.BeginLocalDescent(frame.ToWorld(Physical(pad)),Math.Max(4,(local.Y-pad.Y)/12d));
            Publish("Manual landing: descending to checked pad.");return;
        }
        var forward=new Vector3(-MathF.Sin(_shipYaw),0,-MathF.Cos(_shipYaw));
        var right=new Vector3(-forward.Z,0,forward.X);
        var horizontal=forward*Axis(Key.W,Key.S)+right*Axis(Key.D,Key.A);
        if(horizontal.LengthSquared()>1)horizontal=horizontal.Normalized();
        var proposed=local+horizontal*(float)(_manualSpeed*delta);
        proposed.Y+=Axis(Key.E,Key.Q)*(float)(Math.Min(100,_manualSpeed)*delta);
        var world=frame.ToWorld(Physical(proposed));
        if(_sparseVolume is null&&(!_surfaceStream.Active||!_surfaceStream.Ready(world)))
        {
            _streamWarning="Manual flight waiting for surface terrain ahead.";return;
        }
        // Flight is a lab hover controller, not an aerodynamic simulation.
        // Step over the existing collider only; hold if an approaching cliff
        // cannot be cleared within the vertical speed limit.
        var hit=_scene.GetWorld3D().DirectSpaceState.IntersectRay(
            PhysicsRayQueryParameters3D.Create(new(proposed.X,Math.Max(3000,proposed.Y+100),proposed.Z),
                new(proposed.X,-3000,proposed.Z),1));
        _manualRetry=Math.Max(0,_manualRetry-delta);
        if(hit.Count==0)
        {
            if(_sparseVolume is not null&&_manualRetry<=0)
            {_manualRetry=1;QueueSparseBuild(null,frame.ToWorld(new(proposed.X,0,proposed.Z)),true,128);}
            _streamWarning="Manual flight waiting for ground collision.";return;
        }
        var ground=hit["position"].AsVector3();
        if(_sparseVolume is not null)
        {
            var groundFocus=frame.ToWorld(Physical(ground));
            if(!ReferenceEquals(_manualIndexSession,_session)||_manualIndex?.Revision!=_session.Edits.Revision)
            {
                _manualIndex=new(ActivePlanetId,_session.Edits.Snapshot());_manualIndexSession=_session;
            }
            // Away from edited ground, retain the existing kilometre-scale
            // height tiles and only rebase after 500 m, not every 24 m.
            var nearby=WorldEngine.Terrain.BodyVolumeResidency.Select(_manualIndex!,groundFocus,32,_sparseBudget);
            bool needsRebase=frame.ToLocal(groundFocus).Length()>500;
            if(needsRebase||nearby.Any(k=>!_sparseVolume.Chunks.ContainsKey(k)))
            {
                if(_manualRetry<=0){_manualRetry=1;QueueSparseBuild(null,groundFocus,true,128);}
                _streamWarning="Manual flight waiting for sparse terrain ahead.";return;
            }
        }
        float clearance=ground.Y+3;
        if(proposed.Y<clearance&&clearance-local.Y>Math.Min(100,_manualSpeed)*delta+3)
        {
            _streamWarning="Terrain rises ahead; press E to climb before advancing.";return;
        }
        proposed.Y=Math.Clamp(proposed.Y,clearance,ground.Y+1500);
        _flight.MoveAtmospheric(frame.ToWorld(Physical(proposed)),delta);
        _streamWarning="";
    }
}
