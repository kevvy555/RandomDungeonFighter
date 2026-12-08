using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Motion;

public enum LabFlightPhase { Landed, Boarded, Ascent, Space, Cruise, Approach, Descent, Atmospheric }

/// <summary>SI position and velocity remain authoritative; render scaling is separate.
/// Guided legs are cubic trajectories with endpoint velocity continuity, not instantaneous teleportation.
/// The POC flight computer supplies thrust; it is not a fuel or orbital mechanics simulation.</summary>
public sealed class LabFlight
{
    private readonly ReferenceFrameRegistry _frames;
    private readonly string _systemId;
    private double _gravity;
    private FrameMotion _start,_end;
    private double _duration,_elapsed;
    public FrameMotion Motion {get;private set;}
    public double Epoch {get;private set;}
    public LabFlightPhase Phase {get;private set;}=LabFlightPhase.Landed;
    public string PlanetId {get;private set;}
    public string? DestinationId {get;private set;}
    public double Progress=>_duration>0?Math.Clamp(_elapsed/_duration,0,1):0;
    public bool Guided=>Phase is LabFlightPhase.Cruise or LabFlightPhase.Descent;

    public LabFlight(ReferenceFrameRegistry frames,string systemId,MetricPosition landed,double gravity,double epoch=0)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if(!landed.IsPlaced||landed.FrameId==systemId||!double.IsFinite(gravity)||gravity<0||!double.IsFinite(epoch))
            throw new ArgumentException("Invalid landed motion.");
        _frames=frames;_systemId=systemId;_gravity=gravity;PlanetId=landed.FrameId!;
        Motion=new(landed,default);Epoch=epoch;
    }

    public void SetSurfaceGravity(double gravity)
    {
        Require(LabFlightPhase.Boarded);
        if(!double.IsFinite(gravity)||gravity<0)throw new ArgumentOutOfRangeException(nameof(gravity));
        _gravity=gravity;
    }
    public void Board(MetricPosition actor,double reach=5)
    {
        Require(LabFlightPhase.Landed);
        if(actor.FrameId!=Motion.Position.FrameId||actor.RelativeTo(Motion.Position).Length()>reach)
            throw new InvalidOperationException("Character is outside boarding range.");
        Phase=LabFlightPhase.Boarded;
    }
    public void Disembark(){Require(LabFlightPhase.Boarded);Phase=LabFlightPhase.Landed;}
    public void Launch(){Require(LabFlightPhase.Boarded);Phase=LabFlightPhase.Ascent;}
    public void BeginAtmospheric(){Require(LabFlightPhase.Boarded);Phase=LabFlightPhase.Atmospheric;}
    public void MoveAtmospheric(MetricPosition position,double dt)
    {
        Require(LabFlightPhase.Atmospheric);CheckDelta(dt);
        if(position.FrameId!=PlanetId)throw new ArgumentException("Wrong atmospheric frame.");
        Motion=new(position,position.RelativeTo(Motion.Position)/dt);Epoch+=dt;
    }
    public void BeginLocalDescent(MetricPosition pad,double duration)
    {
        Require(LabFlightPhase.Atmospheric);
        if(pad.FrameId!=PlanetId)throw new ArgumentException("Wrong pad frame.");
        Motion=new(Motion.Position,default);StartLeg(new(pad,default),duration,LabFlightPhase.Descent);
    }
    public void LeaveAtmosphere(){Require(LabFlightPhase.Atmospheric);Phase=LabFlightPhase.Ascent;}

    public void Ascend(double dt,double escapeRadius,Vector3D steering=default)
    {
        Require(LabFlightPhase.Ascent);CheckDelta(dt);
        if(!double.IsFinite(escapeRadius)||escapeRadius<=0)throw new ArgumentOutOfRangeException(nameof(escapeRadius));
        var up=Motion.Position.ToMetres().Normalize();
        var thrust=up*(_gravity+30)+steering*15;
        var velocity=Motion.Velocity+(thrust-up*_gravity)*dt;
        Motion=new(Motion.Position.Translate((Motion.Velocity+velocity)*(.5*dt)),velocity);
        Epoch+=dt;
        if(Motion.Position.ToMetres().Length()<escapeRadius)return;
        Motion=_frames.Convert(Motion,_systemId,Epoch);Phase=LabFlightPhase.Space;
    }

    public void Steer(Vector3D acceleration,double dt)
    {
        Require(LabFlightPhase.Space);CheckDelta(dt);
        if(!double.IsFinite(acceleration.LengthSquared()))throw new ArgumentOutOfRangeException(nameof(acceleration));
        var velocity=Motion.Velocity+acceleration*dt;
        Motion=new(Motion.Position.Translate((Motion.Velocity+velocity)*(.5*dt)),velocity);Epoch+=dt;
    }

    public void BeginCruise(MetricPosition approach,double duration)
    {
        Require(LabFlightPhase.Space);CheckDelta(duration);
        if(!approach.IsPlaced||approach.FrameId==_systemId)throw new ArgumentException("Destination must be planetary.");
        DestinationId=approach.FrameId;
        StartLeg(_frames.Convert(new(approach,default),_systemId,Epoch+duration),duration,LabFlightPhase.Cruise);
    }

    /// <summary>Real-time acceleration for the laboratory guided transfer.
    /// Hyperdrive and the speed dial taper to ordinary guidance before approach.
    /// This never changes the physical trajectory or endpoint velocity.</summary>
    public static double CruiseTimeRate(double baseRate,double dial,bool hyperdrive,double progress,bool preparing)
    {
        CheckDelta(baseRate);
        if(!double.IsFinite(dial)||!double.IsFinite(progress))throw new ArgumentOutOfRangeException(nameof(dial));
        double t=Math.Clamp((progress-.70)/.20,0,1);
        double taper=t*t*(3-2*t);
        double requested=Math.Clamp(dial,.25,4)*(hyperdrive?20:1);
        double rate=baseRate*(requested+(1-requested)*taper);
        if(progress>.90)rate*=.20;
        if(preparing&&progress>.85)rate*=.5;
        return rate;
    }

    /// <summary>Bound real-frame transfer steps so even low frame rates cannot
    /// skip the slowdown band in one accelerated simulation update.</summary>
    public void AdvanceCruise(double dt)
    {
        Require(LabFlightPhase.Cruise);CheckDelta(dt);
        AdvanceGuided(Math.Min(dt,_duration*.025));
    }

    public void HoldApproach(double dt)
    {
        Require(LabFlightPhase.Approach);CheckDelta(dt);
        // A guided station-keeping hold in the rotating destination frame.
        Epoch+=dt;
    }

    public void BeginDescent(MetricPosition landed,double duration)
    {
        Require(LabFlightPhase.Approach);
        if(landed.FrameId!=Motion.Position.FrameId)throw new ArgumentException("Wrong landing frame.");
        StartLeg(new(landed,default),duration,LabFlightPhase.Descent);
    }

    public void AdvanceGuided(double dt)
    {
        if(!Guided)throw new InvalidOperationException("No guided flight active.");
        CheckDelta(dt);double actual=Math.Min(dt,_duration-_elapsed);
        _elapsed+=actual;Epoch+=actual;
        double t=_elapsed/_duration,t2=t*t,t3=t2*t;
        var displacement=_end.Position.RelativeTo(_start.Position);
        var offset=displacement*(3*t2-2*t3)+_start.Velocity*(_duration*(t3-2*t2+t))+
            _end.Velocity*(_duration*(t3-t2));
        var velocity=displacement*((6*t-6*t2)/_duration)+_start.Velocity*(3*t2-4*t+1)+_end.Velocity*(3*t2-2*t);
        Motion=new(_start.Position.Translate(offset),velocity);
        if(_elapsed<_duration)return;
        Motion=_end;
        if(Phase==LabFlightPhase.Cruise)
        {
            Motion=_frames.Convert(Motion,DestinationId!,Epoch);PlanetId=DestinationId!;Phase=LabFlightPhase.Approach;
        }
        else {Phase=LabFlightPhase.Boarded;DestinationId=null;}
    }

    public void AbortCruise()
    {
        if(Phase is LabFlightPhase.Approach or LabFlightPhase.Descent)Motion=_frames.Convert(Motion,_systemId,Epoch);
        else if(Phase!=LabFlightPhase.Cruise)throw new InvalidOperationException("No cruise to abort.");
        DestinationId=null;Phase=LabFlightPhase.Space;_elapsed=_duration=0;
    }

    private void StartLeg(FrameMotion end,double duration,LabFlightPhase phase)
    {
        CheckDelta(duration);_start=Motion;_end=end;_duration=duration;_elapsed=0;Phase=phase;
    }
    private void Require(LabFlightPhase phase)
    {
        if(Phase!=phase)throw new InvalidOperationException($"Flight is {Phase}, expected {phase}.");
    }
    private static void CheckDelta(double dt)
    {
        if(!double.IsFinite(dt)||dt<=0)throw new ArgumentOutOfRangeException(nameof(dt));
    }
}
