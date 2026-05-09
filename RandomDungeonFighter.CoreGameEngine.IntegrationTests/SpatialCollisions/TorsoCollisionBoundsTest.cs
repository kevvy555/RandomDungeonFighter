using System;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.SpatialCollisions;

[TestFixture]
internal sealed class TorsoCollisionBoundsTest
{
    private sealed class TestEntity : WorldEntity
    {
    }

    [Test]
    public void ApplyToEntityFromBodyParts_UsesWidestTorsoAndSetsMaxRadius()
    {
        var entity = new TestEntity();
        var torso1 = new BodyPartComponent(
            new EntityId(Guid.NewGuid()), new DefinitionId("mat_meat"), BodyPartType.Torso, 0.4, 0.5, 0.2);
        var torso2 = new BodyPartComponent(
            new EntityId(Guid.NewGuid()), new DefinitionId("mat_meat"), BodyPartType.Torso, 0.6, 0.5, 0.1);

        TorsoCollisionBounds.ApplyToEntityFromBodyParts(
            entity, new[] { torso1, torso2 }, 0.35f);

        Assert.That(entity.CollisionHalfWidth, Is.EqualTo(0.3f).Within(1e-5));
        Assert.That(entity.CollisionHalfDepth, Is.EqualTo(0.05f).Within(1e-5));
        Assert.That(entity.CollisionRadius, Is.EqualTo(0.3f).Within(1e-5));
    }

    [Test]
    public void GetHalfExtentsOrFallback_FallbackUsesCollisionRadius()
    {
        var entity = new TestEntity
        {
            CollisionRadius = 0.2f
        };
        var (w, d) = TorsoCollisionBounds.GetHalfExtentsOrFallback(entity);
        Assert.That(w, Is.EqualTo(0.2f).Within(1e-5));
        Assert.That(d, Is.EqualTo(0.2f).Within(1e-5));
    }

    [Test]
    public void GetHalfExtentsOrFallback_SymmetricTorso_MatchesMaxHalfExtent()
    {
        var entity = new TestEntity();
        var torso = new BodyPartComponent(
            new EntityId(Guid.NewGuid()), new DefinitionId("mat_meat"), BodyPartType.Torso, 0.8, 0.5, 0.8);
        TorsoCollisionBounds.ApplyToEntityFromBodyParts(entity, new[] { torso }, 0.4f);
        Assert.That(entity.CollisionRadius, Is.EqualTo(0.4f).Within(1e-5));
    }
}
