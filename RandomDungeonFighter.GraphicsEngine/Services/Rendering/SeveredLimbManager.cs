using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// A severed body part flying through the air in a 2D parabolic arc.
/// Spawned when a monster's limb is severed during combat.
/// </summary>
internal struct SeveredLimbProjectile
{
    /// <summary>Screen-space X position.</summary>
    public float ScreenX;

    /// <summary>Screen-space Y position (baseline — ground level).</summary>
    public float ScreenY;

    /// <summary>Simulated height above the ground in pixels (0 = on the floor).</summary>
    public float Height;

    /// <summary>Horizontal velocity in pixels/sec.</summary>
    public float VelocityX;

    /// <summary>Horizontal velocity in pixels/sec (screen Y axis).</summary>
    public float VelocityY;

    /// <summary>Vertical velocity in pixels/sec (simulated Z — positive = upward).</summary>
    public float VelocityZ;

    /// <summary>Current tumble rotation in radians.</summary>
    public float Rotation;

    /// <summary>Tumble rotation speed in radians/sec.</summary>
    public float RotationSpeed;

    /// <summary>Draw size in pixels (based on body part mass).</summary>
    public float Size;

    /// <summary>The body part type (for texture lookup).</summary>
    public BodyPartType PartType;

    /// <summary>Mass of the severed part in kg.</summary>
    public double Mass;

    /// <summary>World-space X of the monster when the limb was severed (for floor placement).</summary>
    public float WorldOriginX;

    /// <summary>World-space Y of the monster when the limb was severed.</summary>
    public float WorldOriginY;

    /// <summary>Screen-space X at spawn time (used to compute landing world offset).</summary>
    public float InitialScreenX;

    /// <summary>Screen-space Y at spawn time (used to compute landing world offset).</summary>
    public float InitialScreenY;

    /// <summary>Tile size in pixels at spawn time (for screen-to-world conversion).</summary>
    public float TileSize;

    /// <summary>True when the projectile has landed and should become a floor item.</summary>
    public bool HasLanded;

    /// <summary>Depth level index of the monster.</summary>
    public int DepthLevel;

    /// <summary>Dungeon index of the monster.</summary>
    public int DungeonIndex;

    /// <summary>Species identifier for per-species texture lookup.</summary>
    public string SpeciesId;

    /// <summary>Primary flesh material id for floor placement and pickup.</summary>
    public string PrimaryMaterialId;

    /// <summary>Blood volume contained in the severed limb (litres) for drain effects on landing.</summary>
    public double BloodVolumeLitres;

    /// <summary>Packed RGBA blood colour (0xRRGGBBAA) for drain visuals.</summary>
    public uint BloodColorPacked;
}

/// <summary>
/// Manages the lifecycle of severed limb projectiles: spawning, physics update, and rendering.
/// Uses a 2D parabolic arc with tumble rotation and a ground shadow.
/// </summary>
internal sealed class SeveredLimbManager
{
    private readonly List<SeveredLimbProjectile> _projectiles = new();
    private readonly Dictionary<(string speciesId, BodyPartType partType), Texture2D?> _limbTextures = new();
    private readonly HashSet<string> _loadedSpecies = new();
    private Texture2D? _pixel;

    /// <summary>Gravity acceleration in pixels/sec^2 for the simulated Z axis.</summary>
    private const float Gravity = 600f;

    /// <summary>Base launch speed multiplier — scales with damage.</summary>
    internal const float BaseLaunchSpeed = 300f;

    /// <summary>Base upward velocity in pixels/sec.</summary>
    internal const float BaseUpwardSpeed = 600f;

    /// <summary>Maximum physics time-step to prevent projectiles skipping their entire arc.</summary>
    private const float MaxDeltaTime = 0.05f;

    /// <summary>
    /// Callback invoked when a projectile lands, providing world position, part info, species/material, and blood data.
    /// </summary>
    public Action<float, float, int, int, BodyPartType, double, string, string, double, uint>? OnLanded { get; set; }

