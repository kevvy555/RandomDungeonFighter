using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;
using RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Unified per-limb creature renderer. Draws every <see cref="BodyPartComponent"/>
/// individually using a layout calculator, a draw strategy (texture or debug mode),
/// and the articulated joint animation system.
///
/// Animation is driven by <see cref="CreatureAnimationController"/> (layer-based clip
/// playback) and <see cref="JointPoseApplier"/> (hierarchical pivot accumulation).
/// Walk, idle, combat swings, and additive leg kicks are generated procedurally by clip factories
/// and blended through the animation resolver.
/// </summary>
public sealed class CreatureLimbRenderer
{
    public readonly record struct WeaponHandPoseSnapshot(
        float AnimationRotationOffset,
        float LengthForeshorteningScale,
        float HoldTiltRadians,
        float WidthForeshorteningScale,
        float CompositeRotationOffset);

    private readonly CreatureBodyLayout _layout = new();
    private readonly DebugLimbDrawStrategy _debugStrategy;
    private readonly TextureLimbDrawStrategy _textureStrategy;
    private readonly CreatureAnimationController _animController = new();
    private readonly JointPoseApplier _poseApplier = new();

    private List<LimbLayoutEntry>? _cachedLayout;
    private readonly Dictionary<(BodyPartType PartType, int SideIndex, BodyPartAnchorPoint AnchorPoint), Vector2> _lastScreenAnchors = new();
    private bool _initialized;

    /// <summary>
    /// When set, rotation/pitch offsets from the limb inspector are merged into the pose each draw (player only).
    /// </summary>
    public LimbInspectorRuntimeState? LimbInspectorState { get; set; }

    /// <summary>
    /// Optional joint constraints used to clamp animation rotations to
    /// anatomically realistic ranges. Sourced from species data or
    /// <see cref="JointConstraint.HumanoidDefaults"/>.
    /// Applied when the creature is in <see cref="BodyOrientation.Standing"/> orientation.
    /// </summary>
    public IReadOnlyDictionary<BodyPartType, JointConstraint>? JointConstraints { get; set; }

    /// <summary>
    /// Joint constraints applied when the creature's orientation is
    /// <see cref="BodyOrientation.Prone"/> (lying face-down).
    /// Falls back to <see cref="JointConstraints"/> when null.
    /// </summary>
    public IReadOnlyDictionary<BodyPartType, JointConstraint>? ProneJointConstraints { get; set; }

    /// <summary>
    /// Joint constraints applied when the creature's orientation is
    /// <see cref="BodyOrientation.Supine"/> (lying face-up).
    /// Falls back to <see cref="JointConstraints"/> when null.
    /// </summary>
    public IReadOnlyDictionary<BodyPartType, JointConstraint>? SupineJointConstraints { get; set; }

    /// <summary>
    /// Optional ground-contact provider used by the leg foreshortening strategy
    /// to determine whether bilateral leg pitch should shift the whole body.
    /// When null, both legs are assumed fully grounded.
    /// </summary>
    public IGroundContactProvider? GroundContactProvider { get; set; }

    /// <summary>
    /// The whole-body offset (normalised body units) computed during the most
    /// recent draw call. <see cref="Vector2.Zero"/> when no shift was active.
    /// Game logic reads this to mirror the visual body-shift in hitboxes.
    /// </summary>
    public Vector2 LastBodyOffset { get; private set; }

    /// <summary>
    /// Foreshortening scale used for the most recently drawn main-hand weapon.
    /// Equals <c>cos(HandAnimPitch)</c>: 1.0 when flat, less than 1 when pitched forward.
    /// Core reads this each frame to keep weapon-wall collision OBB size in sync with visuals.
    /// </summary>
    public float LastWeaponForeshorteningScale { get; private set; } = 1f;

    /// <summary>
    /// Width projection scale used for the most recently drawn main-hand weapon.
    /// Equals <c>cos(WeaponHoldTilt)</c>: 1.0 when the weapon is flat in-hand, less than 1 when rolled to point down.
    /// </summary>
    public float LastWeaponWidthForeshorteningScale { get; private set; } = 1f;

    /// <summary>
    /// Animation rotation offset (radians) applied to the main-hand weapon in the most recent draw.
    /// This is the hand's animated yaw-in-plane offset and is added to facing for rendering.
    /// Core reads this to rotate weapon-world collision OBBs with the same arm animation.
    /// </summary>
    public float LastWeaponAnimationRotationOffset { get; private set; }

