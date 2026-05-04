using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Renders the player character as a multi-part animated sprite (top-down view).
/// Each body part is a separate texture drawn at an offset from the player centre,
/// with sine-wave-driven walk animation (alternating arms/feet, slight body twist).
/// Always faces forward; the whole assembly rotates to match the facing direction.
/// The equipped weapon attaches to the left arm.
/// </summary>
/// <remarks>
/// <b>Deprecated</b>: Use <see cref="CreatureLimbRenderer"/> for all new creature rendering.
/// This class is retained as a legacy fallback during migration.
/// </remarks>
[Obsolete("Use CreatureLimbRenderer instead. Retained as legacy fallback.")]
public sealed class CharacterBodyRenderer
{
    // ── Textures ──
    private Texture2D? _headAndShoulders;
    private Texture2D? _frontLeftArm;
    private Texture2D? _frontRightArm;
    private Texture2D? _frontLeftFoot;
    private Texture2D? _frontRightFoot;
    private Texture2D? _rearLeftFoot;
    private Texture2D? _rearRightFoot;

    // ── Walk cycle ──
    private float _walkCycleT;
    private const float WalkCycleSpeed = 10f; // radians per second — controls stride frequency

    /// <summary>
    /// Gets or sets the current walk cycle phase (0 to 2π).
    /// Used by <see cref="MonsterRenderer"/> to apply per-monster walk animation
    /// rather than a shared species-level cycle.
    /// </summary>
    public float WalkCyclePhase { get => _walkCycleT; set => _walkCycleT = value; }

    // ── Animation amplitudes (radians) ──
    private const float ArmSwingAmplitude = MathHelper.Pi / 12f;  // ±15 degrees
    private const float FootStrideAmplitude = MathHelper.Pi / 18f; // ±10 degrees
    private const float BodyTwistAmplitude = MathHelper.Pi / 60f;  // ±3 degrees

    // ── Stride translation (fraction of body size) ──
    private const float FootStrideTranslation = 0.08f;
    private const float ArmStrideTranslation = 0.05f;

    // ── Part layout offsets (normalised to body width = 1.0) ──
    // These position each part's pivot relative to the character centre.
    // X: left/right, Y: up(forward)/down(back) in the character's local frame.
    // Estimated from sprite proportions:
    //   Body (HeadAndShoulders) 633×294 — centred at (0,0)
    //   Arms ~167 wide, shoulders at ±0.42 body half-widths, hanging slightly down
    //   Front feet at ±0.25, below body centre
    //   Rear feet at ±0.20, above body centre (behind in top-down)

    private static readonly Vector2 DefaultLeftArmOffset = new(-0.38f, -0.08f);
    private static readonly Vector2 DefaultRightArmOffset = new(0.38f, -0.08f);
    // Feet rest positions — gait animation moves them forward/back dynamically
    private static readonly Vector2 DefaultLeftFootRestOffset = new(-0.26f, 0.05f);
    private static readonly Vector2 DefaultRightFootRestOffset = new(0.26f, 0.05f);

    // ── Part sizes (normalised to body width = 1.0) ──
    // HeadAndShoulders fills the full body size (1.0 × aspect)
    // Arms: ~0.26 × 0.36  (167/633 × 229/633)
    // Front feet: ~0.19 × 0.20
    // Rear feet: ~0.18 × 0.17
    private const float DefaultBodyAspect = 294f / 633f; // height / width

    private static readonly Vector2 DefaultArmSize = new(167f / 633f, 229f / 633f);
    private static readonly Vector2 DefaultFrontFootSize = new(122f / 633f, 125f / 633f);
    private static readonly Vector2 DefaultRearFootSize = new(113f / 633f, 107f / 633f);

    // ── Data-driven layout overrides (set by SetBodyLayout) ──
    private Vector2 _leftArmOffset;
    private Vector2 _rightArmOffset;
    private Vector2 _leftFootRestOffset;
    private Vector2 _rightFootRestOffset;
    private float _bodyAspect;
    private Vector2 _armSize;
    private Vector2 _frontFootSize;
    private Vector2 _rearFootSize;

    // Weapon size relative to body width
    private const float WeaponSizeRatio = 1f;

    // Weapon attachment offset from arm centre (normalised), points forward from hand
    private static readonly Vector2 WeaponOffsetFromArm = new(0f, -0.30f);

    public bool IsLoaded { get; private set; }

    public CharacterBodyRenderer()
    {
        ResetLayoutToDefaults();
    }

