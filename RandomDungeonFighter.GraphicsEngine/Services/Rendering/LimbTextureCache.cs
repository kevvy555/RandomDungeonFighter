using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Services.Rendering;

/// <summary>
/// Loads and caches species limb textures using the same paths as <see cref="Strategies.TextureLimbDrawStrategy"/>.
/// </summary>
internal sealed class LimbTextureCache
{
    private readonly Dictionary<(string SpeciesId, BodyPartType PartType), Texture2D?> _textures = new();
    private readonly HashSet<string> _loadedSpecies = new();

    public void EnsureSpeciesLoaded(string speciesId, Func<string, Texture2D?> loadTexture)
    {
        if (string.IsNullOrWhiteSpace(speciesId) || !_loadedSpecies.Add(speciesId))
            return;

        var basePath = $"Images/Creatures/{speciesId}/Limbs";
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
            if (!_textures.ContainsKey(key))
                _textures[key] = loadTexture($"{basePath}/{pt}");
        }
    }

    public Texture2D? TryGet(string speciesId, BodyPartType partType)
    {
        if (string.IsNullOrWhiteSpace(speciesId))
            return null;

        return _textures.TryGetValue((speciesId, partType), out var tex) ? tex : null;
    }
}
