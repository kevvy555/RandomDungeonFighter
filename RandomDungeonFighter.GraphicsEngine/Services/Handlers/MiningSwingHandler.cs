using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Handles all player mining and weapon-swing logic:
/// weapon resolution, swing execution, ore resistance, material deposit,
/// dropped-part spawning, and floating-text feedback.
/// </summary>
internal sealed class MiningSwingHandler
{
    // â”€â”€ Services (read-only references) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private readonly MiningYieldService? _miningYield;
    private readonly MiningDamageService? _combatDamage;
    private readonly GripAssessmentService? _gripAssessment;
    private readonly IMiningSwingOrchestrator? _combatOrchestrator;
    private readonly IDefinitionStore? _definitionStore;
    private readonly CharacterService _characterService;
    private readonly GameSessionController _sessionController;
    private readonly FloatingTextManager _floatingTextMgr;
    private readonly Func<Character, float, float, double, double, float, (bool Success, float GripX, float GripY)>? _tryGetWeaponGripWorldTiles;

    // â”€â”€ Mutable scene state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private readonly SwingAnimState _swingAnim;
    private readonly List<DroppedPart> _droppedParts;

    // â”€â”€ Local mutable state â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public float DigCooldown;
    public float CurrentDigInterval = 0.15f;
    public float NoWeaponMessageCooldown;
    public bool ShowRaycastDebug { get; private set; }
    private readonly List<MiningRayTrace> _lastMiningRayTraces = [];
    private readonly List<MiningRaySample> _lastMiningRayContacts = [];
    private readonly List<MeleeWeaponPartHitbox> _lastMiningWeaponHitboxes = [];
    private readonly List<MiningTileDebugHit> _lastMiningTileHits = [];
    private EntityId? _lastSelectedContactPartId;
    private bool _lastSelectedContactPartWasFinishing;
    private float _lastGripWorldX;
    private float _lastGripWorldY;
    private float _lastPrimaryImpactX;
    private float _lastPrimaryImpactY;
    private float _lastImpactAlongFacingTiles;
    private float _lastImpactStopFactor;
    private float _lastReachTilesForStop;

    // â”€â”€ Callbacks into scene â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private readonly Func<bool> _isMouseOverHud;
    private readonly Func<PlayerSwingKind> _getSelectedSwing;
    private readonly Action<float, AttackId>? _onMiningLimbSwingVisual;
    private readonly Action<AttackId>? _onMiningLimbSwingStarted;
    private readonly Func<WorldDropService?>? _getDropService;
    private readonly Func<DropActorContext> _getPlayerDropContext;
    private UndergroundMiningSwingSession? _undergroundSession;
    private readonly Action _invalidateWeaponCache;
    private readonly SoundService? _soundService;

    // â”€â”€ Rendering helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private ItemRenderer? _itemRenderer;

    public MiningSwingHandler(
        MiningYieldService? miningYield,
        MiningDamageService? combatDamage,
        GripAssessmentService? gripAssessment,
        IMiningSwingOrchestrator? combatOrchestrator,
        IDefinitionStore? definitionStore,
        CharacterService characterService,
        GameSessionController sessionController,
        FloatingTextManager floatingTextMgr,
        SwingAnimState swingAnim,
        List<DroppedPart> droppedParts,
        SoundService? soundService,
        Func<bool> isMouseOverHud,
        Func<PlayerSwingKind> getSelectedSwing,
        Action<float, AttackId>? onMiningLimbSwingVisual,
        Action invalidateWeaponCache,
        Func<Character, float, float, double, double, float, (bool Success, float GripX, float GripY)>? tryGetWeaponGripWorldTiles = null,
        Action<AttackId>? onMiningLimbSwingStarted = null,
        Func<WorldDropService?>? getDropService = null,
        Func<DropActorContext>? getPlayerDropContext = null)
    {
        _miningYield = miningYield;
        _combatDamage = combatDamage;
        _gripAssessment = gripAssessment;
        _combatOrchestrator = combatOrchestrator;
        _definitionStore = definitionStore;
        _characterService = characterService;
        _sessionController = sessionController;
        _floatingTextMgr = floatingTextMgr;
        _swingAnim = swingAnim;
        _droppedParts = droppedParts;
        _soundService = soundService;
        _isMouseOverHud = isMouseOverHud;
        _getSelectedSwing = getSelectedSwing ?? throw new ArgumentNullException(nameof(getSelectedSwing));
        _onMiningLimbSwingVisual = onMiningLimbSwingVisual;
        _onMiningLimbSwingStarted = onMiningLimbSwingStarted;
        _invalidateWeaponCache = invalidateWeaponCache;
        _tryGetWeaponGripWorldTiles = tryGetWeaponGripWorldTiles;
        _getDropService = getDropService;
        _getPlayerDropContext = getPlayerDropContext ?? (() => new DropActorContext(0, 0, 0, 0, "player"));
    }

    public bool HasActiveUndergroundSwing => _undergroundSession is not null;

    // â”€â”€ Public entry points â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// Shared dig/swing logic for both underground and surface modes.
    /// </summary>
    public void ProcessDigSwing(MouseState mouse, bool underground, (int X, int Y)? hoverTile)
    {
        if (mouse.LeftButton == ButtonState.Pressed)
        {
            DigCooldown -= Time.DeltaTime;
            if (DigCooldown <= 0f)
            {
                var swingCtx = PrepareSwingContext(underground);
                if (!swingCtx.HasWeapon)
                {
                    DigCooldown = 0.25f;
                    ShowNoWeaponMessage();
                }
                else
                {
                    DigCooldown = swingCtx.Interval;
                    CurrentDigInterval = swingCtx.Interval;
                    // Underground mode: the OBB-based contact detection uses player position and
                    // facing angle only — the hover tile is not needed and must not block the swing.
                    // Surface mode: hover tile is used directly to identify the target tile so it
                    // is still required there.
                    var canSwing = !_isMouseOverHud() && (underground || hoverTile.HasValue);
                    if (canSwing)
                    {
                        var digTarget = hoverTile.GetValueOrDefault();
                        // Determine the clip type before contact detection so the OBB can be
                        // foreshortened identically to the visual animation at impact time.
                        var miningAttackId = ResolveMiningAttackId(_getSelectedSwing());

                        var attackSpeedScale = MathF.Max(_sessionController.GetPlayerInjuryAttackSpeedMultiplier(), 0.1f);
                        DigCooldown = ComputeMiningDigCooldown(swingCtx, miningAttackId, attackSpeedScale);
                        CurrentDigInterval = DigCooldown;

                        if (underground)
                        {
                            if (_undergroundSession is null)
                                StartUndergroundMiningSwing(swingCtx, miningAttackId, attackSpeedScale);
                        }
                        else
                        {
                            var contactResolution = CollectMiningContacts(swingCtx, underground, digTarget, miningAttackId);
                            var contacts = contactResolution.Contacts;
                            var baseSwingVis = ComputeMiningSwingVisualSeconds(swingCtx, miningAttackId, attackSpeedScale);

                            if (contacts.Count == 0)
                            {
                                _swingAnim.Activate(baseSwingVis, miningAttackId);
                                _onMiningLimbSwingVisual?.Invoke(1.0f, miningAttackId);
                                _soundService?.Play(GameSoundId.PlayerSwing);
                            }
                            else
                            {
                                var primary = contacts[0];
                                var reachForStop = Math.Max(0.2f, ComputeWeaponReachTiles(swingCtx));
                                var impactStopFactor = Math.Clamp(
                                    contactResolution.ImpactAlongFacingTiles / reachForStop, 0.05f, 1f);
                                _lastReachTilesForStop = reachForStop;
                                _lastImpactStopFactor = impactStopFactor;
                                _lastImpactAlongFacingTiles = contactResolution.ImpactAlongFacingTiles;
                                _lastGripWorldX = contactResolution.GripWorldX;
                                _lastGripWorldY = contactResolution.GripWorldY;
                                _lastPrimaryImpactX = primary.ImpactX;
                                _lastPrimaryImpactY = primary.ImpactY;
                                var (effectiveDmg, _) = ExecuteOrchestratedSwing(
                                    swingCtx, primary.ScreenTileX, primary.ScreenTileY, underground,
                                    contactResolution.SelectedContactPartId, impactStopFactor, miningAttackId);
                                _soundService?.Play(GameSoundId.PlayerSwing);

                                if (effectiveDmg <= 0)
                                {
                                    _soundService?.Play(GameSoundId.WeaponMiss);
                                }
                                else
                                {
                                    ApplyDigDamageToContacts(
                                        contacts,
                                        effectiveDmg,
                                        underground,
                                        contactResolution.GripWorldX,
                                        contactResolution.GripWorldY);
                                }
                            }
                        }
                    }
                }
            }
        }
        else
        {
            DigCooldown = 0f;
        }
    }

