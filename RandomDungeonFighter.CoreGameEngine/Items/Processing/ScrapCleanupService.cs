using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing;

/// <summary>
/// Removes scrap <see cref="PlacedObject"/> entries from the world once they have
/// exceeded the configured lifespan (<see cref="GameSettings.ScrapCleanupGameSeconds"/>).
/// Call <see cref="Cleanup"/> once per game tick or on a suitable interval.
/// </summary>
public sealed class ScrapCleanupService
{
    private readonly GameTimeService _gameTime;
    private readonly GameSettings _settings;

    public ScrapCleanupService(GameTimeService gameTime, GameSettings settings)
    {
        _gameTime = gameTime ?? throw new ArgumentNullException(nameof(gameTime));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    /// <summary>
    /// Removes all scrap objects from <paramref name="placedObjects"/> whose age
    /// (in game-seconds) exceeds <see cref="GameSettings.ScrapCleanupGameSeconds"/>.
    /// </summary>
    /// <param name="placedObjects">Live collection of world objects. Modified in place.</param>
    /// <returns>The number of scrap objects removed.</returns>
    public int Cleanup(IList<PlacedObject> placedObjects)
    {
        if (placedObjects is null)
            throw new ArgumentNullException(nameof(placedObjects));

        var toRemove = new List<PlacedObject>();

        foreach (var obj in placedObjects)
        {
            if (!obj.IsScrap)
                continue;

            double age = _gameTime.TotalGameSeconds - obj.GameSecondsCreated;
            if (age >= _settings.ScrapCleanupGameSeconds)
                toRemove.Add(obj);
        }

        foreach (var obj in toRemove)
            placedObjects.Remove(obj);

        return toRemove.Count;
    }

    /// <summary>
    /// Returns true if the given scrap object has exceeded its cleanup threshold
    /// without removing it.
    /// </summary>
    public bool IsExpired(PlacedObject obj)
    {
        if (obj is null)
            throw new ArgumentNullException(nameof(obj));

        if (!obj.IsScrap)
            return false;

        double age = _gameTime.TotalGameSeconds - obj.GameSecondsCreated;
        return age >= _settings.ScrapCleanupGameSeconds;
    }
}
