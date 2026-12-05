using System.Diagnostics;

namespace MineIT.WorldGeneration.Diagnostics;

public sealed class SurfaceSamplePhaseRecorder
{
    private readonly Dictionary<string, long> _ticksByPhase = new(StringComparer.Ordinal);

    public void Record(string phase, TimeSpan elapsed)
    {
        if (!_ticksByPhase.TryGetValue(phase, out var existing))
        {
            _ticksByPhase[phase] = elapsed.Ticks;
            return;
        }

        _ticksByPhase[phase] = existing + elapsed.Ticks;
    }

    public void Time(string phase, Action action)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            action();
        }
        finally
        {
            stopwatch.Stop();
            Record(phase, stopwatch.Elapsed);
        }
    }

    public T Time<T>(string phase, Func<T> func)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            return func();
        }
        finally
        {
            stopwatch.Stop();
            Record(phase, stopwatch.Elapsed);
        }
    }

    public SurfaceSampleProfileReport ToReport(int sampleCount, string scenario)
    {
        var phases = _ticksByPhase
            .OrderByDescending(static pair => pair.Value)
            .Select(pair => new SurfaceSamplePhaseTiming(
                pair.Key,
                TimeSpan.FromTicks(pair.Value).TotalMilliseconds,
                sampleCount))
            .ToArray();

        var totalMs = phases.Sum(static phase => phase.TotalMilliseconds);
        return new SurfaceSampleProfileReport(scenario, sampleCount, totalMs, phases);
    }
}

public sealed record SurfaceSamplePhaseTiming(string Phase, double TotalMilliseconds, int SampleCount)
{
    public double AverageMilliseconds => SampleCount > 0 ? TotalMilliseconds / SampleCount : 0d;

    public double PercentOfTotal(double totalAverageMilliseconds) =>
        totalAverageMilliseconds > 0d ? AverageMilliseconds / totalAverageMilliseconds * 100d : 0d;
}

public sealed record SurfaceSampleProfileReport(
    string Scenario,
    int SampleCount,
    double TotalMilliseconds,
    IReadOnlyList<SurfaceSamplePhaseTiming> Phases)
{
    public double AverageMillisecondsPerSample => SampleCount > 0 ? TotalMilliseconds / SampleCount : 0d;
}