    /// <summary>
    /// Per-frame stride speed multiplier from the walk animation cycle.
    /// </summary>
    public float StrideSpeedMultiplier => _animController.StrideSpeedMultiplier;

    /// <summary>
    /// Per-frame body scale multiplier simulating vertical walk bob.
    /// </summary>
    public float WalkBobScale => _animController.WalkBobScale;

    /// <summary>Hand side indexes used for main-hand weapon rendering and grip queries.</summary>
    public IReadOnlyList<int> ParticipatingHandSideIndexes => _animController.ParticipatingHandSideIndexes;

    /// <summary>
    /// Dominant hand side index selected from current grip participation.
    /// </summary>
    public int DominantWeaponHandSideIndex { get; private set; }

    /// <summary>
    /// Last per-hand weapon pose snapshot captured during draw, keyed by hand side index.
    /// </summary>
    public IReadOnlyDictionary<int, WeaponHandPoseSnapshot> LastWeaponHandPoseBySide => _lastWeaponHandPoseBySide;

    /// <summary>
    /// Attempts to get the last weapon pose snapshot for a given hand side index.
    /// </summary>
    public bool TryGetLastWeaponHandPoseSnapshot(int sideIndex, out WeaponHandPoseSnapshot snapshot)
        => _lastWeaponHandPoseBySide.TryGetValue(sideIndex, out snapshot);

    // ── Held-item rendering state ────────────────────────────────────────
    private Texture2D? _heldItemTexture;
    private float _heldItemScale = 1f;
    private Vector2? _heldItemGripOriginPx;
    private readonly Dictionary<int, WeaponHandPoseSnapshot> _lastWeaponHandPoseBySide = new();

    /// <summary>
    /// Raised whenever an animation event fires (e.g., "impact", "footstep").
    /// Subscribe to synchronize gameplay effects with animation timing.
    /// </summary>
    public event Action<AnimationEvent>? OnAnimationEvent
    {
        add => _animController.OnAnimationEvent += value;
        remove => _animController.OnAnimationEvent -= value;
    }

    /// <summary>
    /// Clears the cached layout, forcing it to be recomputed on the next draw.
    /// Useful when body part definitions have changed.
    /// </summary>
    public void ClearLayoutCache()
    {
        _cachedLayout = null;
    }

    public CreatureLimbRenderer(Texture2D pixel)
    {
        _debugStrategy = new DebugLimbDrawStrategy(pixel);
        _textureStrategy = new TextureLimbDrawStrategy(_debugStrategy);
    }

    /// <summary>Sets the font used for debug dimension labels on body parts.</summary>
    public void SetDebugFont(SpriteFont? font) => _debugStrategy.SetFont(font);

    /// <summary>
    /// Sets the ellipse-clip shader for rounded top-face clipping.
    /// </summary>
    public void SetEllipseClipEffect(Effect effect) => _textureStrategy.SetEllipseClipEffect(effect);

    /// <summary>
    /// Pre-loads species textures for texture-mode rendering.
    /// </summary>
    public void LoadSpeciesTextures(string speciesId, Func<string, Texture2D?> loadTexture)
    {
        _textureStrategy.LoadSpeciesTextures(speciesId, loadTexture);
    }

    /// <summary>
    /// Initializes the animation controller with the creature's body parts.
    /// Call once when the creature is first created, and again when body parts change.
    /// </summary>
    /// <param name="parts">The creature's current body parts.</param>
    /// <param name="grip">Optional grip assessment for weapon holding.</param>
    public void InitializeAnimation(IReadOnlyList<BodyPartComponent> parts, GripAssessment? grip = null)
    {
        _animController.Initialize(parts, grip);
        _initialized = true;
    }

    /// <summary>
    /// Updates the grip assessment (e.g., when a weapon is equipped or unequipped).
    /// </summary>
    public void UpdateGrip(GripAssessment? grip)
    {
        _animController.UpdateGrip(grip);
    }

    /// <summary>
    /// Sets the held-item (weapon) texture and scale for rendering at the hand position.
    /// <paramref name="scale"/> is relative to torso width (same as <see cref="DrawWithPose"/> weapon scale), not raw texture pixels.
    /// <paramref name="gripOriginPixels"/> when set is the primary grip in source texture pixels (Core <c>WeaponAssemblyLayout</c>).
    /// Pass null texture to clear the held item.
    /// </summary>
    public void SetHeldItemTexture(Texture2D? texture, float scale = 1f, Vector2? gripOriginPixels = null)
    {
        _heldItemTexture = texture;
        _heldItemScale = scale;
        _heldItemGripOriginPx = texture is null ? null : gripOriginPixels;
    }

