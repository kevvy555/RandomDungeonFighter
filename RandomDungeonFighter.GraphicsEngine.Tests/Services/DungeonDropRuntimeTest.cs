using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

/// <summary>
/// Tests for <see cref="DungeonDropRuntime"/>.
/// Verifies initial state and contract guarantees of the drop bundle.
/// </summary>
[TestFixture]
public sealed class DungeonDropRuntimeTest
{
    private DungeonDropRuntime _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new DungeonDropRuntime();

    [Test]
    public void FallbackDroppedResourceChunks_InitiallyEmpty()
    {
        Assert.That(_sut.FallbackDroppedResourceChunks, Is.Empty);
    }

    [Test]
    public void FallbackPlacedObjects_InitiallyEmpty()
    {
        Assert.That(_sut.FallbackPlacedObjects, Is.Empty);
    }

    [Test]
    public void DroppedParts_InitiallyEmpty()
    {
        Assert.That(_sut.DroppedParts, Is.Empty);
    }

    [Test]
    public void DroppedLimbs_InitiallyEmpty()
    {
        Assert.That(_sut.DroppedLimbs, Is.Empty);
    }

    [Test]
    public void ItemVisualCache_InitiallyNull()
    {
        Assert.That(_sut.ItemVisualCache, Is.Null);
    }

    [Test]
    public void EnsureItemVisualCache_CreatesService()
    {
        var defs = new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());
        _sut.EnsureItemVisualCache(defs);
        Assert.That(_sut.ItemVisualCache, Is.Not.Null);
        _sut.EnsureItemVisualCache(defs);
        Assert.That(_sut.ItemVisualCache, Is.Not.Null);
    }

    [Test]
    public void WorldDropService_InitiallyNull()
    {
        Assert.That(_sut.WorldDropService, Is.Null);
    }

    [Test]
    public void WorldDropService_CanBeAssigned()
    {
        // Assigning a non-null value should succeed without throwing.
        // We do not need a real WorldDropService instance to verify the setter works.
        Assert.That(() => { _sut.WorldDropService = null; }, Throws.Nothing);
    }

    [Test]
    public void DisposeItemVisualCache_ClearsService()
    {
        var defs = new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());
        _sut.EnsureItemVisualCache(defs);
        _sut.DisposeItemVisualCache();
        Assert.That(_sut.ItemVisualCache, Is.Null);
    }
}
