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
    private ItemRenderer? _itemRenderer;
    private IDefinitionStore? _definitionStore;
    private ItemStorageService? _itemStorage;

    /// <summary>
    /// Initialises the renderer with a 1×1 white pixel texture for health bars / fallback.
    /// </summary>
    public void Init(Texture2D pixel, IDefinitionStore? definitionStore = null,
        ItemStorageService? itemStorage = null)
    {
        _pixel = pixel;
        _definitionStore = definitionStore;
        _itemStorage = itemStorage;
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
        }
    }

    /// <summary>
    /// Draws a corpse at the given screen position.
    /// </summary>
    public void DrawCorpse(SpriteBatch sb, CorpseEntity corpse, Vector2 screenPos, float bodySize)
    {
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
                (int)bodySize, (int)bodySize);
            sb.Draw(deadTex, dest, null, tint, corpse.FacingAngle, origin, SpriteEffects.None, 0f);
        }
        else if (_pixel is not null)
        {
            // Fallback: dark red square
            var rect = new Rectangle(
                (int)(screenPos.X - bodySize * 0.5f),
                (int)(screenPos.Y - bodySize * 0.5f),
                (int)bodySize, (int)bodySize);
            sb.Draw(_pixel, rect, Color.DarkRed);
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
