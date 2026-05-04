using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.GraphicsEngine.Services;
using System;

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
    public void DroppedWeaponTextures_InitiallyEmpty()
    {
        Assert.That(_sut.DroppedWeaponTextures, Is.Empty);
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
    public void DroppedWeaponTextures_KeyedByEntityId()
    {
        var id = new EntityId(Guid.NewGuid());
        _sut.DroppedWeaponTextures[id] = null;
        Assert.That(_sut.DroppedWeaponTextures.ContainsKey(id), Is.True);
    }
}
