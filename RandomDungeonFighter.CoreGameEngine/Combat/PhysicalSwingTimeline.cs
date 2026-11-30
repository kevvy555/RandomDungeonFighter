namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>One accepted swing can consume its impact only once, even across long frames.</summary>
public sealed class PhysicalSwingTimeline(float duration)
{
    public float Duration { get; } = float.IsFinite(duration)&&duration>0
        ?duration:throw new ArgumentOutOfRangeException(nameof(duration));
    public float Elapsed { get; private set; }
    public float Progress => Math.Clamp(Elapsed/Duration,0,1);
    public bool IsComplete=>Elapsed>=Duration;
    public bool ImpactConsumed {get;private set;}
    public bool Advance(float seconds)
    {
        if(!float.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        Elapsed=Math.Min(Duration,Elapsed+seconds);
        if(ImpactConsumed||Elapsed<Duration*.5f)return false;
        ImpactConsumed=true;
        return true;
    }
}
