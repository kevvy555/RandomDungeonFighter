using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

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
    private readonly Dictionary<int, float> _weaponHoldTiltByHandSideIndex = new();
    private readonly Dictionary<int, float> _weaponHandGripRotationByHandSideIndex = new();
    private readonly Dictionary<int, float> _weaponHandGripPitchByHandSideIndex = new();

    /// <summary>
    /// Hand slots available to this creature.
    /// Count matches <see cref="SpeciesDefinition.HandCount"/> for the creature's species.
    /// Creatures with 0 hands cannot hold or equip anything.
    /// </summary>
    public IReadOnlyList<HandSlot> HandSlots => _handSlots;

    /// <summary>
    /// Runtime-only per-hand weapon hold tilt (radians), keyed by <see cref="BodyPartComponent.SideIndex"/>.
    /// Positive values rotate the held weapon to the wielder's right in-hand; negative to the left.
    /// This state intentionally does not participate in persistence yet.
    /// </summary>
    public IReadOnlyDictionary<int, float> WeaponHoldTiltByHandSideIndex => _weaponHoldTiltByHandSideIndex;

    /// <summary>
    /// Runtime-only per-hand grip yaw (radians), keyed by <see cref="BodyPartComponent.SideIndex"/>.
    /// Added on top of animation clip rotation at the hand joint so the held weapon follows hand orientation.
    /// This state intentionally does not participate in persistence yet.
    /// </summary>
    public IReadOnlyDictionary<int, float> WeaponHandGripRotationByHandSideIndex => _weaponHandGripRotationByHandSideIndex;

    /// <summary>
    /// Runtime-only per-hand palm pitch (radians) for hand foreshortening at rest.
    /// Does not collapse weapon length; see <see cref="WeaponGripDefaults.DefaultHandPalmPitchRadians"/>.
    /// </summary>
    public IReadOnlyDictionary<int, float> WeaponHandGripPitchByHandSideIndex => _weaponHandGripPitchByHandSideIndex;

    /// <summary>
    /// Preferred dominant hand side index used by grip resolution and animation/collision
    /// wiring when multiple hands participate. Defaults to left-hand side index (0).
    /// </summary>
    public int DominantHandSideIndex { get; set; } = 0;

    /// <summary>
    /// Initialises hand slots to match the given species hand count.
    /// Call after body generation. Replaces any existing slots.
    /// </summary>
    public void InitialiseHandSlots(int handCount)
    {
        _handSlots.Clear();
        _weaponHoldTiltByHandSideIndex.Clear();
        _weaponHandGripRotationByHandSideIndex.Clear();
        _weaponHandGripPitchByHandSideIndex.Clear();
        for (var i = 0; i < handCount; i++)
        {
            _handSlots.Add(new HandSlot { SlotIndex = i });
            _weaponHoldTiltByHandSideIndex[i] = WeaponGripDefaults.DefaultGripTiltRadians;
            _weaponHandGripRotationByHandSideIndex[i] = WeaponGripDefaults.GetSideSignedGripYaw(i);
            _weaponHandGripPitchByHandSideIndex[i] = WeaponGripDefaults.DefaultHandPalmPitchRadians;
        }
    }

    /// <summary>
    /// Returns the runtime weapon hold tilt for the given hand side index, or the default grip tilt when unset.
    /// </summary>
    public float GetWeaponHoldTilt(int handSideIndex)
        => _weaponHoldTiltByHandSideIndex.TryGetValue(handSideIndex, out var tilt)
            ? tilt
            : WeaponGripDefaults.DefaultGripTiltRadians;

    /// <summary>
    /// Sets the runtime weapon hold tilt for a specific hand side index.
    /// Removes the entry when the tilt matches the default to keep the runtime map sparse.
    /// </summary>
    public void SetWeaponHoldTilt(int handSideIndex, float tiltRadians)
    {
        if (WeaponGripDefaults.IsDefaultValue(tiltRadians, WeaponGripDefaults.DefaultGripTiltRadians))
        {
            _weaponHoldTiltByHandSideIndex.Remove(handSideIndex);
            return;
        }

        _weaponHoldTiltByHandSideIndex[handSideIndex] = tiltRadians;
    }

    /// <summary>
    /// Adds a delta to the runtime weapon hold tilt for a specific hand side index and returns the new value.
    /// </summary>
    public float StepWeaponHoldTilt(int handSideIndex, float deltaRadians)
    {
        var newTilt = GetWeaponHoldTilt(handSideIndex) + deltaRadians;
        SetWeaponHoldTilt(handSideIndex, newTilt);
        return GetWeaponHoldTilt(handSideIndex);
    }

    /// <summary>
    /// Restores the default weapon hold tilt for a specific hand side index.
    /// </summary>
    public void ResetWeaponHoldTilt(int handSideIndex)
        => _weaponHoldTiltByHandSideIndex.Remove(handSideIndex);

    /// <summary>
    /// Restores default weapon hold tilt values across all hands.
    /// </summary>
    public void ResetAllWeaponHoldTilts()
        => _weaponHoldTiltByHandSideIndex.Clear();

    /// <summary>
    /// Returns the runtime hand grip yaw for the given hand side index, or the default when unset.
    /// </summary>
    public float GetWeaponHandGripRotation(int handSideIndex)
        => _weaponHandGripRotationByHandSideIndex.TryGetValue(handSideIndex, out var rotation)
            ? rotation
            : WeaponGripDefaults.GetSideSignedGripYaw(handSideIndex);

    /// <summary>
    /// Sets the runtime hand grip yaw for a specific hand side index.
    /// Removes the entry when the yaw matches the default for that side.
    /// </summary>
    public void SetWeaponHandGripRotation(int handSideIndex, float rotationRadians)
    {
        var defaultRotation = WeaponGripDefaults.GetSideSignedGripYaw(handSideIndex);
        if (WeaponGripDefaults.IsDefaultValue(rotationRadians, defaultRotation))
        {
            _weaponHandGripRotationByHandSideIndex.Remove(handSideIndex);
            return;
        }

        _weaponHandGripRotationByHandSideIndex[handSideIndex] = rotationRadians;
    }

    /// <summary>
    /// Adds a delta to the runtime hand grip rotation for a specific hand side index and returns the new value.
    /// </summary>
    public float StepWeaponHandGripRotation(int handSideIndex, float deltaRadians)
    {
        var newRotation = GetWeaponHandGripRotation(handSideIndex) + deltaRadians;
        SetWeaponHandGripRotation(handSideIndex, newRotation);
        return GetWeaponHandGripRotation(handSideIndex);
    }

    /// <summary>
    /// Restores the default hand grip rotation for a specific hand side index.
    /// </summary>
    public void ResetWeaponHandGripRotation(int handSideIndex)
        => _weaponHandGripRotationByHandSideIndex.Remove(handSideIndex);

    /// <summary>
    /// Restores default hand grip rotation values across all hands.
    /// </summary>
    public void ResetAllWeaponHandGripRotations()
        => _weaponHandGripRotationByHandSideIndex.Clear();

    /// <summary>
    /// Returns the runtime hand palm pitch for the given hand side index, or the default when unset.
    /// </summary>
    public float GetWeaponHandGripPitch(int handSideIndex)
        => _weaponHandGripPitchByHandSideIndex.TryGetValue(handSideIndex, out var pitch)
            ? pitch
            : WeaponGripDefaults.DefaultHandPalmPitchRadians;

    /// <summary>
    /// Sets the runtime hand palm pitch for a specific hand side index.
    /// Removes the entry when the pitch matches the default.
    /// </summary>
    public void SetWeaponHandGripPitch(int handSideIndex, float pitchRadians)
    {
        if (WeaponGripDefaults.IsDefaultValue(pitchRadians, WeaponGripDefaults.DefaultHandPalmPitchRadians))
        {
            _weaponHandGripPitchByHandSideIndex.Remove(handSideIndex);
            return;
        }

        _weaponHandGripPitchByHandSideIndex[handSideIndex] = pitchRadians;
    }

    /// <summary>
    /// Adds a delta to the runtime hand palm pitch for a specific hand side index and returns the new value.
    /// </summary>
    public float StepWeaponHandGripPitch(int handSideIndex, float deltaRadians)
    {
        var newPitch = GetWeaponHandGripPitch(handSideIndex) + deltaRadians;
        SetWeaponHandGripPitch(handSideIndex, newPitch);
        return GetWeaponHandGripPitch(handSideIndex);
    }

    /// <summary>
    /// Restores the default hand palm pitch for a specific hand side index.
    /// </summary>
    public void ResetWeaponHandGripPitch(int handSideIndex)
        => _weaponHandGripPitchByHandSideIndex.Remove(handSideIndex);

    /// <summary>
    /// Restores default hand palm pitch values across all hands.
    /// </summary>
    public void ResetAllWeaponHandGripPitches()
        => _weaponHandGripPitchByHandSideIndex.Clear();

    /// <summary>
    /// Resolves the dominant participating hand and applies a hold-tilt step to that hand.
    /// Returns the selected hand side index and the updated tilt value.
    /// </summary>
    public (int HandSideIndex, float TiltRadians) StepDominantParticipatingWeaponHoldTilt(
        IReadOnlyList<int> participatingHandSideIndexes,
        float deltaRadians)
    {
        var handSideIndex = ResolveDominantParticipatingHandSideIndex(participatingHandSideIndexes);
        var tilt = StepWeaponHoldTilt(handSideIndex, deltaRadians);
        return (handSideIndex, tilt);
    }

    /// <summary>
    /// Resolves a valid dominant hand side index from the provided participating hand sides.
    /// Returns <see cref="DominantHandSideIndex"/> when present; otherwise returns the first
    /// participating side or 0 when none are available.
    /// </summary>
    public int ResolveDominantParticipatingHandSideIndex(IReadOnlyList<int> participatingHandSideIndexes)
    {
        if (participatingHandSideIndexes is { Count: > 0 })
        {
            for (var i = 0; i < participatingHandSideIndexes.Count; i++)
            {
                if (participatingHandSideIndexes[i] == DominantHandSideIndex)
                    return DominantHandSideIndex;
            }

            return participatingHandSideIndexes[0];
        }

        return DominantHandSideIndex;
    }

    // ── Body Orientation ─────────────────────────────────────────────
    /// <summary>
    /// Current body orientation: Standing, Prone (face-down), or Supine (face-up).
    /// Defaults to <see cref="BodyOrientation.Standing"/>.
    /// Set to Prone or Supine (randomly) when the creature dies via <see cref="TryCommitDeath"/>.
    /// </summary>
    public BodyOrientation Orientation { get; private set; } = BodyOrientation.Standing;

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

    /// <summary>
    /// Attaches the same material density resolver to every body part (e.g. after loading from persistence).
    /// Without this, deserialised parts have no <see cref="PhysicalBase.DensityResolver"/> and <see cref="PhysicalBase.Mass"/> is zero.
    /// </summary>
    public void AttachBodyPartDensityResolvers(Func<DefinitionId, double> densityResolver)
    {
        ArgumentNullException.ThrowIfNull(densityResolver);
        foreach (var part in _bodyParts)
            part.AttachDensityResolver(densityResolver);
    }

    /// <summary>
    /// Restores <see cref="ResourceChunkEntity.Mass"/> after load when dimensions were persisted but not density.
    /// </summary>
    public void AttachResourceChunkDensityResolvers(Func<DefinitionId, double> densityResolver)
    {
        ArgumentNullException.ThrowIfNull(densityResolver);
        foreach (var chunk in _resourceChunks.Values)
            chunk.AttachDensityResolver(densityResolver);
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

    /// <summary>
    /// Single authoritative transition to dead for every fatality source (bleed, organ failure,
    /// combat trauma, timers, direct HP). Idempotent: returns <see langword="false"/> when the creature
    /// was already fully committed (<see cref="IsDead"/> and <see cref="DeathState.IsDead"/>).
    /// </summary>
    /// <param name="causeOfDeath">Stored on <see cref="DeathState.CauseOfDeath"/> when non-empty and none is set yet.</param>
    /// <param name="clearActiveDeathTimers">When <see langword="true"/>, clears organ countdown timers on death.</param>
    /// <returns><see langword="true"/> if this call performed the first full death commit; otherwise <see langword="false"/>.</returns>
    public bool TryCommitDeath(string? causeOfDeath = null, bool clearActiveDeathTimers = true)
    {
        if (IsDead && DeathState is { IsDead: true })
            return false;

        IsDead = true;
        Orientation = Random.Shared.Next(2) == 0 ? BodyOrientation.Prone : BodyOrientation.Supine;
        var state = DeathState ??= new DeathState();
        state.IsDead = true;

        if (clearActiveDeathTimers)
            state.ActiveTimers.Clear();

        if (!string.IsNullOrWhiteSpace(causeOfDeath) && string.IsNullOrWhiteSpace(state.CauseOfDeath))
            state.CauseOfDeath = causeOfDeath;

        // Corpses stay in the world until explicitly destroyed (see MonsterService corpse cleanup).
        IsActive = true;
        _directHealth = 0f;
        return true;
    }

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

    /// <summary>
    /// Maximum regen rate (stamina/sec) when stamina is empty.
    /// Used as the peak rate in the exponential regen formula.
    /// Default 30 recovers ~63% of a 1000-pool in ~33 seconds of rest.
    /// </summary>
    public double StaminaRegenPerSecond { get; set; } = 30.0;

    /// <summary>
    /// Accumulated fatigue debt from sustained over-exertion in the Spent zone.
    /// Reduces regen rate by up to 50%. Decays automatically during rest.
    /// </summary>
    public double ExhaustionDebt { get; set; } = 0.0;

    /// <summary>
    /// Whether the Second Wind burst has already fired this exhaustion cycle.
    /// Reset to false when stamina reaches maximum.
    /// </summary>
    public bool SecondWindUsed { get; set; } = false;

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
    /// Future natural melee (fist, foot, head) may attack without <see cref="MainHandItemId"/> via
    /// <see cref="Combat.IPlayerNaturalMeleeAttackSource"/>.
    /// </summary>
    public EntityId? MainHandItemId
    {
        get
        {
            foreach (var part in _bodyParts)
            {
                if (part.PartType == BodyPartType.Hand && part.HeldItemId is not null)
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
        foreach (var part in _bodyParts)
        {
            if (part.PartType == BodyPartType.Hand && part.HeldItemId is null)
            {
                part.HeldItemId = itemId;
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Wears <paramref name="item"/> on the first body part matching <paramref name="slotPriority"/>
    /// that accepts equipment per <paramref name="wearCapabilities"/>.
    /// </summary>
    public bool TryWearItemOnFirstAvailableBodyPart(
        ItemInstance item,
        IReadOnlyList<BodyPartType> slotPriority,
        EquipService equipService,
        IReadOnlyDictionary<BodyPartType, BodyPartWearCapability> wearCapabilities,
        string materialCategory,
        out string? failureMessage)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(slotPriority);
        ArgumentNullException.ThrowIfNull(equipService);
        ArgumentNullException.ThrowIfNull(wearCapabilities);

        if (!item.Parts.TryGetValue(item.RootPartId, out var rootPart))
        {
            failureMessage = "Item has no root part.";
            return false;
        }

        foreach (var slot in slotPriority)
        {
            foreach (var bodyPart in _bodyParts)
            {
                if (bodyPart.PartType != slot || bodyPart.IsSevered || bodyPart.ParentBodyPartId is not null)
                    continue;

                var result = equipService.Equip(
                    bodyPart,
                    item.ItemId,
                    rootPart.ComponentId,
                    materialCategory,
                    wearCapabilities);

                if (result.Success)
                {
                    failureMessage = null;
                    return true;
                }
            }
        }

        var slotNames = string.Join(", ", slotPriority.Select(s => s.ToString()));
        failureMessage = $"No availible: {slotNames} to wear item on.";
        return false;
    }

    /// <summary>
    /// Releases the given item from every hand body part that references it.
    /// Returns <see langword="true"/> if at least one hand was cleared.
    /// </summary>
    public bool TryReleaseItem(EntityId itemId)
    {
        var released = false;
        foreach (var part in _bodyParts)
        {
            if (part.PartType == BodyPartType.Hand && part.HeldItemId == itemId)
            {
                part.HeldItemId = null;
                released = true;
            }
        }
        return released;
    }

    // ── Picked-up severed body parts (runtime; persistence deferred) ──
    private readonly List<HeldBodyPart> _heldBodyParts = new();

    /// <summary>Severed body parts carried by this creature (not in normal item inventory).</summary>
    public IReadOnlyList<HeldBodyPart> HeldBodyParts => _heldBodyParts;

    public void AddHeldBodyPart(HeldBodyPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        _heldBodyParts.Add(part);
    }

    public bool RemoveHeldBodyPartAt(int index)
    {
        if (index < 0 || index >= _heldBodyParts.Count)
            return false;
        _heldBodyParts.RemoveAt(index);
        return true;
    }

    public void ClearHeldBodyParts() => _heldBodyParts.Clear();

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
    /// Each <see cref="MaterialSummary"/> aggregates total mass, total volume, weighted purity/yield and MQ.
    /// </summary>
    public IReadOnlyList<MaterialSummary> GetMaterialSummaries()
    {
        var groups = new Dictionary<string, (DefinitionId Id, double Mass, double TotalVolume, double WeightSum, double PuritySum, double YieldSum)>();

        foreach (var chunk in _resourceChunks.Values)
        {
            if (!chunk.IsActive || (chunk.Mass <= 0.0 && chunk.Volume <= 0.0))
                continue;

            var key = chunk.MaterialId.Value;
            // Use Volume as weight fallback when no density resolver is set (Mass would be 0)
            var weight = chunk.Mass > 0.0 ? chunk.Mass : chunk.Volume;
            var vol = chunk.Volume;
            if (groups.TryGetValue(key, out var g))
                groups[key] = (g.Id, g.Mass + chunk.Mass, g.TotalVolume + vol, g.WeightSum + weight, g.PuritySum + chunk.Purity * weight, g.YieldSum + chunk.Yield * weight);
            else
                groups[key] = (chunk.MaterialId, chunk.Mass, vol, weight, chunk.Purity * weight, chunk.Yield * weight);
        }

        var result = new List<MaterialSummary>(groups.Count);
        foreach (var g in groups.Values)
        {
            var avgPurity = g.WeightSum > 0.0 ? g.PuritySum / g.WeightSum : 0.0;
            var avgYield = g.WeightSum > 0.0 ? g.YieldSum / g.WeightSum : 1.0;
            result.Add(new MaterialSummary(g.Id, g.Mass, g.TotalVolume, avgPurity, avgYield, (int)System.Math.Round(avgPurity * 100.0)));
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
        private DefinitionId _bodyMaterialId = new DefinitionId("mat_flesh");
        public DefinitionId BodyMaterialId
        {
            get => _bodyMaterialId;
            set
            {
                _bodyMaterialId = value;
                _resolvedSurfaceHardness = null;
            }
        }

    private double? _resolvedSurfaceHardness;
    public double SurfaceHardness => _resolvedSurfaceHardness ?? Strength;

    /// <summary>
    /// Resolves and caches the body material's structural strength for use as
    /// <see cref="SurfaceHardness"/>.
    /// </summary>
    public void ResolveSurfaceHardness(Items.Definitions.IDefinitionStore defs)
    {
        _resolvedSurfaceHardness = null;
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
            var strikeIntensity = Math.Sqrt(Math.Max(effectiveDamage, 0.0))
                * Math.Max(BloodStrengthMultiplier, 0.1)
                * Math.Max(WeaponImpactFallbacks.UnarmedMassKg, 0.25);
            var packet = new DamagePacket
            {
                AttackerId = Id,
                RawDamage = effectiveDamage,
                StrikeIntensity = strikeIntensity,
                WeaponSurfaceHardness = 0.0,
                WeaponType = WeaponType.Slashing,
                WeaponMass = WeaponImpactFallbacks.UnarmedMassKg,
                WeaponContactVolume = WeaponImpactFallbacks.UnarmedContactVolumeM3
            };

            var report = s_pipelineService.ResolveDamage(this, packet, PipelineStepConfig.CombatDefault, s_combatRng);

            // Track severing-classified hits for limb-projectile effects (IsSevered is committed later
            // by SeveranceService when the full combat path runs ProcessOutcome).
            if (report.HitBodyPart is not null &&
                report.WoundSeverityResult == WoundSeverity.Severed)
            {
                _recentlySeveredParts ??= new List<SeveredLimbInfo>(1);
                _recentlySeveredParts.Add(new SeveredLimbInfo(
                    report.HitBodyPart.PartType, report.HitBodyPart.Mass, effectiveDamage));
            }

            // Lethal pipeline / blood loss: one shared death commit (may no-op if CriticalInjuryStep already committed)
            if (report.IsLethal || Blood.IsLethalLoss)
            {
                var cause = Blood.IsLethalLoss ? "Blood loss" : "Lethal trauma";
                TryCommitDeath(cause, clearActiveDeathTimers: true);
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
            TryCommitDeath("Trauma", clearActiveDeathTimers: true);
        }

        return dealt;
    }
}
