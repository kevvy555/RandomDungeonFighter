using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Swing;

public enum PlayerSwingKind
{
    MiningFullForce = 0,
    CombatSide = 1,
    CombatForward = 2,
    CombatWhirl = 3
}

public static class PlayerSwingCatalog
{
    public static readonly IReadOnlyList<PlayerSwingKind> CycleOrder = new[]
    {
        PlayerSwingKind.MiningFullForce,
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
        kind == PlayerSwingKind.MiningFullForce;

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

    public static string GetHudLabel(PlayerSwingKind kind) =>
        kind switch
        {
            PlayerSwingKind.MiningFullForce => "Full Force (mining)",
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