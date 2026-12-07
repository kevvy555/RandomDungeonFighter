using NUnit.Framework;
using WorldEngine.Terrain;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine.Terrain;

public sealed class TerrainPartDeltaTest
{
    [Test]
    public void OwnershipExpansionRetainsUnchangedAndStagesNewAndChangedParts()
    {
        var delta=TerrainPartDelta<string>.Create(
            new[]{"height-1","height-2","volume-1","volume-old"},
            new[]{"height-1","height-2","volume-1","volume-new"},
            key=>key=="height-2");
        Assert.That(delta.Stage,Is.EquivalentTo(new[]{"height-2","volume-new"}));
        Assert.That(delta.Retire,Is.EquivalentTo(new[]{"height-2","volume-old"}));
        Assert.That(delta.Retain,Is.EquivalentTo(new[]{"height-1","volume-1"}));
    }
    [Test]
    public void IdenticalOwnershipHasNoNativeWork()
    {
        var delta=TerrainPartDelta<int>.Create(new[]{1,2,3},new[]{3,2,1},_=>false);
        Assert.That(delta.Stage,Is.Empty);
        Assert.That(delta.Retire,Is.Empty);
        Assert.That(delta.Retain,Is.EquivalentTo(new[]{1,2,3}));
    }
}