    /// <summary>
    /// Resets all part layout values to the hardcoded sprite-based defaults.
    /// </summary>
    private void ResetLayoutToDefaults()
    {
        _leftArmOffset = DefaultLeftArmOffset;
        _rightArmOffset = DefaultRightArmOffset;
        _leftFootRestOffset = DefaultLeftFootRestOffset;
        _rightFootRestOffset = DefaultRightFootRestOffset;
        _bodyAspect = DefaultBodyAspect;
        _armSize = DefaultArmSize;
        _frontFootSize = DefaultFrontFootSize;
        _rearFootSize = DefaultRearFootSize;
    }

    /// <summary>
    /// Computes data-driven part layout from body-part dimensions. Normalises
    /// all sizes relative to the torso width so the renderer adapts to different
    /// species body proportions.
    /// When no body parts are provided (or none match), defaults are preserved.
    /// </summary>
    public void SetBodyLayout(IReadOnlyList<BodyPartComponent> bodyParts)
    {
        if (bodyParts is null || bodyParts.Count == 0)
        {
            ResetLayoutToDefaults();
            return;
        }

        // Collect dimensions by part type (average across duplicates like two arms)
        double torsoW = 0, torsoH = 0;
        double armW = 0, armH = 0; int armCount = 0;
        double footW = 0, footH = 0; int footCount = 0;
        double headW = 0, headH = 0;

        foreach (var part in bodyParts)
        {
            switch (part.PartType)
            {
                case BodyPartType.Torso:
                    torsoW = part.Width;
                    torsoH = part.Height;
                    break;
                case BodyPartType.Head:
                    headW = part.Width;
                    headH = part.Height;
                    break;
                case BodyPartType.UpperArm:
                    armW += part.Width;
                    armH += part.Height;
                    armCount++;
                    break;
                case BodyPartType.Foot:
                    footW += part.Width;
                    footH += part.Height;
                    footCount++;
                    break;
            }
        }

        // Need at least a torso to compute meaningful layout
        if (torsoW <= 0)
        {
            ResetLayoutToDefaults();
            return;
        }

        // Average duplicates
        if (armCount > 0) { armW /= armCount; armH /= armCount; }
        if (footCount > 0) { footW /= footCount; footH /= footCount; }

        // Head+shoulders aspect: combine head height + partial torso height, width = torso width
        var headTorsoW = torsoW;
        var headTorsoH = (headH > 0 ? headH : torsoH * 0.4) + torsoH * 0.3;
        _bodyAspect = (float)(headTorsoH / headTorsoW);

        // Arm size normalised to torso width
        if (armW > 0 && armH > 0)
            _armSize = new Vector2((float)(armW / torsoW), (float)(armH / torsoW));
        else
            _armSize = DefaultArmSize;

        // Foot size normalised to torso width
        if (footW > 0 && footH > 0)
        {
            _frontFootSize = new Vector2((float)(footW / torsoW), (float)(footH / torsoW));
            _rearFootSize = new Vector2(_frontFootSize.X * 0.93f, _frontFootSize.Y * 0.85f);
        }
        else
        {
            _frontFootSize = DefaultFrontFootSize;
            _rearFootSize = DefaultRearFootSize;
        }

        // Arm offsets: positioned at torso half-width + arm half-width
        var armXOff = (float)(0.5 + armW / (2.0 * torsoW));
        var armYOff = -0.08f;
        _leftArmOffset = new Vector2(-armXOff, armYOff);
        _rightArmOffset = new Vector2(armXOff, armYOff);

        // Foot offsets: slightly narrower than arms, below body centre
        var footXOff = (float)(0.5 * footW / torsoW + 0.18);
        _leftFootRestOffset = new Vector2(-footXOff, 0.05f);
        _rightFootRestOffset = new Vector2(footXOff, 0.05f);
    }

    // ── Wound state per visual group ────────────────────────────────────
    // Populated by SetWoundState() from body-part wound counts.
    // Each entry aggregates wound counts for a visual group (Head, UpperArm, Foot).
    private readonly Dictionary<BodyPartType, WoundDrawData> _woundData = new();
    private readonly HashSet<BodyPartType> _severedParts = new();
    private readonly WoundLineRenderer _woundLineRenderer = new();

    /// <summary>Per-visual-group wound counts and a deterministic seed for line placement.</summary>
    private struct WoundDrawData
    {
        public int ScratchCount;
        public int CutCount;
        public int DeepWoundCount;
        public int Seed;
    }

