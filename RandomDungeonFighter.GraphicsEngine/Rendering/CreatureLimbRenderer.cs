using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Animation;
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
/// Walk, idle, and combat swing animations are generated procedurally by clip factories
/// and blended through the animation resolver.
/// </summary>
public sealed class CreatureLimbRenderer
{
    private readonly CreatureBodyLayout _layout = new();
    private readonly DebugLimbDrawStrategy _debugStrategy;
    private readonly TextureLimbDrawStrategy _textureStrategy;
    private readonly CreatureAnimationController _animController = new();
    private readonly JointPoseApplier _poseApplier = new();

    private List<LimbLayoutEntry>? _cachedLayout;
    private bool _initialized;

    // ── Debug arm stepping state ─────────────────────────────────────────
    private float _debugArmRotation;
    private float _debugArmPitch;
    private const float DebugArmStep = 5f * (MathF.PI / 180f); // 5 degrees

    /// <summary>
    /// Optional joint constraints used to clamp animation rotations to
    /// anatomically realistic ranges. Sourced from species data or
    /// <see cref="JointConstraint.HumanoidDefaults"/>.
    /// </summary>
    public IReadOnlyDictionary<BodyPartType, JointConstraint>? JointConstraints { get; set; }

    // ── Held-item rendering state ────────────────────────────────────────
    private Texture2D? _heldItemTexture;
    private float _heldItemScale = 1f;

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
    /// Steps the debug arm rotation offset by one increment.
    /// </summary>
    public void StepDebugArmRotation(int direction) => _debugArmRotation += direction * DebugArmStep;

    /// <summary>
    /// Steps the debug arm pitch offset by one increment.
    /// </summary>
    public void StepDebugArmPitch(int direction) => _debugArmPitch += direction * DebugArmStep;

    /// <summary>
    /// Resets the debug arm pose offsets to zero.
    /// </summary>
    public void ResetDebugArmPose() { _debugArmRotation = 0f; _debugArmPitch = 0f; }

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
    /// Pass null to clear the held item.
    /// </summary>
    public void SetHeldItemTexture(Texture2D? texture, float scale = 1f)
    {
        _heldItemTexture = texture;
        _heldItemScale = scale;
    }

    /// <summary>
    /// Triggers a weapon swing animation via the articulated animation system.
    /// The swing style is determined by the current grip context.
    /// </summary>
    public void PlaySwing()
    {
        _animController.PlaySwing();
    }

    /// <summary>
    /// Stops any active swing animation.
    /// </summary>
    public void StopSwing()
    {
        _animController.StopSwing();
    }

    /// <summary>
    /// Advances the animation system.
    /// </summary>
    public void Update(float deltaTime, bool isMoving)
    {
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
        HashSet<BodyPartType>? hiddenTypes = null)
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
        ApplyDebugArmOffsets(pose);
        DrawWithPose(sb, screenCentre, bodyPixelWidth, facingAngle, parts, speciesId, pose, isDebugMode, hiddenTypes);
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
    /// <param name="weaponScale">Scale multiplier for the held-item texture.</param>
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
        float weaponScale = 1f)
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

        // Select active strategy.
        ILimbDrawStrategy strategy = isDebugMode ? _debugStrategy : _textureStrategy;
        _textureStrategy.SetSpecies(speciesId);

        // Apply hierarchical pivot accumulation with optional joint constraint clamping.
        var appliedPoses = _poseApplier.Apply(externalPose, _cachedLayout, JointConstraints);

        // Determine the effective held-item texture (explicit parameter overrides instance state).
        var effectiveWeaponTex = weaponTexture ?? _heldItemTexture;
        var effectiveWeaponScale = weaponTexture != null ? weaponScale : _heldItemScale;

        // Sort by Z-order: prioritize logical draw order, then use depth for similar parts.
        var facingDir = new Vector2(MathF.Sin(facingAngle), -MathF.Cos(facingAngle));
        var sortedEntries = _cachedLayout
            .OrderBy(e => e.DrawOrder)
            .ThenByDescending(e => Vector2.Dot(e.RestOffset, facingDir))
            .ToList();

        // Pre-pass: draw held weapon at each hand position BEFORE any limbs so that
        // UpperArm, LowerArm, Hand, Shoulder, and Finger all render on top of the weapon.
        if (effectiveWeaponTex != null)
        {
            foreach (var entry in sortedEntries)
            {
                if (entry.IsOrgan || entry.Part.PartType != BodyPartType.Hand)
                    continue;
                if (hiddenTypes != null && hiddenTypes.Contains(entry.Part.PartType))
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
                var screenPos = screenCentre + rotatedOffset;

                float pixelWidth = entry.NormSize.X * bodyPixelWidth;
                float pixelHeight = entry.NormSize.Y * bodyPixelWidth;
                if (animPitch != 0f)
                    pixelHeight *= Math.Max(MathF.Cos(MathF.Abs(animPitch)), 0.1f);

                float totalRotation = facingAngle + animRotation;
                strategy.DrawHeldItem(sb, entry, screenPos, pixelWidth, pixelHeight,
                    totalRotation, effectiveWeaponTex, effectiveWeaponScale);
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
            if (appliedPoses.TryGetValue(key, out var applied))
            {
                animOffset = applied.AnimOffset;
                animRotation = applied.AnimRotation;
                animPitch = applied.AnimPitch;
            }

            // Final screen position.
            var localOffset = entry.RestOffset + animOffset;
            var rotatedOffset = RotateVector(localOffset * bodyPixelWidth, facingAngle);
            var screenPos = screenCentre + rotatedOffset;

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

            if (animPitch != 0f)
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

            if (entry.IsOrgan)
            {
                strategy.DrawOrgan(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency);
            }
            else
            {
                strategy.DrawLimb(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency);

                // Equipment overlays.
                if (entry.Part.WornItems.Count > 0)
                {
                    foreach (var worn in entry.Part.WornItems)
                    {
                        strategy.DrawEquipment(sb, entry, screenPos, pixelWidth * 0.9f, pixelHeight * 0.9f, totalRotation, worn);
                    }
                }
            }
        }
    }

    private static Vector2 RotateVector(Vector2 v, float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private void ApplyDebugArmOffsets(AnimationPose pose)
    {
        if (_debugArmRotation == 0f && _debugArmPitch == 0f)
            return;

        // Snapshot keys to avoid modifying the dictionary during enumeration.
        var upperArmKeys = new List<(BodyPartType PartType, int SideIndex)>();
        foreach (var (key, _) in pose.AllPoses)
        {
            if (key.PartType == BodyPartType.UpperArm)
                upperArmKeys.Add(key);
        }

        foreach (var key in upperArmKeys)
        {
            if (pose.TryGetPartPose(key.PartType, key.SideIndex, out var partPose))
            {
                pose.SetPartPose(
                    key.PartType,
                    key.SideIndex,
                    partPose.RotationRadians + _debugArmRotation,
                    partPose.OffsetX,
                    partPose.OffsetY,
                    partPose.PitchRadians + _debugArmPitch);
            }
        }
    }
}
