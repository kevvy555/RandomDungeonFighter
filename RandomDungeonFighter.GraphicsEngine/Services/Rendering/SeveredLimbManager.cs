using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// A severed body part sliding across the floor from the sever point to a nearby landing tile.
/// </summary>
internal struct SeveredLimbProjectile
{
    public float ScreenX;
    public float ScreenY;
    public float Rotation;
    public float RotationSpeed;
    public float Size;
    public BodyPartType PartType;
    public double Mass;
    public float WorldOriginX;
    public float WorldOriginY;
    public float LandingWorldX;
    public float LandingWorldY;
    public float TravelElapsedSec;
    public float TravelDurationSec;
    public float TileSize;
    public bool HasLanded;
    public int DepthLevel;
    public int DungeonIndex;
    public string SpeciesId;
    public string PrimaryMaterialId;
    public double BloodVolumeLitres;
    public uint BloodColorPacked;
}

/// <summary>
/// Manages severed limb ground-slide projectiles and rendering.
/// </summary>
internal sealed class SeveredLimbManager
{
    private readonly List<SeveredLimbProjectile> _projectiles = new();
    private readonly Dictionary<(string speciesId, BodyPartType partType), Texture2D?> _limbTextures = new();
    private readonly HashSet<string> _loadedSpecies = new(StringComparer.OrdinalIgnoreCase);
    private Texture2D? _pixel;
    private Func<string, Texture2D?>? _loadTexture;

    private const float MaxDeltaTime = 0.05f;

    public Action<float, float, int, int, BodyPartType, double, string, string, double, uint>? OnLanded { get; set; }

    /// <summary>Snaps landing within a small tile radius (see <see cref="ResolveLandingNear"/>).</summary>
    public Func<float, float, int, int, (float WorldX, float WorldY)>? ResolveLandingNear { get; set; }

    /// <summary>Converts world tile coords to screen pixels; set each frame before <see cref="Update"/>.</summary>
    public Func<float, float, (float ScreenX, float ScreenY)>? WorldToScreen { get; set; }

    public IReadOnlyList<SeveredLimbProjectile> Projectiles => _projectiles;

    public Texture2D? GetTexture(BodyPartType partType, string speciesId = "")
    {
        if (!string.IsNullOrEmpty(speciesId)
            && _limbTextures.TryGetValue((speciesId, partType), out var specTex)
            && specTex is not null)
            return specTex;

        foreach (var kvp in _limbTextures)
        {
            if (kvp.Key.partType == partType && kvp.Value is not null)
                return kvp.Value;
        }

        return null;
    }

    public void Init(Texture2D? pixel) => _pixel = pixel;

    public void SetTextureLoader(Func<string, Texture2D?> loadTexture) => _loadTexture = loadTexture;

    public void EnsureSpeciesTextures(string speciesId)
    {
        if (_loadTexture is null || string.IsNullOrWhiteSpace(speciesId))
            return;

        LoadTextures(_loadTexture, speciesId);
    }

    public void LoadTextures(Func<string, Texture2D?> loadTexture, string speciesId = "Orc")
    {
        _loadTexture ??= loadTexture;
        if (!_loadedSpecies.Add(speciesId))
            return;

        var basePath = $"Images/Creatures/{speciesId}/Limbs";
        _limbTextures[(speciesId, BodyPartType.Head)] = loadTexture($"{basePath}/Head");
        _limbTextures[(speciesId, BodyPartType.Torso)] = loadTexture($"{basePath}/Torso");
        _limbTextures[(speciesId, BodyPartType.UpperArm)] = loadTexture($"{basePath}/UpperArm");
        _limbTextures[(speciesId, BodyPartType.LowerArm)] = loadTexture($"{basePath}/LowerArm");
        _limbTextures[(speciesId, BodyPartType.Hand)] = loadTexture($"{basePath}/Hand");
        _limbTextures[(speciesId, BodyPartType.Finger)] = loadTexture($"{basePath}/Finger");
        _limbTextures[(speciesId, BodyPartType.UpperLeg)] = loadTexture($"{basePath}/UpperLeg");
        _limbTextures[(speciesId, BodyPartType.LowerLeg)] = loadTexture($"{basePath}/LowerLeg");
        _limbTextures[(speciesId, BodyPartType.Foot)] = loadTexture($"{basePath}/Foot");
        _limbTextures[(speciesId, BodyPartType.Toe)] = loadTexture($"{basePath}/Toe");
        _limbTextures[(speciesId, BodyPartType.Ear)] = loadTexture($"{basePath}/Ear");
        _limbTextures[(speciesId, BodyPartType.Eye)] = loadTexture($"{basePath}/Eye");
        _limbTextures[(speciesId, BodyPartType.Nose)] = loadTexture($"{basePath}/Nose");
    }

