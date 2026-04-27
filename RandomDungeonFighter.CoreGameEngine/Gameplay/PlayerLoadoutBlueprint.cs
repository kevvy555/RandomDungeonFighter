using RandomDungeonFighter.CoreGameEngine.Arena;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>
/// Neutral description of a playable creature loadout (species, core stats, weapon, armour).
/// Used by arena setup, quick-create flows, and (later) character creation UI.
/// </summary>
public sealed record PlayerLoadoutBlueprint(
    string SpeciesId = "human",
    double Strength = 10.0,
    double Dexterity = 10.0,
    double MaxBloodVolume = 0.0,
    double StaminaMax = 100.0,
    string WeaponArchetypeDisplayName = "Short Sword",
    string WeaponMaterialId = "mat_iron",
    ArenaArmourConfig? Armour = null);
