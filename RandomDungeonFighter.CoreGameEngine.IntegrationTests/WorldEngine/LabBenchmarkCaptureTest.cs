using WorldEngine.Diagnostics;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class LabBenchmarkCaptureTest
{
    [Test]
    public void KeepsCpuAndFrameIntervalsDistinctAndReportsObservedMemory()
    {
        var capture=new LabBenchmarkCapture();
        capture.ObserveFrame(.01,1000);capture.ObserveFrame(.04,2000);
        capture.Add(new("A",150,9,0,0));capture.Add(new("B",100,9,6,0));
        var report=capture.Finish("Travel","seed 1729");
        Assert.That(report.CpuBuild.Median,Is.EqualTo(125));
        Assert.That(report.FrameIntervals!.Value.Median,Is.EqualTo(25).Within(1e-8));
        Assert.That(report.FrameP99,Is.EqualTo(40).Within(1e-8));
        Assert.That(report.PeakManagedBytes,Is.EqualTo(2000));
        Assert.That(report.Steps[1].ReusedChunks,Is.EqualTo(6));
    }
}