    /// <summary>
    /// Triggers a weapon swing animation via the articulated animation system.
    /// The swing style is determined by the current grip context.
    /// </summary>
    public void PlaySwing(AttackId attackId = AttackId.Forward, float? miningWallImpactNormalizedCap = null)
    {
        _animController.PlaySwing(attackId, miningWallImpactNormalizedCap);
    }

    /// <summary>Starts an underground mining strike (per-frame wall contact handles interrupt).</summary>
    public void PlayMiningSwingStrike(AttackId attackId) => _animController.PlayMiningSwingStrike(attackId);

    public bool IsActionSwingActive => _animController.IsActionSwingActive;

    public bool TryGetActionSwingNormalizedTime(out float normalizedTime01) =>
        _animController.TryGetActionSwingNormalizedTime(out normalizedTime01);

    public AnimationPose GetCurrentPose() => _animController.GetCurrentPose();

    public void InterruptMiningSwingForWallHit(AttackId miningAttackId) =>
        _animController.InterruptMiningSwingForWallHit(miningAttackId);

    /// <summary>
    /// Ends mining wall-impact clamp and removes the swing layer if still playing (typically after mining swing timer ends).
    /// </summary>
    public void ClearMiningSwingWallClamp()
    {
        _animController.ClearMiningSwingWallClampAndStop();
    }

    /// <summary>
    /// Stops any active swing animation.
    /// </summary>
    public void StopSwing()
    {
        _animController.StopSwing();
    }

    /// <summary>
    /// Plays the head survey animation (look left and right).
    /// </summary>
    public void PlayDungeonHeadNod()
    {
        _animController.PlayDungeonHeadNod();
    }

    /// <summary>
    /// Triggers an additive right-leg kick (number row 4). Blends onto walk or idle.
    /// </summary>
    public void PlayRightLegKick() => _animController.PlayRightLegKick();

    /// <summary>
    /// Triggers an additive left-leg kick (number row 3).
    /// </summary>
    public void PlayLeftLegKick() => _animController.PlayLeftLegKick();

    /// <summary>
    /// Advances the animation system.
    /// </summary>
    /// <param name="deltaTime">Frame delta in seconds.</param>
    /// <param name="isMoving">Whether the creature is currently moving.</param>
    /// <param name="movementSpeed">Current movement speed in tiles/sec (0 when stationary).
    /// Scales walk animation playback relative to <see cref="CreatureAnimationController.ReferenceSpeedTilesPerSecond"/>.</param>
    public void Update(float deltaTime, bool isMoving, float movementSpeed = 0f)
    {
        _animController.SetMovementSpeed(movementSpeed);
        _animController.SetMoving(isMoving);
        _animController.Update(deltaTime);
    }

    /// <summary>
    /// Forces layout recomputation on the next draw call.
    /// Call when body parts change (severance, regeneration).
    /// </summary>
    public void InvalidateLayout()
    {
        _cachedLayout = null;
    }

    /// <summary>
    /// Draws the full creature at the given screen position, using the internal animation controller.
    /// </summary>
    /// <param name="sb">Active SpriteBatch (Begin already called).</param>
    /// <param name="screenCentre">Screen-space centre of the creature.</param>
    /// <param name="bodyPixelWidth">Total body pixel width (torso width in pixels). Controls scale.</param>
    /// <param name="facingAngle">Facing angle in radians. 0 = up, clockwise.</param>
    /// <param name="parts">The creature's current body parts.</param>
    /// <param name="speciesId">Species identifier for texture lookup.</param>
    /// <param name="isDebugMode">When true, use debug (coloured shape) rendering instead of textures.</param>
    /// <param name="hiddenTypes">Set of body part types to skip drawing entirely (debug panel). Null = draw all.</param>
    public void Draw(
        SpriteBatch sb,
        Vector2 screenCentre,
        float bodyPixelWidth,
        float facingAngle,
        IReadOnlyList<BodyPartComponent> parts,
        string speciesId,
        bool isDebugMode = true,
        HashSet<BodyPartType>? hiddenTypes = null,
        IReadOnlyDictionary<int, float>? weaponHoldTiltsBySideIndex = null,
        IReadOnlyDictionary<int, float>? weaponHandGripRotationsBySideIndex = null,
        IReadOnlyDictionary<int, float>? weaponHandGripPitchesBySideIndex = null)
    {
        if (parts == null || parts.Count == 0)
            return;

        // Auto-initialize on first draw if not explicitly initialized.
        if (!_initialized)
        {
            _animController.Initialize(parts);
            _initialized = true;
        }

        var pose = _animController.GetCurrentPose();
        LimbInspectorState?.ApplyToPose(pose);
        DrawWithPose(sb, screenCentre, bodyPixelWidth, facingAngle, parts, speciesId, pose, isDebugMode, hiddenTypes,
            weaponTexture: null, weaponScale: 1f, heldItemHandSideIndexes: null, weaponGripOriginPixels: null,
            weaponHoldTiltsBySideIndex: weaponHoldTiltsBySideIndex,
            weaponHandGripRotationsBySideIndex: weaponHandGripRotationsBySideIndex,
            weaponHandGripPitchesBySideIndex: weaponHandGripPitchesBySideIndex);
    }