    /// <summary>
    /// Attempts to load all body part textures. Call once during content loading.
    /// Returns true if all parts loaded successfully.
    /// </summary>
    public bool TryLoad(Func<string, Texture2D?> loadTexture)
    {
        _headAndShoulders = loadTexture("Images/Characters/HeadAndShoulders");
        _frontLeftArm = loadTexture("Images/Characters/FrontLeftArm");
        _frontRightArm = loadTexture("Images/Characters/FrontRightArm");
        _frontLeftFoot = loadTexture("Images/Characters/FrontLeftFoot");
        _frontRightFoot = loadTexture("Images/Characters/FrontRightFoot");
        _rearLeftFoot = loadTexture("Images/Characters/RearLeftFoot");
        _rearRightFoot = loadTexture("Images/Characters/RearRightFoot");

        IsLoaded = _headAndShoulders is not null;
        return IsLoaded;
    }

    /// <summary>
    /// Attempts to load body part textures from data-driven sprite paths on the body parts.
    /// Falls back to the default content paths when a part's <see cref="BodyPartComponent.SpritePathTemplate"/> is null.
    /// </summary>
    /// <param name="bodyParts">Creature's body parts with optional <see cref="BodyPartComponent.SpritePathTemplate"/>.</param>
    /// <param name="loadTexture">Content loader function (path → Texture2D?).</param>
    /// <returns>True if at least the head/shoulders texture loaded.</returns>
    public bool TryLoad(IReadOnlyList<BodyPartComponent> bodyParts, Func<string, Texture2D?> loadTexture)
    {
        // Build a lookup: BodyPartType → SpritePathTemplate (first match wins for duplicates like two arms)
        string? headPath = null;
        string? armPath = null;
        string? footPath = null;

        foreach (var part in bodyParts)
        {
            if (part.SpritePathTemplate is null)
                continue;

            switch (part.PartType)
            {
                case BodyPartType.Head:
                case BodyPartType.Torso:
                    headPath ??= part.SpritePathTemplate;
                    break;
                case BodyPartType.UpperArm:
                case BodyPartType.LowerArm:
                case BodyPartType.Hand:
                    armPath ??= part.SpritePathTemplate;
                    break;
                case BodyPartType.UpperLeg:
                case BodyPartType.LowerLeg:
                case BodyPartType.Foot:
                    footPath ??= part.SpritePathTemplate;
                    break;
            }
        }

        // Load textures — use data-driven paths when available, fall back to defaults
        _headAndShoulders = loadTexture(headPath ?? "Images/Characters/HeadAndShoulders");
        _frontLeftArm = loadTexture(armPath != null ? $"{armPath}FrontLeftArm" : "Images/Characters/FrontLeftArm");
        _frontRightArm = loadTexture(armPath != null ? $"{armPath}FrontRightArm" : "Images/Characters/FrontRightArm");
        _frontLeftFoot = loadTexture(footPath != null ? $"{footPath}FrontLeftFoot" : "Images/Characters/FrontLeftFoot");
        _frontRightFoot = loadTexture(footPath != null ? $"{footPath}FrontRightFoot" : "Images/Characters/FrontRightFoot");
        _rearLeftFoot = loadTexture(footPath != null ? $"{footPath}RearLeftFoot" : "Images/Characters/RearLeftFoot");
        _rearRightFoot = loadTexture(footPath != null ? $"{footPath}RearRightFoot" : "Images/Characters/RearRightFoot");

        IsLoaded = _headAndShoulders is not null;
        return IsLoaded;
    }

    /// <summary>
    /// Updates wound state from the creature's current body-part wound counts.
    /// Call each frame (or when wounds change) so damaged parts render with wound lines
    /// and severed parts are hidden.
    /// </summary>
    /// <param name="bodyParts">Creature's body parts with current wound state.</param>
    public void SetWoundState(IReadOnlyList<BodyPartComponent> bodyParts)
    {
        _woundData.Clear();
        _severedParts.Clear();

        foreach (var part in bodyParts)
        {
            var visualGroup = ToVisualGroup(part.PartType);

            if (part.IsSevered)
            {
                _severedParts.Add(visualGroup);
                continue;
            }

            var totalScratches = part.ScratchCount;
            var totalCuts = part.CutCount + part.BluntCutCount;
            var totalDeep = part.DeepWoundCount + part.BluntDeepWoundCount;

            if (totalScratches <= 0 && totalCuts <= 0 && totalDeep <= 0)
                continue;

            if (_woundData.TryGetValue(visualGroup, out var existing))
            {
                existing.ScratchCount += totalScratches;
                existing.CutCount += totalCuts;
                existing.DeepWoundCount += totalDeep;
                _woundData[visualGroup] = existing;
            }
            else
            {
                _woundData[visualGroup] = new WoundDrawData
                {
                    ScratchCount = totalScratches,
                    CutCount = totalCuts,
                    DeepWoundCount = totalDeep,
                    Seed = part.ComponentId.GetHashCode()
                };
            }
        }
    }

