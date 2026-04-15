using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;
using RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Unified per-limb creature renderer that replaces <see cref="CharacterBodyRenderer"/>.
/// Draws every <see cref="BodyPartComponent"/> individually using a layout calculator
/// and a draw strategy (texture or debug mode). Supports chained sine-wave walk animation,
/// dynamic Z-ordering based on facing direction, and organ/equipment overlays.
/// </summary>
public sealed class CreatureLimbRenderer
{
    // ── Animation constants (same values as old CharacterBodyRenderer) ──
    private const float WalkCycleSpeed = 10f;
    private const float ArmSwingAmplitude = MathHelper.Pi / 12f;   // 15 deg
    private const float FootStrideAmplitude = MathHelper.Pi / 18f; // 10 deg
    private const float BodyTwistAmplitude = MathHelper.Pi / 60f;  // 3 deg
    private const float TailSwayAmplitude = MathHelper.Pi / 22.5f; // 8 deg
    private const float WingFlapAmplitude = MathHelper.Pi / 9f;    // 20 deg
    private const float ArmStrideTranslation = 0.05f;
    private const float FootStrideTranslation = 0.08f;

    // ── Dampening factors for chained parts ──
    private const float LowerLimbDampen = 0.5f;
    private const float ExtremityDampen = 0.3f;

    private readonly CreatureBodyLayout _layout = new();
    private readonly DebugLimbDrawStrategy _debugStrategy;
    private readonly TextureLimbDrawStrategy _textureStrategy;

    private List<LimbLayoutEntry>? _cachedLayout;
    private float _walkCycleT;

    /// <summary>
    /// Gets or sets the walk cycle phase (0 to 2pi).
    /// Exposed for per-monster independent walk cycle tracking.
    /// </summary>
    public float WalkCyclePhase { get => _walkCycleT; set => _walkCycleT = value; }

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

    /// <summary>
    /// Pre-loads species textures for texture-mode rendering.
    /// </summary>
    public void LoadSpeciesTextures(string speciesId, Func<string, Texture2D?> loadTexture)
    {
        _textureStrategy.LoadSpeciesTextures(speciesId, loadTexture);
    }

