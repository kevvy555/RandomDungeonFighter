using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class PlayerMeleeSwingEligibilityTest
{
    [Test]
    public void HasWeaponOrNaturalAttack_false_when_unarmed_and_no_natural_source()
    {
        var character = new Character { IsActive = true };
        Assert.That(PlayerMeleeSwingEligibility.HasWeaponOrNaturalAttack(character, null), Is.False);
        Assert.That(
            PlayerMeleeSwingEligibility.HasWeaponOrNaturalAttack(
                character,
                NullPlayerNaturalMeleeAttackSource.Instance),
            Is.False);
    }

    [Test]
    public void HasWeaponOrNaturalAttack_true_when_main_hand_holds_item()
    {
        var character = CreateCharacterWithHand();
        Assert.That(character.TryHoldItem(EntityId.New()), Is.True);
        Assert.That(PlayerMeleeSwingEligibility.HasWeaponOrNaturalAttack(character, null), Is.True);
    }

    private static Character CreateCharacterWithHand()
    {
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Test",
            Kind = CharacterKind.Player,
            SpeciesId = InitialSpeciesData.Human.Id,
            IsActive = true
        };
        character.SetBodyParts(new List<BodyPartComponent>
        {
            new(EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Torso, 0.4, 0.6, 0.2),
            new(EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Hand, 0.1, 0.1, 0.1)
        });
        return character;
    }

    [Test]
    public void HasWeaponOrNaturalAttack_true_when_natural_source_provides_attack()
    {
        var character = new Character { IsActive = true };
        var source = new StubNaturalMeleeSource();
        Assert.That(PlayerMeleeSwingEligibility.HasWeaponOrNaturalAttack(character, source), Is.True);
    }

    private sealed class StubNaturalMeleeSource : IPlayerNaturalMeleeAttackSource
    {
        public bool TryGetNaturalAttack(Character character, out NaturalMeleeAttackDescriptor attack)
        {
            attack = new NaturalMeleeAttackDescriptor
            {
                AttackingPart = BodyPartType.Hand,
                AttackId = AttackId.Forward
            };
            return true;
        }
    }
}
