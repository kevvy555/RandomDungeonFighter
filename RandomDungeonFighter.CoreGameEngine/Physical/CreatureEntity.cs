using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Unified entity for any living creature in the game world — players and monsters alike.
/// Extends <see cref="WorldEntity"/> for spatial presence, implements <see cref="IComposite{T}"/>
/// for body-part composition, and <see cref="IDamageable"/> for combat interaction.
/// <para>
/// Mass is the sum of body-part masses. Health is derived from blood volume ratio (not direct HP).
/// Death occurs when blood volume reaches zero.
/// </para>
/// </summary>
public class CreatureEntity : WorldEntity, IComposite<BodyPartComponent>, IDamageable, ICreatureStats
{
    // ── Species Identity ────────────────────────────────────────────
    /// <summary>Species identifier linking to <see cref="Species.SpeciesDefinition"/>.</summary>
    public string SpeciesId { get; set; } = "";

    /// <summary>
    /// Character identity for the Items system. Delegates to <see cref="GameEntity.Id"/>.
    /// </summary>
    EntityId ICreatureStats.CharacterId => Id;

    // ── Body Parts ──────────────────────────────────────────────────
    private readonly List<BodyPartComponent> _bodyParts = new();

    /// <summary>All body parts comprising this creature.</summary>
    public IReadOnlyList<BodyPartComponent> BodyParts => _bodyParts;

    /// <summary><see cref="IComposite{T}"/> implementation — components are body parts.</summary>
    IReadOnlyList<BodyPartComponent> IComposite<BodyPartComponent>.Components => _bodyParts;

    /// <summary>
    /// Replaces the body-part list (used by <see cref="Species.SpeciesBodyGenerator"/> at creation
    /// and by deserialization).
    /// </summary>
    public void SetBodyParts(IEnumerable<BodyPartComponent> parts)
    {
        _bodyParts.Clear();
        _bodyParts.AddRange(parts);
        RecalculateBlood();
    }

    // ── Mass (composite override) ───────────────────────────────────
    /// <summary>
    /// Total creature mass is the sum of all body-part masses (kg).
    /// </summary>
    public override double Mass
    {
        get
        {
            double total = 0.0;
            foreach (var part in _bodyParts)
                total += part.Mass;
            return total;
        }
    }

    // ── Blood State ─────────────────────────────────────────────────
    /// <summary>Blood state tracking volume, type, and colour.</summary>
    public BloodState Blood { get; set; } = new();

    /// <summary>
    /// Recalculates total blood volume from current body mass and resets current to full.
    /// Preserves existing blood type and colour across recalculation.
    /// Call after body parts are set or regenerated.
    /// </summary>
    public void RecalculateBlood()
    {
        Blood = BloodState.FromMass(Mass, Blood.Type, Blood.BloodColorPacked);
    }

    // ── Health ────────────────────────────────────────────────────────
    // Health is derived from blood ratio when body parts are populated.
    // When no body parts exist, Health/MaxHealth remain as direct float values
    // so pre-body-part code continues to work.

    /// <summary>
    /// Backing field for direct-HP mode (used when creature has no body parts).
    /// When body parts are present, Health reads from blood ratio instead.
    /// </summary>
    private float _directHealth = 100f;

    /// <summary>
    /// Current health. When body parts exist, derived from blood ratio × MaxHealth.
    /// Otherwise, direct float from GameEntity.
    /// </summary>
    public override float Health
    {
        get => _bodyParts.Count > 0 && Blood.TotalVolume > 0.0
            ? (float)(Blood.BloodRatio * MaxHealth)
            : _directHealth;
        set => _directHealth = value;
    }

    /// <summary>True when the creature is dead (blood-based when body parts exist, HP-based otherwise).</summary>
    public bool IsDead { get; set; }

    // ── Creature State Controller ───────────────────────────────────
    /// <summary>
    /// Optional state controller for AI (monsters) or player state machines.
    /// Null for simple creatures with no complex behaviour.
    /// </summary>
    public CreatureStateController? StateController { get; set; }

