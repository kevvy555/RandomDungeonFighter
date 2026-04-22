using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Object pool for <see cref="DamageReport"/> instances to avoid per-hit allocation.
/// Single-threaded — no locking required. Game loop is single-threaded.
/// <para>
/// Usage: <c>var report = pool.Acquire();</c> ... <c>pool.Return(report);</c>
/// </para>
/// </summary>
public sealed class DamageReportPool
{
    private readonly Stack<DamageReport> _pool = new();

    /// <summary>
    /// Returns a <see cref="DamageReport"/> from the pool, or creates a new one if empty.
    /// The returned report is in a clean (reset) state.
    /// </summary>
    public DamageReport Acquire()
    {
        if (_pool.Count > 0)
            return _pool.Pop();

        return new DamageReport();
    }

    /// <summary>
    /// Returns a <see cref="DamageReport"/> to the pool after resetting its state.
    /// </summary>
    public void Return(DamageReport report)
    {
        report.Reset();
        _pool.Push(report);
    }

    /// <summary>Number of reports currently available in the pool.</summary>
    public int Count => _pool.Count;
}