    /// <summary>
    /// Advances the walk cycle animation.
    /// </summary>
    public void Update(float deltaTime, bool isMoving)
    {
        if (isMoving)
        {
            _walkCycleT += WalkCycleSpeed * deltaTime;
            if (_walkCycleT > MathHelper.TwoPi)
                _walkCycleT -= MathHelper.TwoPi;
        }
        else
        {
            if (_walkCycleT != 0f)
            {
                _walkCycleT += WalkCycleSpeed * deltaTime;
                if (_walkCycleT > MathHelper.TwoPi)
                    _walkCycleT = 0f;
            }
        }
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
    /// Draws the full creature at the given screen position.
    /// </summary>
    /// <param name="sb">Active SpriteBatch (Begin already called).</param>
    /// <param name="screenCentre">Screen-space centre of the creature.</param>
    /// <param name="bodyPixelWidth">Total body pixel width (torso width in pixels). Controls scale.</param>
    /// <param name="facingAngle">Facing angle in radians. 0 = up, clockwise.</param>
    /// <param name="parts">The creature's current body parts.</param>
    /// <param name="speciesId">Species identifier for texture lookup.</param>
    /// <param name="hiddenTypes">Set of body part types to skip drawing entirely (debug panel). Null = draw all.</param>
    public void Draw(
        SpriteBatch sb,
        Vector2 screenCentre,
        float bodyPixelWidth,
        float facingAngle,
        IReadOnlyList<BodyPartComponent> parts,
        string speciesId,
        HashSet<BodyPartType>? hiddenTypes = null)
    {
        if (parts == null || parts.Count == 0)
            return;

        // Compute or use cached layout.
        // In debug mode, always recompute to pick up JSON changes
        if (RenderModeState.IsDebugMode || _cachedLayout == null)
        {
            _cachedLayout = _layout.ComputeLayout(parts);
        }
        if (_cachedLayout.Count == 0)
            return;

        // Select active strategy.
        ILimbDrawStrategy strategy = RenderModeState.IsDebugMode ? _debugStrategy : _textureStrategy;
        _textureStrategy.SetSpecies(speciesId);

        float sinT = MathF.Sin(_walkCycleT);

        // Sort by Z-order: prioritize logical draw order, then use depth for similar parts.
        var facingDir = new Vector2(MathF.Sin(facingAngle), -MathF.Cos(facingAngle));
        var sortedEntries = _cachedLayout
            .OrderBy(e => e.DrawOrder)
            .ThenByDescending(e => Vector2.Dot(e.RestOffset, facingDir))
            .ToList();

        foreach (var entry in sortedEntries)
        {
            // Skip parts that are hidden via the debug panel.
            if (hiddenTypes != null && hiddenTypes.Contains(entry.Part.PartType))
            {
                System.Diagnostics.Debug.WriteLine($"[LimbRenderer] Skipping {entry.Part.PartType} (hidden)");
                continue;
            }

            float transparency = 1f;

            // Compute animation offset and rotation for this part.
            var (animOffset, animRotation) = ComputeAnimation(entry, sinT);

            // Final screen position.
            var localOffset = entry.RestOffset + animOffset;
            var rotatedOffset = RotateVector(localOffset * bodyPixelWidth, facingAngle);
            var screenPos = screenCentre + rotatedOffset;

            float pixelWidth = entry.NormSize.X * bodyPixelWidth;
            float pixelHeight = entry.NormSize.Y * bodyPixelWidth;
            float totalRotation = facingAngle + animRotation;

            if (entry.IsOrgan)
            {
                strategy.DrawOrgan(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency);
            }
            else
            {
                strategy.DrawLimb(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency);

                // Equipment overlays (debug mode only for now).
                if (RenderModeState.IsDebugMode && entry.Part.WornItems.Count > 0)
                {
                    foreach (var worn in entry.Part.WornItems)
                    {
                        strategy.DrawEquipment(sb, entry, screenPos, pixelWidth * 0.9f, pixelHeight * 0.9f, totalRotation, worn);
                    }
                }
            }
        }
    }

    // ── Animation computation ────────────────────────────────────────

    private (Vector2 offset, float rotation) ComputeAnimation(LimbLayoutEntry entry, float sinT)
    {
        if (_walkCycleT == 0f)
            return (Vector2.Zero, 0f);

        // Side alternation: left uses sinT, right uses -sinT.
        float sideSign = entry.IsLeftSide ? 1f : -1f;

        // Multi-limb phase stagger.
        float phaseOffset = entry.SideIndex / 2 * MathHelper.Pi / 6f;
        float effectiveSinT = MathF.Sin(_walkCycleT + phaseOffset) * sideSign;

        return entry.Part.PartType switch
        {
            BodyPartType.Torso => (Vector2.Zero, effectiveSinT * BodyTwistAmplitude * 0.5f),
            BodyPartType.Head => (Vector2.Zero, effectiveSinT * BodyTwistAmplitude * 0.3f),

            BodyPartType.UpperArm => (
                new Vector2(0f, effectiveSinT * ArmStrideTranslation),
                effectiveSinT * ArmSwingAmplitude),

            BodyPartType.LowerArm => (
                new Vector2(0f, effectiveSinT * ArmStrideTranslation * LowerLimbDampen),
                effectiveSinT * ArmSwingAmplitude * LowerLimbDampen),

            BodyPartType.Hand => (
                new Vector2(0f, effectiveSinT * ArmStrideTranslation * ExtremityDampen),
                effectiveSinT * ArmSwingAmplitude * ExtremityDampen),

            BodyPartType.Finger => (
                new Vector2(0f, effectiveSinT * ArmStrideTranslation * ExtremityDampen),
                effectiveSinT * ArmSwingAmplitude * ExtremityDampen),

            BodyPartType.UpperLeg => (
                new Vector2(0f, effectiveSinT * FootStrideTranslation),
                effectiveSinT * FootStrideAmplitude),

            BodyPartType.LowerLeg => (
                new Vector2(0f, effectiveSinT * FootStrideTranslation * LowerLimbDampen),
                effectiveSinT * FootStrideAmplitude * LowerLimbDampen),

            BodyPartType.Foot => (
                new Vector2(0f, effectiveSinT * FootStrideTranslation * ExtremityDampen),
                effectiveSinT * FootStrideAmplitude * ExtremityDampen),

            BodyPartType.Toe => (
                new Vector2(0f, effectiveSinT * FootStrideTranslation * ExtremityDampen),
                effectiveSinT * FootStrideAmplitude * ExtremityDampen),

            BodyPartType.Tail => (Vector2.Zero, -effectiveSinT * TailSwayAmplitude),

            BodyPartType.Wing => (Vector2.Zero,
                MathF.Sin(_walkCycleT * 2f + phaseOffset) * sideSign * WingFlapAmplitude),

            // Head sub-parts inherit head motion.
            BodyPartType.Eye or BodyPartType.Ear or BodyPartType.Nose
                or BodyPartType.Antenna or BodyPartType.Mandible =>
                (Vector2.Zero, effectiveSinT * BodyTwistAmplitude * 0.3f),

            // Organs don't animate.
            _ => (Vector2.Zero, 0f),
        };
    }

    private static Vector2 RotateVector(Vector2 v, float angle)
    {
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}