    /// <summary>
    /// Maps detailed body part types to the visual groups used by the 7-slot renderer.
    /// Arms (upper, lower, hand, finger) all map to UpperArm.
    /// Legs (upper, lower, foot, toe) all map to Foot.
    /// Head, ears, eyes, nose all map to Head.
    /// </summary>
    private static BodyPartType ToVisualGroup(BodyPartType partType) => partType switch
    {
        BodyPartType.Head or BodyPartType.Ear or BodyPartType.Eye or BodyPartType.Nose => BodyPartType.Head,
        BodyPartType.UpperArm or BodyPartType.LowerArm or BodyPartType.Hand or BodyPartType.Finger => BodyPartType.UpperArm,
        BodyPartType.UpperLeg or BodyPartType.LowerLeg or BodyPartType.Foot or BodyPartType.Toe => BodyPartType.Foot,
        _ => partType
    };

    /// <summary>
    /// Advances the walk cycle animation. Call once per frame from Update().
    /// </summary>
    public void Update(float deltaTime, bool isMoving)
    {
        if (isMoving)
        {
            _walkCycleT += WalkCycleSpeed * deltaTime;
            // Keep in [0, 2π) to avoid float drift
            if (_walkCycleT > MathHelper.TwoPi)
                _walkCycleT -= MathHelper.TwoPi;
        }
        else
        {
            // Smoothly return to rest pose
            if (_walkCycleT != 0f)
            {
                _walkCycleT += WalkCycleSpeed * deltaTime;
                if (_walkCycleT > MathHelper.TwoPi)
                    _walkCycleT = 0f;
            }
        }
    }

