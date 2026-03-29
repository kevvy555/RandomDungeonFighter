using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Renders living monsters (via <see cref="CharacterBodyRenderer"/> per species)
/// and corpses (single dead sprite). Also draws health bars above monsters.
/// Uses <see cref="ItemRenderer"/> to render equipped weapon textures from the Parts system.
/// </summary>
public sealed class MonsterRenderer
{
    private readonly Dictionary<string, CharacterBodyRenderer> _bodyRenderers = [];
    private readonly Dictionary<string, Texture2D?> _deadSprites = [];
    private readonly Dictionary<EntityId, RenderTarget2D> _weaponTextureCache = [];
    private Texture2D? _pixel;
    private SpriteFont? _font;
    private ItemRenderer? _itemRenderer;
    private IDefinitionStore? _definitionStore;
    private ItemStorageService? _itemStorage;

    /// <summary>
    /// Initialises the renderer with a 1×1 white pixel texture for health bars / fallback.
    /// </summary>
    public void Init(Texture2D pixel, IDefinitionStore? definitionStore = null,
        ItemStorageService? itemStorage = null, SpriteFont? font = null)
    {
        _pixel = pixel;
        _definitionStore = definitionStore;
        _itemStorage = itemStorage;
        _font = font;
    }

    /// <summary>
    /// Ensures a body renderer is loaded for the given species. Call when a new species spawns.
    /// </summary>
    /// <param name="config">Monster species config.</param>
    /// <param name="loadTexture">Content loader function (path → Texture2D?).</param>
    public void EnsureSpeciesLoaded(MonsterConfig config, Func<string, Texture2D?> loadTexture)
    {
        if (_bodyRenderers.ContainsKey(config.SpeciesId))
            return;

        var renderer = new CharacterBodyRenderer();
        // Build species-specific content paths from the config's SpritePrefix
        var prefix = config.SpritePrefix;
        renderer.TryLoad(name =>
        {
            // Map generic part names to species-specific paths.
            // The CharacterBodyRenderer expects generic paths like "Images/Characters/HeadAndShoulders"
            // but we intercept and redirect to species-specific paths.
            return name switch
            {
                "Images/Characters/HeadAndShoulders" => loadTexture($"{prefix}HeadAndShoulders"),
                "Images/Characters/FrontLeftArm" => loadTexture($"{prefix}FrontLeftArm"),
                "Images/Characters/FrontRightArm" => loadTexture($"{prefix}FrontRightArm"),
                "Images/Characters/FrontLeftFoot" => loadTexture($"{prefix}FrontLeftFoot"),
                "Images/Characters/FrontRightFoot" => loadTexture($"{prefix}FrontRightFoot"),
                "Images/Characters/RearLeftFoot" => loadTexture($"{prefix}RearLeftFoot"),
                "Images/Characters/RearRightFoot" => loadTexture($"{prefix}RearRightFoot"),
                _ => loadTexture(name)
            };
        });

        _bodyRenderers[config.SpeciesId] = renderer;

        // Load dead sprite
        _deadSprites[config.SpeciesId] = loadTexture(config.DeadSpritePath);
    }

    /// <summary>
    /// Updates walk cycle animations for all species renderers.
    /// </summary>
    public void Update(float deltaTime, IReadOnlyList<MonsterInstance> monsters)
    {
        // Track which species have moving monsters
        var speciesMoving = new HashSet<string>();
        foreach (var m in monsters)
        {
            if (m.State == MonsterState.Alive && m.CurrentPath is not null && m.PathIndex < m.CurrentPath.Length)
                speciesMoving.Add(m.SpeciesId);
        }

        foreach (var (speciesId, renderer) in _bodyRenderers)
        {
            renderer.Update(deltaTime, speciesMoving.Contains(speciesId));
        }
    }

    /// <summary>
    /// Draws a single living monster at the given screen position.
    /// </summary>
    /// <param name="sb">Active SpriteBatch.</param>
    /// <param name="monster">The monster to draw.</param>
    /// <param name="screenPos">Screen-space centre position.</param>
    /// <param name="bodySize">Pixel size of the body.</param>
    public void DrawMonster(SpriteBatch sb, MonsterInstance monster, Vector2 screenPos, float bodySize)
    {
        // Compute weapon swing rotation from monster's swing timer
        float swingRot = 0f;
        const float swingArcDeg = 90f;
        if (monster.SwingTimer > 0f && monster.SwingDuration > 0f)
        {
            var t = 1f - (monster.SwingTimer / monster.SwingDuration);
            var halfArc = MathHelper.ToRadians(swingArcDeg * 0.5f);
            swingRot = MathHelper.Lerp(-halfArc, halfArc, t);
        }

        // Resolve weapon texture from the Parts system (Equipment → ItemStorage → ItemRenderer)
        var weaponTex = GetOrRenderMonsterWeapon(sb.GraphicsDevice, monster);

        if (_bodyRenderers.TryGetValue(monster.SpeciesId, out var renderer))
        {
            renderer.Draw(sb, screenPos, bodySize, monster.FacingAngle,
                weaponTex: weaponTex, weaponScale: 0.6f, swingRotation: swingRot,
                fallbackPixel: _pixel);
        }
        else if (_pixel is not null)
        {
            // Fallback: red square
            var rect = new Rectangle(
                (int)(screenPos.X - bodySize * 0.5f),
                (int)(screenPos.Y - bodySize * 0.5f),
                (int)bodySize, (int)bodySize);
            sb.Draw(_pixel, rect, Color.Red);
        }

        // Always show health bar above monsters
        if (_pixel is not null)
        {
            DrawHealthBar(sb, screenPos, bodySize, monster.Health, monster.MaxHealth);
            DrawStaminaBar(sb, screenPos, bodySize, monster.StaminaCurrent, monster.StaminaMax);
        }
    }

