using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// Captures every combat hit during an arena fight via the
/// <see cref="CombatService.CombatResolved"/> event and exports the
/// complete log as a self-describing JSON file.
/// </summary>
public sealed class CombatLogger
{
    private readonly CombatService _combatService;
    private readonly List<CombatLogEntry> _entries = new();
    private readonly Stopwatch _stopwatch = new();
    private bool _listening;

    public CombatLogger(CombatService combatService)
    {
        _combatService = combatService ?? throw new ArgumentNullException(nameof(combatService));
    }

    /// <summary>Clears previous entries and starts capturing.</summary>
    public void Start()
    {
        _entries.Clear();
        _stopwatch.Restart();

        if (!_listening)
        {
            _combatService.CombatResolved += OnCombatResolved;
            _listening = true;
        }
    }

    /// <summary>Stops capturing and the fight timer.</summary>
    public void Stop()
    {
        _stopwatch.Stop();

        if (_listening)
        {
            _combatService.CombatResolved -= OnCombatResolved;
            _listening = false;
        }
    }

    /// <summary>Number of hits captured so far.</summary>
    public int EntryCount => _entries.Count;

    /// <summary>Elapsed fight time in seconds.</summary>
    public double ElapsedSeconds => _stopwatch.Elapsed.TotalSeconds;

    /// <summary>
    /// Serialises the complete fight log (config + outcome + entries) to a JSON file.
    /// Creates the output directory if it does not exist.
    /// </summary>
    public void ExportJson(ArenaConfig config, string outcome, string outputPath)
    {
        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);

        var document = new ArenaFightLog
        {
            Config = config,
            Outcome = outcome,
            FightDurationSeconds = _stopwatch.Elapsed.TotalSeconds,
            TotalHits = _entries.Count,
            Entries = _entries
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        var json = JsonSerializer.Serialize(document, options);
        File.WriteAllText(outputPath, json);
    }

    /// <summary>
    /// Returns the default output directory for arena logs.
    /// <c>{LocalApplicationData}/RDF/ArenaLogs/</c>
    /// </summary>
    public static string DefaultOutputDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RDF", "ArenaLogs");

    /// <summary>
    /// Generates a default filename for the given seed and current time.
    /// </summary>
    public static string GenerateFileName(int seed) =>
        $"arena_{seed}_{DateTime.Now:yyyyMMdd_HHmmss}.json";

    // ── Event handler ───────────────────────────────────────────────

    private void OnCombatResolved(DamageReport report, CombatTarget target, CombatSource source)
    {
        var entry = new CombatLogEntry
        {
            TimestampSeconds = _stopwatch.Elapsed.TotalSeconds,
            AttackerId = source.AttackerId.ToString(),
            AttackerName = source.AttackerName,
            DefenderId = target.Target.Id.ToString(),
            DefenderName = target.Target.Name,
            DamageAfterArmour = System.Math.Round(report.DamageAfterArmour, 4),
            WoundSeverity = report.WoundSeverityResult.ToString(),
            PenetrationDepth = report.PenetrationDepthResult.ToString(),
            IsLethal = report.IsLethal,
            BleedRateChange = System.Math.Round(report.BleedRateChange, 4)
        };

        // Hit location
        if (report.HitBodyPart is not null)
        {
            entry.HitBodyPartType = report.HitBodyPart.PartType.ToString();
            // Use the organ's named type for organs (e.g. "Heart"), PartType for external parts
            entry.HitBodyPartName = !string.IsNullOrEmpty(report.HitBodyPart.OrganType)
                ? report.HitBodyPart.OrganType
                : report.HitBodyPart.PartType.ToString();
        }

        // Organs hit
        foreach (var organ in report.OrgansHit)
            entry.OrgansHit.Add(organ.PartType.ToString());

        // Injury effects
        foreach (var effect in report.InjuryEffectsTriggered)
        {
            entry.InjuryEffects.Add(new CombatLogInjuryEffect
            {
                AffectedStat = effect.AffectedStat,
                Multiplier = effect.Multiplier,
                SpecialEffect = effect.SpecialEffect,
                SourcePartType = effect.SourcePartType.ToString(),
                TriggeringSeverity = effect.TriggeringSeverity.ToString()
            });
        }

        // Armour breaks
        foreach (var breakEntry in report.ArmourBreakEntries)
            entry.ArmourPartsDestroyed.Add(breakEntry.ToString());

        // Death timers
        foreach (var timer in report.DeathTimersStarted)
        {
            entry.DeathTimersStarted.Add(new CombatLogDeathTimer
            {
                OrganName = timer.OrganType,
                RemainingSeconds = timer.RemainingGameSeconds
            });
        }

        _entries.Add(entry);
    }
}

/// <summary>
/// Root JSON document for an arena fight log.
/// </summary>
public sealed class ArenaFightLog
{
    public ArenaConfig Config { get; set; } = null!;
    public string Outcome { get; set; } = string.Empty;
    public double FightDurationSeconds { get; set; }
    public int TotalHits { get; set; }
    public List<CombatLogEntry> Entries { get; set; } = new();
}
