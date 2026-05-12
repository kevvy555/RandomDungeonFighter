using System;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.Creatures;

/// <summary>
/// Builds a <see cref="CreatureBlueprint"/> for a new main-menu player: species stat rolls,
/// starter layered cloth armour, random catalog weapon, and optional cloth bag flag.
/// </summary>
public static class StarterCharacterBlueprintFactory
{
    /// <param name="depthLevel">Dungeon depth for stat scaling (0 for new characters).</param>
    public static CreatureBlueprint Create(
        SpeciesDefinitionStore speciesStore,
        CharacterRace race,
        Random rng,
        int seed,
        int depthLevel = 0)
    {
        ArgumentNullException.ThrowIfNull(speciesStore);
        ArgumentNullException.ThrowIfNull(rng);

        var speciesId = CharacterSelectionController.RaceToSpeciesId(race);
        var spawn = speciesStore.GetSpawnProfile(speciesId);

        var scaledStatMin = spawn.BaseStatMin + (int)(depthLevel * spawn.StatScalePerLevel);
        var scaledStatMax = Math.Max(scaledStatMin, spawn.BaseStatMax + (int)(depthLevel * spawn.StatScalePerLevel));
        var strength = (double)rng.Next(scaledStatMin, scaledStatMax + 1);
        var dexterity = (double)rng.Next(scaledStatMin, scaledStatMax + 1);
        var intelligence = (double)rng.Next(scaledStatMin, scaledStatMax + 1);

        var weaponEntries = DefaultWeaponCatalog.GetAllEntries();
        var weapon = weaponEntries[rng.Next(weaponEntries.Count)];

        var armourSeed = rng.Next() ^ seed;

        return new CreatureBlueprint(
            Kind: CharacterKind.Player,
            SpeciesId: speciesId,
            PlayerDisplayName: "Adventurer",
            Strength: strength,
            Dexterity: dexterity,
            Intelligence: intelligence,
            StaminaMax: 0.0,
            StaminaRegenScale: 1.0,
            HealthRegenPerSecond: (float)spawn.HealthRegenPerSecond,
            WeaponMode: CreatureWeaponEquipmentMode.Catalog,
            WeaponArchetypeDisplayName: weapon.DisplayName,
            WeaponMaterialId: "mat_iron",
            WeaponProceduralSeedOffset: rng.Next(),
            ArmourMode: CreatureArmourEquipmentMode.ArenaLayered,
            ArenaArmour: ArenaArmourConfig.StarterClothing,
            ArenaArmourSeed: armourSeed,
            IncludeStarterBag: true);
    }
}