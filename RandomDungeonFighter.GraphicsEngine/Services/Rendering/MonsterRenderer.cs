using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Renders living monsters (via <see cref="CreatureLimbRenderer"/> per species, with
/// <see cref="CharacterBodyRenderer"/> as a legacy fallback) and corpses (single dead sprite).
/// Also draws health bars above monsters.
/// Uses <see cref="ItemRenderer"/> to render equipped weapon textures from the Parts system.
/// </summary>
public sealed class MonsterRenderer
{
    private readonly Dictionary<string, CharacterBodyRenderer> _bodyRenderers = [];
    private readonly Dictionary<string, CreatureLimbRenderer> _limbRenderers = [];
    private readonly Dictionary<string, Texture2D?> _deadSprites = [];
    private readonly Dictionary<EntityId, RenderTarget2D> _weaponTextureCache = [];
    private readonly Dictionary<(EntityId CreatureId, BodyPartType PartType, int SideIndex, BodyPartAnchorPoint AnchorPoint), Vector2> _lastPartAnchors = [];

    /// <summary>Per-monster animation controllers so each monster animates independently.</summary>
    private readonly Dictionary<EntityId, CreatureAnimationController> _perMonsterAnimControllers = [];

    /// <summary>Tracks whether each monster was swinging last frame to detect swing start/stop.</summary>
    private readonly Dictionary<EntityId, bool> _perMonsterWasSwinging = [];

    /// <summary>Tracks each monster's last known main-hand weapon ID to detect equipment changes.</summary>
    private readonly Dictionary<EntityId, EntityId?> _perMonsterWeaponId = [];



    private readonly GripAssessmentService _gripAssessment = new();

    private Texture2D? _pixel;

    /// <summary>
    /// Raised when any monster's animation fires an event (e.g., impact, footstep).
    /// The <see cref="EntityId"/> identifies the monster.
    /// </summary>
    public event Action<EntityId, AnimationEvent>? OnMonsterAnimationEvent;

    /// <summary>
    /// Set of body part types to hide completely in debug mode.
    /// Populated by <see cref="LimbInspectorPanel"/>.
    /// </summary>
    public HashSet<BodyPartType>? HiddenPartTypes { get; set; }
    private Texture2D? _circleTexture;
    private SpriteFont? _font;
    private ItemRenderer? _itemRenderer;
    private IDefinitionStore? _definitionStore;
    private ItemStorageService? _itemStorage;

    /// <summary>When false, blood splatters are not rendered (toggle with - key).</summary>
    public bool ShowBlood { get; set; } = true;

    private Effect? _ellipseClipEffect;

    /// <summary>
    /// Sets the ellipse-clip shader for rounded top-face clipping on all limb renderers.
    /// </summary>
    public void SetEllipseClipEffect(Effect effect)
    {
        _ellipseClipEffect = effect;
        foreach (var renderer in _limbRenderers.Values)
            renderer.SetEllipseClipEffect(effect);
    }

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

        // Create a small circle texture for rounded blood splatters
        if (pixel?.GraphicsDevice is not null && _circleTexture is null)
        {
            const int circleSize = 16;
            _circleTexture = new Texture2D(pixel.GraphicsDevice, circleSize, circleSize);
            var circleData = new Color[circleSize * circleSize];
            var center = (circleSize - 1) / 2f;
            var radiusSq = center * center;
            for (var cy = 0; cy < circleSize; cy++)
            for (var cx = 0; cx < circleSize; cx++)
            {
                var ddx = cx - center;
                var ddy = cy - center;
                circleData[cy * circleSize + cx] = (ddx * ddx + ddy * ddy <= radiusSq) ? Color.White : Color.Transparent;
            }
            _circleTexture.SetData(circleData);
        }
    }

    /// <summary>
    /// Ensures a body renderer is loaded for the given species. Call when a new species spawns.
    /// </summary>
    /// <param name="speciesId">Species identifier.</param>
    /// <param name="spritePrefix">Content path prefix for species sprites.</param>
    /// <param name="deadSpritePath">Content path for the dead sprite.</param>
    /// <param name="loadTexture">Content loader function (path → Texture2D?).</param>
    public void EnsureSpeciesLoaded(string speciesId, string spritePrefix, string deadSpritePath, Func<string, Texture2D?> loadTexture)
    {
        if (_bodyRenderers.ContainsKey(speciesId))
            return;

        var renderer = new CharacterBodyRenderer();
        // Build species-specific content paths from the SpritePrefix
        var prefix = spritePrefix;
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

        _bodyRenderers[speciesId] = renderer;

        // Create per-limb renderer alongside legacy renderer
        if (_pixel is not null && !_limbRenderers.ContainsKey(speciesId))
        {
            var limbRenderer = new CreatureLimbRenderer(_pixel);
            limbRenderer.JointConstraints = JointConstraint.HumanoidDefaults;
            limbRenderer.ProneJointConstraints = JointConstraint.HumanoidProneDefaults;
            limbRenderer.SupineJointConstraints = JointConstraint.HumanoidSupineDefaults;
            limbRenderer.LoadSpeciesTextures(speciesId, loadTexture);
            if (_ellipseClipEffect is not null) limbRenderer.SetEllipseClipEffect(_ellipseClipEffect);
            _limbRenderers[speciesId] = limbRenderer;
        }

        // Load dead sprite
        _deadSprites[speciesId] = loadTexture(deadSpritePath);
    }

    /// <summary>
    /// Ensures a body renderer is loaded for the given species using data-driven
    /// <see cref="SpeciesDefinition"/> body-part sprite paths. Falls back to
    /// sprite prefix paths when no SpritePathTemplate is set on parts.
    /// </summary>
    /// <param name="speciesId">Species identifier.</param>
    /// <param name="spritePrefix">Content path prefix for species sprites (fallback).</param>
    /// <param name="deadSpritePath">Content path for the dead sprite.</param>
    /// <param name="species">Species definition with body-part sprite templates.</param>
    /// <param name="loadTexture">Content loader function (path → Texture2D?).</param>
    public void EnsureSpeciesLoaded(string speciesId, string spritePrefix, string deadSpritePath,
        SpeciesDefinition species, Func<string, Texture2D?> loadTexture)
    {
        if (_bodyRenderers.ContainsKey(speciesId))
            return;

        var renderer = new CharacterBodyRenderer();

        // Check if any body-part slot has a SpritePathTemplate
        bool hasDataDrivenPaths = false;
        foreach (var slot in species.BodyPartSlots)
        {
            if (slot.SpritePathTemplate is not null)
            {
                hasDataDrivenPaths = true;
                break;
            }
        }

        if (hasDataDrivenPaths)
        {
            // Build temporary BodyPartComponents to pass to the data-driven TryLoad
            var bodyGen = new SpeciesBodyGenerator();
            var parts = bodyGen.Generate(species, speciesId.GetHashCode());
            renderer.TryLoad(parts, loadTexture);
            renderer.SetBodyLayout(parts);
        }
        else
        {
            // Fall back to SpritePrefix-based loading
            var prefix = spritePrefix;
            renderer.TryLoad(name => name switch
            {
                "Images/Characters/HeadAndShoulders" => loadTexture($"{prefix}HeadAndShoulders"),
                "Images/Characters/FrontLeftArm" => loadTexture($"{prefix}FrontLeftArm"),
                "Images/Characters/FrontRightArm" => loadTexture($"{prefix}FrontRightArm"),
                "Images/Characters/FrontLeftFoot" => loadTexture($"{prefix}FrontLeftFoot"),
                "Images/Characters/FrontRightFoot" => loadTexture($"{prefix}FrontRightFoot"),
                "Images/Characters/RearLeftFoot" => loadTexture($"{prefix}RearLeftFoot"),
                "Images/Characters/RearRightFoot" => loadTexture($"{prefix}RearRightFoot"),
                _ => loadTexture(name)
            });

            // Generate temporary parts for data-driven body layout even with prefix-based textures
            var bodyGen = new SpeciesBodyGenerator();
            var parts = bodyGen.Generate(species, speciesId.GetHashCode());
            renderer.SetBodyLayout(parts);
        }

        _bodyRenderers[speciesId] = renderer;

        // Create per-limb renderer alongside legacy renderer
        if (_pixel is not null && !_limbRenderers.ContainsKey(speciesId))
        {
            var limbRenderer = new CreatureLimbRenderer(_pixel);
            limbRenderer.JointConstraints = JointConstraint.HumanoidDefaults;
            limbRenderer.ProneJointConstraints = JointConstraint.HumanoidProneDefaults;
            limbRenderer.SupineJointConstraints = JointConstraint.HumanoidSupineDefaults;
            limbRenderer.LoadSpeciesTextures(speciesId, loadTexture);
            if (_ellipseClipEffect is not null) limbRenderer.SetEllipseClipEffect(_ellipseClipEffect);
            _limbRenderers[speciesId] = limbRenderer;
        }

        _deadSprites[speciesId] = loadTexture(deadSpritePath);
    }

    /// <summary>
    /// Updates animation controllers per monster (not per species).
    /// Only monsters that are actually following a path play the walk animation;
    /// monsters standing still in Attack state return to idle pose.
    /// Also detects swing start/stop transitions and grip changes.
    /// </summary>
    public void Update(float deltaTime, IReadOnlyList<MonsterInstance> monsters)
    {
        foreach (var m in monsters)
        {
            if (m.State != MonsterState.Alive)
                continue;

            // Ensure this monster has an animation controller.
            if (!_perMonsterAnimControllers.TryGetValue(m.Id, out var controller))
            {
                controller = new CreatureAnimationController();
                var grip = ComputeMonsterGrip(m);
                if (m.BodyParts.Count > 0)
                    controller.Initialize(m.BodyParts, grip);
                _perMonsterWeaponId[m.Id] = m.MainHandItemId;

                // Subscribe to animation events so combat timing is synchronised.
                var monsterId = m.Id;
                controller.OnAnimationEvent += evt => OnMonsterAnimationEvent?.Invoke(monsterId, evt);

                _perMonsterAnimControllers[m.Id] = controller;
            }
            else
            {
                // Detect weapon change and update grip if necessary.
                _perMonsterWeaponId.TryGetValue(m.Id, out var prevWeaponId);
                if (m.MainHandItemId != prevWeaponId)
                {
                    var grip = ComputeMonsterGrip(m);
                    controller.UpdateGrip(grip);
                    _perMonsterWeaponId[m.Id] = m.MainHandItemId;
                }
            }

            // A monster is visually moving only when it has a live path to follow
            // AND is not in Attack state (Attack = standing still to fight).
            var isMoving = m.Behavior != AiBehavior.Attack
                && m.CurrentPath is not null
                && m.PathIndex < m.CurrentPath.Length;

            var monsterSpeed = isMoving ? m.SpeedTilesPerSecond * (float)m.BloodSpeedMultiplier : 0f;
            controller.SetMovementSpeed(monsterSpeed);
            controller.SetMoving(isMoving);

            // Detect swing transitions.
            bool isSwinging = m.SwingTimer > 0f && m.SwingDuration > 0f;
            _perMonsterWasSwinging.TryGetValue(m.Id, out var wasSwinging);
            if (isSwinging && !wasSwinging)
                controller.PlaySwing(m.CurrentAttackId);
            else if (!isSwinging && wasSwinging)
                controller.StopSwing();
            _perMonsterWasSwinging[m.Id] = isSwinging;

            controller.Update(deltaTime);

            // Let legacy body renderer track its own walk cycle (shared per-species).
            if (_bodyRenderers.TryGetValue(m.SpeciesId, out var legacyRenderer))
                legacyRenderer.Update(deltaTime, isMoving);
        }
    }

    private float GetWeaponLimbScaleForMonster(MonsterInstance monster)
    {
        if (_definitionStore is null || _itemStorage is null
            || monster.MainHandItemId is not { } id)
            return 1f;
        var w = _itemStorage.GetItem(id);
        if (w is null)
            return 1f;
        var torsoW = CreatureBodyDimensions.GetTorsoWidthPx(monster.BodyParts);
        return HeldItemLimbDisplayScale.Compute(_definitionStore, w, torsoW);
    }

    /// <summary>
    /// Computes a grip assessment for a monster based on its equipped weapon.
    /// Returns <see langword="null"/> when the monster has no weapon or no usable hands.
    /// </summary>
    private GripAssessment? ComputeMonsterGrip(MonsterInstance monster)
    {
        if (_itemStorage is null)
            return null;

        var weaponId = monster.MainHandItemId;
        if (weaponId is null)
            return null;

        var weapon = _itemStorage.GetItem(weaponId.Value);
        if (weapon is null)
            return null;

        return _gripAssessment.Assess(monster, weapon);
    }

    /// <summary>
    /// Hand <see cref="BodyPartComponent.SideIndex"/> values where the main-hand weapon should be drawn.
    /// Shared per-species <see cref="CreatureLimbRenderer"/> instances do not use this creature's
    /// animation controller for grip, so this must be computed per monster.
    /// </summary>
    private IReadOnlyList<int>? GetHeldItemHandSidesForMonsterDraw(MonsterInstance monster)
    {
        if (monster.MainHandItemId is null)
            return null;

        var grip = ComputeMonsterGrip(monster);
        if (grip is not null)
            return grip.ParticipatingHandSideIndexes;

        foreach (var p in monster.BodyParts)
        {
            if (p.PartType == BodyPartType.Hand && !p.IsSevered)
                return new[] { p.SideIndex };
        }

        return null;
    }

    /// <summary>
    /// Draws a single living monster at the given screen position.
    /// </summary>
    /// <param name="sb">Active SpriteBatch.</param>
    /// <param name="monster">The monster to draw.</param>
    /// <param name="screenPos">Screen-space centre position.</param>
    /// <param name="bodySize">Pixel size of the body.</param>
    /// <param name="isDebugMode">When true, use debug (coloured shape) rendering instead of textures.</param>
    public void DrawMonster(SpriteBatch sb, MonsterInstance monster, Vector2 screenPos, float bodySize, bool isDebugMode = false)
    {
        // Compute weapon swing rotation from monster's swing timer (legacy path only)
        float swingRot = 0f;
        const float swingArcDeg = 90f;
        if (monster.SwingTimer > 0f && monster.SwingDuration > 0f)
        {
            var t = 1f - (monster.SwingTimer / monster.SwingDuration);
            var halfArc = MathHelper.ToRadians(swingArcDeg * 0.5f);
            swingRot = MathHelper.Lerp(-halfArc, halfArc, t);
        }

        // Per-limb renderer path (new articulated system)
        if (_limbRenderers.TryGetValue(monster.SpeciesId, out var limbRenderer)
            && monster.BodyParts.Count > 0)
        {
            // This renderer instance is shared per species across many monsters.
            // Ensure layout is rebuilt from this monster's current body parts so
            // severed state from one instance cannot leak into another.
            limbRenderer.InvalidateLayout();

            // Get the per-monster animation pose.
            AnimationPose pose;
            if (_perMonsterAnimControllers.TryGetValue(monster.Id, out var controller))
            {
                pose = controller.GetCurrentPose();
            }
            else
            {
                pose = new AnimationPose(); // rest pose
            }

            // Resolve weapon texture for held-item rendering (scale matches player limb path).
            var weaponTex = GetOrRenderMonsterWeapon(sb.GraphicsDevice, monster);
            var weaponScale = GetWeaponLimbScaleForMonster(monster);
            var weaponHandSides = weaponTex is not null
                ? GetHeldItemHandSidesForMonsterDraw(monster)
                : null;

            Vector2? gripPx = null;
            if (weaponTex is not null && _definitionStore is not null && _itemStorage is not null
                && monster.MainHandItemId is { } mwId)
            {
                var wItem = _itemStorage.GetItem(mwId);
                if (wItem is not null
                    && WeaponAssemblyLayout.TryResolvePrimaryGripTexturePixels(
                        wItem, _definitionStore, weaponTex.Width, weaponTex.Height, out var gx, out var gy))
                    gripPx = new Vector2(gx, gy);
            }

            limbRenderer.DrawWithPose(sb, screenPos, bodySize, monster.FacingAngle,
                monster.BodyParts, monster.SpeciesId, pose, isDebugMode, HiddenPartTypes,
                weaponTex, weaponScale, weaponHandSides, gripPx,
                weaponHoldTiltsBySideIndex: monster.WeaponHoldTiltByHandSideIndex,
                weaponHandGripRotationsBySideIndex: monster.WeaponHandGripRotationByHandSideIndex,
                weaponHandGripPitchesBySideIndex: monster.WeaponHandGripPitchByHandSideIndex);

            CacheMonsterPartAnchors(monster, limbRenderer);
        }
        else if (_bodyRenderers.TryGetValue(monster.SpeciesId, out var renderer))
        {
            // Legacy fallback — body renderer manages its own walk cycle internally.

            if (monster.BodyParts.Count > 0)
                renderer.SetWoundState(monster.BodyParts);

            // Resolve weapon texture from the Parts system
            var weaponTex = GetOrRenderMonsterWeapon(sb.GraphicsDevice, monster);
            var weaponScale = GetWeaponLimbScaleForMonster(monster);
            renderer.Draw(sb, screenPos, bodySize, monster.FacingAngle,
                weaponTex: weaponTex, weaponScale: weaponScale, swingRotation: swingRot,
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
    public void DrawCorpse(SpriteBatch sb, MonsterInstance corpse, Vector2 screenPos, float bodySize, bool isDebugMode = false)
    {
        var deathState = corpse.DeathState;
        var stackHeight = deathState?.StackHeight ?? 1;

        // Scale corpse size based on stack height: top of a 2+ stack is drawn larger
        var scaledSize = bodySize;
        if (stackHeight >= 2)
            scaledSize = bodySize * (1f + 0.15f * (stackHeight - 1));

        // Per-limb corpse rendering: death pose at the orientation chosen on death.
        if (_limbRenderers.TryGetValue(corpse.SpeciesId, out var limbRenderer)
            && corpse.BodyParts.Count > 0)
        {
            var facingAngle = deathState?.FacingAngleAtDeath ?? 0f;
            var orientation = corpse.Orientation;
            var deathPose = DeathPoseFactory.Create(orientation);
            limbRenderer.InvalidateLayout();
            limbRenderer.DrawWithPose(sb, screenPos, scaledSize, facingAngle,
                corpse.BodyParts, corpse.SpeciesId, deathPose, isDebugMode, HiddenPartTypes,
                orientation: orientation,
                weaponHoldTiltsBySideIndex: corpse.WeaponHoldTiltByHandSideIndex,
                weaponHandGripRotationsBySideIndex: corpse.WeaponHandGripRotationByHandSideIndex,
                weaponHandGripPitchesBySideIndex: corpse.WeaponHandGripPitchByHandSideIndex);
        }
        else
        {
            // Legacy dead sprite fallback
            Texture2D? deadTex = null;
            _deadSprites.TryGetValue(corpse.SpeciesId, out deadTex);

            if (deadTex is not null)
            {
                var tint = Color.White;
                var origin = new Vector2(deadTex.Width * 0.5f, deadTex.Height * 0.5f);
                var facingAngle = deathState?.FacingAngleAtDeath ?? 0f;
                var dest = new Rectangle(
                    (int)screenPos.X, (int)screenPos.Y,
                    (int)scaledSize, (int)scaledSize);
                sb.Draw(deadTex, dest, null, tint, facingAngle, origin, SpriteEffects.None, 0f);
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
        }

        // Blood splatters (spec 2.17.4): procedural red pixels based on HitCount
        var hitCount = deathState?.HitCount ?? 0;
        if (_pixel is not null && hitCount > 0 && ShowBlood)
        {
            DrawBloodSplatters(sb, corpse, hitCount, screenPos, scaledSize);
        }
    }

    /// <summary>
    /// Draws procedural blood splatter blobs around a corpse, seeded by position for consistency.
    /// Each splat uses a circle texture for irregular rounded shapes.
    /// </summary>
    private void DrawBloodSplatters(SpriteBatch sb, MonsterInstance corpse, int hitCount, Vector2 screenPos, float bodySize)
    {
        var tex = _circleTexture ?? _pixel;
        if (tex is null) return;

        // Seed based on corpse position so splatters are deterministic per corpse
        var seed = HashCode.Combine((int)(corpse.X * 1000), (int)(corpse.Y * 1000));
        var rng = new Random(seed);

        // Number of blood blobs scales with hit count (3-5 per hit, capped at 30)
        var splatCount = Math.Min(hitCount * 4, 30);
        var halfSize = bodySize * 0.6f;
        var baseSize = Math.Max(3, (int)(bodySize * 0.08f));

        for (var i = 0; i < splatCount; i++)
        {
            var ox = (float)(rng.NextDouble() * 2 - 1) * halfSize;
            var oy = (float)(rng.NextDouble() * 2 - 1) * halfSize;

            // Vary red shades for realism
            var shade = (byte)(100 + rng.Next(0, 100));
            var bloodColor = new Color((int)shade, 0, 0, 180 + rng.Next(0, 76));

            // Draw a cluster of 2–4 overlapping circles for an irregular rounded blob
            var clusterCount = 2 + rng.Next(3);
            var blobRadius = baseSize * 0.8f;
            for (var j = 0; j < clusterCount; j++)
            {
                var blobOx = (float)(rng.NextDouble() * 2 - 1) * blobRadius;
                var blobOy = (float)(rng.NextDouble() * 2 - 1) * blobRadius;
                var w = baseSize + rng.Next(0, baseSize);
                var h = baseSize + rng.Next(0, baseSize);
                sb.Draw(tex, new Rectangle(
                    (int)(screenPos.X + ox + blobOx),
                    (int)(screenPos.Y + oy + blobOy),
                    w, h), bloodColor);
            }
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
    /// Draws a small stamina bar below the health bar using zone-based colours.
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

        // Fill — colour matches the stamina zone
        var ratio = maxStamina > 0 ? (float)(stamina / maxStamina) : 0f;
        var fillColor = ratio switch
        {
            > 0.60f => Color.CornflowerBlue,
            > 0.30f => Color.SteelBlue,
            > 0.10f => Color.Orange,
            _       => Color.OrangeRed
        };

        var fillWidth = barWidth * ratio;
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

        var weaponId = monster.MainHandItemId;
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

    /// <summary>
    /// Draws combat debug info on a corpse: stack height number.
    /// Must be called inside an active SpriteBatch.Begin block.
    /// </summary>
    public void DrawCorpseDebug(SpriteBatch sb, MonsterInstance corpse, Vector2 screenPos, float bodySize)
    {
        if (_font is null) return;

        var stackHeight = corpse.DeathState?.StackHeight ?? 1;
        var text = $"Stack:{stackHeight}";
        var textSize = _font.MeasureString(text);
        var scale = Math.Max(0.3f, bodySize * 0.015f);
        var pos = new Vector2(
            screenPos.X - textSize.X * scale * 0.5f,
            screenPos.Y + bodySize * 0.1f);
        sb.DrawString(_font, text, pos + Vector2.One, Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(_font, text, pos, Color.Yellow, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Draws combat debug info above a monster: current AI state.
    /// Must be called inside an active SpriteBatch.Begin block.
    /// </summary>
    public void DrawMonsterDebug(SpriteBatch sb, MonsterInstance monster, Vector2 screenPos, float bodySize)
    {
        if (_font is null) return;

        var text = monster.Behavior.ToString();
        var textSize = _font.MeasureString(text);
        var scale = Math.Max(0.3f, bodySize * 0.015f);
        var pos = new Vector2(
            screenPos.X - textSize.X * scale * 0.5f,
            screenPos.Y - bodySize * 0.75f);
        sb.DrawString(_font, text, pos + Vector2.One, Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(_font, text, pos, Color.Cyan, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    public bool TryGetMonsterPartAnchor(EntityId creatureId, BodyPartType partType, int sideIndex, BodyPartAnchorPoint anchorPoint, out Vector2 screenPos)
        => _lastPartAnchors.TryGetValue((creatureId, partType, sideIndex, anchorPoint), out screenPos);

    /// <summary>
    /// Returns the tile-space offset of the weapon-hand anchor from the monster's screen centre,
    /// using part positions cached during the most recent <see cref="DrawMonster"/> call.
    /// Tries both side-index 0 and 1 so it works regardless of which hand is the main-hand.
    /// Returns false when no cached anchor exists (e.g. the first frame after spawn, or a species
    /// without the articulated limb renderer).
    /// </summary>
    /// <param name="monsterId">The monster to query.</param>
    /// <param name="monsterScreenCenter">
    /// The screen-space position of the monster's world centre — identical to the value passed as
    /// <c>screenPos</c> to <see cref="DrawMonster"/> on the previous frame.
    /// </param>
    /// <param name="tileSize">Current tile size in pixels.</param>
    /// <param name="offsetX">Tile-space X offset: (handScreen.X - monsterScreenCenter.X) / tileSize.</param>
    /// <param name="offsetY">Tile-space Y offset: (handScreen.Y - monsterScreenCenter.Y) / tileSize.</param>
    public bool TryGetCachedMonsterHandTileOffset(
        EntityId monsterId,
        Vector2 monsterScreenCenter,
        float tileSize,
        out float offsetX,
        out float offsetY)
    {
        offsetX = 0f;
        offsetY = 0f;
        for (var sideIndex = 0; sideIndex <= 1; sideIndex++)
        {
            if (_lastPartAnchors.TryGetValue(
                    (monsterId, BodyPartType.Hand, sideIndex, BodyPartAnchorPoint.Center),
                    out var handScreen))
            {
                offsetX = (handScreen.X - monsterScreenCenter.X) / tileSize;
                offsetY = (handScreen.Y - monsterScreenCenter.Y) / tileSize;
                return true;
            }
        }
        return false;
    }

    public bool TryGetLiveMonsterPartAnchor(
        MonsterInstance monster,
        Vector2 screenPos,
        float bodySize,
        BodyPartType partType,
        int sideIndex,
        BodyPartAnchorPoint anchorPoint,
        out Vector2 anchorScreenPos)
    {
        anchorScreenPos = default;
        if (!_limbRenderers.TryGetValue(monster.SpeciesId, out var limbRenderer) || monster.BodyParts.Count == 0)
            return false;

        limbRenderer.InvalidateLayout();
        var pose = _perMonsterAnimControllers.TryGetValue(monster.Id, out var controller)
            ? controller.GetCurrentPose()
            : new AnimationPose();

        return limbRenderer.TryGetCurrentScreenAnchor(
            screenPos,
            bodySize,
            monster.FacingAngle,
            monster.BodyParts,
            partType,
            sideIndex,
            anchorPoint,
            out anchorScreenPos,
            HiddenPartTypes,
            pose);
    }

    private void CacheMonsterPartAnchors(MonsterInstance monster, CreatureLimbRenderer renderer)
    {
        for (var i = 0; i < monster.BodyParts.Count; i++)
        {
            var part = monster.BodyParts[i];
            if (part.IsOrgan)
                continue;
            foreach (BodyPartAnchorPoint anchorPoint in Enum.GetValues<BodyPartAnchorPoint>())
            {
                if (renderer.TryGetLastScreenAnchor(part.PartType, part.SideIndex, anchorPoint, out var screenPos))
                    _lastPartAnchors[(monster.Id, part.PartType, part.SideIndex, anchorPoint)] = screenPos;
            }
        }
    }
}