    /// <summary>
    /// Draws the full character at the given screen position.
    /// </summary>
    /// <param name="sb">Active SpriteBatch (Begin already called).</param>
    /// <param name="centre">Screen-space centre of the character.</param>
    /// <param name="bodySize">Pixel size of the full body (width). Controls overall scale.</param>
    /// <param name="facingAngle">Facing angle in radians. 0 = up, increases clockwise.</param>
    /// <param name="weaponTex">Optional equipped weapon texture (cached RenderTarget2D).</param>
    /// <param name="weaponScale">Draw scale for the weapon relative to tile size.</param>
    /// <param name="swingRotation">Additional rotation for the weapon swing animation (radians).</param>
    /// <param name="fallbackPixel">1×1 pixel texture for fallback drawing.</param>
    /// <param name="jumpProgress">Jump arc progress 0..1 (0=ground, 0.5=apex, 1=landed). 0 when not jumping.</param>
    public void Draw(
        SpriteBatch sb,
        Vector2 centre,
        float bodySize,
        float facingAngle,
        Texture2D? weaponTex,
        float weaponScale,
        float swingRotation,
        Texture2D? fallbackPixel,
        float jumpProgress = 0f)
    {
        // Lazily initialise the wound line renderer with the pixel texture
        if (fallbackPixel is not null)
            _woundLineRenderer.Init(fallbackPixel);

        if (!IsLoaded)
        {
            // Fallback: draw an orange rectangle like the old code
            if (fallbackPixel is not null)
            {
                var rect = new Rectangle(
                    (int)(centre.X - bodySize * 0.5f),
                    (int)(centre.Y - bodySize * 0.5f),
                    (int)bodySize, (int)bodySize);
                sb.Draw(fallbackPixel, rect, Color.Orange);
            }
            return;
        }

        // Jump scale: sprite grows to 1.3× at apex (progress=0.5) then shrinks back
        if (jumpProgress > 0f && jumpProgress < 1f)
        {
            var jumpScale = 1f + 0.3f * MathF.Sin(MathF.PI * jumpProgress);
            bodySize *= jumpScale;
        }

        // facingAngle is already in radians (0 = up, clockwise)
        var facingRot = facingAngle;

        // Walk cycle values
        var sinT = MathF.Sin(_walkCycleT);
        var cosT = MathF.Cos(_walkCycleT);

        // Body twist
        var bodyTwist = sinT * BodyTwistAmplitude;

        // Arm swing: left and right alternate
        var leftArmSwing = sinT * ArmSwingAmplitude;
        var rightArmSwing = -sinT * ArmSwingAmplitude;

        // Arm stride translation (forward/back along Y in local space)
        var leftArmStride = sinT * ArmStrideTranslation;
        var rightArmStride = -sinT * ArmStrideTranslation;

        // Diagonal gait: sinT > 0 => FrontRight + RearLeft are the "step" pair
        // Each foot moves forward or back along Y by FootStrideTranslation.
        // Left foot strides forward when sinT > 0; right foot strides back (and vice-versa).
        var leftFootStride  =  sinT * FootStrideTranslation;  // +Y = forward
        var rightFootStride = -sinT * FootStrideTranslation;  // opposite

        // Rotation: foot tips slightly in the direction of travel
        var leftFootSwing  =  sinT * FootStrideAmplitude;
        var rightFootSwing = -sinT * FootStrideAmplitude;

        // Pick front/rear textures based on which foot is currently forward:
        //   left foot forward  (sinT > 0) => left uses FrontLeft tex,  right uses RearRight tex
        //   right foot forward (sinT < 0) => right uses FrontRight tex, left uses RearLeft tex
        var leftFootTex  = sinT >= 0f ? _frontLeftFoot  : _rearLeftFoot;
        var rightFootTex = sinT >= 0f ? _rearRightFoot  : _frontRightFoot;
        var leftFootSize  = sinT >= 0f ? _frontFootSize : _rearFootSize;
        var rightFootSize = sinT >= 0f ? _rearFootSize  : _frontFootSize;

        var feetSevered = _severedParts.Contains(BodyPartType.Foot);
        var armsSevered = _severedParts.Contains(BodyPartType.UpperArm);
        var headSevered = _severedParts.Contains(BodyPartType.Head);

        // Draw order (bottom to top):
        // 1. The foot that is behind (rear) drawn first
        // 2. The foot that is in front drawn on top
        // 3. Arms (+ weapon on left arm)
        // 4. Head and shoulders (always on top)
        // Severed parts are skipped entirely.

        // ── Feet ──
        if (!feetSevered)
        {
            var leftIsForward = sinT >= 0f;
            if (!leftIsForward)
            {
                DrawPartWithWounds(sb, leftFootTex, centre, bodySize, _leftFootRestOffset,
                    new Vector2(0f, leftFootStride), leftFootSwing, facingRot, leftFootSize, BodyPartType.Foot);
                DrawPartWithWounds(sb, rightFootTex, centre, bodySize, _rightFootRestOffset,
                    new Vector2(0f, rightFootStride), rightFootSwing, facingRot, rightFootSize, BodyPartType.Foot);
            }
            else
            {
                DrawPartWithWounds(sb, rightFootTex, centre, bodySize, _rightFootRestOffset,
                    new Vector2(0f, rightFootStride), rightFootSwing, facingRot, rightFootSize, BodyPartType.Foot);
                DrawPartWithWounds(sb, leftFootTex, centre, bodySize, _leftFootRestOffset,
                    new Vector2(0f, leftFootStride), leftFootSwing, facingRot, leftFootSize, BodyPartType.Foot);
            }
        }

        // ── Arms ──
        if (!armsSevered)
        {
            // Right arm (no weapon)
            DrawPartWithWounds(sb, _frontRightArm, centre, bodySize, _rightArmOffset,
                new Vector2(0f, rightArmStride), rightArmSwing,
                facingRot, _armSize, BodyPartType.UpperArm);

            // Left arm (weapon arm) — swings with the weapon during attack
            var leftArmTotalSwing = leftArmSwing + swingRotation;
            DrawPartWithWounds(sb, _frontLeftArm, centre, bodySize, _leftArmOffset,
                new Vector2(0f, leftArmStride), leftArmTotalSwing,
                facingRot, _armSize, BodyPartType.UpperArm);

            // Weapon attached to left arm
            if (weaponTex is not null)
            {
                DrawWeapon(sb, weaponTex, centre, bodySize, _leftArmOffset,
                    new Vector2(0f, leftArmStride), leftArmTotalSwing,
                    facingRot, weaponScale, swingRotation);
            }
        }

        // ── Head and shoulders (on top, with body twist) ──
        if (!headSevered)
        {
            DrawPartWithWounds(sb, _headAndShoulders, centre, bodySize, Vector2.Zero,
                Vector2.Zero, bodyTwist,
                facingRot, new Vector2(1f, _bodyAspect), BodyPartType.Head);
        }
    }