    /// <summary>Per-frame underground mining: weapon OBB vs tiles, interrupt on first hit.</summary>
    public void TickUndergroundMiningSwing(float deltaSeconds, CreatureLimbRenderer? limbRenderer, float weaponLengthForeshorteningScale)
    {
        _ = deltaSeconds;
        if (_undergroundSession is null)
            return;

        var session = _undergroundSession;

        if (limbRenderer is null || !limbRenderer.IsActionSwingActive)
        {
            _undergroundSession = null;
            return;
        }

        if (session.Phase == UndergroundMiningSwingPhase.Recovering)
            return;

        if (!limbRenderer.TryGetActionSwingNormalizedTime(out var normalizedTime))
            return;

        var contactResolution = SampleUndergroundWeaponContacts(
            session, weaponLengthForeshorteningScale, normalizedTime);
        if (contactResolution.Contacts.Count == 0)
            return;

        session.DamageResolved = true;
        var primary = contactResolution.Contacts[0];

        _lastReachTilesForStop = Math.Max(0.2f, ComputeWeaponReachTiles(ToSwingContext(session)));
        _lastImpactAlongFacingTiles = contactResolution.ImpactAlongFacingTiles;
        _lastGripWorldX = contactResolution.GripWorldX;
        _lastGripWorldY = contactResolution.GripWorldY;
        _lastPrimaryImpactX = primary.ImpactX;
        _lastPrimaryImpactY = primary.ImpactY;
        _lastImpactStopFactor = normalizedTime;

        limbRenderer.InterruptMiningSwingForWallHit(session.MiningAttackId);
        session.Phase = UndergroundMiningSwingPhase.Recovering;

        var swingCtx = ToSwingContext(session);
        var (effectiveDmg, _) = ExecuteOrchestratedSwing(
            swingCtx,
            primary.ScreenTileX,
            primary.ScreenTileY,
            underground: true,
            contactResolution.SelectedContactPartId,
            impactStopFactor: 1f,
            session.MiningAttackId,
            activatePresentation: false);

        _soundService?.Play(GameSoundId.PlayerSwing);
        if (effectiveDmg <= 0)
            _soundService?.Play(GameSoundId.WeaponMiss);
        else
        {
            _soundService?.Play(GameSoundId.WeaponHit);
            ApplyDigDamageToContacts(
                contactResolution.Contacts,
                effectiveDmg,
                underground: true,
                contactResolution.GripWorldX,
                contactResolution.GripWorldY);
        }
    }

    private void StartUndergroundMiningSwing(SwingContext swingCtx, AttackId miningAttackId, float attackSpeedScale)
    {
        if (swingCtx.Character is null || swingCtx.Weapon is null || swingCtx.Wielder is null)
            return;

        _undergroundSession = new UndergroundMiningSwingSession
        {
            Phase = UndergroundMiningSwingPhase.Striking,
            MiningAttackId = miningAttackId,
            AttackSpeedScale = attackSpeedScale,
            Character = swingCtx.Character,
            Weapon = swingCtx.Weapon,
            Wielder = swingCtx.Wielder,
            Interval = swingCtx.Interval,
            GripStyle = swingCtx.GripStyle,
            ParticipatingHandCount = swingCtx.ParticipatingHandCount,
            DamageResolved = false
        };

        var baseSwingVis = ComputeMiningSwingVisualSeconds(swingCtx, miningAttackId, attackSpeedScale);
        _swingAnim.Activate(baseSwingVis, miningAttackId);
        _onMiningLimbSwingStarted?.Invoke(miningAttackId);
        _soundService?.Play(GameSoundId.PlayerSwing);
    }

    private void ApplyDigDamageToContacts(
        List<MiningTileContact> contacts,
        double effectiveDmg,
        bool underground,
        float erosionSourceAbsX,
        float erosionSourceAbsY)
    {
        var totalWeight = 0;
        foreach (var c in contacts)
            totalWeight += c.HitCount;
        totalWeight = Math.Max(1, totalWeight);

        foreach (var c in contacts)
        {
            var weightedDamage = effectiveDmg * c.HitCount / totalWeight;
            if (weightedDamage <= 0)
                continue;

            var oreRes = ResolveOreResistance(c.ScreenTileX, c.ScreenTileY, underground);
            var result = underground
                ? _sessionController.TryDigVoxelAt(c.ScreenTileX, c.ScreenTileY, weightedDamage, oreRes)
                : _sessionController.TryDigSurfaceTile(c.ScreenTileX, c.ScreenTileY, weightedDamage, oreRes);
            HandleMineResult(result, erosionSourceAbsX, erosionSourceAbsY);
        }
    }

    private static SwingContext ToSwingContext(UndergroundMiningSwingSession session) =>
        new()
        {
            HasWeapon = true,
            Interval = session.Interval,
            FallbackDamage = 0,
            Character = session.Character,
            Weapon = session.Weapon,
            Wielder = session.Wielder,
            GripStyle = session.GripStyle,
            ParticipatingHandCount = session.ParticipatingHandCount
        };

    private MiningContactResolution SampleUndergroundWeaponContacts(
        UndergroundMiningSwingSession session,
        float weaponLengthForeshorteningScale,
        float normalizedSwingTime01)
    {
        var swingCtx = ToSwingContext(session);
        return CollectMiningContacts(
            swingCtx,
            underground: true,
            hoverTile: default,
            session.MiningAttackId,
            weaponLengthForeshorteningScale,
            normalizedSwingTime01);
    }

    public void ShowNoWeaponMessage()
    {
        if (NoWeaponMessageCooldown > 0f) return;
        NoWeaponMessageCooldown = 1.5f;
        var screenX = Screen.Width * 0.5f;
        var screenY = Screen.Height * 0.4f;
        _floatingTextMgr.Spawn("Need a weapon to mine!",
            new Vector2(screenX, screenY), lifetime: 1.5f, driftLeft: false);
    }

    /// <summary>Exposes a minimal weapon resolve for door-attack callers in the scene.</summary>
    public (double Damage, bool HasWeapon) ResolveMiningSwingPublic()
    {
        var r = ResolveMiningSwing();
        return (r.Damage, r.HasWeapon);
    }

    // â”€â”€ Private helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private void HandleMineResult(MineVoxelResult result, float erosionSourceAbsX, float erosionSourceAbsY)
    {
        if (!result.Success) return;

        var tileSize = _sessionController.Session.Config.SegmentSizeTiles; // not pixel size â€” use cameraPx indirectly
        // floating text position is computed relative to canvas; pass raw tile coords
        // (the scene's _tileSize and _cameraPx are not available here; use screen-centre fallback)
        var hpText = result.VoxelBroken ? "0" : $"{result.RemainingHp:F0}";
        _floatingTextMgr.Spawn(hpText,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.45f), lifetime: 1.0f);

        // Every hit removes volume and yields material (dimension-based mining)
        var resultForVisuals = result;
        if (result.RemovedVolume > 0)
        {
            var jitteredVolume = MiningVolumeVariation.ApplyJitter(result.RemovedVolume, _depositRng);
            resultForVisuals = result with { RemovedVolume = jitteredVolume };
        }

        var operationSide = RecordErosionProgress(resultForVisuals, erosionSourceAbsX, erosionSourceAbsY);

