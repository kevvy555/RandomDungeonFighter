using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Models;

using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
namespace RandomDungeonFighter.CoreGameEngine.Services.World;

/// <summary>
/// Advances the <see cref="Physical.DecayStage"/> of dead creatures based on elapsed game time.
/// Gated behind <see cref="CorpseSettings.CanCorpsesRot"/>; when false, corpses stay Fresh indefinitely.
/// Uses <see cref="GameTimeService"/> for time tracking — not real-world time.
/// </summary>
public sealed class CorpseDecayService
{
    private readonly GameTimeService _gameTime;
    private readonly CorpseSettings _settings;

    public CorpseDecayService(GameTimeService gameTime, GameSettings settings)
    {
        _gameTime = gameTime ?? throw new ArgumentNullException(nameof(gameTime));
        _settings = settings?.CorpseSettings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <summary>
    /// Updates the decay stage of all dead creatures in the provided collection.
    /// Call once per game tick (or on a suitable interval).
    /// </summary>
    /// <param name="creatures">Creatures to evaluate. Alive creatures are skipped.</param>
    public void Update(IEnumerable<Physical.CreatureEntity> creatures)
    {
        if (creatures is null)
            throw new ArgumentNullException(nameof(creatures));

        if (!_settings.CanCorpsesRot)
            return;

        foreach (var creature in creatures)
        {
            var death = creature.DeathState;
            if (death is null || !death.IsDead)
                continue;

            Advance(death);
        }
    }

    /// <summary>
    /// Advances the decay stage of a single <see cref="Physical.DeathState"/> if thresholds are met.
    /// </summary>
    public void Advance(Physical.DeathState death)
    {
        if (death is null)
            throw new ArgumentNullException(nameof(death));

        if (!_settings.CanCorpsesRot || death.Stage == Physical.DecayStage.Skeleton)
            return;

        var elapsedGameSeconds = _gameTime.TotalGameSeconds - death.DeathGameTime;

        if (death.Stage == Physical.DecayStage.Fresh)
        {
            var freshThresholdSeconds = _settings.FreshToRottenGameDays * 86_400.0;
            if (elapsedGameSeconds >= freshThresholdSeconds)
                death.Stage = Physical.DecayStage.Rotten;
        }

        if (death.Stage == Physical.DecayStage.Rotten)
        {
            var rottenThresholdSeconds =
                (_settings.FreshToRottenGameDays + _settings.RottenToSkeletonGameDays) * 86_400.0;
            if (elapsedGameSeconds >= rottenThresholdSeconds)
                death.Stage = Physical.DecayStage.Skeleton;
        }
    }
}
