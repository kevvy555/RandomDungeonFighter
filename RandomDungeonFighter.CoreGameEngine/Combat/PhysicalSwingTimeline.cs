namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>One accepted swing can consume its impact only once, even across long frames.</summary>
public sealed class PhysicalSwingTimeline(float duration,float impactFraction=.5f)
{
    public float Duration { get; } = float.IsFinite(duration)&&duration>0
        ?duration:throw new ArgumentOutOfRangeException(nameof(duration));
    public float ImpactFraction {get;}=float.IsFinite(impactFraction)&&impactFraction>0&&impactFraction<=1
        ?impactFraction:throw new ArgumentOutOfRangeException(nameof(impactFraction));
    public Guid ActionId {get;private set;}=Guid.NewGuid();
    public bool IsCancelled {get;private set;}
    public void Cancel()=>IsCancelled=true;
    public float Elapsed { get; private set; }
    public float Progress => Math.Clamp(Elapsed/Duration,0,1);
    public bool IsComplete=>IsCancelled||Elapsed>=Duration;
    public bool ImpactConsumed {get;private set;}
    public static PhysicalSwingTimeline Restore(Guid id,float duration,float fraction,float elapsed,bool consumed)
    {
        var timeline=new PhysicalSwingTimeline(duration,fraction);
        if(id==Guid.Empty||!float.IsFinite(elapsed)||elapsed<0||elapsed>=duration||
            consumed!=(elapsed>=duration*fraction))
            throw new InvalidDataException("Invalid saved swing timeline.");
        timeline.ActionId=id;timeline.Elapsed=elapsed;timeline.ImpactConsumed=consumed;
        return timeline;
    }
    public bool Advance(float seconds)
    {
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        if(IsComplete)return false;
        Elapsed=Math.Min(Duration,Elapsed+seconds);
        if(ImpactConsumed||Elapsed<Duration*ImpactFraction)return false;
        ImpactConsumed=true;
        return true;
    }
}