    // ── Character Stats ─────────────────────────────────────────────
    public double Strength { get; set; } = 10.0;
    public double Dexterity { get; set; } = 10.0;
    public double Intelligence { get; set; } = 10.0;
    public double CraftingSkill { get; set; } = 5.0;

    /// <summary>
    /// Name-keyed stat dictionary for the Items system.
    /// </summary>
    public Dictionary<string, double> Stats => new()
    {
        ["Strength"] = Strength,
        ["Dexterity"] = Dexterity,
        ["Intelligence"] = Intelligence,
        ["CraftingSkill"] = CraftingSkill
    };

    // ── Resource States ─────────────────────────────────────────────
    // Lifeforce (magical energy, regenerated by consuming Essence)
    public double LifeforceCurrent { get; set; } = 100.0;
    public double LifeforceMax { get; set; } = 100.0;
    public double LifeforceRegenPerSecond { get; set; } = 1.0;

    // Stamina
    public double StaminaCurrent { get; set; } = 100.0;
    public double StaminaMax { get; set; } = 100.0;
    public double StaminaRegenPerSecond { get; set; } = 5.0;

    // Essence (extracted from materials, fuels Lifeforce regeneration)
    public double Essence { get; set; } = 0.0;

    /// <summary>
    /// Regenerates Lifeforce by consuming Essence over time.
    /// Returns the amount of Lifeforce actually restored.
    /// </summary>
    public double RegenerateLifeforceFromEssence(double deltaSeconds)
    {
        if (LifeforceCurrent >= LifeforceMax || Essence <= 0.0 || deltaSeconds <= 0.0)
            return 0.0;

        var regenAmount = Math.Max(0.0, LifeforceRegenPerSecond) * deltaSeconds;
        var deficit = LifeforceMax - LifeforceCurrent;
        var actualRegen = Math.Min(regenAmount, Math.Min(deficit, Essence));

        LifeforceCurrent += actualRegen;
        Essence -= actualRegen;

        return actualRegen;
    }

    // ── Encumbrance ─────────────────────────────────────────────────
    public double CurrentCarryMass { get; set; } = 0.0;
    public double MaxCarryMass { get; set; } = 100.0;

    // ── Vision / Perception ─────────────────────────────────────────
    public float VisionRange { get; set; } = 20f;
    public float VisionArcDegrees { get; set; } = 120f;
    public float FacingAngle { get; set; }

    // ── Inventory & Equipment ───────────────────────────────────────
    public Inventory Inventory { get; } = new();
    public Equipment Equipment { get; } = new();

    // ── Resource Chunk Storage (physical resource model) ────────────
    private readonly Dictionary<EntityId, ResourceChunkEntity> _resourceChunks = new();

    /// <summary>All resource chunks owned by this creature (keyed by EntityId).</summary>
    public IReadOnlyDictionary<EntityId, ResourceChunkEntity> ResourceChunks => _resourceChunks;

    /// <summary>
    /// Adds a resource chunk to this creature's resource storage and inventory.
    /// </summary>
    public void AddResourceChunk(ResourceChunkEntity chunk)
    {
        _resourceChunks[chunk.Id] = chunk;
        Inventory.Add(chunk.Id);
    }

    /// <summary>
    /// Gets a resource chunk by its entity ID, or null if not found.
    /// </summary>
    public ResourceChunkEntity? GetResourceChunk(EntityId id)
    {
        return _resourceChunks.TryGetValue(id, out var chunk) ? chunk : null;
    }

    /// <summary>
    /// Removes a resource chunk from this creature's storage and inventory.
    /// </summary>
    public bool RemoveResourceChunk(EntityId id)
    {
        if (!_resourceChunks.Remove(id))
            return false;
        Inventory.Remove(id);
        return true;
    }

    /// <summary>
    /// Clears all resource chunks from storage and removes their IDs from inventory.
    /// </summary>
    public void ClearResourceChunks()
    {
        foreach (var id in _resourceChunks.Keys)
            Inventory.Remove(id);
        _resourceChunks.Clear();
    }

