using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Data-only description of an attack (phases, hit policy, shape). Total duration is applied at runtime.
/// </summary>
public sealed class AttackMotionScript
{
    public required AttackId AttackId { get; init; }
    public required IReadOnlyList<AttackMotionPhase> Phases { get; init; }
    public required string ClipShapeSuffix { get; init; }

    public void Validate()
    {
        if (Phases is null || Phases.Count == 0)
            throw new InvalidOperationException("Attack motion script must have at least one phase.");
        var sum = Phases.Sum(p => p.DurationFraction);
        if (Math.Abs(sum - 1f) > 0.001f)
            throw new InvalidOperationException($"Phase fractions must sum to 1 (got {sum} for {AttackId}).");
        foreach (var p in Phases)
        {
            if (p.DurationFraction <= 0f)
                throw new InvalidOperationException($"Phase {p.PhaseId} has non-positive duration fraction.");
        }
    }
}
