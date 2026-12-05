namespace WorldEngine.Diagnostics;

public sealed record LabProgressSnapshot(string Stage,int Completed,int Total)
{
    public bool Indeterminate=>Total==0;
    public double Percent=>Total==0?0:100d*Completed/Total;
}

/// <summary>Worker reports immutable stage snapshots; only the engine thread reads them into UI.</summary>
public sealed class LabLoadProgress
{
    private LabProgressSnapshot _current=new("Idle",0,0);
    public LabProgressSnapshot Current=>Volatile.Read(ref _current);
    public void Report(string stage,int completed=0,int total=0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stage);
        if(total<0||completed<0||completed>total)throw new ArgumentOutOfRangeException(nameof(completed));
        Volatile.Write(ref _current,new(stage,completed,total));
    }
}
