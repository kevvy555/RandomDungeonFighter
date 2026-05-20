using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;
using Effect = Microsoft.Xna.Framework.Graphics.Effect;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

/// <summary>
/// Draws body parts using per-species textures loaded dynamically.
/// Falls back to <see cref="DebugLimbDrawStrategy"/> for any part whose texture is missing.
/// Texture convention: <c>Images/Creatures/{SpeciesId}/Limbs/{BodyPartType}</c>.
/// Right-side parts are drawn mirrored horizontally.
/// </summary>
internal sealed class TextureLimbDrawStrategy : ILimbDrawStrategy
{
    private readonly DebugLimbDrawStrategy _fallback;
    private readonly Dictionary<(string SpeciesId, BodyPartType), Texture2D?> _textureCache = new();
    private readonly Dictionary<(string SpeciesId, BodyPartType), Texture2D?> _backTextureCache = new();
    private readonly Dictionary<(string SpeciesId, BodyPartType), Texture2D?> _frontTextureCache = new();
    private readonly Dictionary<(string SpeciesId, BodyPartType), Texture2D?> _leftTextureCache = new();
    private readonly Dictionary<(string SpeciesId, BodyPartType), Texture2D?> _rightTextureCache = new();

    private static readonly BodyPartType[] BoxProjectedParts = [BodyPartType.Head, BodyPartType.Torso];

    private string _currentSpeciesId = string.Empty;
    private Effect? _ellipseClipEffect;

    /// <summary>
    /// How much the trailing-edge crop boundary curves inward at the sides (in UV units).
    /// 0 = straight line, higher = more pronounced round-head curvature.
    /// </summary>
    internal const float CurvedCropCurvature = 0.15f;

    public TextureLimbDrawStrategy(DebugLimbDrawStrategy fallback)
    {
        _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
    }

    /// <summary>
    /// Sets the ellipse-clip shader used to round the top-face trailing edge
    /// during box-projection draws. Call once after loading the effect from
    /// the content pipeline: <c>Content.Load&lt;Effect&gt;("Effects/EllipseClip")</c>.
    /// </summary>
    public void SetEllipseClipEffect(Effect effect) => _ellipseClipEffect = effect;

    /// <summary>
    /// Pre-loads all limb textures for a species. Call once per species when it first appears.
    /// </summary>
    /// <param name="speciesId">Species identifier (e.g. "Orc").</param>
    /// <param name="loadTexture">Content loader: path -> Texture2D or null if missing.</param>
    public void LoadSpeciesTextures(string speciesId, Func<string, Texture2D?> loadTexture)
    {
        if (string.IsNullOrEmpty(speciesId)) return;

        // External part types to attempt loading.
        var partTypes = new[]
        {
            BodyPartType.Head, BodyPartType.Torso,
            BodyPartType.Shoulder,
            BodyPartType.UpperArm, BodyPartType.LowerArm, BodyPartType.Hand, BodyPartType.Finger,
            BodyPartType.UpperLeg, BodyPartType.LowerLeg, BodyPartType.Foot, BodyPartType.Toe,
            BodyPartType.Ear, BodyPartType.Eye, BodyPartType.Nose,
            BodyPartType.Tail, BodyPartType.Wing, BodyPartType.Antenna, BodyPartType.Mandible,
        };

        foreach (var pt in partTypes)
        {
            var key = (speciesId, pt);
            if (!_textureCache.ContainsKey(key))
            {
                var path = $"Images/Creatures/{speciesId}/Limbs/{pt}";
                _textureCache[key] = loadTexture(path);
            }

            // Back variant for crossfade blending.
            if (!_backTextureCache.ContainsKey(key))
            {
                var backPath = $"Images/Creatures/{speciesId}/Limbs/{pt}_Back";
                _backTextureCache[key] = loadTexture(backPath);
            }

            // Box-projection face variants (front, left, right) for parts that use 3D box projection.
            if (Array.IndexOf(BoxProjectedParts, pt) >= 0)
            {
                if (!_frontTextureCache.ContainsKey(key))
                    _frontTextureCache[key] = loadTexture($"Images/Creatures/{speciesId}/Limbs/{pt}_Front");
                if (!_leftTextureCache.ContainsKey(key))
                    _leftTextureCache[key] = loadTexture($"Images/Creatures/{speciesId}/Limbs/{pt}_Left");
                if (!_rightTextureCache.ContainsKey(key))
                    _rightTextureCache[key] = loadTexture($"Images/Creatures/{speciesId}/Limbs/{pt}_Right");
            }
        }

        // Organ textures.
        var organTypes = new[]
        {
            BodyPartType.Brain, BodyPartType.Heart, BodyPartType.Lung,
            BodyPartType.Liver, BodyPartType.Kidney, BodyPartType.Stomach,
        };

        foreach (var ot in organTypes)
        {
            var key = (speciesId, ot);
            if (_textureCache.ContainsKey(key))
                continue;

            var path = $"Images/Creatures/{speciesId}/Organs/{ot}";
            _textureCache[key] = loadTexture(path);
        }
    }