        if (result.RemovedVolume > 0)
            DepositMinedMaterial(resultForVisuals);
    }

    private readonly record struct MiningTileContact(
        int ScreenTileX,
        int ScreenTileY,
        float ImpactX,
        float ImpactY,
        int HitCount,
        float Distance,
        EntityId? ContactPartId);

    private readonly record struct MiningContactResolution(
        List<MiningTileContact> Contacts,
        EntityId? SelectedContactPartId,
        bool SelectedPartFinishing,
        float GripWorldX,
        float GripWorldY,
        float ImpactAlongFacingTiles);

    private readonly record struct MiningTileDebugHit(
        long TileX,
        long TileY,
        EntityId PartId,
        bool IsFinishing);

    internal readonly record struct MiningRaySample(
        long AbsX,
        long AbsY,
        float ImpactX,
        float ImpactY,
        int HitCount,
        float Distance);

    private readonly record struct MiningRayTrace(
        float StartX,
        float StartY,
        float EndX,
        float EndY,
        bool Hit,
        long HitTileX,
        long HitTileY);

    private readonly record struct WeaponTileContactCandidate(
        EntityId PartId,
        long TileX,
        long TileY,
        float ImpactX,
        float ImpactY,
        float ProjectedDistance,
        bool IsFinishing,
        bool IsStructural);

    public string GetMiningDebugSummary()
    {
        if (!ShowRaycastDebug)
            return string.Empty;
        var partLine = !_lastSelectedContactPartId.HasValue
            ? "  MiningHitPart: none"
            : $"  MiningHitPart: {_lastSelectedContactPartId.Value} ({(_lastSelectedContactPartWasFinishing ? "finishing" : "structural")})";
        var wallLine =
            $"  MiningWall: OBB melee hitboxes (WeaponMeleeHitboxBuilder) vs solid dig tiles | gripAlongFacing={_lastImpactAlongFacingTiles:F2} reach={_lastReachTilesForStop:F2} stopFactor={_lastImpactStopFactor:F2}";
        return partLine + " |" + wallLine;
    }

    public void SetRaycastDebugEnabled(bool enabled)
    {
        ShowRaycastDebug = enabled;
        if (!enabled)
        {
            _lastMiningRayTraces.Clear();
            _lastMiningRayContacts.Clear();
        }
    }

    public void DrawRaycastDebug(SpriteBatch sb, Texture2D px, Vector2 origin, float tileSize)
    {
        if (!ShowRaycastDebug)
            return;

        var seg = _sessionController.World.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;

        foreach (var hitbox in _lastMiningWeaponHitboxes)
        {
            var cx = hitbox.CenterX - segOffsetX;
            var cy = hitbox.CenterY - segOffsetY;
            var center = new Vector2(origin.X + cx * tileSize, origin.Y + cy * tileSize);
            var halfWidthPx = Math.Max(1f, hitbox.HalfWidth * tileSize);
            var halfDepthPx = Math.Max(1f, hitbox.HalfDepth * tileSize);
            var isSelected = _lastSelectedContactPartId.HasValue && _lastSelectedContactPartId.Value == hitbox.PartId;
            var color = isSelected
                ? Color.Magenta
                : (_lastSelectedContactPartWasFinishing ? Color.Orange : Color.CornflowerBlue);
            DrawObbOutline(sb, px, center, halfWidthPx, halfDepthPx, hitbox.RotationRadians, color, 1f);
        }

        foreach (var tileHit in _lastMiningTileHits)
        {
            var localX = tileHit.TileX - segOffsetX;
            var localY = tileHit.TileY - segOffsetY;
            var hitRect = new Rectangle(
                (int)(origin.X + localX * tileSize),
                (int)(origin.Y + localY * tileSize),
                Math.Max(1, (int)tileSize),
                Math.Max(1, (int)tileSize));
            DrawRectOutline(sb, px, hitRect, tileHit.IsFinishing ? Color.Gold : Color.YellowGreen, 1);
        }

        var gripLx = _lastGripWorldX - segOffsetX;
        var gripLy = _lastGripWorldY - segOffsetY;
        var impactLx = _lastPrimaryImpactX - segOffsetX;
        var impactLy = _lastPrimaryImpactY - segOffsetY;
        var gripScr = new Vector2(origin.X + gripLx * tileSize, origin.Y + gripLy * tileSize);
        var impactScr = new Vector2(origin.X + impactLx * tileSize, origin.Y + impactLy * tileSize);
        DrawLine(sb, px, gripScr, impactScr, Color.White, 2f);
        var nmSq = (_lastPrimaryImpactX - _lastGripWorldX) * (_lastPrimaryImpactX - _lastGripWorldX)
            + (_lastPrimaryImpactY - _lastGripWorldY) * (_lastPrimaryImpactY - _lastGripWorldY);
        if (nmSq > 1e-6f)
        {
            var nmx = (_lastPrimaryImpactX - _lastGripWorldX) / MathF.Sqrt(nmSq);
            var nmy = (_lastPrimaryImpactY - _lastGripWorldY) / MathF.Sqrt(nmSq);
            var tip = new Vector2(impactScr.X + nmx * tileSize * 0.35f, impactScr.Y + nmy * tileSize * 0.35f);
            DrawLine(sb, px, impactScr, tip, new Color(255, 105, 180), 2f);
        }

        foreach (var ray in _lastMiningRayTraces)
        {
            var startLocalX = ray.StartX - segOffsetX;
            var startLocalY = ray.StartY - segOffsetY;
            var endLocalX = ray.EndX - segOffsetX;
            var endLocalY = ray.EndY - segOffsetY;
            var start = new Vector2(origin.X + startLocalX * tileSize, origin.Y + startLocalY * tileSize);
            var end = new Vector2(origin.X + endLocalX * tileSize, origin.Y + endLocalY * tileSize);
            DrawLine(sb, px, start, end, ray.Hit ? Color.LimeGreen : Color.Cyan * 0.65f, ray.Hit ? 2f : 1f);
            if (ray.Hit)
            {
                var hitLocalX = ray.HitTileX - segOffsetX;
                var hitLocalY = ray.HitTileY - segOffsetY;
                var hitRect = new Rectangle(
                    (int)(origin.X + hitLocalX * tileSize),
                    (int)(origin.Y + hitLocalY * tileSize),
                    Math.Max(1, (int)tileSize),
                    Math.Max(1, (int)tileSize));
                DrawRectOutline(sb, px, hitRect, Color.Yellow, 1);
            }
        }

        foreach (var contact in _lastMiningRayContacts)
        {
            var localX = contact.ImpactX - segOffsetX;
            var localY = contact.ImpactY - segOffsetY;
            var p = new Vector2(
                origin.X + localX * tileSize,
                origin.Y + localY * tileSize);
            var marker = new Rectangle((int)p.X - 2, (int)p.Y - 2, 4, 4);
            sb.Draw(px, marker, Color.OrangeRed);
        }
    }

    private MiningContactResolution CollectMiningContacts(
        SwingContext ctx,
        bool underground,
        (int X, int Y) hoverTile,
        AttackId miningAttackId = AttackId.MiningAngled,
        float? liveWeaponLengthScale = null,
        float? normalizedSwingTime01 = null)
    {
        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + world.Player.Y);
        var facing = _sessionController.FacingAngle;
        var forward = new Vector2(MathF.Sin(facing), -MathF.Cos(facing));
        var segOffsetX = seg.SegX * segSize;
        var segOffsetY = seg.SegY * segSize;

        if (!underground)
        {
            float gx = playerAbsX, gy = playerAbsY;
            if (ctx.Character is not null && _tryGetWeaponGripWorldTiles is not null)
            {
                var g = _tryGetWeaponGripWorldTiles(ctx.Character, playerAbsX, playerAbsY, segOffsetX, segOffsetY, facing);
                if (g.Success)
                {
                    gx = g.GripX;
                    gy = g.GripY;
                }
            }

            var ix = hoverTile.X + 0.5f;
            var iy = hoverTile.Y + 0.5f;
            var along = (ix - gx) * forward.X + (iy - gy) * forward.Y;
            along = Math.Max(0.08f, along);
            return new MiningContactResolution(
                [new MiningTileContact(hoverTile.X, hoverTile.Y, ix, iy, 1, 0f, null)],
                SelectedContactPartId: null,
                SelectedPartFinishing: false,
                gx,
                gy,
                along);
        }

        var reachTiles = ComputeWeaponReachTiles(ctx);

        var absZ = (long)Math.Round(_sessionController.ZSlice * segSize);
        var digState = _sessionController.CurrentDigState;
        if (digState is null)
            return new MiningContactResolution([], null, false, 0f, 0f, 0f);

        _lastSelectedContactPartId = null;
        _lastSelectedContactPartWasFinishing = false;
        _lastMiningRayTraces.Clear();
        _lastMiningRayContacts.Clear();
        _lastMiningWeaponHitboxes.Clear();
        _lastMiningTileHits.Clear();

        if (ctx.Weapon is null || ctx.Character is null || _definitionStore is null)
            return new MiningContactResolution([], null, false, 0f, 0f, 0f);

        var swingScript = AttackMotionScripts.Get(miningAttackId);
        var phase = swingScript.Phases[0];
        var originX = playerAbsX;
        var originY = playerAbsY;
        if (_tryGetWeaponGripWorldTiles is not null)
        {
            var grip = _tryGetWeaponGripWorldTiles(
                ctx.Character,
                playerAbsX,
                playerAbsY,
                segOffsetX,
                segOffsetY,
                facing);
            if (grip.Success)
            {
                originX = grip.GripX;
                originY = grip.GripY;
            }
        }

        // Scale OBB length to match the visual foreshortening at impact: cos(arm pitch at impact).
        // Uses the single per-segment pitch constant so the OBB shrinks proportionally to
        // how foreshortened the arm appears without collapsing to zero.
        float impactArmPitch = miningAttackId == AttackId.MiningOverhead
            ? SwingClipFactory.MiningOverheadImpactArmPitchRad
            : SwingClipFactory.MiningAngledImpactArmPitchRad;
        float impactPoseScale = MathF.Max(MathF.Cos(MathF.Abs(impactArmPitch)), 0f);
        float weaponLengthScale = liveWeaponLengthScale.HasValue && normalizedSwingTime01.HasValue
            ? MiningSwingWallStop.ComputeWeaponLengthScaleForSwingContact(
                miningAttackId, normalizedSwingTime01.Value, liveWeaponLengthScale.Value)
            : liveWeaponLengthScale.HasValue
                ? Math.Clamp(liveWeaponLengthScale.Value, 0.12f, 1f)
                : impactPoseScale;

        var hitboxes = WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            ctx.Weapon,
            originX,
            originY,
            facing,
            reachTiles,
            phase.Shape,
            phase.Geometry,
            _definitionStore,
            weaponLengthScale);
        if (ShowRaycastDebug)
            _lastMiningWeaponHitboxes.AddRange(hitboxes);

        var finishingParts = new HashSet<EntityId>();
        var structuralParts = new HashSet<EntityId>();
        foreach (var part in ctx.Weapon.Parts.Values)
        {
            if (!_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                continue;
            if (partDef.Category == PartCategory.Finishing)
                finishingParts.Add(part.PartId);
            else if (partDef.Category == PartCategory.Structural)
                structuralParts.Add(part.PartId);
        }

        var candidates = ResolveWeaponTileContactCandidates(
            hitboxes,
            forward,
            (x, y) => !digState.IsDug(x, y, absZ),
            finishingParts,
            structuralParts,
            ShowRaycastDebug ? _lastMiningTileHits : null);
        if (candidates.Count == 0)
            return new MiningContactResolution([], null, false, originX, originY, 0f);

        var selectedPart = SelectPreferredCollidingPart(candidates);
        _lastSelectedContactPartId = selectedPart.PartId;
        _lastSelectedContactPartWasFinishing = selectedPart.IsFinishing;

        var byTile = new Dictionary<(long X, long Y), MiningTileContact>();
        foreach (var c in candidates)
        {
            var key = (c.TileX, c.TileY);
            if (byTile.TryGetValue(key, out var existing))
            {
                byTile[key] = existing with { HitCount = existing.HitCount + 1 };
            }
            else
            {
                var screenX = (int)(c.TileX - segOffsetX);
                var screenY = (int)(c.TileY - segOffsetY);
                byTile[key] = new MiningTileContact(screenX, screenY, c.ImpactX, c.ImpactY, 1, c.ProjectedDistance, selectedPart.PartId);
            }
        }

        var contacts = byTile.Values.ToList();
        contacts.Sort((a, b) =>
        {
            var distCmp = a.Distance.CompareTo(b.Distance);
            if (distCmp != 0) return distCmp;
            var countCmp = b.HitCount.CompareTo(a.HitCount);
            if (countCmp != 0) return countCmp;
            var xCmp = a.ScreenTileX.CompareTo(b.ScreenTileX);
            return xCmp != 0 ? xCmp : a.ScreenTileY.CompareTo(b.ScreenTileY);
        });

        var primaryContact = contacts[0];
        var alongFacing = (primaryContact.ImpactX - originX) * forward.X + (primaryContact.ImpactY - originY) * forward.Y;
        alongFacing = Math.Max(0.08f, alongFacing);

        if (ShowRaycastDebug)
        {
            foreach (var c in contacts)
                _lastMiningRayContacts.Add(new MiningRaySample(0, 0, c.ImpactX, c.ImpactY, c.HitCount, c.Distance));
            _lastGripWorldX = originX;
            _lastGripWorldY = originY;
            _lastPrimaryImpactX = primaryContact.ImpactX;
            _lastPrimaryImpactY = primaryContact.ImpactY;
            _lastImpactAlongFacingTiles = alongFacing;
        }

        return new MiningContactResolution(contacts, selectedPart.PartId, selectedPart.IsFinishing, originX, originY, alongFacing);
    }

    private static List<WeaponTileContactCandidate> ResolveWeaponTileContactCandidates(
        IReadOnlyList<MeleeWeaponPartHitbox> hitboxes,
        Vector2 forward,
        Func<long, long, bool> isBlockingTile,
        IReadOnlySet<EntityId> finishingParts,
        IReadOnlySet<EntityId> structuralParts,
        List<MiningTileDebugHit>? debugHits)
    {
        var candidates = new List<WeaponTileContactCandidate>(16);
        if (hitboxes.Count == 0)
            return candidates;

        var axis = forward;
        if (axis.LengthSquared() <= 1e-6f)
            axis = new Vector2(0f, -1f);
        else
            axis.Normalize();

        var minProjected = float.MaxValue;
        foreach (var part in hitboxes)
        {
            var partMinX = (long)Math.Floor(part.CenterX - part.HalfWidth - 1f);
            var partMaxX = (long)Math.Ceiling(part.CenterX + part.HalfWidth + 1f);
            var partMinY = (long)Math.Floor(part.CenterY - part.HalfWidth - 1f);
            var partMaxY = (long)Math.Ceiling(part.CenterY + part.HalfWidth + 1f);

            var isFinishing = finishingParts.Contains(part.PartId);
            var isStructural = structuralParts.Contains(part.PartId);
            for (var ty = partMinY; ty <= partMaxY; ty++)
            for (var tx = partMinX; tx <= partMaxX; tx++)
            {
                if (!isBlockingTile(tx, ty))
                    continue;

                var tileCx = tx + 0.5f;
                var tileCy = ty + 0.5f;
                if (!ObbCollision2D.Intersects(
                        part.CenterX,
                        part.CenterY,
                        part.HalfWidth,
                        part.HalfDepth,
                        part.RotationRadians,
                        tileCx,
                        tileCy,
                        0.5f,
                        0.5f,
                        0f))
                    continue;

                var dx = tileCx - part.CenterX;
                var dy = tileCy - part.CenterY;
                var projected = dx * axis.X + dy * axis.Y;
                if (projected < minProjected)
                    minProjected = projected;

                // ImpactX/Y are tile-centre world coords (collision probe), not the miner position.
                candidates.Add(new WeaponTileContactCandidate(
                    part.PartId,
                    tx,
                    ty,
                    tileCx,
                    tileCy,
                    projected,
                    isFinishing && !isStructural,
                    isStructural));
            }
        }

        if (candidates.Count == 0)
            return candidates;

        // Strict stop at first wall impact: keep only nearest contact depth (with small seam tolerance).
        const float seamTolerance = 0.35f;
        var firstWave = new List<WeaponTileContactCandidate>(candidates.Count);
        foreach (var c in candidates)
        {
            if (c.ProjectedDistance <= minProjected + seamTolerance)
                firstWave.Add(c);
        }

        if (debugHits is not null)
        {
            debugHits.Clear();
            foreach (var c in firstWave)
                debugHits.Add(new MiningTileDebugHit(c.TileX, c.TileY, c.PartId, c.IsFinishing));
        }

        return firstWave;
    }

    internal static List<(EntityId PartId, long TileX, long TileY, bool IsFinishing, bool IsStructural, float ProjectedDistance)> ResolveWeaponTileContactsForTest(
        IReadOnlyList<MeleeWeaponPartHitbox> hitboxes,
        Vector2 forward,
        Func<long, long, bool> isBlockingTile,
        IReadOnlySet<EntityId> finishingParts,
        IReadOnlySet<EntityId> structuralParts)
    {
        var resolved = ResolveWeaponTileContactCandidates(
            hitboxes,
            forward,
            isBlockingTile,
            finishingParts,
            structuralParts,
            debugHits: null);
        var rows = new List<(EntityId, long, long, bool, bool, float)>(resolved.Count);
        foreach (var r in resolved)
            rows.Add((r.PartId, r.TileX, r.TileY, r.IsFinishing, r.IsStructural, r.ProjectedDistance));
        return rows;
    }

    private static (EntityId PartId, bool IsFinishing) SelectPreferredCollidingPart(
        IReadOnlyList<WeaponTileContactCandidate> candidates)
    {
        if (candidates.Count == 0)
            return (default, false);

        WeaponTileContactCandidate? bestFinishing = null;
        WeaponTileContactCandidate? bestStructural = null;
        foreach (var c in candidates)
        {
            if (c.IsFinishing)
            {
                if (!bestFinishing.HasValue
                    || c.ProjectedDistance < bestFinishing.Value.ProjectedDistance
                    || (Math.Abs(c.ProjectedDistance - bestFinishing.Value.ProjectedDistance) <= 1e-4f && c.PartId.Value < bestFinishing.Value.PartId.Value))
                    bestFinishing = c;
                continue;
            }

            if (!c.IsStructural)
                continue;

            if (!bestStructural.HasValue
                || c.ProjectedDistance < bestStructural.Value.ProjectedDistance
                || (Math.Abs(c.ProjectedDistance - bestStructural.Value.ProjectedDistance) <= 1e-4f && c.PartId.Value < bestStructural.Value.PartId.Value))
                bestStructural = c;
        }

        if (bestFinishing.HasValue)
            return (bestFinishing.Value.PartId, true);
        if (bestStructural.HasValue)
            return (bestStructural.Value.PartId, false);

        var fallback = candidates
            .OrderBy(c => c.ProjectedDistance)
            .ThenBy(c => c.PartId.Value)
            .First();
        return (fallback.PartId, fallback.IsFinishing);
    }

    internal static (EntityId PartId, bool IsFinishing) SelectPreferredCollidingPartForTest(
        IReadOnlyList<(EntityId PartId, long TileX, long TileY, bool IsFinishing, bool IsStructural, float ProjectedDistance)> candidates)
    {
        var internalCandidates = new List<WeaponTileContactCandidate>(candidates.Count);
        foreach (var c in candidates)
            internalCandidates.Add(new WeaponTileContactCandidate(c.PartId, c.TileX, c.TileY, c.TileX + 0.5f, c.TileY + 0.5f, c.ProjectedDistance, c.IsFinishing, c.IsStructural));
        return SelectPreferredCollidingPart(internalCandidates);
    }

    internal static AttackId ResolveMiningAttackId(PlayerSwingKind selectedSwing) =>
        PlayerSwingCatalog.GetMiningAttackId(selectedSwing);

    internal static int ComputeAdaptiveRayCountForTest(float reachTiles) => ComputeAdaptiveRayCount(reachTiles);

    private static int ComputeAdaptiveRayCount(float reachTiles)
    {
        if (reachTiles < 1.4f) return 5;
        if (reachTiles < 2.4f) return 7;
        if (reachTiles < 3.4f) return 9;
        return 11;
    }

    internal static float ComputeAdaptiveFanHalfAngleDegForTest(float reachTiles) => ComputeAdaptiveFanHalfAngleDeg(reachTiles);

    private static float ComputeAdaptiveFanHalfAngleDeg(float reachTiles)
    {
        if (reachTiles < 1.4f) return 10f;
        if (reachTiles < 2.4f) return 14f;
        if (reachTiles < 3.4f) return 18f;
        return 22f;
    }

    private static float ComputeWeaponReachTiles(SwingContext ctx)
    {
        if (ctx.Weapon is null || ctx.Weapon.Parts.Count == 0)
            return 1.5f;

        var metres = 0.0;
        foreach (var part in ctx.Weapon.Parts.Values)
            metres += Math.Max(0.0, part.Height);
        var tiles = (float)(metres / WorldLayoutConstants.DefinitionMetresPerWorldTile);
        return Math.Clamp(tiles, 1.0f, 6.0f);
    }

    private readonly record struct RayVoxelHit(long AbsX, long AbsY, float ImpactX, float ImpactY, float Distance);

    internal static List<MiningRaySample> SampleMiningContactsForTest(
        float originX,
        float originY,
        Vector2 forward,
        float reachTiles,
        int? rayCountOverride,
        Func<long, long, bool> isBlocking)
        => SampleMiningContacts(originX, originY, forward, reachTiles, rayCountOverride, isBlocking, rayTraceSink: null);

    private static List<MiningRaySample> SampleMiningContacts(
        float originX,
        float originY,
        Vector2 forward,
        float reachTiles,
        int? rayCountOverride,
        Func<long, long, bool> isBlocking,
        List<MiningRayTrace>? rayTraceSink)
    {
        rayTraceSink?.Clear();
        var dir = forward;
        if (dir.LengthSquared() < 1e-6f)
            dir = new Vector2(0f, -1f);
        else
            dir.Normalize();

        var rayCount = rayCountOverride.GetValueOrDefault(ComputeAdaptiveRayCount(reachTiles));
        rayCount = Math.Max(1, rayCount);
        var fanHalfAngleDeg = ComputeAdaptiveFanHalfAngleDeg(reachTiles);
        var maxDistance = Math.Max(1.0f, reachTiles);
        const float rayStep = 0.08f;
        const float minDistance = 0.28f;

        var byTile = new Dictionary<(long X, long Y), MiningRaySample>();
        for (var i = 0; i < rayCount; i++)
        {
            var t = rayCount == 1 ? 0.5f : i / (float)(rayCount - 1);
            var angleOffset = MathHelper.Lerp(-fanHalfAngleDeg, fanHalfAngleDeg, t) * (MathF.PI / 180f);
            var rayDir = Rotate(dir, angleOffset);
            if (rayDir.LengthSquared() < 1e-6f)
                continue;
            rayDir.Normalize();

            var hit = TraceFirstBlockingVoxel(originX, originY, rayDir, minDistance, maxDistance, rayStep, isBlocking);
            if (!hit.HasValue)
            {
                var missEnd = new Vector2(originX, originY) + rayDir * maxDistance;
                rayTraceSink?.Add(new MiningRayTrace(originX, originY, missEnd.X, missEnd.Y, false, 0, 0));
                continue;
            }

            var h = hit.Value;
            rayTraceSink?.Add(new MiningRayTrace(originX, originY, h.ImpactX, h.ImpactY, true, h.AbsX, h.AbsY));
            var key = (h.AbsX, h.AbsY);
            if (byTile.TryGetValue(key, out var existing))
            {
                byTile[key] = existing with { HitCount = existing.HitCount + 1 };
            }
            else
            {
                byTile[key] = new MiningRaySample(h.AbsX, h.AbsY, h.ImpactX, h.ImpactY, 1, h.Distance);
            }
        }

        var ordered = byTile.Values.ToList();
        ordered.Sort((a, b) =>
        {
            var countCmp = b.HitCount.CompareTo(a.HitCount);
            if (countCmp != 0) return countCmp;
            var distCmp = a.Distance.CompareTo(b.Distance);
            if (distCmp != 0) return distCmp;
            var xCmp = a.AbsX.CompareTo(b.AbsX);
            return xCmp != 0 ? xCmp : a.AbsY.CompareTo(b.AbsY);
        });
        return ordered;
    }

    private static RayVoxelHit? TraceFirstBlockingVoxel(
        float originX,
        float originY,
        Vector2 dir,
        float minDistance,
        float maxDistance,
        float rayStep,
        Func<long, long, bool> isBlocking)
    {
        var lastX = long.MinValue;
        var lastY = long.MinValue;
        for (var d = minDistance; d <= maxDistance; d += rayStep)
        {
            var px = originX + dir.X * d;
            var py = originY + dir.Y * d;
            var tileX = (long)Math.Floor(px);
            var tileY = (long)Math.Floor(py);
            if (tileX == lastX && tileY == lastY)
                continue;

            lastX = tileX;
            lastY = tileY;
            if (!isBlocking(tileX, tileY))
                continue;

            return new RayVoxelHit(tileX, tileY, px, py, d);
        }

        return null;
    }

    private static Vector2 Rotate(Vector2 v, float radians)
    {
        var c = MathF.Cos(radians);
        var s = MathF.Sin(radians);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    private static void DrawLine(SpriteBatch sb, Texture2D px, Vector2 start, Vector2 end, Color color, float thickness)
    {
        var delta = end - start;
        var length = delta.Length();
        if (length <= 1e-4f)
            return;

        var rotation = MathF.Atan2(delta.Y, delta.X);
        var rect = new Rectangle((int)start.X, (int)start.Y, Math.Max(1, (int)length), Math.Max(1, (int)thickness));
        sb.Draw(px, rect, null, color, rotation, Vector2.Zero, SpriteEffects.None, 0f);
    }

    private static void DrawRectOutline(SpriteBatch sb, Texture2D px, Rectangle r, Color color, int thickness)
    {
        if (r.Width <= 0 || r.Height <= 0)
            return;

        sb.Draw(px, new Rectangle(r.X, r.Y, r.Width, thickness), color);
        sb.Draw(px, new Rectangle(r.X, r.Bottom - thickness, r.Width, thickness), color);
        sb.Draw(px, new Rectangle(r.X, r.Y, thickness, r.Height), color);
        sb.Draw(px, new Rectangle(r.Right - thickness, r.Y, thickness, r.Height), color);
    }

    private static void DrawObbOutline(
        SpriteBatch sb,
        Texture2D px,
        Vector2 center,
        float halfWidthPx,
        float halfDepthPx,
        float rotationRadians,
        Color color,
        float thickness)
    {
        var ux = new Vector2(MathF.Cos(rotationRadians), MathF.Sin(rotationRadians));
        var uy = new Vector2(-ux.Y, ux.X);
        var p0 = center + ux * halfWidthPx + uy * halfDepthPx;
        var p1 = center - ux * halfWidthPx + uy * halfDepthPx;
        var p2 = center - ux * halfWidthPx - uy * halfDepthPx;
        var p3 = center + ux * halfWidthPx - uy * halfDepthPx;
        DrawLine(sb, px, p0, p1, color, thickness);
        DrawLine(sb, px, p1, p2, color, thickness);
        DrawLine(sb, px, p2, p3, color, thickness);
        DrawLine(sb, px, p3, p0, color, thickness);
    }

    private VoxelErosionSide RecordErosionProgress(MineVoxelResult result, float playerAbsX, float playerAbsY)
    {
        var side = ResolveErosionSide(playerAbsX, playerAbsY, result.AbsX, result.AbsY);
        if (result.RemovedVolume <= 0 || result.VoxelBroken)
            return side;

        var centerX = result.AbsX + 0.5f;
        var centerY = result.AbsY + 0.5f;
        var request = new ErosionOperationRequest(
            AbsX: result.AbsX,
            AbsY: result.AbsY,
            AbsZ: result.AbsZ,
            RemovedVolume: result.RemovedVolume,
            Face: ErosionFace.Horizontal8,
            Mode: ErosionOperationMode.FrontierBiased,
            MaxStamps: 16,
            Reverse: false,
            DirectionX: playerAbsX - centerX,
            DirectionY: playerAbsY - centerY);

        _sessionController.TryGetVoxelErosionState(result.AbsX, result.AbsY, result.AbsZ, out var existing);
        var built = ErosionMaskOperationBuilder.BuildMask(
            request,
            existing,
            GameSessionController.ErosionMaskResolutionPixels,
            GameSessionController.GetChunkEmissionQuantumVolumeForMiningVisuals(),
            _erosionStampMasks,
            ErosionStampMaskSize,
            _erosionStampRng);

        var cappedDelta = CapDeltaByCurrentHp(
            built.MaskBits,
            existing,
            result.AbsX,
            result.AbsY,
            result.AbsZ,
            GameSessionController.ErosionMaskResolutionPixels);

        _sessionController.ApplyVoxelErosionMask(
            result.AbsX, result.AbsY, result.AbsZ,
            GameSessionController.ErosionMaskResolutionPixels,
            GameSessionController.ErosionMaskResolutionPixels,
            cappedDelta);
        return built.PrimarySide;
    }

    internal static VoxelErosionSide ResolveErosionSide(float playerAbsX, float playerAbsY, long voxelAbsX, long voxelAbsY)
    {
        var centerX = voxelAbsX + 0.5f;
        var centerY = voxelAbsY + 0.5f;
        var dx = playerAbsX - centerX;
        var dy = playerAbsY - centerY;
        return ResolveErosionSideFromVector(dx, dy);
    }

    private const int ErosionStampMaskSize = 48;
    private const int ErosionStampVariants = 8;
    private static readonly byte[][] _erosionStampMasks =
        ProceduralSplatMaskFactory.BuildAlphaMasks(ErosionStampMaskSize, ErosionStampVariants);
    private static readonly System.Random _erosionStampRng = new();

    internal static VoxelErosionSide ResolveErosionSideFromVector(float dx, float dy)
    {
        var absDx = Math.Abs(dx);
        var absDy = Math.Abs(dy);
        if (absDx < 1e-5f && absDy < 1e-5f)
            return VoxelErosionSide.South;

        const float tan22_5 = 0.41421356f;
        const float tan67_5 = 2.41421356f;
        if (absDy <= absDx * tan22_5)
            return dx >= 0 ? VoxelErosionSide.East : VoxelErosionSide.West;
        if (absDy >= absDx * tan67_5)
            return dy >= 0 ? VoxelErosionSide.South : VoxelErosionSide.North;
        if (dx >= 0 && dy < 0) return VoxelErosionSide.NorthEast;
        if (dx >= 0 && dy >= 0) return VoxelErosionSide.SouthEast;
        if (dx < 0 && dy >= 0) return VoxelErosionSide.SouthWest;
        return VoxelErosionSide.NorthWest;
    }

    private readonly record struct ErosionMaskBuildResult(
        byte[] MaskBits,
        VoxelErosionSide PrimarySide);

    private static class ErosionMaskOperationBuilder
    {
        public static ErosionMaskBuildResult BuildMask(
            ErosionOperationRequest request,
            VoxelErosionState? existing,
            int maskSize,
            double quantum,
            byte[][] stampMasks,
            int stampMaskSize,
            System.Random rng)
        {
            var side = ResolveSideForRequest(request);
            var packedSize = VoxelErosionState.PackedByteCount(maskSize, maskSize);
            var deltaBits = new byte[packedSize];
            if (request.RemovedVolume <= 0.0)
                return new ErosionMaskBuildResult(deltaBits, side);

            var filled = BuildFilledMap(maskSize, existing);
            var stampCount = Math.Max(1, (int)Math.Round(request.RemovedVolume / Math.Max(quantum, 1e-12)));
            stampCount = Math.Min(stampCount, Math.Max(1, request.MaxStamps));
            var perStampVolume = request.RemovedVolume / stampCount;
            var sideMetres = Math.Cbrt(Math.Max(0.0, perStampVolume));
            var tileFraction = sideMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile;
            var stampDiameter = Math.Clamp((int)Math.Round(maskSize * tileFraction), 2, maskSize);

            if (request.Mode == ErosionOperationMode.InstantDestroy)
            {
                for (var y = 0; y < maskSize; y++)
                for (var x = 0; x < maskSize; x++)
                {
                    if (!filled[y * maskSize + x])
                        VoxelErosionState.SetRemoved(deltaBits, maskSize, x, y);
                }

                return new ErosionMaskBuildResult(deltaBits, side);
            }

            for (var i = 0; i < stampCount; i++)
            {
                var center = PickStampCenter(maskSize, filled, request.Mode, side, rng);
                if (center.X < 0)
                    break;

                var variant = rng.Next(stampMasks.Length);
                BlitStampIntoDeltaMask(
                    deltaBits,
                    filled,
                    maskSize,
                    stampMasks[variant],
                    stampMaskSize,
                    center.X,
                    center.Y,
                    stampDiameter,
                    request.Reverse);
            }

            return new ErosionMaskBuildResult(deltaBits, side);
        }

        private static VoxelErosionSide ResolveSideForRequest(ErosionOperationRequest request)
            => request.DirectionX.HasValue && request.DirectionY.HasValue
                ? ResolveErosionSideFromVector(request.DirectionX.Value, request.DirectionY.Value)
                : VoxelErosionSide.South;

        private static bool[] BuildFilledMap(int size, VoxelErosionState? existing)
        {
            var filled = new bool[size * size];
            if (existing is null || existing.Width <= 0 || existing.Height <= 0 || existing.MaskBits.Length == 0)
                return filled;

            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var mx = x * existing.Width / size;
                var my = y * existing.Height / size;
                filled[y * size + x] = VoxelErosionState.IsRemoved(existing.MaskBits, existing.Width, mx, my);
            }

            return filled;
        }

        private static Point PickStampCenter(int size, bool[] filled, ErosionOperationMode mode, VoxelErosionSide side, System.Random rng)
        {
            var frontier = new List<Point>(size);
            var fallbackSideBand = new List<Point>(size);
            var all = new List<Point>(size * size);
            var removedCount = 0;
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                if (filled[y * size + x])
                {
                    removedCount++;
                    continue;
                }

                all.Add(new Point(x, y));
                if (IsInSideBand(x, y, size, side, Math.Max(1, size / 5)))
                    fallbackSideBand.Add(new Point(x, y));
                if (IsFrontierSolid(x, y, size, filled))
                    frontier.Add(new Point(x, y));
            }

            List<Point> pool;
            switch (mode)
            {
                case ErosionOperationMode.InteriorAllowed:
                    pool = all;
                    break;
                case ErosionOperationMode.FrontierOnly:
                    pool = frontier.Count > 0 ? frontier : fallbackSideBand;
                    break;
                default:
                    pool = frontier.Count > 0 ? frontier : fallbackSideBand;
                    break;
            }

            if (pool.Count == 0)
                return new Point(-1, -1);

            if (mode == ErosionOperationMode.FrontierBiased)
            {
                // Constrain early progression tightly to the mined side, then gradually widen inward.
                var fillRatio = (float)removedCount / Math.Max(1, size * size);
                var sideDepth = Math.Clamp((int)Math.Round(size * (0.15f + fillRatio * 0.75f)), 1, size);
                var sideFrontier = new List<Point>(pool.Count);
                foreach (var p in pool)
                {
                    if (IsInSideBand(p.X, p.Y, size, side, sideDepth))
                        sideFrontier.Add(p);
                }

                if (sideFrontier.Count > 0)
                    pool = sideFrontier;

                var normal = GetSideUnitVector(side);
                var center = size * 0.5f;
                var weights = new float[pool.Count];
                var totalWeight = 0f;
                for (var i = 0; i < pool.Count; i++)
                {
                    var p = pool[i];
                    var vx = p.X + 0.5f - center;
                    var vy = p.Y + 0.5f - center;
                    var dot = vx * normal.X + vy * normal.Y;
                    var normalized = dot / Math.Max(1f, center);
                    var w = Math.Clamp(1.0f + normalized, 0.2f, 2.4f);
                    weights[i] = w;
                    totalWeight += w;
                }

                if (totalWeight <= 1e-6f)
                    return pool[rng.Next(pool.Count)];

                var roll = (float)rng.NextDouble() * totalWeight;
                for (var i = 0; i < pool.Count; i++)
                {
                    roll -= weights[i];
                    if (roll <= 0f)
                        return pool[i];
                }

                return pool[^1];
            }

            return pool[rng.Next(pool.Count)];
        }

        private static bool IsInSideBand(int x, int y, int size, VoxelErosionSide side, int depth)
        {
            var eastMinX = size - depth;
            var westMaxX = depth - 1;
            var southMinY = size - depth;
            var northMaxY = depth - 1;
            return side switch
            {
                VoxelErosionSide.North => y <= northMaxY,
                VoxelErosionSide.NorthEast => x >= eastMinX && y <= northMaxY,
                VoxelErosionSide.East => x >= eastMinX,
                VoxelErosionSide.SouthEast => x >= eastMinX && y >= southMinY,
                VoxelErosionSide.South => y >= southMinY,
                VoxelErosionSide.SouthWest => x <= westMaxX && y >= southMinY,
                VoxelErosionSide.West => x <= westMaxX,
                VoxelErosionSide.NorthWest => x <= westMaxX && y <= northMaxY,
                _ => false
            };
        }

        private static bool IsFrontierSolid(int x, int y, int size, bool[] filled)
        {
            if (filled[y * size + x])
                return false;

            for (var oy = -1; oy <= 1; oy++)
            for (var ox = -1; ox <= 1; ox++)
            {
                if (ox == 0 && oy == 0)
                    continue;

                var nx = x + ox;
                var ny = y + oy;
                if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                    return true;
                if (filled[ny * size + nx])
                    return true;
            }

            return false;
        }

        private static void BlitStampIntoDeltaMask(
            byte[] deltaBits,
            bool[] filled,
            int destSize,
            byte[] stampAlpha,
            int stampSize,
            int centerX,
            int centerY,
            int targetDiameter,
            bool reverse)
        {
            var targetSize = Math.Max(1, targetDiameter);
            var half = targetSize / 2;
            var startX = centerX - half;
            var startY = centerY - half;
            for (var y = 0; y < targetSize; y++)
            for (var x = 0; x < targetSize; x++)
            {
                var dx = startX + x;
                var dy = startY + y;
                if (dx < 0 || dy < 0 || dx >= destSize || dy >= destSize)
                    continue;

                var sx = x * stampSize / targetSize;
                var sy = y * stampSize / targetSize;
                if (stampAlpha[sy * stampSize + sx] == 0)
                    continue;

                var idx = dy * destSize + dx;
                if (!reverse)
                {
                    if (filled[idx])
                        continue;
                    if (VoxelErosionState.SetRemoved(deltaBits, destSize, dx, dy))
                        filled[idx] = true;
                }
                else
                {
                    if (!filled[idx])
                        continue;
                    if (VoxelErosionState.SetRemoved(deltaBits, destSize, dx, dy))
                        filled[idx] = false;
                }
            }
        }
    }

    internal static byte[] BuildErosionDeltaForTest(
        ErosionOperationRequest request,
        VoxelErosionState? existing,
        int maskSize,
        double quantum,
        int randomSeed = 123,
        byte[][]? stampMasks = null,
        int? stampMaskSize = null)
    {
        var rng = new System.Random(randomSeed);
        var masks = stampMasks ?? ProceduralSplatMaskFactory.BuildAlphaMasks(ErosionStampMaskSize, ErosionStampVariants);
        var maskSizePx = stampMaskSize ?? ErosionStampMaskSize;
        return ErosionMaskOperationBuilder.BuildMask(
            request,
            existing,
            maskSize,
            quantum,
            masks,
            maskSizePx,
            rng).MaskBits;
    }

    private byte[] CapDeltaByCurrentHp(
        byte[] deltaBits,
        VoxelErosionState? existing,
        long absX,
        long absY,
        long absZ,
        int maskSize)
    {
        var hpFraction = _sessionController.GetVoxelHpFraction(absX, absY, absZ);
        if (hpFraction <= 0.0)
            return deltaBits;

        var totalPixels = maskSize * maskSize;
        var existingRemoved = Math.Clamp(existing?.RemovedPixelCount ?? 0, 0, totalPixels);

        // Keep at least one solid pixel while voxel HP is still above zero.
        var capFraction = Math.Clamp(1.0 - hpFraction + 0.01, 0.0, 0.999);
        var maxRemovedWhileAlive = Math.Min(totalPixels - 1, (int)Math.Floor(totalPixels * capFraction));
        if (existingRemoved >= maxRemovedWhileAlive)
            return new byte[deltaBits.Length];

        var remainingBudget = maxRemovedWhileAlive - existingRemoved;
        var capped = new byte[deltaBits.Length];
        var added = 0;
        for (var y = 0; y < maskSize; y++)
        for (var x = 0; x < maskSize; x++)
        {
            if (!VoxelErosionState.IsRemoved(deltaBits, maskSize, x, y))
                continue;

            if (added >= remainingBudget)
                continue;

            if (VoxelErosionState.SetRemoved(capped, maskSize, x, y))
                added++;
        }

        return capped;
    }

    private static readonly System.Random _depositRng = new();

    private void DepositMinedMaterial(MineVoxelResult result)
    {
        if (_miningYield is null) return;
        var chunk = _miningYield.CreateChunkYield(result);
        if (chunk is null) return;

        var digState = _sessionController.CurrentDigState;
        if (digState is null)
        {
            _characterService.AddResourceChunkToCurrentCharacter(chunk);
            return;
        }

        var world = _sessionController.World;
        var seg = world.Player.Position.Segment;
        var segSize = _sessionController.Session.Config.SegmentSizeTiles;
        var playerAbsX = (float)(seg.SegX * segSize + world.Player.X);
        var playerAbsY = (float)(seg.SegY * segSize + world.Player.Y);
        var chunkWorldPos = ComputeChunkScatterPosition(
            _depositRng,
            playerAbsX,
            playerAbsY,
            result.AbsZ,
            digState);
        chunk.X = chunkWorldPos.X;
        chunk.Y = chunkWorldPos.Y;
        chunk.Z = (float)result.AbsZ;
        chunk.IsActive = true;
        digState.ResourceChunks.Add(chunk);
    }

    internal static bool IsWalkableFloorTile(CelestialBodyState digState, long tileX, long tileY, long absZ)
        => digState.IsDug(tileX, tileY, absZ)
           && !digState.IsStairs(tileX, tileY, absZ)
           && !digState.IsShaft(tileX, tileY, absZ);

    internal const float ChunkScatterBaseRadiusTiles = 1.5f;
    internal const float ChunkScatterRadiusMinFactor = 0.75f;
    internal const float ChunkScatterRadiusMaxFactor = 1.25f;
    internal const float ChunkScatterMaxRadiusTiles = ChunkScatterBaseRadiusTiles * ChunkScatterRadiusMaxFactor;
    private const int ChunkScatterMaxAttempts = 32;
    private const float ChunkScatterTileCenterJitter = 0.1f;

    internal static Vector2 ComputeChunkScatterPosition(
        System.Random rng,
        float playerAbsX,
        float playerAbsY,
        long absZ,
        CelestialBodyState digState,
        int? maxAttemptsOverride = null)
    {
        var radius = ChunkScatterBaseRadiusTiles * (
            ChunkScatterRadiusMinFactor
            + (float)rng.NextDouble() * (ChunkScatterRadiusMaxFactor - ChunkScatterRadiusMinFactor));

        var maxAttempts = maxAttemptsOverride ?? ChunkScatterMaxAttempts;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var angle = (float)(rng.NextDouble() * Math.PI * 2.0);
            var distance = MathF.Sqrt((float)rng.NextDouble()) * radius;
            var x = playerAbsX + MathF.Cos(angle) * distance;
            var y = playerAbsY + MathF.Sin(angle) * distance;
            var tileX = (long)Math.Floor(x);
            var tileY = (long)Math.Floor(y);
            if (IsWalkableFloorTile(digState, tileX, tileY, absZ))
                return new Vector2(x, y);
        }

        var playerTileX = (long)Math.Floor(playerAbsX);
        var playerTileY = (long)Math.Floor(playerAbsY);
        if (IsWalkableFloorTile(digState, playerTileX, playerTileY, absZ))
        {
            var jitter = ChunkScatterTileCenterJitter;
            return new Vector2(
                playerTileX + 0.5f + ((float)rng.NextDouble() * 2f - 1f) * jitter,
                playerTileY + 0.5f + ((float)rng.NextDouble() * 2f - 1f) * jitter);
        }

        return new Vector2(playerAbsX, playerAbsY);
    }

    private static Vector2 GetSideUnitVector(VoxelErosionSide side)
        => side switch
        {
            VoxelErosionSide.North => new Vector2(0f, -1f),
            VoxelErosionSide.NorthEast => Vector2.Normalize(new Vector2(1f, -1f)),
            VoxelErosionSide.East => new Vector2(1f, 0f),
            VoxelErosionSide.SouthEast => Vector2.Normalize(new Vector2(1f, 1f)),
            VoxelErosionSide.South => new Vector2(0f, 1f),
            VoxelErosionSide.SouthWest => Vector2.Normalize(new Vector2(-1f, 1f)),
            VoxelErosionSide.West => new Vector2(-1f, 0f),
            VoxelErosionSide.NorthWest => Vector2.Normalize(new Vector2(-1f, -1f)),
            _ => new Vector2(0f, 1f)
        };

    private (double Damage, float Interval, bool HasWeapon) ResolveMiningSwing()
    {
        if (_combatDamage is null || _definitionStore is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: services not initialised");
            return (0, 0.15f, false);
        }

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: no current character");
            return (0, 0.15f, false);
        }

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
        {
            System.Diagnostics.Debug.WriteLine("ResolveMiningSwing: no weapon in MainHand slot");
            return (0, 0.15f, false);
        }

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null)
        {
            System.Diagnostics.Debug.WriteLine($"ResolveMiningSwing: weapon item {weaponId.Value} not found in item storage");
            return (0, 0.15f, false);
        }

        var wielder = character;
        var injStr = _sessionController.GetPlayerInjuryModifiers().StrengthMultiplier;
        var damage = _combatDamage.ComputeSwingDamage(weapon, wielder, injStr);
        var interval = _combatDamage.ComputeSwingInterval(weapon, wielder);
        System.Diagnostics.Debug.WriteLine($"ResolveMiningSwing: damage={damage:F2} interval={interval:F3}");
        return (damage, interval, true);
    }

    private double ResolveOreResistance(int tileX, int tileY, bool underground)
    {
        if (_combatDamage is null)
            throw new InvalidOperationException("MiningDamageService is not initialised.");
        var materialId = _sessionController.PeekMaterialAt(tileX, tileY, underground);
        if (materialId == default)
            throw new InvalidOperationException($"Missing material id for dig target ({tileX},{tileY}) underground={underground}.");
        return _combatDamage.ComputeOreResistance(materialId);
    }

    private SwingContext PrepareSwingContext(bool underground)
    {
        if (_combatDamage is null || _definitionStore is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var character = _characterService.GetCurrentCharacter();
        if (character is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var weaponId = character.MainHandItemId;
        if (weaponId is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var weapon = _characterService.GetItem(weaponId.Value);
        if (weapon is null)
            return new SwingContext { HasWeapon = false, Interval = 0.15f };

        var wielder = character;
        var injStr = _sessionController.GetPlayerInjuryModifiers().StrengthMultiplier;
        var damage = _combatDamage.ComputeSwingDamage(weapon, wielder, injStr);
        var interval = _combatDamage.ComputeSwingInterval(weapon, wielder);
        // Injury: slower attack rate (longer interval), not less damage
        var injAtk = _sessionController.GetPlayerInjuryAttackSpeedMultiplier();
        interval = interval / MathF.Max(injAtk, 0.1f);
        interval = MathF.Max(0.08f, interval);

        var gripAssessment = _gripAssessment?.Assess(character, weapon);
        var gripStyle = gripAssessment?.Style ?? GripStyle.OneHandMedium;
        var handCount = Math.Max(1, gripAssessment?.ParticipatingHandSideIndexes.Count ?? 1);

        return new SwingContext
        {
            HasWeapon = true,
            Interval = interval,
            FallbackDamage = damage,
            Character = character,
            Weapon = weapon,
            Wielder = wielder,
            GripStyle = gripStyle,
            ParticipatingHandCount = handCount
        };
    }

    private static float ComputeMiningSwingVisualSeconds(SwingContext ctx, AttackId miningAttackId, float attackSpeedScale) =>
        SwingMotionDuration.ComputeMiningPresentationSeconds(
            miningAttackId,
            ctx.GripStyle,
            ctx.ParticipatingHandCount) / attackSpeedScale;

    private static float ComputeMiningDigCooldown(SwingContext ctx, AttackId miningAttackId, float attackSpeedScale) =>
        SwingMotionDuration.ComputeMiningDigCooldownSeconds(
            ctx.Interval,
            miningAttackId,
            attackSpeedScale,
            ctx.GripStyle,
            ctx.ParticipatingHandCount);

    private (double EffectiveDamage, double OreResistance) ExecuteOrchestratedSwing(
        SwingContext ctx, int tileX, int tileY, bool underground, EntityId? forcedContactPartId, float impactStopFactor,
        AttackId miningAttackId = AttackId.MiningAngled,
        bool activatePresentation = true)
    {
        var oreRes = ResolveOreResistance(tileX, tileY, underground);

        if (_combatOrchestrator is null || ctx.Character is null || ctx.Weapon is null || ctx.Wielder is null)
            throw new InvalidOperationException("Mining swing orchestrator context is not fully initialised.");
        if (_combatDamage is null)
            throw new InvalidOperationException("MiningDamageService is not initialised.");

        var materialId = _sessionController.PeekMaterialAt(tileX, tileY, underground);
        if (materialId == default)
            throw new InvalidOperationException($"Missing material id for orchestrated swing target ({tileX},{tileY}) underground={underground}.");
        var hardness = _combatDamage.GetOreHardness(materialId);

        var injStr = _sessionController.GetPlayerInjuryModifiers().StrengthMultiplier;
        var request = new MiningSwingRequest(
            ctx.Wielder,
            ctx.Weapon,
            materialId,
            hardness,
            Tick: Environment.TickCount64,
            InjuryStrengthMultiplier: injStr,
            ForcedContactPartId: forcedContactPartId);

        var swingResult = _combatOrchestrator.ExecuteSwing(request);

        ctx.Character.StaminaCurrent = swingResult.UpdatedWielder.StaminaCurrent;
        ctx.Character.LifeforceCurrent = swingResult.UpdatedWielder.LifeforceCurrent;
        _characterService.ItemStorage.StoreItem(swingResult.UpdatedWeapon);

        if (!swingResult.Succeeded)
        {
            var blockMsg = swingResult.BlockReason switch
            {
                SwingBlockReason.WeaponBroken => "Weapon broken!",
                SwingBlockReason.HandlingTooLow => "Can't control weapon!",
                SwingBlockReason.InsufficientStamina => "Too exhausted!",
                _ => "Can't swing!"
            };
            ShowSwingFloatingText(blockMsg, Color.OrangeRed);
            return (0, oreRes);
        }

        if (activatePresentation)
        {
            var attackSpeedScale = MathF.Max(_sessionController.GetPlayerInjuryAttackSpeedMultiplier(), 0.1f);
            var vis = ComputeMiningSwingVisualSeconds(ctx, miningAttackId, attackSpeedScale);
            vis *= Math.Clamp(impactStopFactor, 0.05f, 1f);
            _swingAnim.Activate(vis, miningAttackId);
            _onMiningLimbSwingVisual?.Invoke(impactStopFactor, miningAttackId);
        }

        if (swingResult.WeaponBroken)
        {
            ShowSwingFloatingText("Weapon broken!", Color.Red);
            _invalidateWeaponCache();
        }
        else if (swingResult.PartsDetached.Count > 0)
        {
            ShowSwingFloatingText($"Part detached! ({swingResult.PartsDetached.Count})", Color.Orange);
            SpawnDroppedParts(swingResult.DetachedPartSnapshots);
            _invalidateWeaponCache();
        }
        else if (swingResult.WeaponConditionAfter < 0.25 && swingResult.WeaponConditionBefore >= 0.25)
        {
            ShowSwingFloatingText("Weapon critical!", Color.OrangeRed);
        }
        else if (swingResult.WeaponConditionAfter < 0.5 && swingResult.WeaponConditionBefore >= 0.5)
        {
            ShowSwingFloatingText("Weapon damaged", Color.Yellow);
        }

        ProcessSwingEvents(swingResult.Events);

        return (swingResult.EffectiveDamage, oreRes);
    }

    private void ProcessSwingEvents(IReadOnlyList<IGameEvent> events)
    {
        foreach (var evt in events)
        {
            switch (evt.EventType)
            {
                case "PART_SPENT":       ShowSwingFloatingText("Blade dulled!", Color.Orange); break;
                case "ITEM_BROKEN":      ShowSwingFloatingText("Weapon broken!", Color.Red); break;
                case "JOINT_FAILED":     ShowSwingFloatingText("Part detached!", Color.Orange); break;
                case "INSTABILITY_CRITICAL":  ShowSwingFloatingText("Magic unstable!", Color.MediumPurple); break;
                case "INSTABILITY_COLLAPSE":  ShowSwingFloatingText("Magic collapsed!", Color.DarkViolet); break;
                case "MAGIC_EXHAUSTED":  ShowSwingFloatingText("Magic fading!", Color.MediumPurple); break;
                case "CASCADE_DETACH":   ShowSwingFloatingText("Cascade failure!", Color.OrangeRed); break;
            }
        }
    }

    private void ShowSwingFloatingText(string message, Color color)
    {
        _floatingTextMgr.Spawn(message,
            new Vector2(Screen.Width * 0.5f, Screen.Height * 0.35f), lifetime: 1.2f);
    }

    private void SpawnDroppedParts(IReadOnlyList<DetachedPartSnapshot> snapshots)
    {
        if (snapshots.Count == 0 || _definitionStore is null)
            return;

        var dropService = _getDropService?.Invoke();
        if (dropService is null)
            return;

        var rng = new System.Random();
        var baseContext = _getPlayerDropContext();

        foreach (var snap in snapshots)
        {
            var offsetContext = new DropActorContext(
                baseContext.WorldX + (float)(rng.NextDouble() * 2.0 - 1.0) * 1.5f,
                baseContext.WorldY + (float)(rng.NextDouble() * 2.0 - 1.0) * 1.5f,
                baseContext.DepthLevel,
                baseContext.DungeonIndex,
                baseContext.SourceSpeciesId,
                baseContext.Location,
                baseContext.WorldAbsZ);

            var salvageItem = WorldItemPickupService.CreateSalvageItem(snap.Part, _definitionStore);
            _characterService.ItemStorage.StoreItem(salvageItem);
            dropService.DropSalvageItem(salvageItem, offsetContext);
        }
    }

    // â”€â”€ Private context struct â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private readonly struct SwingContext
    {
        public bool HasWeapon { get; init; }
        public float Interval { get; init; }
        public double FallbackDamage { get; init; }
        public Character? Character { get; init; }
        public ItemInstance? Weapon { get; init; }
        public ICreatureStats? Wielder { get; init; }
        public GripStyle GripStyle { get; init; }
        public int ParticipatingHandCount { get; init; }
    }
}
