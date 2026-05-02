using System;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>Weighted random <see cref="AttackId"/> for monsters (replaces legacy MonsterSwingWeights).</summary>
public static class MonsterAttackPicker
{
    public readonly record struct Entry(AttackId AttackId, double Weight);

    public static readonly Entry[] DefaultEntries =
    {
        new(AttackId.Forward, 0.55),
        new(AttackId.Side, 0.28),
        new(AttackId.Whirl, 0.17)
    };

    public static AttackId Pick(Random rng, ReadOnlySpan<Entry> entries)
    {
        if (entries.IsEmpty)
            return AttackId.Forward;

        double sum = 0;
        foreach (var e in entries)
            sum += Math.Max(0.0, e.Weight);
        if (sum <= 0)
            return AttackId.Forward;
        var r = rng.NextDouble() * sum;
        foreach (var e in entries)
        {
            r -= Math.Max(0.0, e.Weight);
            if (r < 0)
                return e.AttackId;
        }

        return entries[^1].AttackId;
    }
}