    /// <summary>
    /// Draws a corpse at the given screen position with optional blood splatters (spec 2.17.4)
    /// and stack-based size scaling.
    /// </summary>
    public void DrawCorpse(SpriteBatch sb, CorpseEntity corpse, Vector2 screenPos, float bodySize)
    {
        // Scale corpse size based on stack height: top of a 2+ stack is drawn larger
        var scaledSize = bodySize;
        if (corpse.StackHeight >= 2)
            scaledSize = bodySize * (1f + 0.15f * (corpse.StackHeight - 1));

        Texture2D? deadTex = null;
        _deadSprites.TryGetValue(corpse.SpeciesId, out deadTex);

        if (deadTex is not null)
        {
            // Fade out as age approaches max
            var alpha = 1f;
            var fadeStart = corpse.MaxAge * 0.75f;
            if (corpse.Age > fadeStart)
                alpha = 1f - (corpse.Age - fadeStart) / (corpse.MaxAge - fadeStart);

            var tint = Color.White * Math.Max(0f, alpha);
            var origin = new Vector2(deadTex.Width * 0.5f, deadTex.Height * 0.5f);
            var dest = new Rectangle(
                (int)screenPos.X, (int)screenPos.Y,
                (int)scaledSize, (int)scaledSize);
            sb.Draw(deadTex, dest, null, tint, corpse.FacingAngle, origin, SpriteEffects.None, 0f);
        }
        else if (_pixel is not null)
        {
            // Fallback: dark red square
            var rect = new Rectangle(
                (int)(screenPos.X - scaledSize * 0.5f),
                (int)(screenPos.Y - scaledSize * 0.5f),
                (int)scaledSize, (int)scaledSize);
            sb.Draw(_pixel, rect, Color.DarkRed);
        }

        // Blood splatters (spec 2.17.4): procedural red pixels based on HitCount
        if (_pixel is not null && corpse.HitCount > 0)
        {
            DrawBloodSplatters(sb, corpse, screenPos, scaledSize);
        }
    }

    /// <summary>
    /// Draws procedural blood splatter pixels around a corpse, seeded by position for consistency.
    /// </summary>
    private void DrawBloodSplatters(SpriteBatch sb, CorpseEntity corpse, Vector2 screenPos, float bodySize)
    {
        // Seed based on corpse position so splatters are deterministic per corpse
        var seed = HashCode.Combine((int)(corpse.X * 1000), (int)(corpse.Y * 1000));
        var rng = new Random(seed);

        // Number of blood pixels scales with hit count (3-5 per hit, capped at 30)
        var splatCount = Math.Min(corpse.HitCount * 4, 30);
        var halfSize = bodySize * 0.6f;
        var splatSize = Math.Max(2, (int)(bodySize * 0.06f));

        for (var i = 0; i < splatCount; i++)
        {
            var ox = (float)(rng.NextDouble() * 2 - 1) * halfSize;
            var oy = (float)(rng.NextDouble() * 2 - 1) * halfSize;

            // Vary red shades for realism
            var shade = (byte)(120 + rng.Next(0, 80));
            var bloodColor = new Color((int)shade, 0, 0, 180 + rng.Next(0, 76));

            var splatRect = new Rectangle(
                (int)(screenPos.X + ox - splatSize * 0.5f),
                (int)(screenPos.Y + oy - splatSize * 0.5f),
                splatSize + rng.Next(0, 3),
                splatSize + rng.Next(0, 3));

            sb.Draw(_pixel, splatRect, bloodColor);
        }
    }