    /// <summary>
    /// Returns all active resource chunks matching the given material ID.
    /// </summary>
    public IEnumerable<ResourceChunkEntity> GetChunksByMaterial(DefinitionId materialId)
    {
        foreach (var chunk in _resourceChunks.Values)
        {
            if (chunk.IsActive && chunk.MaterialId == materialId)
                yield return chunk;
        }
    }

    /// <summary>
    /// Builds a display-friendly summary of resource chunks grouped by material.
    /// Each <see cref="MaterialSummary"/> aggregates total mass, weighted purity/yield and MQ.
    /// </summary>
    public IReadOnlyList<MaterialSummary> GetMaterialSummaries()
    {
        var groups = new Dictionary<string, (DefinitionId Id, double Mass, double PuritySum, double YieldSum)>();

        foreach (var chunk in _resourceChunks.Values)
        {
            if (!chunk.IsActive || chunk.Mass <= 0.0)
                continue;

            var key = chunk.MaterialId.Value;
            if (groups.TryGetValue(key, out var g))
                groups[key] = (g.Id, g.Mass + chunk.Mass, g.PuritySum + chunk.Purity * chunk.Mass, g.YieldSum + chunk.Yield * chunk.Mass);
            else
                groups[key] = (chunk.MaterialId, chunk.Mass, chunk.Purity * chunk.Mass, chunk.Yield * chunk.Mass);
        }

        var result = new List<MaterialSummary>(groups.Count);
        foreach (var g in groups.Values)
        {
            var avgPurity = g.Mass > 0.0 ? g.PuritySum / g.Mass : 0.0;
            var avgYield = g.Mass > 0.0 ? g.YieldSum / g.Mass : 1.0;
            result.Add(new MaterialSummary(g.Id, g.Mass, avgPurity, avgYield, (int)System.Math.Round(avgPurity * 100.0)));
        }
        return result;
    }

    /// <summary>
    /// Consumes the requested mass of a material from resource chunks.
    /// Draws from the largest chunks first. Returns the actual mass consumed.
    /// </summary>
    public double DeductChunkMass(DefinitionId materialId, double requestedMass)
    {
        if (requestedMass <= 0.0)
            return 0.0;

        var remaining = requestedMass;
        var toRemove = new List<EntityId>();

        // Sort by mass descending so we consume from the largest chunks first
        var matchingChunks = new List<ResourceChunkEntity>();
        foreach (var chunk in _resourceChunks.Values)
        {
            if (chunk.IsActive && chunk.MaterialId == materialId && chunk.Mass > 0.0)
                matchingChunks.Add(chunk);
        }
        matchingChunks.Sort((a, b) => b.Mass.CompareTo(a.Mass));

        foreach (var chunk in matchingChunks)
        {
            if (remaining <= 0.0)
                break;

            var consumed = ResourceChunkService.ConsumeMass(chunk, remaining);
            remaining -= consumed;

            if (!chunk.IsActive)
                toRemove.Add(chunk.Id);
        }

        // Clean up fully consumed chunks
        foreach (var id in toRemove)
            RemoveResourceChunk(id);

        return requestedMass - remaining;
    }

    // ── Body Material & Surface Hardness ────────────────────────────
    /// <summary>Primary body material (e.g. mat_flesh). Used for surface hardness in combat.</summary>
    public DefinitionId BodyMaterialId { get; set; } = new DefinitionId("mat_flesh");

    private double? _resolvedSurfaceHardness;
    public double SurfaceHardness => _resolvedSurfaceHardness ?? Strength;

    /// <summary>
    /// Resolves and caches the body material's structural strength for use as
    /// <see cref="SurfaceHardness"/>.
    /// </summary>
    public void ResolveSurfaceHardness(Items.Definitions.IDefinitionStore defs)
    {
        if (defs.TryGetMaterial(BodyMaterialId, out var mat))
            _resolvedSurfaceHardness = mat.BaseProps.StructuralStrength;
    }

