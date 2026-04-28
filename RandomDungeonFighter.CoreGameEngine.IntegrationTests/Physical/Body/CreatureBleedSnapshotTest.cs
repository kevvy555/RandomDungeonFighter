using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Body;

[TestFixture]
public class CreatureBleedSnapshotTest
{
    [Test]
    public void Snapshot_stores_all_fields()
    {
        var id = EntityId.New();
        var snapshot = new CreatureBleedSnapshot(
            id, 5f, 10f, 2, 1, 0.05, 3, 1, true, 0xFF0000FF);

        Assert.That(snapshot.CreatureId, Is.EqualTo(id));
        Assert.That(snapshot.WorldX, Is.EqualTo(5f));
        Assert.That(snapshot.WorldY, Is.EqualTo(10f));
        Assert.That(snapshot.DepthLevel, Is.EqualTo(2));
        Assert.That(snapshot.DungeonIndex, Is.EqualTo(1));
        Assert.That(snapshot.TotalBleedRateLitresPerSec, Is.EqualTo(0.05));
        Assert.That(snapshot.TotalCutCount, Is.EqualTo(3));
        Assert.That(snapshot.TotalDeepWoundCount, Is.EqualTo(1));
        Assert.That(snapshot.HasSeveredStump, Is.True);
        Assert.That(snapshot.BloodColorPacked, Is.EqualTo(0xFF0000FF));
    }

    [Test]
    public void Snapshot_is_value_equal_by_content()
    {
        var id = EntityId.New();
        var a = new CreatureBleedSnapshot(id, 1f, 2f, 0, 0, 0.01, 1, 0, false, 0xFF0000FF);
        var b = new CreatureBleedSnapshot(id, 1f, 2f, 0, 0, 0.01, 1, 0, false, 0xFF0000FF);

        Assert.That(a, Is.EqualTo(b));
    }
}