    /// <summary>Optional snap of landing world position to walkable floor tiles before <see cref="OnLanded"/>.</summary>
    public Func<float, float, int, int, (float WorldX, float WorldY)>? SnapLandingWorld { get; set; }

    /// <summary>Active projectiles that are still in flight.</summary>
    public IReadOnlyList<SeveredLimbProjectile> Projectiles => _projectiles;

    /// <summary>
    /// Gets the loaded texture for a given body part type and species, or null if not loaded.
    /// Used by the scene to assign textures to landed limb floor items.
    /// </summary>
    public Texture2D? GetTexture(BodyPartType partType, string speciesId = "")
    {
        if (!string.IsNullOrEmpty(speciesId) && _limbTextures.TryGetValue((speciesId, partType), out var specTex))
            return specTex;
        // Fallback: try any loaded species
        foreach (var kvp in _limbTextures)
        {
            if (kvp.Key.partType == partType && kvp.Value is not null)
                return kvp.Value;
        }
        return null;
    }

    /// <summary>
    /// Initialises the manager with a 1x1 white pixel for shadow rendering.
    /// </summary>
    public void Init(Texture2D? pixel)
    {
        _pixel = pixel;
    }

    /// <summary>
    /// Loads limb textures for a given species using the content loader.
    /// Maps each <see cref="BodyPartType"/> to its species-specific limb image path.
    /// Safe to call multiple times for different species; already-loaded species are skipped.
    /// </summary>
    public void LoadTextures(Func<string, Texture2D?> loadTexture, string speciesId = "Orc")
    {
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

    /// <summary>
    /// Spawns a severed limb projectile at the given screen position.
    /// </summary>
    /// <param name="screenX">Screen X of the monster.</param>
    /// <param name="screenY">Screen Y of the monster.</param>
    /// <param name="partType">The body part type that was severed.</param>
    /// <param name="mass">Mass of the part in kg (drives sprite size).</param>
    /// <param name="damageDealt">Damage that caused the severing (drives arc intensity).</param>
    /// <param name="directionX">Normalised X direction away from the player.</param>
    /// <param name="directionY">Normalised Y direction away from the player.</param>
    /// <param name="worldX">World X of the monster (for floor item placement).</param>
    /// <param name="worldY">World Y of the monster.</param>
    /// <param name="depthLevel">Dungeon depth level.</param>
    /// <param name="dungeonIndex">Dungeon index.</param>
    /// <param name="tileSize">Current tile size in pixels (for screen-to-world conversion at landing).</param>
    /// <param name="speciesId">Species identifier for per-species texture lookup.</param>
    /// <param name="bloodVolumeLitres">Blood volume in the severed limb (litres) for drain effects.</param>
    /// <param name="bloodColorPacked">Packed RGBA blood colour for drain visuals.</param>
    public void Spawn(float screenX, float screenY,
        BodyPartType partType, double mass, double damageDealt,
        float directionX, float directionY,
        float worldX, float worldY,
        int depthLevel, int dungeonIndex,
        float tileSize,
        string speciesId = "",
        string primaryMaterialId = "",
        double bloodVolumeLitres = 0.0,
        uint bloodColorPacked = 0xFF0000FF)
    {
        var rng = new Random();

        var scatter = (float)(rng.NextDouble() - 0.5) * 0.6f;
        var launchDirX = directionX + scatter;
        var launchDirY = directionY + scatter * 0.5f;
        var dirLen = MathF.Sqrt(launchDirX * launchDirX + launchDirY * launchDirY);
        if (dirLen > 0.01f)
        {
            launchDirX /= dirLen;
            launchDirY /= dirLen;
        }

        var launch = SeveredLimbLaunchPhysics.ComputeLaunchVelocities(
            damageDealt, launchDirX, launchDirY, rng.NextDouble());

        var size = SeveredLimbDisplaySize.ComputeDrawPixels(partType, tileSize);

        var proj = new SeveredLimbProjectile
        {
            ScreenX = screenX,
            ScreenY = screenY,
            Height = 0f,
            VelocityX = launch.VelocityX,
            VelocityY = launch.VelocityY,
            VelocityZ = launch.VelocityZ,
            Rotation = 0f,
            RotationSpeed = (3f + (float)rng.NextDouble() * 8f) * (rng.NextDouble() < 0.5 ? -1f : 1f),
            Size = size,
            PartType = partType,
            Mass = mass,
            WorldOriginX = worldX,
            WorldOriginY = worldY,
            InitialScreenX = screenX,
            InitialScreenY = screenY,
            TileSize = tileSize,
            HasLanded = false,
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            SpeciesId = speciesId,
            PrimaryMaterialId = primaryMaterialId,
            BloodVolumeLitres = bloodVolumeLitres,
            BloodColorPacked = bloodColorPacked
        };

        _projectiles.Add(proj);
    }

    /// <summary>
    /// Updates all active projectiles: applies gravity, moves position, checks for landing.
    /// </summary>
    public void Update(float deltaTime)
    {
        for (var i = _projectiles.Count - 1; i >= 0; i--)
        {
            var p = _projectiles[i];

            // Sub-step large frames so projectiles don't skip their entire arc
            var remaining = deltaTime;
            while (remaining > 0f)
            {
                var dt = Math.Min(remaining, MaxDeltaTime);
                remaining -= dt;

                // Update positions first (symplectic Euler — more stable for arcs)
                p.ScreenX += p.VelocityX * dt;
                p.ScreenY += p.VelocityY * dt;
                p.Height += p.VelocityZ * dt;

                // Then apply gravity to vertical velocity
                p.VelocityZ -= Gravity * dt;

                // Tumble
                p.Rotation += p.RotationSpeed * dt;

                // Apply air drag to horizontal movement
                p.VelocityX *= 1f - 1.5f * dt;
                p.VelocityY *= 1f - 1.5f * dt;

                // Landing check — break out of sub-step loop on landing
                if (p.Height <= 0f && p.VelocityZ < 0f)
                {
                    remaining = 0f; // exit sub-step loop
                }
            }

            if (p.Height <= 0f && p.VelocityZ < 0f)
            {
                p.Height = 0f;
                p.HasLanded = true;

                var (clampedScreenX, clampedScreenY) = SeveredLimbLaunchPhysics.ClampScreenDrift(
                    p.InitialScreenX, p.InitialScreenY, p.ScreenX, p.ScreenY, p.TileSize);

                var landingWorldX = p.TileSize > 0f
                    ? p.WorldOriginX + (clampedScreenX - p.InitialScreenX) / p.TileSize
                    : p.WorldOriginX;
                var landingWorldY = p.TileSize > 0f
                    ? p.WorldOriginY + (clampedScreenY - p.InitialScreenY) / p.TileSize
                    : p.WorldOriginY;

                if (SnapLandingWorld is not null)
                {
                    var snapped = SnapLandingWorld(landingWorldX, landingWorldY, p.DepthLevel, p.DungeonIndex);
                    landingWorldX = snapped.WorldX;
                    landingWorldY = snapped.WorldY;
                }

                OnLanded?.Invoke(landingWorldX, landingWorldY,
                    p.DepthLevel, p.DungeonIndex, p.PartType, p.Mass,
                    p.SpeciesId, p.PrimaryMaterialId, p.BloodVolumeLitres, p.BloodColorPacked);

                _projectiles.RemoveAt(i);
                continue;
            }

            _projectiles[i] = p;
        }
    }

    /// <summary>
    /// Draws all active projectiles with their limb sprites, tumble rotation, and ground shadows.
    /// In debug mode, draws coloured rectangles regardless of texture availability.
    /// Must be called inside an active SpriteBatch.Begin block.
    /// </summary>
    public void Draw(SpriteBatch sb, bool isDebugMode = false)
    {
        foreach (var p in _projectiles)
        {
            var drawY = p.ScreenY - p.Height;

            // Draw shadow on the ground (ellipse flattened, darkened, scaled by height)
            if (_pixel is not null)
            {
                var shadowAlpha = Math.Clamp(1f - p.Height / 400f, 0.1f, 0.5f);
                var shadowScale = 1f + p.Height / 300f;
                var shadowW = (int)(p.Size * 0.6f * shadowScale);
                var shadowH = (int)(p.Size * 0.2f * shadowScale);
                var shadowRect = new Rectangle(
                    (int)(p.ScreenX - shadowW * 0.5f),
                    (int)(p.ScreenY - shadowH * 0.5f + p.Size * 0.3f),
                    shadowW, shadowH);
                sb.Draw(_pixel, shadowRect, Color.Black * shadowAlpha);
            }

            // In debug mode, always draw coloured fallback squares
            if (isDebugMode)
            {
                if (_pixel is not null)
                {
                    var chunkSize = Math.Max(12, (int)p.Size);
                    var chunkRect = new Rectangle(
                        (int)p.ScreenX - chunkSize / 2,
                        (int)drawY - chunkSize / 2,
                        chunkSize, chunkSize);
                    sb.Draw(_pixel, chunkRect, GetPartColor(p.PartType));
                }
                continue;
            }

            // Draw the limb texture if loaded, otherwise a coloured fallback square
            Texture2D? tex = null;
            if (!string.IsNullOrEmpty(p.SpeciesId))
                _limbTextures.TryGetValue((p.SpeciesId, p.PartType), out tex);

            if (tex is not null)
            {
                var origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);

                // Scale texture to the target size
                var scaleX = p.Size / tex.Width;
                var scaleY = p.Size / tex.Height;
                var scale = Math.Max(scaleX, scaleY);

                sb.Draw(tex,
                    new Vector2(p.ScreenX, drawY),
                    null, Color.White,
                    p.Rotation, origin, scale,
                    SpriteEffects.None, 0f);
            }
            else if (_pixel is not null)
            {
                var chunkSize = Math.Max(12, (int)p.Size);
                var chunkRect = new Rectangle(
                    (int)p.ScreenX - chunkSize / 2,
                    (int)drawY - chunkSize / 2,
                    chunkSize, chunkSize);
                sb.Draw(_pixel, chunkRect, GetPartColor(p.PartType));
            }
        }
    }

