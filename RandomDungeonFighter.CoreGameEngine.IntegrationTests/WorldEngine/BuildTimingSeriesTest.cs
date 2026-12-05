using NUnit.Framework;
using WorldEngine.Diagnostics;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class BuildTimingSeriesTest
{
    [Test]
    public void RetainsBoundedSamplesAndReportsNearestRankPercentile()
    {
        var series=new BuildTimingSeries(4);
        foreach(var value in new double[]{100,8,2,6,4})series.Add(value);
        var result=series.Summarize();
        Assert.That(result,Is.EqualTo(new BuildTimingSummary(4,2,5,8,8)));
        series.Clear();
        Assert.Throws<InvalidOperationException>(()=>series.Summarize());
        Assert.Throws<ArgumentOutOfRangeException>(()=>series.Add(double.NaN));
    }
}