    /// <summary>
    /// Sets the species context for subsequent draw calls.
    /// </summary>
    public void SetSpecies(string speciesId)
    {
        _currentSpeciesId = speciesId ?? string.Empty;
    }

    public void DrawLimb(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency,
        float animPitch = 0f, float animYaw = 0f, float animRoll = 0f)
    {
        var texture = ResolveTexture(entry.Part);
        if (texture == null)
        {
            _fallback.DrawLimb(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency);
            return;
        }

        if (Array.IndexOf(BoxProjectedParts, entry.Part.PartType) >= 0)
        {
            DrawBoxProjectedPart(sb, entry, texture, screenPos, pixelWidth, pixelHeight,
                totalRotation, transparency, animPitch, animRoll);
            return;
        }

        DrawCrossfadePart(sb, entry, texture, screenPos, pixelWidth, pixelHeight,
            totalRotation, transparency, animPitch, animYaw);
    }

    private void DrawCrossfadePart(SpriteBatch sb, LimbLayoutEntry entry, Texture2D texture,
        Vector2 screenPos, float pixelWidth, float pixelHeight,
        float totalRotation, float transparency, float animPitch, float animYaw)
    {
        var effects = entry.IsLeftSide ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        var destRect = new Rectangle(
            (int)screenPos.X, (int)screenPos.Y,
            (int)Math.Max(pixelWidth, 2f), (int)Math.Max(pixelHeight, 2f));

        float crossfade = ComputeCrossfadeAlpha(animPitch, animYaw);
        var backTexture = crossfade > 0f ? ResolveBackTexture(entry.Part) : null;

        float frontAlpha = backTexture != null ? 1f - crossfade : 1f;
        int frontA = (int)(255 * Math.Clamp(transparency * frontAlpha, 0f, 1f));
        var frontTint = Color.White with { A = (byte)frontA };
        var frontOrigin = new Vector2(texture.Width / 2f, texture.Height / 2f);
        sb.Draw(texture, destRect, null, frontTint, totalRotation, frontOrigin, effects, 0f);

        if (backTexture != null && crossfade > 0f)
        {
            int backA = (int)(255 * Math.Clamp(transparency * crossfade, 0f, 1f));
            var backTint = Color.White with { A = (byte)backA };
            var backOrigin = new Vector2(backTexture.Width / 2f, backTexture.Height / 2f);
            sb.Draw(backTexture, destRect, null, backTint, totalRotation, backOrigin, effects, 0f);
        }
    }

