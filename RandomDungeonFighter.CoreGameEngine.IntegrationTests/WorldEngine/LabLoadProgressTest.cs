using WorldEngine.Diagnostics;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class LabLoadProgressTest
{
    [Test]
    public void ReportsRealCountsAndIndeterminateStages()
    {
        var progress=new LabLoadProgress();
        Assert.That(progress.Current.Indeterminate,Is.True);
        progress.Report("Globe rows",12,72);
        Assert.That(progress.Current.Percent,Is.EqualTo(100d/6).Within(1e-9));
        Assert.That(progress.Current.Indeterminate,Is.False);
        progress.Report("Meshing");
        Assert.That(progress.Current.Indeterminate,Is.True);
        Assert.Throws<ArgumentOutOfRangeException>(()=>progress.Report("Invalid",8,7));
    }
}
