using System.Diagnostics;
using System.Text.Json;

namespace WorldEngine.Diagnostics;

public sealed record LabBenchmarkStep(string Location,double CpuMilliseconds,int ResidentChunks,int ReusedChunks,long BaseDensityBytes);
public sealed record LabBenchmarkReport(string Scenario,string Settings,DateTimeOffset StartedUtc,double ElapsedMilliseconds,
    string OperatingSystem,string Runtime,int LogicalProcessors,long PeakManagedBytes,long FrameSamplesObserved,
    BuildTimingSummary CpuBuild,BuildTimingSummary? FrameIntervals,double? FrameP99,IReadOnlyList<LabBenchmarkStep> Steps);

/// <summary>Bounded frame interval history and explicit build samples. Frame intervals include
/// scheduling/upload overhead, not a separate GPU timing measurement.</summary>
public sealed class LabBenchmarkCapture
{
    private readonly Stopwatch _watch=Stopwatch.StartNew();
    private readonly DateTimeOffset _started=DateTimeOffset.UtcNow;
    private readonly BuildTimingSeries _cpu=new(64);
    private readonly BuildTimingSeries _frames=new(10000);
    private readonly List<LabBenchmarkStep> _steps=[];
    private long _peakManaged;
    private long _frameCount;

    public void ObserveFrame(double seconds,long managedBytes)
    {
        if(!double.IsFinite(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
        _frames.Add(seconds*1000);_frameCount++;_peakManaged=Math.Max(_peakManaged,managedBytes);
    }

    public void Add(LabBenchmarkStep step)
    {
        if(_steps.Count>=64)throw new InvalidOperationException("Benchmark step capacity reached.");
        _cpu.Add(step.CpuMilliseconds);_steps.Add(step);
    }

    public LabBenchmarkReport Finish(string scenario,string settings)=>new(scenario,settings,_started,
        _watch.Elapsed.TotalMilliseconds,Environment.OSVersion.ToString(),
        System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,Environment.ProcessorCount,
        _peakManaged,_frameCount,_cpu.Summarize(),_frameCount>0?_frames.Summarize():null,
        _frameCount>0?_frames.Percentile(.99):null,_steps.ToArray());

    public static void Export(LabBenchmarkReport report,string path)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        File.WriteAllText(path,JsonSerializer.Serialize(report,new JsonSerializerOptions {WriteIndented=true}));
    }
}
