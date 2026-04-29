using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Body;

[TestFixture]
public class CreatureBleedSnapshotTest
{
    [Test]
    public void Snapshot_stores_all_fields()
    {
        var id = EntityId.New();
        var partBleeds = new List<CreatureBodyPartBleedSnapshot>
        {
            new(
                BodyPartId: EntityId.New(),
                PartType: BodyPartType.UpperArm,
                SideIndex: 0,
                SourcePartType: BodyPartType.UpperArm,
                SourceSideIndex: 0,
                WorldX: 5f,
                WorldY: 10f,
                BleedRateLitresPerSec: 0.02,
                CutCount: 1,
                DeepWoundCount: 0,
                IsSevered: false)
        };
        var snapshot = new CreatureBleedSnapshot(
            id, 5f, 10f, 2, 1, 0.05, 3, 1, true, 0xFF0000FF, partBleeds);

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
        Assert.That(snapshot.BodyPartBleeds.Count, Is.EqualTo(1));
        Assert.That(snapshot.BodyPartBleeds[0].PartType, Is.EqualTo(BodyPartType.UpperArm));
        Assert.That(snapshot.BodyPartBleeds[0].BleedRateLitresPerSec, Is.EqualTo(0.02));
    }

    [Test]
    public void Snapshot_is_value_equal_by_content()
    {
        var id = EntityId.New();
        var partId = EntityId.New();
        var parts = new List<CreatureBodyPartBleedSnapshot>
        {
            new(partId, BodyPartType.Hand, 1, BodyPartType.Hand, 1, 1f, 2f, 0.01, 1, 0, false)
        };
        var a = new CreatureBleedSnapshot(id, 1f, 2f, 0, 0, 0.01, 1, 0, false, 0xFF0000FF, parts);
        var b = new CreatureBleedSnapshot(id, 1f, 2f, 0, 0, 0.01, 1, 0, false, 0xFF0000FF, parts);

        Assert.That(a, Is.EqualTo(b));
    }
}
