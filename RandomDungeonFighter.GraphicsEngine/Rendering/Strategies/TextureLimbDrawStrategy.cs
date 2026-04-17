using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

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

    private string _currentSpeciesId = string.Empty;

    public TextureLimbDrawStrategy(DebugLimbDrawStrategy fallback)
    {
        _fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
    }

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
            if (_textureCache.ContainsKey(key))
                continue;

            var path = $"Images/Creatures/{speciesId}/Limbs/{pt}";
            _textureCache[key] = loadTexture(path);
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
        float pixelWidth, float pixelHeight, float totalRotation, float transparency)
    {
        var texture = ResolveTexture(entry.Part);
        if (texture == null)
        {
            _fallback.DrawLimb(sb, entry, screenPos, pixelWidth, pixelHeight, totalRotation, transparency);
            return;
        }

        int alpha = (int)(255 * Math.Clamp(transparency, 0f, 1f));
        var tint = Color.White with { A = (byte)alpha };
        var effects = entry.IsLeftSide ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

        var destRect = new Rectangle(
            (int)screenPos.X, (int)screenPos.Y,
            (int)Math.Max(pixelWidth, 2f), (int)Math.Max(pixelHeight, 2f));

        var origin = new Vector2(texture.Width / 2f, texture.Height / 2f);

        sb.Draw(texture, destRect, null, tint, totalRotation, origin, effects, 0f);
    }

    public void DrawOrgan(SpriteBatch sb, LimbLayoutEntry entry, Vector2 screenPos,
        float pixelWidth, float pixelHeight, float totalRotation, float transparency)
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
        Texture2D? weaponTexture, float weaponScale)
    {
        if (weaponTexture == null)
            return;

        // Position the weapon extending forward from the hand.
        // Scale the texture relative to the hand size.
        int drawW = (int)Math.Max(weaponTexture.Width * weaponScale, 2f);
        int drawH = (int)Math.Max(weaponTexture.Height * weaponScale, 2f);

        var origin = new Vector2(weaponTexture.Width / 2f, weaponTexture.Height * 0.8f); // Pivot near handle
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
}
