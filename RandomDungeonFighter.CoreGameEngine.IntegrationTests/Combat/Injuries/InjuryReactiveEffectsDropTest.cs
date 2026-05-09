using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Injuries;

[TestFixture]
public class InjuryReactiveEffectsDropTest
{
    private List<DroppedItemEntity> _drops = null!;
    private WorldDropService _dropService = null!;

    [SetUp]
    public void SetUp()
    {
        _drops = [];
        _dropService = new WorldDropService(
            _drops,
            new List<ResourceChunkEntity>(),
            new List<PlacedObject>());
    }

    [Test]
    public void TryDropFirstHeldItem_drops_at_provided_context_coordinates()
    {
        var weaponId = new EntityId(Guid.NewGuid());
        var victim = BuildVictimHolding(weaponId);
        var context = new DropActorContext(3.8f, 7.1f, 0, 0, "orc");

        InjuryReactiveEffects.TryDropFirstHeldItem(victim, _dropService, context);

        Assert.That(_drops, Has.Count.EqualTo(1));
        Assert.That(_drops[0].X, Is.EqualTo(3.8f).Within(0.001f), "Drop X must match the provided context");
        Assert.That(_drops[0].Y, Is.EqualTo(7.1f).Within(0.001f), "Drop Y must match the provided context");
    }

    [Test]
    public void TryDropFirstHeldItem_sets_rotation_in_valid_range()
    {
        var weaponId = new EntityId(Guid.NewGuid());
        var victim = BuildVictimHolding(weaponId);
        var context = new DropActorContext(0f, 0f, 0, 0, "orc");

        InjuryReactiveEffects.TryDropFirstHeldItem(victim, _dropService, context);

        Assert.That(_drops, Has.Count.EqualTo(1));
        Assert.That(_drops[0].Rotation, Is.InRange(0f, MathF.PI * 2f),
            "Rotation must be within [0, 2pi)");
    }

    [Test]
    public void TryDropFirstHeldItem_returns_false_when_victim_holds_no_item()
    {
        var victim = new MonsterInstance();
        var context = new DropActorContext(0f, 0f, 0, 0, "orc");

        var result = InjuryReactiveEffects.TryDropFirstHeldItem(victim, _dropService, context);

        Assert.That(result, Is.False);
        Assert.That(_drops, Is.Empty);
    }

    private static MonsterInstance BuildVictimHolding(EntityId weaponId)
    {
        var victim = new MonsterInstance();
        var hand = new BodyPartComponent(
            EntityId.New(), new DefinitionId("bone"), BodyPartType.Hand,
            width: 0.08, height: 0.12, depth: 0.04,
            densityResolver: _ => 1050.0);
        hand.HeldItemId = weaponId;
        victim.SetBodyParts([hand]);
        return victim;
    }
}
