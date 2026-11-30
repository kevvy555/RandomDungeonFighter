using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>
/// Engine-independent post-movement resource and world maintenance extracted from the
/// legacy dungeon scene. Clock advancement still precedes movement; death and decay
/// run after monster AI and attack resolution.
/// </summary>
public sealed class DungeonFrameMaintenance
{
    private readonly StaminaService _stamina = new();
    private readonly Dictionary<CelestialBodyState,long> _lastScrapCleanupGameDay=new();

    public void RegenerateAfterSwing(CreatureEntity? character, float swingCooldown, float deltaSeconds)
    {
        if (character is null || swingCooldown > 0f)
            return;

        _stamina.Regenerate(character, deltaSeconds);
        character.RegenerateLifeforceFromEssence(deltaSeconds);
    }

    public void CompleteFrame(GameTimeService? clock, DeathTimerService? deathTimers,
        CorpseDecayService? decay, ScrapCleanupService? scrapCleanup,
        IEnumerable<CreatureEntity>? living, IEnumerable<CreatureEntity>? dead,
        CelestialBodyState? digState)
    {
        if (clock is not null && deathTimers is not null && living is not null)
        {
            foreach (var creature in living)
            {
                if (creature.DeathState is { IsDead: false })
                    deathTimers.Tick(creature, clock.DeltaGameTime);
            }
        }

        decay?.Update(dead ?? Array.Empty<CreatureEntity>());

        if (clock is null || scrapCleanup is null || digState is null)
            return;

        var day = (long)clock.ToGameDays(clock.TotalGameSeconds);
        if (_lastScrapCleanupGameDay.TryGetValue(digState,out var lastDay)&&day<=lastDay)
            return;

        _lastScrapCleanupGameDay[digState] = day;
        scrapCleanup.Cleanup(digState.PlacedObjects);
    }
}