    /// <summary>
    /// Draws the full creature using an externally-supplied animation pose.
    /// Used when multiple creatures share one renderer but each has independent animation state
    /// (e.g., per-monster animation controllers in <see cref="MonsterRenderer"/>).
    /// </summary>
    /// <param name="sb">Active SpriteBatch (Begin already called).</param>
    /// <param name="screenCentre">Screen-space centre of the creature.</param>
    /// <param name="bodyPixelWidth">Total body pixel width (torso width in pixels). Controls scale.</param>
    /// <param name="facingAngle">Facing angle in radians. 0 = up, clockwise.</param>
    /// <param name="parts">The creature's current body parts.</param>
    /// <param name="speciesId">Species identifier for texture lookup.</param>
    /// <param name="externalPose">Pre-computed animation pose from an external controller.</param>
    /// <param name="isDebugMode">When true, use debug (coloured shape) rendering instead of textures.</param>
    /// <param name="hiddenTypes">Set of body part types to skip drawing entirely (debug panel). Null = draw all.</param>
    /// <param name="weaponTexture">Optional held-item texture to render at hand positions.</param>
    /// <param name="weaponScale">Relative to torso width (see <c>ILimbDrawStrategy.DrawHeldItem</c>), not texture pixels.</param>
    /// <param name="heldItemHandSideIndexes">
    /// When set, the held item is drawn only on <see cref="BodyPartType.Hand"/> parts whose
    /// <see cref="BodyPartComponent.SideIndex"/> is in this list. When <see langword="null"/>,
    /// uses this renderer's <see cref="CreatureAnimationController.ParticipatingHandSideIndexes"/>.
    /// Callers that use a shared <see cref="CreatureLimbRenderer"/> with an external pose (e.g. monsters)
    /// should pass the same hand indexes as their grip assessment. When that list is empty but a
    /// weapon texture is present, the first drawable hand in layout order is used so a single item
    /// is not duplicated on every hand.
    /// </param>
    /// <param name="weaponGripOriginPixels">Draw pivot in texture pixels; when null, uses value from <see cref="SetHeldItemTexture"/> if the effective texture matches the stored held texture.</param>
    /// <param name="orientation">Whole-body orientation used to select the correct joint constraints and foreshortening behaviour.</param>
    public void DrawWithPose(
        SpriteBatch sb,
        Vector2 screenCentre,
        float bodyPixelWidth,
        float facingAngle,
        IReadOnlyList<BodyPartComponent> parts,
        string speciesId,
        AnimationPose externalPose,
        bool isDebugMode = true,
        HashSet<BodyPartType>? hiddenTypes = null,
        Texture2D? weaponTexture = null,
        float weaponScale = 1f,
        IReadOnlyList<int>? heldItemHandSideIndexes = null,
        Vector2? weaponGripOriginPixels = null,
        BodyOrientation orientation = BodyOrientation.Standing,
        IReadOnlyDictionary<int, float>? weaponHoldTiltsBySideIndex = null,
        IReadOnlyDictionary<int, float>? weaponHandGripRotationsBySideIndex = null,
        IReadOnlyDictionary<int, float>? weaponHandGripPitchesBySideIndex = null)
    {
        if (parts == null || parts.Count == 0)
            return;

        // Compute or use cached layout.
        // In debug mode, always recompute to pick up JSON changes.
        if (isDebugMode || _cachedLayout == null)
        {
            _cachedLayout = _layout.ComputeLayout(parts);
        }
        if (_cachedLayout.Count == 0)
            return;

        _lastScreenAnchors.Clear();

        // Select active strategy.
        ILimbDrawStrategy strategy = isDebugMode ? _debugStrategy : _textureStrategy;
        _textureStrategy.SetSpecies(speciesId);

        // Select orientation-specific constraints, falling back to standing defaults.
        var activeConstraints = orientation switch
        {
            BodyOrientation.Prone  => ProneJointConstraints ?? JointConstraints,
            BodyOrientation.Supine => SupineJointConstraints ?? JointConstraints,
            _                      => JointConstraints
        };

        var resolvedHandGripRotations = BuildResolvedHandGripRotations(_cachedLayout, weaponHandGripRotationsBySideIndex);
        var resolvedHandGripPitches = BuildResolvedHandGripPitches(_cachedLayout, weaponHandGripPitchesBySideIndex);

        // Apply hierarchical pivot accumulation with optional joint constraint clamping.
        var poseResult = _poseApplier.Apply(
            externalPose,
            _cachedLayout,
            GroundContactProvider,
            activeConstraints,
            orientation,
            weaponHandGripRotationsBySideIndex: resolvedHandGripRotations,
            weaponHandGripPitchesBySideIndex: resolvedHandGripPitches);
        var appliedPoses = poseResult.Poses;
        LastBodyOffset = poseResult.BodyOffset;

        // Shift the screen anchor by the body offset (rotate + scale to screen space).
        var effectiveCentre = screenCentre;
        if (LastBodyOffset != Vector2.Zero)
            effectiveCentre += RotateVector(LastBodyOffset * bodyPixelWidth, facingAngle);

        // Determine the effective held-item texture (explicit parameter overrides instance state).
        var effectiveWeaponTex = weaponTexture ?? _heldItemTexture;
        var effectiveWeaponScale = weaponTexture != null ? weaponScale : _heldItemScale;
        var effectiveGripOrigin = weaponGripOriginPixels
            ?? (weaponTexture is null ? _heldItemGripOriginPx : null);

        // Sort by Z-order: prioritize logical draw order, then use depth for similar parts.
        var facingDir = new Vector2(MathF.Sin(facingAngle), -MathF.Cos(facingAngle));
        var sortedEntries = _cachedLayout
            .OrderBy(e => e.DrawOrder)
            .ThenByDescending(e => Vector2.Dot(e.RestOffset, facingDir))
            .ToList();

        IReadOnlyList<int>? weaponHandSides = heldItemHandSideIndexes;
        if (weaponHandSides is null && effectiveWeaponTex is not null)
            weaponHandSides = _animController.ParticipatingHandSideIndexes;

        if (effectiveWeaponTex is not null && weaponHandSides is { Count: 0 })
        {
            var firstHandEntry = sortedEntries.FirstOrDefault(e => !e.IsOrgan
                && e.Part.PartType == BodyPartType.Hand
                && (hiddenTypes is null || !hiddenTypes.Contains(e.Part.PartType)));
            weaponHandSides = firstHandEntry is null ? null : new[] { firstHandEntry.Part.SideIndex };
        }

        // Pre-pass: draw held weapon at each participating hand BEFORE any limbs so that
        // UpperArm, LowerArm, Hand, Shoulder, and Finger all render on top of the weapon.
        DominantWeaponHandSideIndex = _animController.DominantParticipatingHandSideIndex;
        _lastWeaponHandPoseBySide.Clear();
        LastWeaponForeshorteningScale = 1f;
        LastWeaponWidthForeshorteningScale = 1f;
        LastWeaponAnimationRotationOffset = 0f;
        var selectedAggregateWeaponPose = false;
        if (effectiveWeaponTex != null)
        {
            foreach (var entry in sortedEntries)
            {
                if (entry.IsOrgan || entry.Part.PartType != BodyPartType.Hand)
                    continue;
                if (hiddenTypes != null && hiddenTypes.Contains(entry.Part.PartType))
                    continue;
                if (weaponHandSides is { Count: > 0 } sides && !sides.Contains(entry.Part.SideIndex))
                    continue;

                var key = (entry.Part.PartType, entry.SideIndex);
                var animOffset = Vector2.Zero;
                float animRotation = 0f;
                float animPitch = 0f;
                if (appliedPoses.TryGetValue(key, out var applied))
                {
                    animOffset = applied.AnimOffset;
                    animRotation = applied.AnimRotation;
                    animPitch = applied.AnimPitch;
                }

                var localOffset = entry.RestOffset + animOffset;
                var rotatedOffset = RotateVector(localOffset * bodyPixelWidth, facingAngle);
                var screenPos = effectiveCentre + rotatedOffset;

                // When the arm chain is pitched forward (toward the wall), shift the weapon
                // sprite along the facing direction by the accumulated forward depth.
                // This is the sin component of the 3D arm pitch: the component that moves
                // the hand (and weapon) toward the wall, which is absent from the 2D screenPos.
                float armForwardDepth = 0f;
                if (applied.ArmChainForwardDepth != 0f)
                {
                    armForwardDepth = applied.ArmChainForwardDepth;
                    var weaponFacingDir = new Vector2(MathF.Sin(facingAngle), -MathF.Cos(facingAngle));
                    screenPos += weaponFacingDir * armForwardDepth * bodyPixelWidth;
                }

                var palmPitchRadians = weaponHandGripPitchesBySideIndex is not null
                    ? ResolveWeaponHandGripPitch(entry.Part.SideIndex, weaponHandGripPitchesBySideIndex)
                    : 0f;
                float clipPitchRadians = animPitch - palmPitchRadians;

                float pixelWidth = entry.NormSize.X * bodyPixelWidth;
                float pixelHeight = entry.NormSize.Y * bodyPixelWidth;
                if (clipPitchRadians != 0f)
                    pixelHeight *= Math.Max(MathF.Cos(MathF.Abs(clipPitchRadians)), 0.1f);

                // weaponHeightScale = cos(clip pitch): exclude rest palm pitch so idle grip does not collapse length.
                float weaponHeightScale = MathF.Max(MathF.Cos(MathF.Abs(clipPitchRadians)), 0f);
                var holdTiltRadians = ResolveWeaponHoldTilt(entry.Part.SideIndex, weaponHoldTiltsBySideIndex);
                var weaponWidthScale = MathF.Max(MathF.Cos(MathF.Abs(holdTiltRadians)), 0f);
                var totalWeaponAnimRotationOffset = animRotation;

                _lastWeaponHandPoseBySide[entry.Part.SideIndex] = new WeaponHandPoseSnapshot(
                    AnimationRotationOffset: animRotation,
                    LengthForeshorteningScale: weaponHeightScale,
                    HoldTiltRadians: holdTiltRadians,
                    WidthForeshorteningScale: weaponWidthScale,
                    CompositeRotationOffset: totalWeaponAnimRotationOffset);

                if (entry.Part.SideIndex == DominantWeaponHandSideIndex || !selectedAggregateWeaponPose)
                {
                    LastWeaponForeshorteningScale = weaponHeightScale;
                    LastWeaponWidthForeshorteningScale = weaponWidthScale;
                    LastWeaponAnimationRotationOffset = totalWeaponAnimRotationOffset;
                    selectedAggregateWeaponPose = true;
                }

                float totalRotation = facingAngle + totalWeaponAnimRotationOffset;
                strategy.DrawHeldItem(sb, entry, screenPos, pixelWidth, pixelHeight,
                    totalRotation, effectiveWeaponTex, effectiveWeaponScale, bodyPixelWidth, effectiveGripOrigin,
                    weaponWidthScale, weaponHeightScale);
            }
        }

        // Main pass: draw all limbs (they now always render above the weapon).
        foreach (var entry in sortedEntries)
        {
            // Skip parts that are hidden via the debug panel.
            if (hiddenTypes != null && hiddenTypes.Contains(entry.Part.PartType))
                continue;

            float transparency = 1f;

            // Look up the hierarchical animation result for this part.
            var key = (entry.Part.PartType, entry.SideIndex);
            var animOffset = Vector2.Zero;
            float animRotation = 0f;
            float animPitch = 0f;
            float animYaw = 0f;
            float animRoll = 0f;
            if (appliedPoses.TryGetValue(key, out var applied))
            {
                animOffset = applied.AnimOffset;
                animRotation = applied.AnimRotation;
                animPitch = applied.AnimPitch;
                animYaw = applied.AnimYaw;
                animRoll = applied.AnimRoll;
            }

            // Final screen position.
            var localOffset = entry.RestOffset + animOffset;
            var rotatedOffset = RotateVector(localOffset * bodyPixelWidth, facingAngle);
            var screenPos = effectiveCentre + rotatedOffset;

            // Apply 3px overlap toward the parent joint to blend limbs together.
            if (!LimbHierarchyRules.IsRootPart(entry.Part.PartType) && !entry.IsOrgan
                && entry.PivotOffset != Vector2.Zero)
            {
                const float JointOverlapPx = 3f;
                var pivotDir = Vector2.Normalize(entry.PivotOffset);
                screenPos += RotateVector(pivotDir * JointOverlapPx, facingAngle + animRotation);
            }

            float pixelWidth = entry.NormSize.X * bodyPixelWidth;
            float pixelHeight = entry.NormSize.Y * bodyPixelWidth;

            if (animPitch != 0f && entry.Part.PartType != BodyPartType.Head && entry.Part.PartType != BodyPartType.Torso)
            {
                float pitchScale = MathF.Cos(MathF.Abs(animPitch));
                pixelHeight *= Math.Max(pitchScale, 0.1f);
            }

            float totalRotation = facingAngle + animRotation;

            // When an arm-chain part foreshortens behind the body, rotate the texture 180°
            // so fingers/hand appear to point backwards rather than still facing forward.
            bool isBackFacing = appliedPoses.TryGetValue(key, out var ap) && ap.IsBackFacing;
            if (isBackFacing && !entry.IsOrgan)
                totalRotation += MathF.PI;

            if (!entry.IsOrgan)
                CacheAnchors(entry.Part.PartType, entry.SideIndex, screenPos, pixelHeight, totalRotation);

            if (entry.IsOrgan)
            {
                strategy.DrawOrgan(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency, animPitch, animYaw, animRoll);
            }
            else
            {
                strategy.DrawLimb(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency, animPitch, animYaw, animRoll);

                // Equipment overlays.
                if (entry.Part.WornItems.Count > 0)
                {
                    foreach (var worn in entry.Part.WornItems)
                    {
                        strategy.DrawEquipment(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, worn);
                    }
                }
            }
        }
    }

