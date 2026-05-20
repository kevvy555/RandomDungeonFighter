using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Injuries;

[TestFixture]
public class InjuryReactiveEffectsDropTest
{
    private List<PlacedObject> _placed = null!;
    private WorldDropService _dropService = null!;

    [SetUp]
    public void SetUp()
    {
        _placed = [];
        _dropService = new WorldDropService(
            new List<ResourceChunkEntity>(),
            _placed);
    }

    [Test]
    public void TryDropFirstHeldItem_drops_at_provided_context_coordinates()
    {
        var weaponId = new EntityId(Guid.NewGuid());
        var victim = BuildVictimHolding(weaponId);
        var context = new DropActorContext(3.8f, 7.1f, 0, 0, "orc");

        InjuryReactiveEffects.TryDropFirstHeldItem(victim, _dropService, context);

        Assert.That(_placed, Has.Count.EqualTo(1));
        Assert.That(_placed[0].Position.X, Is.EqualTo(3.8f).Within(0.001f));
        Assert.That(_placed[0].Position.Y, Is.EqualTo(7.1f).Within(0.001f));
        Assert.That(_placed[0].LinkedItemId, Is.EqualTo(weaponId));
    }

    private static CreatureEntity BuildVictimHolding(EntityId weaponId)
    {
        var victim = new CreatureEntity { SpeciesId = "orc" };
        var hand = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("bone"),
            BodyPartType.Hand,
            width: 0.08,
            height: 0.12,
            depth: 0.04,
            densityResolver: _ => 1050.0)
        {
            HeldItemId = weaponId
        };
        victim.SetBodyParts([hand]);
        return victim;
    }
}