    private void DrawBoxProjectedPart(SpriteBatch sb, LimbLayoutEntry entry, Texture2D topTexture,
        Vector2 screenPos, float baseWidth, float baseHeight,
        float totalRotation, float transparency, float pitch, float roll)
    {
        var proj = BoxProjectionRenderer.Compute(pitch, roll, baseWidth, baseHeight);
        int alpha = (int)(255 * Math.Clamp(transparency, 0f, 1f));
        var tint = Color.White with { A = (byte)alpha };
        var effects = entry.IsLeftSide ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

        // Top face: when the curved-crop shader is available AND this is the
        // head, draw the full texture at full size and let the shader clip
        // trailing edges with a parabolic curve (round-head silhouette).
        // The torso uses straight-line source-rect crop — it is rectangular.
        if (_ellipseClipEffect != null && entry.Part.PartType == BodyPartType.Head)
        {
            // Compute crop amounts in UV space (top, bottom, left, right).
            bool flipH = effects.HasFlag(SpriteEffects.FlipHorizontally);
            float cropTop = 0f, cropBottom = 0f, cropLeft = 0f, cropRight = 0f;

            if (proj.TopCrop.HeightCropFraction > 0f)
            {
                if (proj.TopCrop.CropFromBottom) cropBottom = proj.TopCrop.HeightCropFraction;
                else cropTop = proj.TopCrop.HeightCropFraction;
            }

            if (proj.TopCrop.WidthCropFraction > 0f)
            {
                bool uvCropRight = flipH ? !proj.TopCrop.CropFromRight : proj.TopCrop.CropFromRight;
                if (uvCropRight) cropRight = proj.TopCrop.WidthCropFraction;
                else cropLeft = proj.TopCrop.WidthCropFraction;
            }

            var vp = sb.GraphicsDevice.Viewport;
            var projection = Matrix.CreateOrthographicOffCenter(0, vp.Width, vp.Height, 0, 0, 1);
            _ellipseClipEffect.Parameters["MatrixTransform"]?.SetValue(projection);
            _ellipseClipEffect.Parameters["CropAmounts"]?.SetValue(
                new Vector4(cropTop, cropBottom, cropLeft, cropRight));
            _ellipseClipEffect.Parameters["Curvature"]?.SetValue(CurvedCropCurvature);

            var topScreenPos = screenPos + RotateVector(proj.TopFace.LocalOffset, totalRotation);
            var topDest = new Rectangle(
                (int)topScreenPos.X, (int)topScreenPos.Y,
                (int)Math.Max(baseWidth, 2f), (int)Math.Max(baseHeight, 2f));
            var topOrigin = new Vector2(topTexture.Width / 2f, topTexture.Height / 2f);

            sb.End();
            sb.Begin(samplerState: SamplerState.PointClamp, effect: _ellipseClipEffect);
            sb.Draw(topTexture, topDest, null, tint, totalRotation, topOrigin, effects, 0f);
            sb.End();
            sb.Begin(samplerState: SamplerState.PointClamp);
        }
        else if (proj.TopFace.Width > 1f && proj.TopFace.Height > 1f)
        {
            var topScreenPos = screenPos + RotateVector(proj.TopFace.LocalOffset, totalRotation);
            var topDest = new Rectangle(
                (int)topScreenPos.X, (int)topScreenPos.Y,
                (int)Math.Max(proj.TopFace.Width, 2f), (int)Math.Max(proj.TopFace.Height, 2f));

            bool flipH = effects.HasFlag(SpriteEffects.FlipHorizontally);
            var topSourceRect = BoxProjectionRenderer.ComputeTopSourceRect(
                proj.TopCrop, topTexture.Width, topTexture.Height, flipH);

            var topOrigin = topSourceRect.HasValue
                ? new Vector2(topSourceRect.Value.Width / 2f, topSourceRect.Value.Height / 2f)
                : new Vector2(topTexture.Width / 2f, topTexture.Height / 2f);

            sb.Draw(topTexture, topDest, topSourceRect, tint, totalRotation, topOrigin, effects, 0f);
        }

        // Pitch face (front or back). The full texture is drawn compressed into
        // the thin destination strip, creating natural foreshortening. Flipped
        // vertically so the chin (the part that lifts first) is adjacent to the
        // top-of-head edge.
        if (proj.HasPitchFace && proj.PitchFace.Height > 1f)
        {
            var pitchTexture = proj.PitchRevealsFront
                ? ResolveFrontTexture(entry.Part)
                : ResolveBackTexture(entry.Part);

            if (pitchTexture != null)
            {
                var pitchScreenPos = screenPos + RotateVector(proj.PitchFace.LocalOffset, totalRotation);
                var pitchDest = new Rectangle(
                    (int)pitchScreenPos.X, (int)pitchScreenPos.Y,
                    (int)Math.Max(proj.PitchFace.Width, 2f), (int)Math.Max(proj.PitchFace.Height, 2f));

                var pitchOrigin = new Vector2(pitchTexture.Width / 2f, pitchTexture.Height / 2f);
                var pitchEffects = effects | SpriteEffects.FlipVertically;
                sb.Draw(pitchTexture, pitchDest, null, tint, totalRotation, pitchOrigin, pitchEffects, 0f);
            }
        }

        // Roll face (left or right side). Full texture compressed horizontally
        // into the thin destination strip for foreshortened appearance.
        if (proj.HasRollFace && proj.RollFace.Width > 1f)
        {
            var rollTexture = proj.RollRevealsLeft
                ? ResolveLeftTexture(entry.Part)
                : ResolveRightTexture(entry.Part);

            if (rollTexture != null)
            {
                var rollScreenPos = screenPos + RotateVector(proj.RollFace.LocalOffset, totalRotation);
                var rollDest = new Rectangle(
                    (int)rollScreenPos.X, (int)rollScreenPos.Y,
                    (int)Math.Max(proj.RollFace.Width, 2f), (int)Math.Max(proj.RollFace.Height, 2f));

                var rollOrigin = new Vector2(rollTexture.Width / 2f, rollTexture.Height / 2f);
                var rollEffects = effects | SpriteEffects.FlipHorizontally;
                sb.Draw(rollTexture, rollDest, null, tint, totalRotation, rollOrigin, rollEffects, 0f);
            }
        }
    }