    /// <summary>
    /// Draws a body part and overlays wound lines if the visual group has wound data.
    /// </summary>
    private void DrawPartWithWounds(
        SpriteBatch sb,
        Texture2D? tex,
        Vector2 centre,
        float bodySize,
        Vector2 restOffset,
        Vector2 animOffset,
        float animRotation,
        float facingRot,
        Vector2 normSize,
        BodyPartType visualGroup)
    {
        DrawPart(sb, tex, centre, bodySize, restOffset, animOffset, animRotation, facingRot, normSize, Color.White);

        if (_woundData.TryGetValue(visualGroup, out var wounds))
        {
            // Compute part screen position and size (same math as DrawPart)
            var localOffset = (restOffset + animOffset) * bodySize;
            var rotatedOffset = RotateVector(localOffset, facingRot);
            var pos = centre + rotatedOffset;
            var pw = bodySize * normSize.X;
            var ph = bodySize * normSize.Y;
            var totalRot = facingRot + animRotation;

            _woundLineRenderer.DrawWoundLines(sb, pos, pw, ph, totalRot,
                wounds.ScratchCount, wounds.CutCount, wounds.DeepWoundCount, wounds.Seed);
        }
    }

    /// <summary>
    /// Draws a single body part at its animated position.
    /// </summary>
    private static void DrawPart(
        SpriteBatch sb,
        Texture2D? tex,
        Vector2 centre,
        float bodySize,
        Vector2 restOffset,
        Vector2 animOffset,
        float animRotation,
        float facingRot,
        Vector2 normSize,
        Color tint)
    {
        if (tex is null)
            return;

        // Compute local offset (rest + animation stride)
        var localOffset = (restOffset + animOffset) * bodySize;

        // Rotate the offset by facing direction
        var rotatedOffset = RotateVector(localOffset, facingRot);
        var pos = centre + rotatedOffset;

        // Part pixel size
        var pw = bodySize * normSize.X;
        var ph = bodySize * normSize.Y;

        // Total rotation = facing + part animation rotation
        var totalRot = facingRot + animRotation;

        var texOrigin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
        var dest = new Rectangle((int)pos.X, (int)pos.Y, (int)pw, (int)ph);
        sb.Draw(tex, dest, null, tint, totalRot, texOrigin, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Draws the equipped weapon attached to the specified arm position.
    /// The weapon pivots from its handle end (top of texture) so it swings
    /// from the arm's hand rather than spinning around its centre.
    /// </summary>
    private static void DrawWeapon(
        SpriteBatch sb,
        Texture2D weaponTex,
        Vector2 centre,
        float bodySize,
        Vector2 armRestOffset,
        Vector2 armAnimOffset,
        float armSwing,
        float facingRot,
        float weaponScale,
        float swingRotation)
    {
        // Arm position in world space
        var armLocal = (armRestOffset + armAnimOffset) * bodySize;
        var armRotated = RotateVector(armLocal, facingRot);

        // Hand offset from arm centre, rotated by the arm's full rotation (walk + swing)
        var handLocal = WeaponOffsetFromArm * bodySize;
        var armTotalRot = facingRot + armSwing;
        var handRotated = RotateVector(handLocal, armTotalRot);

        // Weapon handle position = arm + hand offset
        var weaponPos = centre + armRotated + handRotated;

        // Weapon draw size
        var weaponSize = bodySize * weaponScale * WeaponSizeRatio;

        // Weapon rotation: arm rotation is already incorporated via armSwing,
        // the additional swingRotation is the attack arc.
        var weaponRot = armTotalRot + swingRotation;

        // Pivot from the handle end (bottom-centre of the texture) so the weapon
        // swings from the grip rather than the blade/head.
        var texOrigin = new Vector2(weaponTex.Width * 0.5f, weaponTex.Height * 0.85f);
        var dest = new Rectangle((int)weaponPos.X, (int)weaponPos.Y, (int)weaponSize, (int)weaponSize);
        sb.Draw(weaponTex, dest, null, Color.White, weaponRot, texOrigin, SpriteEffects.None, 0f);
    }

    private static Vector2 RotateVector(Vector2 v, float radians)
    {
        var cos = MathF.Cos(radians);
        var sin = MathF.Sin(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }
}
