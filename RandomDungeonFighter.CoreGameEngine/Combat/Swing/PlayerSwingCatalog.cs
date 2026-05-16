using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Swing;

public enum PlayerSwingKind
{
    /// <summary>Arms raise from upper-right side, drive weapon forward into wall.</summary>
    MiningAngled = 0,
    /// <summary>Arms lift overhead, push weapon straight out toward wall.</summary>
    MiningOverhead = 4,
    CombatSide = 1,
    CombatForward = 2,
    CombatWhirl = 3
}

public static class PlayerSwingCatalog
{
    public static readonly IReadOnlyList<PlayerSwingKind> CycleOrder = new[]
    {
        PlayerSwingKind.MiningAngled,
        PlayerSwingKind.MiningOverhead,
        PlayerSwingKind.CombatSide,
        PlayerSwingKind.CombatForward,
        PlayerSwingKind.CombatWhirl
    };

    public static PlayerSwingKind FirstInCycle => CycleOrder[0];

    public static PlayerSwingKind GetNext(PlayerSwingKind current)
    {
        var idx = IndexOf(current);
        return CycleOrder[(idx + 1) % CycleOrder.Count];
    }

    public static bool IsMiningKind(PlayerSwingKind kind) =>
        kind == PlayerSwingKind.MiningAngled || kind == PlayerSwingKind.MiningOverhead;

    public static bool IsCombatKind(PlayerSwingKind kind) => !IsMiningKind(kind);

    public static bool TryGetCombatAttackId(PlayerSwingKind kind, out AttackId attackId)
    {
        switch (kind)
        {
            case PlayerSwingKind.CombatForward:
                attackId = AttackId.Forward;
                return true;
            case PlayerSwingKind.CombatSide:
                attackId = AttackId.Side;
                return true;
            case PlayerSwingKind.CombatWhirl:
                attackId = AttackId.Whirl;
                return true;
            default:
                attackId = AttackId.Forward;
                return false;
        }
    }

    public static AttackId GetCombatAttackIdOrDefault(PlayerSwingKind kind) =>
        TryGetCombatAttackId(kind, out var id) ? id : AttackId.Forward;

    /// <summary>
    /// Returns the <see cref="AttackId"/> that drives the weapon OBB and animation clip for a mining swing.
    /// Always returns a mining attack id; defaults to <see cref="AttackId.MiningAngled"/> for non-mining kinds.
    /// </summary>
    public static AttackId GetMiningAttackId(PlayerSwingKind kind) =>
        kind switch
        {
            PlayerSwingKind.MiningAngled => AttackId.MiningAngled,
            PlayerSwingKind.MiningOverhead => AttackId.MiningOverhead,
            _ => AttackId.MiningAngled
        };

    public static string GetHudLabel(PlayerSwingKind kind) =>
        kind switch
        {
            PlayerSwingKind.MiningAngled => "Angled (mining)",
            PlayerSwingKind.MiningOverhead => "Overhead (mining)",
            PlayerSwingKind.CombatSide => "Side (combat)",
            PlayerSwingKind.CombatForward => "Forward (combat)",
            PlayerSwingKind.CombatWhirl => "Whirl (combat)",
            _ => "Unknown"
        };

    private static int IndexOf(PlayerSwingKind current)
    {
        for (var i = 0; i < CycleOrder.Count; i++)
        {
            if (CycleOrder[i] == current)
                return i;
        }

        return 0;
    }
}