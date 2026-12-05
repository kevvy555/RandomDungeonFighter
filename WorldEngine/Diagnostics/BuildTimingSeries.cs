namespace WorldEngine.Diagnostics;

public readonly record struct BuildTimingSummary(int Count,double Minimum,double Median,double P95,double Maximum);

/// <summary>Bounded samples for actual CPU rebuild durations, not GPU or frame latency.</summary>
public sealed class BuildTimingSeries
{
    private readonly Queue<double> _samples=new();
    private readonly int _capacity;

    public BuildTimingSeries(int capacity)
    {
        if(capacity<1||capacity>10000)throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity=capacity;
    }

    public void Clear()=>_samples.Clear();

    public void Add(double milliseconds)
    {
        if(!double.IsFinite(milliseconds)||milliseconds<0)throw new ArgumentOutOfRangeException(nameof(milliseconds));
        if(_samples.Count==_capacity)_samples.Dequeue();
        _samples.Enqueue(milliseconds);
    }

    public double[] Snapshot()=>_samples.ToArray();

    public double Percentile(double fraction)
    {
        if(!double.IsFinite(fraction)||fraction<=0||fraction>1)throw new ArgumentOutOfRangeException(nameof(fraction));
        if(_samples.Count==0)throw new InvalidOperationException("No benchmark samples.");
        var ordered=_samples.Order().ToArray();
        return ordered[(int)Math.Ceiling(ordered.Length*fraction)-1];
    }

    public BuildTimingSummary Summarize()
    {
        if(_samples.Count==0)throw new InvalidOperationException("No benchmark samples.");
        var ordered=_samples.Order().ToArray();
        var middle=ordered.Length/2;
        var median=ordered.Length%2==0?(ordered[middle-1]+ordered[middle])/2:ordered[middle];
        return new(ordered.Length,ordered[0],median,ordered[(int)Math.Ceiling(ordered.Length*.95)-1],ordered[^1]);
    }
}