    public bool TryGetLastScreenAnchor(BodyPartType partType, int sideIndex, out Vector2 screenPos)
        => TryGetLastScreenAnchor(partType, sideIndex, BodyPartAnchorPoint.Center, out screenPos);

    public bool TryGetLastScreenAnchor(
        BodyPartType partType,
        int sideIndex,
        BodyPartAnchorPoint anchorPoint,
        out Vector2 screenPos)
        => _lastScreenAnchors.TryGetValue((partType, sideIndex, anchorPoint), out screenPos);

    public bool TryGetCurrentScreenAnchor(
        Vector2 screenCentre,
        float bodyPixelWidth,
        float facingAngle,
        IReadOnlyList<BodyPartComponent> parts,
        BodyPartType partType,
        int sideIndex,
        BodyPartAnchorPoint anchorPoint,
        out Vector2 screenPos,
        HashSet<BodyPartType>? hiddenTypes = null,
        AnimationPose? externalPose = null)
    {
        screenPos = default;
        if (parts is null || parts.Count == 0)
            return false;

        if (hiddenTypes is not null && hiddenTypes.Contains(partType))
            return false;

        if (_cachedLayout == null)
            _cachedLayout = _layout.ComputeLayout(parts);
        if (_cachedLayout.Count == 0)
            return false;

        var pose = externalPose ?? _animController.GetCurrentPose();
        if (externalPose is null)
            LimbInspectorState?.ApplyToPose(pose);

        var resolvedHandGripRotations = BuildResolvedHandGripRotations(_cachedLayout, source: null);
        var poseResult = _poseApplier.Apply(
            pose,
            _cachedLayout,
            GroundContactProvider,
            JointConstraints,
            weaponHandGripRotationsBySideIndex: resolvedHandGripRotations);
        var appliedPoses = poseResult.Poses;
        var effectiveCentre = screenCentre;
        if (poseResult.BodyOffset != Vector2.Zero)
            effectiveCentre += RotateVector(poseResult.BodyOffset * bodyPixelWidth, facingAngle);

        var facingDir = new Vector2(MathF.Sin(facingAngle), -MathF.Cos(facingAngle));
        var sortedEntries = _cachedLayout
            .OrderBy(e => e.DrawOrder)
            .ThenByDescending(e => Vector2.Dot(e.RestOffset, facingDir));

        foreach (var entry in sortedEntries)
        {
            if (entry.IsOrgan)
                continue;
            if (entry.Part.PartType != partType || entry.SideIndex != sideIndex)
                continue;

            var key = (entry.Part.PartType, entry.SideIndex);
            var animOffset = Vector2.Zero;
            float animRotation = 0f;
            float animPitch = 0f;
            if (appliedPoses.TryGetValue(key, out var applied))
            {
                animOffset = applied.AnimOffset;
                animRotation = applied.AnimRotation;
                animPitch = applied.AnimPitch;
            }

            var localOffset = entry.RestOffset + animOffset;
            var rotatedOffset = RotateVector(localOffset * bodyPixelWidth, facingAngle);
            var anchorCentre = effectiveCentre + rotatedOffset;

            if (!LimbHierarchyRules.IsRootPart(entry.Part.PartType) && entry.PivotOffset != Vector2.Zero)
            {
                const float JointOverlapPx = 3f;
                var pivotDir = Vector2.Normalize(entry.PivotOffset);
                anchorCentre += RotateVector(pivotDir * JointOverlapPx, facingAngle + animRotation);
            }

            var pixelHeight = entry.NormSize.Y * bodyPixelWidth;
            if (animPitch != 0f && entry.Part.PartType != BodyPartType.Head && entry.Part.PartType != BodyPartType.Torso)
            {
                var pitchScale = MathF.Cos(MathF.Abs(animPitch));
                pixelHeight *= Math.Max(pitchScale, 0.1f);
            }

            var totalRotation = facingAngle + animRotation;
            if (appliedPoses.TryGetValue(key, out var ap) && ap.IsBackFacing)
                totalRotation += MathF.PI;

            screenPos = ResolveAnchor(anchorPoint, anchorCentre, pixelHeight, totalRotation);
            return true;
        }

        return false;
    }

