using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class TerrainChangeSubscriptionTest
{
    [Test]
    public void ChangesInvalidateCanonicalVoxelAndUnsubscribeOnDispose()
    {
        var body = new CelestialBodyState();
        var changes = new List<VoxelAddress>();
        var full = 0;
        using var subscription = new TerrainChangeSubscription(new[]{body},64,changes.Add,()=>full++);
        body.SetDug(-1,-64,65);
        body.SetMaterialId(-1,-64,65,new DefinitionId("ore"));
        body.SetMaterialId(-1,-64,65,new DefinitionId("ore"));
        body.RemoveMaterialId(-1,-64,65);
        body.MaterialProfile = BodyMaterialProfile.CreateDefault();
        Assert.That(changes,Is.All.EqualTo(new VoxelAddress(new SegmentAddress(-1,-1,1),63,0,1)));
        Assert.That(changes.Count,Is.EqualTo(3));
        Assert.That(full,Is.EqualTo(1));
        subscription.Dispose();
        body.UndoDug(-1,-64,65);
        Assert.That(changes.Count,Is.EqualTo(3));
    }
}