    /// <summary>
    /// Returns a colour representing the given body part type for fallback rendering.
    /// </summary>
    internal static Color GetPartColor(BodyPartType partType)
    {
        return partType switch
        {
            BodyPartType.Head => new Color(180, 140, 110),
            BodyPartType.Torso => new Color(160, 80, 80),
            BodyPartType.UpperArm or BodyPartType.LowerArm => new Color(140, 100, 80),
            BodyPartType.Hand or BodyPartType.Finger => new Color(170, 130, 100),
            BodyPartType.UpperLeg or BodyPartType.LowerLeg => new Color(130, 90, 70),
            BodyPartType.Foot or BodyPartType.Toe => new Color(150, 110, 90),
            BodyPartType.Ear or BodyPartType.Nose => new Color(190, 140, 120),
            BodyPartType.Eye => new Color(200, 200, 180),
            _ => new Color(140, 60, 60)
        };
    }

    /// <summary>
    /// Returns a draw size in pixels for the given body part type.
    /// Sizes are proportional to realistic anatomy so a torso is visibly larger
    /// than a finger, independent of mass calculation accuracy.
    /// </summary>
    internal static float PartTypeToSize(BodyPartType partType)
    {
        return partType switch
        {
            BodyPartType.Torso                                  => 64f,
            BodyPartType.Head                                   => 48f,
            BodyPartType.UpperLeg or BodyPartType.LowerLeg      => 44f,
            BodyPartType.UpperArm or BodyPartType.LowerArm      => 36f,
            BodyPartType.Hand                                   => 28f,
            BodyPartType.Foot                                   => 28f,
            BodyPartType.Ear or BodyPartType.Nose               => 20f,
            BodyPartType.Eye                                    => 16f,
            BodyPartType.Finger or BodyPartType.Toe             => 14f,
            _                                                   => 32f
        };
    }
}
