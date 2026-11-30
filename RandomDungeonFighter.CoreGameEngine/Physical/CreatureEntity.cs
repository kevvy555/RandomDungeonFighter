using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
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

    // ── Hand Slots ──────────────────────────────────────────────────
    private readonly List<HandSlot> _handSlots = new();

    /// <summary>
    /// Hand slots available to this creature.
    /// Count matches <see cref="SpeciesDefinition.HandCount"/> for the creature's species.
    /// Creatures with 0 hands cannot hold or equip anything.
    /// </summary>
    public IReadOnlyList<HandSlot> HandSlots => _handSlots;

    /// <summary>
    /// Initialises hand slots to match the given species hand count.
    /// Call after body generation. Replaces any existing slots.
    /// </summary>
    public void InitialiseHandSlots(int handCount)
    {
        _handSlots.Clear();
        for (var i = 0; i < handCount; i++)
            _handSlots.Add(new HandSlot { SlotIndex = i });
    }

    // ── Death State ─────────────────────────────────────────────────
    /// <summary>
    /// Death and decay state for this creature.
    /// <see langword="null"/> while the creature is alive.
    /// Populated on death; the creature becomes a corpse in-place.
    /// </summary>
    public DeathState? DeathState { get; set; }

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

    // ── Owned Items ──────────────────────────────────────────────────
    private readonly List<EntityId> _ownedItemIds = new();

    /// <summary>All item IDs owned by this creature (weapons, keys, etc.).</summary>
    public IReadOnlyList<EntityId> OwnedItemIds => _ownedItemIds;

    /// <summary>Number of owned items.</summary>
    public int OwnedItemCount => _ownedItemIds.Count;

    /// <summary>Adds an item ID to the creature's owned-item list. Ignores duplicates.</summary>
    public void AddOwnedItem(EntityId itemId)
    {
        if (!_ownedItemIds.Contains(itemId))
            _ownedItemIds.Add(itemId);
    }

    /// <summary>Removes an item ID from the owned-item list.</summary>
    public bool RemoveOwnedItem(EntityId itemId) => _ownedItemIds.Remove(itemId);

    /// <summary>Returns true if the creature owns the given item.</summary>
    public bool OwnsItem(EntityId itemId) => _ownedItemIds.Contains(itemId);

    /// <summary>
    /// Returns the entity ID of the item held in the creature's main hand
    /// (first <see cref="BodyPartType.Hand"/> body part with a non-null <see cref="BodyPartComponent.HeldItemId"/>).
    /// Returns <see langword="null"/> if no weapon is held.
    /// </summary>
    public EntityId? MainHandItemId
    {
        get
        {
            var detached = GetDetachedParts();
            foreach (var part in _bodyParts)
            {
                if (part.PartType == BodyPartType.Hand && !part.IsSevered &&
                    detached?.Contains(part.ComponentId) != true && part.HeldItemId is { } held &&
                    !_heldBodyParts.ContainsKey(held))
                    return part.HeldItemId;
            }
            return null;
        }
    }

    /// <summary>
    /// Assigns the given item ID to the first available <see cref="BodyPartType.Hand"/> body part.
    /// Returns <see langword="false"/> if no hand body part exists or all hands are occupied.
    /// </summary>
    public bool TryHoldItem(EntityId itemId)
    {
        var detached = GetDetachedParts();
        foreach (var part in _bodyParts)
            if (part.PartType == BodyPartType.Hand && !part.IsSevered &&
                detached?.Contains(part.ComponentId) != true && part.HeldItemId == itemId)
                return true;
        foreach (var part in _bodyParts)
        {
            if (part.PartType == BodyPartType.Hand && !part.IsSevered &&
                detached?.Contains(part.ComponentId) != true && part.HeldItemId is null)
            {
                part.HeldItemId = itemId;
                return true;
            }
        }
        return false;
    }

    private HashSet<EntityId>? GetDetachedParts() => _bodyParts.Any(p => p.IsSevered)
        ? CreatureRigLayout.Build(_bodyParts).GetDetachedPartIds() : null;

    /// <summary>
    /// Releases the given item from whichever hand body part is holding it.
    /// Returns <see langword="false"/> if the item is not held in any hand.
    /// </summary>
    public bool TryReleaseItem(EntityId itemId)
    {
        foreach (var part in _bodyParts)
        {
            if (part.PartType == BodyPartType.Hand && part.HeldItemId == itemId)
            {
                part.HeldItemId = null;
                return true;
            }
        }
        return false;
    }

    // Held anatomical objects use the same hand IDs as equipment, with a typed payload.
    private readonly Dictionary<EntityId, HeldBodyPart> _heldBodyParts = new();
    public IReadOnlyDictionary<EntityId, HeldBodyPart> HeldBodyParts => _heldBodyParts;

    public bool TryHoldBodyPart(HeldBodyPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (IsDead || part.ObjectId.Value == Guid.Empty || OwnsItem(part.ObjectId) ||
            !TryHoldItem(part.ObjectId)) return false;
        RegisterHeldBodyPart(part);
        return true;
    }

    /// <summary>Restore a persisted payload without moving it to another hand or reviving a character.</summary>
    public bool TryRestoreHeldBodyPart(HeldBodyPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        var detached = GetDetachedParts();
        if (part.ObjectId.Value == Guid.Empty || OwnsItem(part.ObjectId) ||
            !_bodyParts.Any(p => p.PartType == BodyPartType.Hand && !p.IsSevered &&
                detached?.Contains(p.ComponentId) != true && p.HeldItemId == part.ObjectId))
            return false;
        RegisterHeldBodyPart(part);
        return true;
    }

    private void RegisterHeldBodyPart(HeldBodyPart part)
    {
        _heldBodyParts.Add(part.ObjectId, part);
        AddOwnedItem(part.ObjectId);
    }

    public bool TryTakeHeldBodyPart(EntityId id, out HeldBodyPart? part)
    {
        if (!_heldBodyParts.Remove(id, out part)) return false;
        while (TryReleaseItem(id)) { }
        RemoveOwnedItem(id);
        return true;
    }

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
        AddOwnedItem(chunk.Id);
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
        RemoveOwnedItem(id);
        return true;
    }

    /// <summary>
    /// Clears all resource chunks from storage and removes their IDs from inventory.
    /// </summary>
    public void ClearResourceChunks()
    {
        foreach (var id in _resourceChunks.Keys)
            RemoveOwnedItem(id);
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
        var groups = new Dictionary<string, (DefinitionId Id, double Mass, double WeightSum, double PuritySum, double YieldSum)>();

        foreach (var chunk in _resourceChunks.Values)
        {
            if (!chunk.IsActive || (chunk.Mass <= 0.0 && chunk.Volume <= 0.0))
                continue;

            var key = chunk.MaterialId.Value;
            // Use Volume as weight fallback when no density resolver is set (Mass would be 0)
            var weight = chunk.Mass > 0.0 ? chunk.Mass : chunk.Volume;
            if (groups.TryGetValue(key, out var g))
                groups[key] = (g.Id, g.Mass + chunk.Mass, g.WeightSum + weight, g.PuritySum + chunk.Purity * weight, g.YieldSum + chunk.Yield * weight);
            else
                groups[key] = (chunk.MaterialId, chunk.Mass, weight, chunk.Purity * weight, chunk.Yield * weight);
        }

        var result = new List<MaterialSummary>(groups.Count);
        foreach (var g in groups.Values)
        {
            var avgPurity = g.WeightSum > 0.0 ? g.PuritySum / g.WeightSum : 0.0;
            var avgYield = g.WeightSum > 0.0 ? g.YieldSum / g.WeightSum : 1.0;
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
    /// Whether this creature is a corpse that can be attacked (Q7=B).
    /// Separate from <see cref="IsTargetable"/> which applies to living creatures.
    /// </summary>
    public bool IsCorpseAttackable => IsDead && IsActive && DeathState is not null;

    // ── Static Pipeline Service ─────────────────────────────────────
    private static DamagePipelineService? s_pipelineService;
    private static readonly Random s_combatRng = new();

    /// <summary>
    /// Registers the damage pipeline service for all creature instances.
    /// Call once at startup from the composition root.
    /// </summary>
    public static void SetPipelineService(DamagePipelineService service)
    {
        s_pipelineService = service ?? throw new ArgumentNullException(nameof(service));
    }

    // ── Severed Limb Tracking ───────────────────────────────────────
    private List<SeveredLimbInfo>? _recentlySeveredParts;

    /// <summary>
    /// Body parts that were severed during the most recent <see cref="ApplyDamage"/> call.
    /// Callers should read and clear this after each call. Empty when no severing occurred.
    /// </summary>
    public IReadOnlyList<SeveredLimbInfo> RecentlySeveredParts =>
        _recentlySeveredParts as IReadOnlyList<SeveredLimbInfo> ?? Array.Empty<SeveredLimbInfo>();

    /// <summary>
    /// Clears the recently severed parts list. Call after processing severing events.
    /// </summary>
    public void ClearRecentlySeveredParts() => _recentlySeveredParts?.Clear();

    /// <summary>
    /// Adds a severed limb info from an external combat path (e.g. <see cref="CombatService"/>).
    /// </summary>
    public void InjectSeveredPart(SeveredLimbInfo info)
    {
        _recentlySeveredParts ??= new List<SeveredLimbInfo>(1);
        _recentlySeveredParts.Add(info);
    }

    /// <summary>
    /// Applies raw damage. When the damage pipeline is available and body parts exist,
    /// delegates to <see cref="DamagePipelineService.ResolveDamage"/> for full wound resolution.
    /// When no pipeline is set, falls back to direct HP reduction.
    /// </summary>
    /// <returns>The actual damage dealt (for combat log / UI compatibility).</returns>
    public virtual double ApplyDamage(double amount)
    {
        if ((!IsTargetable && !IsCorpseAttackable) || amount <= 0.0) return 0.0;

        // Surface hardness damage reduction
        var effectiveDamage = amount / (1.0 + SurfaceHardness);
        if (effectiveDamage <= 0.0) return 0.0;

        // Pipeline path: route through the 9-step damage pipeline
        if (s_pipelineService is not null && _bodyParts.Count > 0)
        {
            var packet = new DamagePacket
            {
                RawDamage = effectiveDamage,
                StrikeIntensity = effectiveDamage,
                WeaponSurfaceHardness = 0.0,
                WeaponType = WeaponType.Slashing
            };

            var report = s_pipelineService.ResolveDamage(this, packet, PipelineStepConfig.CombatDefault, s_combatRng);

            // Track newly severed parts for limb-projectile effects
            if (report.HitBodyPart is not null &&
                report.NewlySevered)
            {
                _recentlySeveredParts ??= new List<SeveredLimbInfo>(1);
                _recentlySeveredParts.Add(new SeveredLimbInfo(
                    report.HitBodyPart.PartType, report.HitBodyPart.Mass, effectiveDamage));
            }

            // Check for lethal conditions
            if (report.IsLethal && !IsDead)
            {
                IsDead = true;
            }
            else if (Blood.IsLethalLoss && !IsDead)
            {
                IsDead = true;
            }

            s_pipelineService.ReturnReport(report);
            return effectiveDamage;
        }

        // Fallback: direct HP reduction (no pipeline or no body parts)
        var before = Health;
        var dealt = (float)Math.Min(effectiveDamage, before);
        _directHealth = before - dealt;

        if (_directHealth <= 0f)
        {
            _directHealth = 0f;
            IsDead = true;
        }

        return dealt;
    }
}
