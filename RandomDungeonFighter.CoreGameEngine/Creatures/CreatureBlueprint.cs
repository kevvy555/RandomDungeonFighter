using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Creatures;

public enum CreatureWeaponEquipmentMode
{
    Catalog,
    Procedural,
}

public enum CreatureArmourEquipmentMode
{
    None,
    ArenaLayered,
    ProceduralDungeon,
}

public enum CreatureNameMode
{
    Fixed,
    UniqueMonsterOrc,
    DisplayNameIndexed,
}

public sealed record CreatureBlueprint(
    CharacterKind Kind = CharacterKind.Monster,
    string SpeciesId = "human",
    string? FixedName = null,
    CreatureNameMode NameMode = CreatureNameMode.UniqueMonsterOrc,
    int NameIndex = 0,
    string PlayerDisplayName = "Arena Fighter",
    double Strength = 10.0,
    double Dexterity = 10.0,
    double Intelligence = 10.0,
    double StaminaMax = 100.0,
    double StaminaRegenScale = 1.0,
    double MaxBloodVolumeOverride = 0.0,
    MonsterTier MonsterTier = MonsterTier.Normal,
    float SpeedTilesPerSecond = 3f,
    float HealthRegenPerSecond = 1f,
    float X = 0f,
    float Y = 0f,
    int DepthLevel = 0,
    int DungeonIndex = 0,
    float FacingAngle = 0f,
    bool IsCorridorSpawn = false,
    float OriginRoomCenterX = 0f,
    float OriginRoomCenterY = 0f,
    int OriginRoomRadius = 2,
    MonsterState InitialMonsterState = MonsterState.Alive,
    AiBehavior InitialBehavior = AiBehavior.Wander,
    SimulationTier InitialTier = SimulationTier.Dormant,
    bool EverActivated = false,
    CreatureWeaponEquipmentMode WeaponMode = CreatureWeaponEquipmentMode.Procedural,
    string WeaponArchetypeDisplayName = "Short Sword",
    string WeaponMaterialId = "mat_iron",
    int WeaponProceduralSeedOffset = 0,
    CreatureArmourEquipmentMode ArmourMode = CreatureArmourEquipmentMode.None,
    ArenaArmourConfig? ArenaArmour = null,
    int ArenaArmourSeed = 0,
    bool ProceduralContainers = true,
    bool ApplyDungeonProceduralKit = false,
    bool IncludeStarterBag = false);