    private static Vector2 RotateVector(Vector2 v, float angle)
    {
        if (v == Vector2.Zero) return Vector2.Zero;
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    public void DrawOrgan(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency,
        float animPitch = 0f, float animYaw = 0f, float animRoll = 0f)
    {
        var texture = ResolveTexture(entry.Part);
        if (texture == null)
        {
            _fallback.DrawOrgan(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency);
            return;
        }

        int alpha = (int)(255 * Math.Clamp(transparency, 0f, 1f));
        var tint = Color.White with { A = (byte)alpha };

        var destRect = new Rectangle(
            (int)screenPos.X, (int)screenPos.Y,
            (int)Math.Max(pixelWidth, 2f), (int)Math.Max(pixelHeight, 2f));

        var origin = new Vector2(texture.Width / 2f, texture.Height / 2f);

        sb.Draw(texture, destRect, null, tint, totalRotation, origin, SpriteEffects.None, 0f);
    }

    public void DrawEquipment(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, WornItemEntry item)
    {
        // TODO: load per-item equipment textures when available.
        // Until then, delegate to the debug strategy so worn items are always visible.
        _fallback.DrawEquipment(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, item);
    }

    public void DrawHeldItem(SpriteBatch sb, LimbLayoutEntry handEntry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation,
        Texture2D? weaponTexture, float weaponScale, float bodyPixelWidth,
        Vector2? weaponGripOriginPixels = null, float weaponWidthScale = 1f, float weaponHeightScale = 1f)
    {
        if (weaponTexture == null)
            return;

        // Match CharacterBodyRenderer: weapon fits within bodyPixelWidth * weaponScale
        // (master assembly bake RT; scale uniformly so the larger tex dimension hits the target).
        var targetMax = bodyPixelWidth * weaponScale;
        var texMax = (float)Math.Max(weaponTexture.Width, weaponTexture.Height);
        var uniform = targetMax / Math.Max(texMax, 1f);
        int drawW = (int)Math.Max(weaponTexture.Width * uniform * weaponWidthScale, 2f);
        int drawH = (int)Math.Max(weaponTexture.Height * uniform * weaponHeightScale, 2f);

        var origin = weaponGripOriginPixels
            ?? new Vector2(weaponTexture.Width / 2f, weaponTexture.Height * 0.8f);
        var destRect = new Rectangle((int)screenPos.X, (int)screenPos.Y, drawW, drawH);

        sb.Draw(weaponTexture, destRect, null, Color.White, totalRotation, origin, SpriteEffects.None, 0f);
    }

    private Texture2D? ResolveTexture(BodyPartComponent part)
    {
        // Priority 1: SpritePathTemplate from the body part itself.
        // (Would need a content loader reference to resolve - skip if not cached.)

        // Priority 2: Species convention path.
        if (!string.IsNullOrEmpty(_currentSpeciesId))
        {
            var key = (_currentSpeciesId, part.PartType);
            if (_textureCache.TryGetValue(key, out var cached))
                return cached;
        }

        return null;
    }

    private Texture2D? ResolveBackTexture(BodyPartComponent part)
    {
        if (!string.IsNullOrEmpty(_currentSpeciesId))
        {
            var key = (_currentSpeciesId, part.PartType);
            if (_backTextureCache.TryGetValue(key, out var cached))
                return cached;
        }

        return null;
    }

    private Texture2D? ResolveFrontTexture(BodyPartComponent part)
    {
        if (!string.IsNullOrEmpty(_currentSpeciesId))
        {
            var key = (_currentSpeciesId, part.PartType);
            if (_frontTextureCache.TryGetValue(key, out var cached))
                return cached;
        }

        return null;
    }

    private Texture2D? ResolveLeftTexture(BodyPartComponent part)
    {
        if (!string.IsNullOrEmpty(_currentSpeciesId))
        {
            var key = (_currentSpeciesId, part.PartType);
            if (_leftTextureCache.TryGetValue(key, out var cached))
                return cached;
        }

        return null;
    }

    private Texture2D? ResolveRightTexture(BodyPartComponent part)
    {
        if (!string.IsNullOrEmpty(_currentSpeciesId))
        {
            var key = (_currentSpeciesId, part.PartType);
            if (_rightTextureCache.TryGetValue(key, out var cached))
                return cached;
        }

        return null;
    }

    /// <summary>
    /// Computes the crossfade blend alpha from pitch and yaw angles.
    /// Returns 0 when the part is front-facing, ramps to 1 as the part
    /// rotates past the crossfade threshold.
    ///
    /// Crossfade range: starts at 60 degrees (1.047 rad), completes at 90 degrees (PI/2).
    /// Uses the maximum of |pitch| and |yaw| as the blend driver.
    /// </summary>
    private static float ComputeCrossfadeAlpha(float animPitch, float animYaw)
    {
        const float FadeStartRad = 1.047f;  // ~60 degrees
        const float FadeEndRad = MathF.PI / 2f; // 90 degrees
        const float FadeRange = FadeEndRad - FadeStartRad;

        float blendAngle = Math.Max(MathF.Abs(animPitch), MathF.Abs(animYaw));
        if (blendAngle <= FadeStartRad)
            return 0f;
        if (blendAngle >= FadeEndRad)
            return 1f;

        return (blendAngle - FadeStartRad) / FadeRange;
    }
}
