using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Arena;

[TestFixture]
public sealed class BuildArenaPlayerBlueprintTest
{
    [Test]
    public void Null_loadout_uses_human_catalog_defaults()
    {
        var config = new ArenaConfig(Seed: 42, PlayerLoadout: null);
        var bp = CreatureFactory.BuildArenaPlayerBlueprint(config);

        Assert.Multiple(() =>
        {
            Assert.That(bp.Kind, Is.EqualTo(CharacterKind.Player));
            Assert.That(bp.SpeciesId, Is.EqualTo("human"));
            Assert.That(bp.WeaponMode, Is.EqualTo(CreatureWeaponEquipmentMode.Catalog));
            Assert.That(bp.WeaponArchetypeDisplayName, Is.EqualTo("Short Sword"));
            Assert.That(bp.ArmourMode, Is.EqualTo(CreatureArmourEquipmentMode.None));
            Assert.That(bp.ArenaArmourSeed, Is.EqualTo(42));
        });
    }

    [Test]
    public void Armour_present_sets_ArenaLayered_mode()
    {
        var config = new ArenaConfig(
            Seed: 7,
            PlayerLoadout: new CreatureBlueprint(
                ArenaArmour: ArenaArmourConfig.FullPlate,
                ArenaArmourSeed: 0));

        var bp = CreatureFactory.BuildArenaPlayerBlueprint(config);

        Assert.That(bp.ArmourMode, Is.EqualTo(CreatureArmourEquipmentMode.ArenaLayered));
        Assert.That(bp.ArenaArmourSeed, Is.EqualTo(7));
    }

    [Test]
    public void Blank_species_id_normalizes_to_human()
    {
        var config = new ArenaConfig(
            PlayerLoadout: new CreatureBlueprint(SpeciesId: "  "));

        var bp = CreatureFactory.BuildArenaPlayerBlueprint(config);
        Assert.That(bp.SpeciesId, Is.EqualTo("human"));
    }

    [Test]
    public void Explicit_armour_seed_is_preserved()
    {
        var config = new ArenaConfig(
            Seed: 1,
            PlayerLoadout: new CreatureBlueprint(
                ArenaArmour: ArenaArmourConfig.StarterClothing,
                ArenaArmourSeed: 99));

        var bp = CreatureFactory.BuildArenaPlayerBlueprint(config);
        Assert.That(bp.ArenaArmourSeed, Is.EqualTo(99));
        Assert.That(bp.ArmourMode, Is.EqualTo(CreatureArmourEquipmentMode.ArenaLayered));
    }
}
