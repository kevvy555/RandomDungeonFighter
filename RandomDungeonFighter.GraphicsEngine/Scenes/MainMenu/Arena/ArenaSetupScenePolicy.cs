using System;
using System.Collections.Generic;
using System.Globalization;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Arena;

/// <summary>
/// Armour grid and arena session assembly rules extracted from <see cref="ArenaSetupScene"/>.
/// </summary>
public static class ArenaSetupScenePolicy
{
    public sealed record ArmourGridRow(BodyPartType PartType, string Label, bool SplitSides);

    public static readonly ArmourGridRow[] ArmourGridRows =
    {
        new(BodyPartType.Torso, "Torso", false),
        new(BodyPartType.Head, "Head", false),
        new(BodyPartType.Hand, "Hand", true),
        new(BodyPartType.Finger, "Finger", true),
        new(BodyPartType.UpperArm, "Upper Arm", true),
        new(BodyPartType.LowerArm, "Lower Arm", true),
        new(BodyPartType.UpperLeg, "Upper Leg", true),
        new(BodyPartType.LowerLeg, "Lower Leg", true),
        new(BodyPartType.Foot, "Foot", true),
    };

    public static string BuildToggleKey(BodyPartType bodyPart, int? sideIndex, string layer)
    {
        var sideToken = sideIndex.HasValue
            ? sideIndex.Value.ToString(CultureInfo.InvariantCulture)
            : "*";
        return string.Create(CultureInfo.InvariantCulture, $"{bodyPart}:{sideToken}:{layer}");
    }

    public static void ApplyDefaultArmourSelections(IDictionary<string, bool> toggles)
    {
        toggles[BuildToggleKey(BodyPartType.Torso, null, "Metal")] = true;
        toggles[BuildToggleKey(BodyPartType.Head, null, "Metal")] = true;
    }

    public static bool TryGetToggle(IReadOnlyDictionary<string, bool> toggles, BodyPartType bodyPart, int? side, string layer)
    {
        var key = BuildToggleKey(bodyPart, side, layer);
        return toggles.TryGetValue(key, out var enabled) && enabled;
    }

    public static Dictionary<string, ArenaArmourLayerSelection> BuildLayerSelectionsFromToggles(
        IReadOnlyDictionary<string, bool> toggles)
    {
        var result = new Dictionary<string, ArenaArmourLayerSelection>(StringComparer.Ordinal);
        foreach (var row in ArmourGridRows)
        {
            var sides = row.SplitSides ? new int?[] { 0, 1 } : new int?[] { null };
            foreach (var side in sides)
            {
                var cloth = TryGetToggle(toggles, row.PartType, side, "Cloth");
                var leather = TryGetToggle(toggles, row.PartType, side, "Leather");
                var metal = TryGetToggle(toggles, row.PartType, side, "Metal");
                if (!cloth && !leather && !metal)
                    continue;

                result[ArenaArmourConfig.BuildSelectionKey(row.PartType, side)] = new ArenaArmourLayerSelection(
                    Cloth: cloth,
                    Leather: leather,
                    Metal: metal);
            }
        }

        return result;
    }

    public static SessionConfig BuildArenaSessionConfig(int seed, int roomSize, int monsterCount)
    {
        var monsterBaseBudget = monsterCount == 0 ? 0 : 100000;
        return new SessionConfig(
            SegmentSizeTiles: SegmentSize.AtIndex(3),
            Seed: seed,
            PlayerSpeedTilesPerSecond: 5f,
            RoomCount: 1,
            MinRoomCount: 1,
            MinRoomSize: roomSize,
            MaxRoomSize: roomSize,
            MinRoomSpacing: 10,
            MaxRoomSpacing: 100,
            EnableCircles: false,
            EnableSquares: true,
            EnableRectangles: false,
            EnablePolygons: false,
            MinPassageWidth: 2,
            MaxPassageWidth: 6,
            MinCorridorLength: 10,
            MaxCorridorLength: 10,
            MinCorridorWidth: 1,
            MaxCorridorWidth: 1,
            JunctionRoomChancePercent: 0,
            CrossJunctionPercent: 0,
            TJunctionPercent: 0,
            RightTurnPercent: 0,
            LeftTurnPercent: 0,
            DeadEndPercent: 100,
            MinDoorsPerCorridor: 0,
            MaxDoorsPerCorridor: 0,
            MinDoorsPerRoom: 1,
            MaxDoorsPerRoom: 4,
            MinDoorWidth: 1,
            MaxDoorWidth: 1,
            MinimumDoorSpacing: 3,
            LockedDoorPercent: 15,
            DoorSwingMode: 2,
            MinPolygonVertices: 5,
            MaxPolygonVertices: 12,
            MinimumStructureSpacing: 2,
            MaxPlacementAttempts: 20,
            DungeonSeed: 1680518671,
            MinLevelSpacing: 1,
            MaxLevelSpacing: 3,
            MinLevel: -224,
            MaxLevel: 288,
            MinSegments: 1,
            MaxSegments: 729,
            AllSegments: true,
            RandomSegments: false,
            MinDungeonCount: 1,
            MaxDungeonCount: 1,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1,
            StairChancePercent: 15,
            MonsterBaseBudget: monsterBaseBudget,
            MaxMonstersPerRoom: monsterCount,
            MaxMonstersPerCorridor: 0,
            MonsterMaxPerLevel: monsterCount,
            MinLevelCount: 1,
            MaxLevelCount: 1,
            MinDungeonWidth: 1,
            MaxDungeonWidth: 1,
            MinDungeonLength: 1,
            MaxDungeonLength: 1,
            MinDungeonHeight: 1,
            MaxDungeonHeight: 1,
            MaxDungeonSegments: 1,
            GalaxyName: "Default Galaxy",
            SolarSystemName: "Default System",
            CelestialBodyName: "Dungeon Planet",
            DungeonName: "Arena");
    }

    public static int ResolveNextSeed(int currentSeed, ArenaSeedMode mode) =>
        mode == ArenaSeedMode.Increment ? currentSeed + 1 : currentSeed;

    public static bool CanLaunchFight(EntityId? rosterCharacterId) => rosterCharacterId is not null;
}