    private void CacheAnchors(BodyPartType partType, int sideIndex, Vector2 centre, float pixelHeight, float totalRotation)
    {
        _lastScreenAnchors[(partType, sideIndex, BodyPartAnchorPoint.Center)] = centre;
        _lastScreenAnchors[(partType, sideIndex, BodyPartAnchorPoint.ProximalEnd)] =
            ResolveAnchor(BodyPartAnchorPoint.ProximalEnd, centre, pixelHeight, totalRotation);
        _lastScreenAnchors[(partType, sideIndex, BodyPartAnchorPoint.DistalEnd)] =
            ResolveAnchor(BodyPartAnchorPoint.DistalEnd, centre, pixelHeight, totalRotation);
    }

    private static Vector2 ResolveAnchor(BodyPartAnchorPoint anchorPoint, Vector2 centre, float pixelHeight, float totalRotation)
    {
        return anchorPoint switch
        {
            BodyPartAnchorPoint.ProximalEnd => centre + RotateVector(new Vector2(0f, -pixelHeight * 0.5f), totalRotation),
            BodyPartAnchorPoint.DistalEnd => centre + RotateVector(new Vector2(0f, pixelHeight * 0.5f), totalRotation),
            _ => centre
        };
    }

    private static Vector2 RotateVector(Vector2 v, float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private static IReadOnlyDictionary<int, float>? BuildResolvedHandGripRotations(
        IReadOnlyList<LimbLayoutEntry> layout,
        IReadOnlyDictionary<int, float>? source)
    {
        if (source is null)
            return null;

        Dictionary<int, float>? resolved = null;
        foreach (var entry in layout)
        {
            if (entry.Part.PartType != BodyPartType.Hand)
                continue;

            resolved ??= new Dictionary<int, float>();
            resolved[entry.SideIndex] = ResolveWeaponHandGripRotation(entry.SideIndex, source);
        }

        return resolved;
    }

    private static float ResolveWeaponHandGripRotation(int sideIndex, IReadOnlyDictionary<int, float>? source)
    {
        if (source is not null && source.TryGetValue(sideIndex, out var rotation))
            return rotation;

        return WeaponGripDefaults.GetSideSignedGripYaw(sideIndex);
    }

    private static IReadOnlyDictionary<int, float>? BuildResolvedHandGripPitches(
        IReadOnlyList<LimbLayoutEntry> layout,
        IReadOnlyDictionary<int, float>? source)
    {
        if (source is null)
            return null;

        Dictionary<int, float>? resolved = null;
        foreach (var entry in layout)
        {
            if (entry.Part.PartType != BodyPartType.Hand)
                continue;

            resolved ??= new Dictionary<int, float>();
            resolved[entry.SideIndex] = ResolveWeaponHandGripPitch(entry.SideIndex, source);
        }

        return resolved;
    }

    private static float ResolveWeaponHandGripPitch(int sideIndex, IReadOnlyDictionary<int, float>? source)
    {
        if (source is not null && source.TryGetValue(sideIndex, out var pitch))
            return pitch;

        return WeaponGripDefaults.DefaultHandPalmPitchRadians;
    }

    private static float ResolveWeaponHoldTilt(int sideIndex, IReadOnlyDictionary<int, float>? source)
    {
        if (source is not null && source.TryGetValue(sideIndex, out var tilt))
            return tilt;

        return WeaponGripDefaults.DefaultGripTiltRadians;
    }

}
