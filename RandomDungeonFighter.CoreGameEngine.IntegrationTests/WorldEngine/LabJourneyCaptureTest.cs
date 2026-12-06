using NUnit.Framework;
using WorldEngine.Diagnostics;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;
public sealed class LabJourneyCaptureTest
{
    [Test]
    public void CapturesFrameIntervalsAndDistinctMemoryMetrics()
    {
        var capture=new LabJourneyCapture();
        capture.Observe(.01,100,200);capture.Observe(.03,150,250);
        capture.Mark("landed","p","p",123,140,300,new(9,4,1000,2000,5));
        var report=capture.Finish("journey");
        Assert.That(report.PeakManagedBytes,Is.EqualTo(150));
        Assert.That(report.PeakProcessBytes,Is.EqualTo(300));
        Assert.That(report.FramesObserved,Is.EqualTo(2));
        Assert.That(report.FrameIntervals!.Value.Median,Is.EqualTo(20).Within(1e-8));
        Assert.That(report.Checkpoints.Single().Residency.RetainedEdits,Is.EqualTo(5));
    }
}
