using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Live 1v1 arena session with one player and one monster in melee range.</summary>
public sealed class CombatArenaSession
{
    public Character Player { get; init; } = null!;
    public MonsterInstance Monster { get; init; } = null!;
}

/// <summary>
/// Creates synthetic flat-arena combatants from a <see cref="CombatScenario"/>.
/// </summary>
public sealed class CombatArenaSessionFactory
{
    private readonly CombatSimulationBootstrap _bootstrap;

    public CombatArenaSessionFactory(CombatSimulationBootstrap bootstrap)
    {
        _bootstrap = bootstrap ?? throw new ArgumentNullException(nameof(bootstrap));
    }

    public CombatArenaSession Create(CombatScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        var playerBp = NormalizePlayerBlueprint(scenario.PlayerBlueprint, scenario.Seed);
        var monsterBp = NormalizeMonsterBlueprint(scenario.MonsterBlueprint, scenario.Seed);

        var playerId = EntityId.New();
        var player = _bootstrap.CreatureFactory.CreatePlayer(playerBp, playerId, scenario.Seed);

        var rng = new Random(scenario.Seed ^ 0x5A17);
        var usedNames = new HashSet<string>(StringComparer.Ordinal);
        var monster = _bootstrap.CreatureFactory.CreateMonster(monsterBp, rng, usedNames);

        _bootstrap.MonsterService.LoadMonsters(new[] { monster });

        return new CombatArenaSession
        {
            Player = player,
            Monster = monster
        };
    }

    private static CreatureBlueprint NormalizePlayerBlueprint(CreatureBlueprint blueprint, int seed)
    {
        var armourMode = blueprint.ArenaArmour?.HasAnyArmour == true
            ? CreatureArmourEquipmentMode.ArenaLayered
            : blueprint.ArmourMode;

        return blueprint with
        {
            Kind = CharacterKind.Player,
            SpeciesId = string.IsNullOrWhiteSpace(blueprint.SpeciesId) ? "human" : blueprint.SpeciesId,
            X = CombatArenaLayout.PlayerX,
            Y = CombatArenaLayout.PlayerY,
            FacingAngle = CombatArenaLayout.PlayerFacingRadians,
            DepthLevel = CombatArenaLayout.DepthLevel,
            DungeonIndex = CombatArenaLayout.DungeonIndex,
            ArmourMode = armourMode,
            ArenaArmourSeed = blueprint.ArenaArmourSeed != 0 ? blueprint.ArenaArmourSeed : seed,
            WeaponMode = blueprint.WeaponMode == CreatureWeaponEquipmentMode.Procedural
                ? CreatureWeaponEquipmentMode.Catalog
                : blueprint.WeaponMode
        };
    }

    private static CreatureBlueprint NormalizeMonsterBlueprint(CreatureBlueprint blueprint, int seed)
    {
        var armourMode = blueprint.ArenaArmour?.HasAnyArmour == true
            ? CreatureArmourEquipmentMode.ArenaLayered
            : blueprint.ArmourMode;

        return blueprint with
        {
            Kind = CharacterKind.Monster,
            SpeciesId = string.IsNullOrWhiteSpace(blueprint.SpeciesId) ? "orc" : blueprint.SpeciesId,
            X = CombatArenaLayout.MonsterX,
            Y = CombatArenaLayout.MonsterY,
            FacingAngle = CombatArenaLayout.MonsterFacingRadians,
            DepthLevel = CombatArenaLayout.DepthLevel,
            DungeonIndex = CombatArenaLayout.DungeonIndex,
            ArmourMode = armourMode,
            ArenaArmourSeed = blueprint.ArenaArmourSeed != 0 ? blueprint.ArenaArmourSeed : seed,
            WeaponMode = blueprint.WeaponMode == CreatureWeaponEquipmentMode.Procedural
                ? CreatureWeaponEquipmentMode.Catalog
                : blueprint.WeaponMode,
            InitialTier = SimulationTier.Full,
            EverActivated = true,
            InitialMonsterState = MonsterState.Alive
        };
    }
}
