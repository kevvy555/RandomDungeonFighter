using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Which side(s) execute an attack action each round.</summary>
public enum CombatAttackMode
{
    PlayerOnly,
    MonsterOnly,
    Both
}

/// <summary>When the simulation stops if rounds remain.</summary>
public enum CombatStopCondition
{
    MaxRounds,
    FirstDeath,
    BothDead,
    NoValidActions
}

/// <summary>Time advancement between completed attack actions.</summary>
public sealed record CombatTimeSettings(
    bool UseAttackDuration = true,
    double MinimumAttackDurationSeconds = 0.35,
    double InterActionDelaySeconds = 0.0);

/// <summary>
/// One configured 1v1 melee fight for the combat test tool.
/// </summary>
public sealed record CombatScenario(
    string Name = "Untitled Scenario",
    string Notes = "",
    int Seed = 42,
    int MaxRounds = 20,
    CombatAttackMode AttackMode = CombatAttackMode.Both,
    CombatStopCondition StopCondition = CombatStopCondition.FirstDeath,
    CombatTimeSettings TimeSettings = null!,
    CreatureBlueprint PlayerBlueprint = null!,
    CreatureBlueprint MonsterBlueprint = null!,
    bool ExportReportOnCompletion = true)
{
    public CombatTimeSettings ResolvedTimeSettings => TimeSettings ?? new CombatTimeSettings();

    public static CombatScenario CreateDefault(int seed = 42) => new(
        Name: "Default Duel",
        Seed: seed,
        MaxRounds: 20,
        AttackMode: CombatAttackMode.Both,
        StopCondition: CombatStopCondition.FirstDeath,
        TimeSettings: new CombatTimeSettings(),
        PlayerBlueprint: new CreatureBlueprint(
            Kind: CharacterKind.Player,
            SpeciesId: "human",
            PlayerDisplayName: "Test Fighter",
            WeaponMode: CreatureWeaponEquipmentMode.Catalog,
            WeaponArchetypeDisplayName: "Short Sword",
            WeaponMaterialId: "mat_iron",
            ArmourMode: CreatureArmourEquipmentMode.ArenaLayered,
            ArenaArmour: ArenaArmourConfig.FullPlate,
            X: CombatArenaLayout.PlayerX,
            Y: CombatArenaLayout.PlayerY,
            FacingAngle: CombatArenaLayout.PlayerFacingRadians),
        MonsterBlueprint: new CreatureBlueprint(
            Kind: CharacterKind.Monster,
            SpeciesId: "orc",
            MonsterTier: Creatures.Monsters.MonsterTier.Normal,
            Strength: 12,
            Dexterity: 10,
            WeaponMode: CreatureWeaponEquipmentMode.Catalog,
            WeaponArchetypeDisplayName: "Short Sword",
            WeaponMaterialId: "mat_iron",
            ArmourMode: CreatureArmourEquipmentMode.ArenaLayered,
            ArenaArmour: ArenaArmourConfig.LeatherSuit,
            X: CombatArenaLayout.MonsterX,
            Y: CombatArenaLayout.MonsterY,
            FacingAngle: CombatArenaLayout.MonsterFacingRadians,
            InitialTier: Creatures.Monsters.SimulationTier.Full,
            EverActivated: true));
}

/// <summary>Fixed positions for synthetic flat-arena melee.</summary>
public static class CombatArenaLayout
{
    public const float PlayerX = 0f;
    public const float PlayerY = 0f;
    public const float PlayerFacingRadians = 0f;

    public const float MonsterX = 0f;
    public const float MonsterY = -1.2f;
    public const float MonsterFacingRadians = (float)System.Math.PI;

    public const int DungeonIndex = 0;
    public const int DepthLevel = 0;
    public const float DefaultWeaponReachTiles = 5f;
}