    public void Spawn(float screenX, float screenY,
        BodyPartType partType, double mass, double damageDealt,
        float directionX, float directionY,
        float worldX, float worldY,
        int depthLevel, int dungeonIndex,
        float tileSize,
        string speciesId = "",
        string primaryMaterialId = "",
        double bloodVolumeLitres = 0.0,
        uint bloodColorPacked = 0xFF0000FF,
        float creatureSpriteScale = 1f)
    {
        if (!string.IsNullOrWhiteSpace(speciesId))
            EnsureSpeciesTextures(speciesId);

        var rng = new Random();
        var scatter = SeveredLimbLaunchPhysics.PickScatterTarget(
            damageDealt, rng.NextDouble(), rng.NextDouble());

        var rawLandingX = worldX + scatter.OffsetWorldX;
        var rawLandingY = worldY + scatter.OffsetWorldY;
        var landingX = rawLandingX;
        var landingY = rawLandingY;
        if (ResolveLandingNear is not null)
        {
            var snapped = ResolveLandingNear(rawLandingX, rawLandingY, depthLevel, dungeonIndex);
            landingX = snapped.WorldX;
            landingY = snapped.WorldY;
        }

        var size = SeveredLimbDisplaySize.ComputeDrawPixels(partType, tileSize, creatureSpriteScale);

        _projectiles.Add(new SeveredLimbProjectile
        {
            ScreenX = screenX,
            ScreenY = screenY,
            Rotation = 0f,
            RotationSpeed = SeveredLimbTravelPolicy.ComputeRotationSpeed(rng.NextDouble(), rng.NextDouble()),
            Size = size,
            PartType = partType,
            Mass = mass,
            WorldOriginX = worldX,
            WorldOriginY = worldY,
            LandingWorldX = landingX,
            LandingWorldY = landingY,
            TravelElapsedSec = 0f,
            TravelDurationSec = scatter.TravelDurationSec,
            TileSize = tileSize,
            HasLanded = false,
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            SpeciesId = speciesId,
            PrimaryMaterialId = primaryMaterialId,
            BloodVolumeLitres = bloodVolumeLitres,
            BloodColorPacked = bloodColorPacked
        });
    }

    public void Update(float deltaTime)
    {
        for (var i = _projectiles.Count - 1; i >= 0; i--)
        {
            var p = _projectiles[i];
            if (p.HasLanded)
                continue;

            var remaining = deltaTime;
            while (remaining > 0f && !p.HasLanded)
            {
                var dt = SeveredLimbTravelPolicy.ClampDeltaTimeStep(remaining);
                remaining -= dt;

                p.TravelElapsedSec += dt;
                p.Rotation += p.RotationSpeed * dt;

                var t = SeveredLimbTravelPolicy.ComputeTravelT(p.TravelElapsedSec, p.TravelDurationSec);
                var (worldX, worldY) = SeveredLimbTravelPolicy.InterpolateWorldPosition(
                    p.WorldOriginX, p.WorldOriginY, p.LandingWorldX, p.LandingWorldY, t);

                if (WorldToScreen is not null)
                {
                    var screen = WorldToScreen(worldX, worldY);
                    p.ScreenX = screen.ScreenX;
                    p.ScreenY = screen.ScreenY;
                }

                if (SeveredLimbTravelPolicy.HasReachedLanding(t))
                {
                    p.HasLanded = true;
                    OnLanded?.Invoke(p.LandingWorldX, p.LandingWorldY,
                        p.DepthLevel, p.DungeonIndex, p.PartType, p.Mass,
                        p.SpeciesId, p.PrimaryMaterialId, p.BloodVolumeLitres, p.BloodColorPacked);
                    _projectiles.RemoveAt(i);
                    break;
                }
            }

            if (!p.HasLanded)
                _projectiles[i] = p;
        }
    }

    public void Draw(SpriteBatch sb, bool isDebugMode = false)
    {
        foreach (var p in _projectiles)
        {
            if (_pixel is not null)
            {
                var shadowW = (int)(p.Size * 0.5f);
                var shadowH = (int)(p.Size * 0.15f);
                var shadowRect = new Rectangle(
                    (int)(p.ScreenX - shadowW * 0.5f),
                    (int)(p.ScreenY - shadowH * 0.5f + p.Size * 0.25f),
                    shadowW, shadowH);
                sb.Draw(_pixel, shadowRect, Color.Black * 0.35f);
            }

            if (isDebugMode && _pixel is not null)
            {
                var chunkSize = Math.Max(12, (int)p.Size);
                var chunkRect = new Rectangle(
                    (int)p.ScreenX - chunkSize / 2,
                    (int)p.ScreenY - chunkSize / 2,
                    chunkSize, chunkSize);
                sb.Draw(_pixel, chunkRect, SeveredLimbDrawPolicy.GetPartColor(p.PartType));
                continue;
            }

            var tex = GetTexture(p.PartType, p.SpeciesId);
            if (tex is not null)
            {
                var origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
                var scale = Math.Max(p.Size / tex.Width, p.Size / tex.Height);
                sb.Draw(tex, new Vector2(p.ScreenX, p.ScreenY), null, Color.White,
                    p.Rotation, origin, scale, SpriteEffects.None, 0f);
            }
            else if (_pixel is not null)
            {
                var chunkSize = Math.Max(12, (int)p.Size);
                var chunkRect = new Rectangle(
                    (int)p.ScreenX - chunkSize / 2,
                    (int)p.ScreenY - chunkSize / 2,
                    chunkSize, chunkSize);
                sb.Draw(_pixel, chunkRect, SeveredLimbDrawPolicy.GetPartColor(p.PartType));
            }
        }
    }

    [Obsolete("Use SeveredLimbDisplaySize.ComputeDrawPixels for floor and flight sizing.")]
    internal static float PartTypeToSize(BodyPartType partType) =>
        partType switch
        {
            BodyPartType.Torso => 64f,
            BodyPartType.Head => 48f,
            BodyPartType.UpperLeg or BodyPartType.LowerLeg => 44f,
            BodyPartType.UpperArm or BodyPartType.LowerArm => 36f,
            BodyPartType.Hand or BodyPartType.Foot => 28f,
            BodyPartType.Ear or BodyPartType.Nose => 20f,
            BodyPartType.Eye => 16f,
            BodyPartType.Finger or BodyPartType.Toe => 14f,
            _ => 32f
        };
}