    /// <summary>
    /// Draws a small health bar above the monster.
    /// </summary>
    private void DrawHealthBar(SpriteBatch sb, Vector2 screenPos, float bodySize, double health, double maxHealth)
    {
        if (_pixel is null || maxHealth <= 0) return;

        var barWidth = bodySize * 0.8f;
        var barHeight = 4f;
        var barX = screenPos.X - barWidth * 0.5f;
        var barY = screenPos.Y - bodySize * 0.55f;

        // Background (dark)
        sb.Draw(_pixel,
            new Rectangle((int)barX, (int)barY, (int)barWidth, (int)barHeight),
            Color.Black * 0.6f);

        // Fill (green → red)
        var ratio = (float)(health / maxHealth);
        var fillWidth = barWidth * ratio;
        var fillColor = ratio > 0.5f ? Color.Lerp(Color.Yellow, Color.Green, (ratio - 0.5f) * 2f)
                                      : Color.Lerp(Color.Red, Color.Yellow, ratio * 2f);

        sb.Draw(_pixel,
            new Rectangle((int)barX, (int)barY, (int)fillWidth, (int)barHeight),
            fillColor);

        // Max health text next to bar
        if (_font is not null)
        {
            var text = $"{(int)health}/{(int)maxHealth}";
            var textSize = _font.MeasureString(text);
            var scale = barHeight * 2.5f / textSize.Y;
            var textPos = new Vector2(barX + barWidth + 2f, barY + barHeight * 0.5f - textSize.Y * scale * 0.5f);
            sb.DrawString(_font, text, textPos, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// Draws a small stamina bar below the health bar.
    /// </summary>
    private void DrawStaminaBar(SpriteBatch sb, Vector2 screenPos, float bodySize, double stamina, double maxStamina)
    {
        if (_pixel is null || maxStamina <= 0) return;

        var barWidth = bodySize * 0.8f;
        var barHeight = 3f;
        var barX = screenPos.X - barWidth * 0.5f;
        // Position below the health bar (health bar is at -0.55 * bodySize, height 4px, plus 1px gap)
        var barY = screenPos.Y - bodySize * 0.55f + 5f;

        // Background (dark)
        sb.Draw(_pixel,
            new Rectangle((int)barX, (int)barY, (int)barWidth, (int)barHeight),
            Color.Black * 0.6f);

        // Fill (blue)
        var ratio = (float)(stamina / maxStamina);
        var fillWidth = barWidth * ratio;
        var fillColor = Color.Lerp(Color.DarkBlue, Color.CornflowerBlue, ratio);

        sb.Draw(_pixel,
            new Rectangle((int)barX, (int)barY, (int)fillWidth, (int)barHeight),
            fillColor);
    }

    /// <summary>
    /// Draws a single combat blood splatter at the given screen position.
    /// Uses the same procedural pixel approach as corpse blood splatters but fades
    /// over the splatter's remaining lifetime.
    /// </summary>
    public void DrawCombatBloodSplatter(SpriteBatch sb, BloodSplatter splatter, Vector2 screenPos, float tileSize)
    {
        if (_pixel is null || splatter.SplatCount <= 0)
            return;

        var rng = new Random(splatter.Seed);
        var alpha = Math.Clamp(splatter.TimeRemaining / splatter.TotalLifetime, 0f, 1f);
        var halfSize = tileSize * 0.5f;
        var splatSize = Math.Max(2, (int)(tileSize * 0.06f));

        for (var i = 0; i < splatter.SplatCount; i++)
        {
            var ox = (float)(rng.NextDouble() * 2 - 1) * halfSize;
            var oy = (float)(rng.NextDouble() * 2 - 1) * halfSize;

            var shade = (byte)(120 + rng.Next(0, 80));
            var bloodAlpha = (byte)((180 + rng.Next(0, 76)) * alpha);
            var bloodColor = new Color((int)shade, 0, 0, (int)bloodAlpha);

            var splatRect = new Rectangle(
                (int)(screenPos.X + ox - splatSize * 0.5f),
                (int)(screenPos.Y + oy - splatSize * 0.5f),
                splatSize + rng.Next(0, 3),
                splatSize + rng.Next(0, 3));

            sb.Draw(_pixel, splatRect, bloodColor);
        }
    }

    /// <summary>
    /// Gets or renders the weapon texture for a specific monster from its equipped MainHand item.
    /// Caches the result by monster Id.
    /// </summary>
    private Texture2D? GetOrRenderMonsterWeapon(GraphicsDevice gd, MonsterInstance monster)
    {
        // Check cache first
        if (_weaponTextureCache.TryGetValue(monster.Id, out var cached))
            return cached;

        if (_definitionStore is null || _itemStorage is null)
            return null;

        var weaponId = monster.Equipment.GetSlot(EquipmentSlot.MainHand);
        if (weaponId is null)
            return null;

        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null || weapon.Parts.Count == 0)
            return null;

        _itemRenderer ??= new ItemRenderer(_definitionStore);

        const int texSize = 128;
        var tex = _itemRenderer.RenderItem(weapon, texSize, texSize);
        if (tex is not null)
            _weaponTextureCache[monster.Id] = tex;

        return tex;
    }
}
