using System.Diagnostics;
using System.Text.Json;

namespace WorldEngine.Diagnostics;

public sealed record JourneyResidency(int SurfaceChunks,int MeshChunks,long BaseBytes,long MeshCacheBytes,int RetainedEdits);
public sealed record JourneyCheckpoint(string Name,string Planet,string Frame,double EpochSeconds,double ElapsedSeconds,
    long ManagedBytes,long ProcessBytes,JourneyResidency Residency);
public sealed record JourneyReport(string Name,DateTimeOffset StartedUtc,double ElapsedSeconds,long PeakManagedBytes,
    long PeakProcessBytes,long FramesObserved,BuildTimingSummary? FrameIntervals,double? P99,IReadOnlyList<JourneyCheckpoint> Checkpoints);

/// <summary>Bounded measurement of a real journey. Managed heap and process working set
/// are different metrics; neither is GPU memory. Frame interval is not GPU time.</summary>
public sealed class LabJourneyCapture
{
    private readonly Stopwatch _clock=Stopwatch.StartNew();
    private readonly DateTimeOffset _started=DateTimeOffset.UtcNow;
    private readonly BuildTimingSeries _frames=new(10000);
    private readonly List<JourneyCheckpoint> _checkpoints=[];
    private long _peakManaged,_peakProcess,_count;
    public void Observe(double seconds,long managedBytes,long processBytes)
    {
        _frames.Add(seconds*1000);_count++;
        _peakManaged=Math.Max(_peakManaged,managedBytes);_peakProcess=Math.Max(_peakProcess,processBytes);
    }
    public void Mark(string name,string planet,string frame,double epoch,long managedBytes,long processBytes,JourneyResidency residency)
    {
        if(_checkpoints.Count==256)_checkpoints.RemoveAt(0);
        _peakManaged=Math.Max(_peakManaged,managedBytes);_peakProcess=Math.Max(_peakProcess,processBytes);
        _checkpoints.Add(new(name,planet,frame,epoch,_clock.Elapsed.TotalSeconds,managedBytes,processBytes,residency));
    }
    public JourneyReport Finish(string name)=>new(name,_started,_clock.Elapsed.TotalSeconds,_peakManaged,_peakProcess,_count,
        _count>0?_frames.Summarize():null,_count>0?_frames.Percentile(.99):null,_checkpoints.ToArray());
    public static void Export(JourneyReport report,string path)=>File.WriteAllText(path,
        JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
}
