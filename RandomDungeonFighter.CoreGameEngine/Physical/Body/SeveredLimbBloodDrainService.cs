using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Ticks exponential blood drain on all active severed limbs and produces
/// per-frame results for the rendering layer.
/// </summary>
public sealed class SeveredLimbBloodDrainService
{
    private readonly List<SeveredLimbBloodDrain> _activeDrains = new();
    private readonly List<DrainTickResult> _tickResults = new();

    /// <summary>Active drains currently being simulated.</summary>
    public IReadOnlyList<SeveredLimbBloodDrain> ActiveDrains => _activeDrains;

    /// <summary>
    /// Registers a new severed limb drain. Typically called when a limb projectile lands.
    /// </summary>
    public void AddDrain(SeveredLimbBloodDrain drain)
    {
        ArgumentNullException.ThrowIfNull(drain);
        _activeDrains.Add(drain);
    }

    /// <summary>
    /// Advances all active drains by <paramref name="deltaSeconds"/> using exponential decay.
    /// Returns the per-drain tick results for this frame. The returned list is reused each call.
    /// </summary>
    public IReadOnlyList<DrainTickResult> Update(double deltaSeconds)
    {
        _tickResults.Clear();

        if (deltaSeconds <= 0.0)
            return _tickResults;

        for (var i = _activeDrains.Count - 1; i >= 0; i--)
        {
            var drain = _activeDrains[i];

            if (drain.IsExhausted)
            {
                _activeDrains.RemoveAt(i);
                continue;
            }

            var k = drain.DecayConstant;
            var lost = k * drain.RemainingBloodLitres * deltaSeconds;
            lost = Math.Min(lost, drain.RemainingBloodLitres);

            drain.RemainingBloodLitres -= lost;
            drain.TotalDrainedLitres += lost;

            if (drain.RemainingBloodLitres < SeveredLimbBloodDrain.ExhaustedThresholdLitres)
                drain.RemainingBloodLitres = 0.0;

            var remainingRatio = drain.InitialBloodLitres > 0.0
                ? drain.RemainingBloodLitres / drain.InitialBloodLitres
                : 0.0;

            _tickResults.Add(new DrainTickResult(
                drain.LimbObjectId,
                drain.WorldX,
                drain.WorldY,
                drain.DepthLevel,
                drain.DungeonIndex,
                lost,
                drain.TotalDrainedLitres,
                remainingRatio,
                drain.BloodColorPacked));
        }

        return _tickResults;
    }

    /// <summary>Removes all active drains (e.g. on room transition).</summary>
    public void Clear() => _activeDrains.Clear();
}