    // ── Character Classification ────────────────────────────────────
    public CharacterRace Race { get; set; } = CharacterRace.Human;
    public CharacterClass Class { get; set; } = CharacterClass.Warrior;
    public CharacterKind Kind { get; set; } = CharacterKind.Player;
    public float BaseDamage { get; set; } = 25f;

    // ── Blood-Loss Stat Modifiers ──────────────────────────────────
    /// <summary>
    /// Speed multiplier derived from blood ratio. At 50% blood → 50% speed.
    /// Returns 1.0 when creature has no body parts (direct-HP mode).
    /// </summary>
    public double BloodSpeedMultiplier => _bodyParts.Count > 0 && Blood.TotalVolume > 0.0
        ? Blood.BloodRatio
        : 1.0;

    /// <summary>
    /// Strength multiplier derived from blood ratio. At 50% blood → 50% strength.
    /// Returns 1.0 when creature has no body parts (direct-HP mode).
    /// </summary>
    public double BloodStrengthMultiplier => _bodyParts.Count > 0 && Blood.TotalVolume > 0.0
        ? Blood.BloodRatio
        : 1.0;

    /// <summary>
    /// Total active bleed rate across all wounded body parts (litres/sec).
    /// Used by bleeding trail visuals to scale intensity.
    /// </summary>
    public double TotalBleedRate
    {
        get
        {
            var total = 0.0;
            foreach (var part in _bodyParts)
                total += part.ActiveBleedRate;
            return total;
        }
    }

    // ── IDamageable ─────────────────────────────────────────────────
    EntityId IDamageable.DamageableId => Id;
    double IDamageable.SurfaceHardness => SurfaceHardness;
    double IDamageable.CurrentHealth => Health;
    double IDamageable.MaxHealth => MaxHealth;
    DamageableKind IDamageable.Kind => DamageableKind.Character;

    /// <summary>Whether this creature can currently receive damage.</summary>
    public virtual bool IsTargetable => !IsDead && IsActive;

    /// <summary>
    /// Shared RNG for hit-location selection. Seeded per-creature is unnecessary;
    /// combat randomness is acceptable with a shared instance.
    /// </summary>
    private static readonly Random s_hitRng = new();

    /// <summary>Services used by the wound/bleed combat path.</summary>
    private static readonly HitLocationService s_hitLocationService = new();
    private static readonly WoundService s_woundService = new();

    /// <summary>
    /// Applies raw damage. When body parts exist, routes through the wound system:
    /// selects a body part → applies wound → bleed accumulates per-tick via <see cref="BleedService"/>.
    /// Surface hardness provides damage reduction before wound severity is calculated.
    /// When no body parts exist, falls back to direct HP reduction.
    /// </summary>
    /// <returns>The actual damage dealt (for combat log / UI compatibility).</returns>
    public virtual double ApplyDamage(double amount)
    {
        if (!IsTargetable || amount <= 0.0) return 0.0;

        // Surface hardness damage reduction
        var effectiveDamage = amount / (1.0 + SurfaceHardness);
        if (effectiveDamage <= 0.0) return 0.0;

        // Wound path: select a body part and wound it
        if (_bodyParts.Count > 0)
        {
            var target = s_hitLocationService.SelectHitTarget(this, HitZone.Random, s_hitRng);
            if (target != null)
                s_woundService.ApplyWound(target, effectiveDamage);

            // Check for instant death from massive damage
            // (blood drain normally handled per-tick by BleedService,
            //  but we still need to sync Health for immediate UI feedback)
            if (Blood.IsLethalLoss && !IsDead)
            {
                IsDead = true;
                IsActive = false;
            }

            return effectiveDamage;
        }

        // Fallback: direct HP reduction (no body parts)
        var before = Health;
        var dealt = (float)Math.Min(effectiveDamage, before);
        _directHealth = before - dealt;

        if (_directHealth <= 0f)
        {
            _directHealth = 0f;
            IsActive = false;
            IsDead = true;
        }

        return dealt;
    }
}
