using System;
using System.Collections;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.BitmapFonts;
using Nez.Particles;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using Clipboard = System.Windows.Forms.Clipboard;
using Label = Nez.UI.Label;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

/// <summary>
/// Interactive tester for Nez <see cref="ParticleEmitter"/> settings with JSON export/import.
/// </summary>
public sealed class ParticleGraphicsTestScene : BaseScene
{
    /// <summary>Fraction of screen width used for the control column (scroll pane).</summary>
    const float LeftColumnWidthFraction = 0.4f;

    static float LeftColumnWidthPixels(float screenWidth) => screenWidth * LeftColumnWidthFraction;

    /// <summary>Stable control column width in pixels (40% of screen, minimum for readability).</summary>
    float LeftColumnOuterWidthPx() => Math.Max(320f, LeftColumnWidthPixels(Screen.Width));

    static readonly FieldInfo? ParticlesField = typeof(ParticleEmitter).GetField(
        "_particles",
        BindingFlags.NonPublic | BindingFlags.Instance);

    readonly Action _onBack;

    readonly ParticleGraphicsTestSettings _settings = new();

    ParticleEmitterConfig _config = new();

    Entity? _emitterEntity;

    ParticleEmitter? _emitter;

    Texture2D? _softCircleTexture;

    /// <summary>Loaded from content; owned by <see cref="Content"/> (do not dispose here).</summary>
    Texture2D? _bloodParticleTexture;

    Entity? _floorEntity;

    SpriteAtlas? _forgeAtlas;

    UICanvas? _canvas;

    Label? _fpsLabel;

    TextField? _jsonField;

    SelectBox<string>? _recipeSelect;

    SelectBox<string>? _blendSelect;

    SelectBox<string>? _emitterTypeSelect;

    SelectBox<string>? _spriteSelect;

    Table? _radialSection;

    GameSkin? _gameSkin;

    int _lastBlendIndex;

    ParticleGraphicsTestSpriteMode _lastSpriteMode = ParticleGraphicsTestSpriteMode.Pixel;

    float _fpsSmoothed = 60f;

    bool _suspendEmitterRefresh;

    public ParticleGraphicsTestScene(Action onBack)
    {
        _onBack = onBack;
    }

    public override void Initialize()
    {
        base.Initialize();

        InitializeMenuScene(Color.White);
        ClearColor = Color.White;

        ParticleGraphicsTestRecipes.Apply(0, _settings);
        _settings.StartPresetIndex = 0;
        _settings.FinishPresetIndex = 0;

        try
        {
            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
        }
        catch (Exception ex)
        {
            Debug.Error($"Forge atlas load failed: {ex.Message}");
        }

        _softCircleTexture = ParticleGraphicsTestSoftCircle.Create(Core.GraphicsDevice);

        try
        {
            _bloodParticleTexture = Content.LoadTexture("Images/Particles/Blood");
        }
        catch (Exception ex)
        {
            Debug.Error($"Blood particle texture load failed: {ex.Message}");
        }

        SetupFloorCollider();

        CreateEmitterEntityAndHudLayout();

        SyncEmitter(forceRebuild: true);
        SetupUi();
    }

    void SetupFloorCollider()
    {
        _floorEntity = CreateEntity("particle-test-floor");
        _floorEntity.Position = new Vector2(Screen.Width * 0.5f, Screen.Height - 40f);
        var floorBox = new BoxCollider(Screen.Width * 0.92f, 48f);
        _floorEntity.AddComponent(floorBox);
    }

    void CreateEmitterEntityAndHudLayout()
    {
        var panel = LeftColumnOuterWidthPx();
        var cx = panel + (Screen.Width - panel) * 0.5f;
        var cy = Screen.Height * 0.48f;

        _emitterEntity = CreateEntity("particle-test-emitter");
        _emitterEntity.Position = new Vector2(cx, cy);
    }

    public override void Update()
    {
        base.Update();

        var dt = Math.Max(Time.DeltaTime, 1e-6f);
        var instFps = 1f / dt;
        _fpsSmoothed = MathHelper.Lerp(_fpsSmoothed, instFps, 0.08f);

        if (_fpsLabel is not null)
        {
            var count = TryGetLiveParticleCount(_emitter);
            _fpsLabel.SetText(
                $"FPS {_fpsSmoothed:0}    Live particles {count}    Max {_settings.MaxParticles}");
        }
    }

    static int TryGetLiveParticleCount(ParticleEmitter? emitter)
    {
        if (emitter is null || ParticlesField is null)
            return 0;
        if (ParticlesField.GetValue(emitter) is IList list)
            return list.Count;
        return 0;
    }

    void SetupUi()
    {
        if (_forgeAtlas is null || _emitterEntity is null)
            return;

        try
        {
            var ui = CreateMenuUi(_forgeAtlas, fontIndex: 2, renderLayer: 999, backgroundTexturePath: "");
            _canvas = ui.Canvas;
            var stage = ui.Stage;
            _gameSkin = ui.Skin as GameSkin ?? new GameSkin();

            var root = new Table();
            root.SetFillParent(true);

            var scrollInner = new Table();
            scrollInner.Top().Left().Defaults().SetAlign(Align.Left).GrowX();

            BuildControls(scrollInner, ui.ButtonStyle);

            var scroll = new ScrollPane(scrollInner, _gameSkin);
            scroll.SetScrollingDisabled(true, false);

            // Fixed pixel width from screen size. Value.PercentWidth() can resolve against an element
            // whose width is not laid out yet, collapsing this column to near zero.
            var leftColumnPx = LeftColumnOuterWidthPx();
            root.Add(scroll).Width(leftColumnPx).SetMinWidth(leftColumnPx).Top().Left().Pad(8);

            var previewPad = new Table();
            previewPad.Add(new Label("( Preview area to the right )", ui.ButtonStyle.Font, new Color(120, 120, 130)))
                .Expand().Center();
            root.Add(previewPad).Expand().Fill();

            stage.AddElement(root);

            var hud = new Table();
            hud.Top().Right().Pad(12).SetFillParent(true);
            _fpsLabel = new Label("FPS --", ui.ButtonStyle.Font, new Color(40, 40, 55));
            hud.Add(_fpsLabel).Right();
            stage.AddElement(hud);

            ApplyResponsiveLayoutForParticleScene(stage);
        }
        catch (Exception ex)
        {
            Debug.Error($"ParticleGraphicsTestScene UI failed: {ex.Message}\n{ex.StackTrace}");
        }
    }

    void ApplyResponsiveLayoutForParticleScene(Stage stage)
    {
        stage.GetRoot().Validate();
    }

    void BuildControls(Table t, TextButtonStyle buttonStyle)
    {
        if (_gameSkin is null)
            return;

        _suspendEmitterRefresh = true;

        var font = buttonStyle.Font ?? GetDefaultFont(2);
        var dim = new Color(60, 60, 75);

        t.Add(new Label("Particle emitter tester", font, dim)).Left().SetPadBottom(6);
        t.Row();
        t.Add(new Label("Changing Emitter type or blend may look chaotic until Reset.", font, new Color(160, 90, 40)))
            .Left().GrowX();
        t.Row();

        var back = new AtlasTextButton("Back to main menu", buttonStyle, Color.Black, new Vector2(2f, 2f), false);
        back.OnClicked += _ => _onBack();
        t.Add(back).Left().SetPadBottom(10);
        t.Row();

        var reset = new AtlasTextButton("Reset particles", buttonStyle, Color.Black, new Vector2(2f, 2f), false);
        reset.OnClicked += _ => SyncEmitter(forceRebuild: false);
        t.Add(reset).Left().SetPadBottom(8);
        t.Row();

        _recipeSelect = new SelectBox<string>(_gameSkin);
        _recipeSelect.SetItems(ParticleGraphicsTestRecipes.Names);
        _recipeSelect.SetSelectedIndex(0);
        _recipeSelect.OnChanged += item =>
        {
            if (_suspendEmitterRefresh)
                return;
            var idx = Array.IndexOf(ParticleGraphicsTestRecipes.Names, item);
            if (idx >= 0)
            {
                ParticleGraphicsTestRecipes.Apply(idx, _settings);
                RefreshUiSelectorsFromSettings();
                SyncEmitter(forceRebuild: true);
            }
        };
        t.Add(new Label("Recipe preset", font, dim)).Left();
        t.Row();
        t.Add(_recipeSelect).Left().GrowX().SetPadBottom(8);
        t.Row();

        _emitterTypeSelect = new SelectBox<string>(_gameSkin);
        _emitterTypeSelect.SetItems("Gravity", "Radial");
        _emitterTypeSelect.OnChanged += item =>
        {
            if (_suspendEmitterRefresh)
                return;
            _settings.EmitterType = item == "Radial"
                ? ParticleEmitterType.Radial
                : ParticleEmitterType.Gravity;
            ToggleRadialVisibility();
            SyncEmitter(forceRebuild: false);
        };
        t.Add(new Label("Emitter type", font, dim)).Left();
        t.Row();
        t.Add(_emitterTypeSelect).Left().GrowX().SetPadBottom(6);
        t.Row();

        _blendSelect = new SelectBox<string>(_gameSkin);
        _blendSelect.SetItems(ParticleGraphicsTestBlendPresets.Names);
        _blendSelect.OnChanged += item =>
        {
            if (_suspendEmitterRefresh)
                return;
            _settings.BlendPresetIndex = Array.IndexOf(ParticleGraphicsTestBlendPresets.Names, item);
            if (_settings.BlendPresetIndex < 0) _settings.BlendPresetIndex = 0;
            SyncEmitter(forceRebuild: true);
        };
        t.Add(new Label("Blend preset", font, dim)).Left();
        t.Row();
        t.Add(_blendSelect).Left().GrowX().SetPadBottom(8);
        t.Row();

        _spriteSelect = new SelectBox<string>(_gameSkin);
        _spriteSelect.SetItems("Pixel", "Soft circle", "Blood");
        _spriteSelect.OnChanged += item =>
        {
            if (_suspendEmitterRefresh)
                return;
            _settings.SpriteMode = item switch
            {
                "Soft circle" => ParticleGraphicsTestSpriteMode.SoftCircle,
                "Blood" => ParticleGraphicsTestSpriteMode.Blood,
                _ => ParticleGraphicsTestSpriteMode.Pixel
            };
            SyncEmitter(forceRebuild: true);
        };
        t.Add(new Label("Particle sprite", font, dim)).Left();
        t.Row();
        t.Add(_spriteSelect).Left().GrowX().SetPadBottom(8);
        t.Row();

        AddSliderRow(t, font, dim, "Emitter visual scale", 0.05f, 4f, 0.02f,
            () => _settings.EmitterVisualScale,
            v => _settings.EmitterVisualScale = v);

        AddSliderRow(t, font, dim, "Emitter offset X", -400f, 400f, 1f,
            () => _settings.LocalOffsetX,
            v => _settings.LocalOffsetX = v);

        AddSliderRow(t, font, dim, "Emitter offset Y", -400f, 400f, 1f,
            () => _settings.LocalOffsetY,
            v => _settings.LocalOffsetY = v);

        AddSliderRow(t, font, dim, "Emission rate", 0f, 400f, 1f,
            () => _settings.EmissionRate,
            v => _settings.EmissionRate = v);

        var durInf = new CheckBox("Infinite emitter duration", _gameSkin);
        durInf.IsChecked = _settings.InfiniteDuration;
        durInf.OnChanged += v =>
        {
            _settings.InfiniteDuration = v;
            SyncEmitter(forceRebuild: false);
        };
        t.Add(durInf).Left().SetPadBottom(4);
        t.Row();

        AddSliderRow(t, font, dim, "Duration sec", 0.02f, 10f, 0.02f,
            () => _settings.DurationSeconds,
            v => _settings.DurationSeconds = v);

        AddSliderRow(t, font, dim, "Max particles", 10f, 500f, 1f,
            () => (float)_settings.MaxParticles,
            v => _settings.MaxParticles = (uint)Math.Clamp((int)Math.Round(v), 10, 5000));

        var simWorld = new CheckBox("Simulate in world space", _gameSkin);
        simWorld.IsChecked = _settings.SimulateInWorldSpace;
        simWorld.OnChanged += v =>
        {
            _settings.SimulateInWorldSpace = v;
            SyncEmitter(forceRebuild: false);
        };
        t.Add(simWorld).Left().SetPadBottom(6);
        t.Row();

        AddSliderRow(t, font, dim, "Spawn spread X", 0f, 120f, 0.5f,
            () => _settings.SourcePositionVarianceX,
            v => _settings.SourcePositionVarianceX = v);

        AddSliderRow(t, font, dim, "Spawn spread Y", 0f, 120f, 0.5f,
            () => _settings.SourcePositionVarianceY,
            v => _settings.SourcePositionVarianceY = v);

        AddSliderRow(t, font, dim, "Speed", 0f, 400f, 1f,
            () => _settings.Speed,
            v => _settings.Speed = v);

        AddSliderRow(t, font, dim, "Speed variance", 0f, 200f, 1f,
            () => _settings.SpeedVariance,
            v => _settings.SpeedVariance = v);

        AddSliderRow(t, font, dim, "Particle lifespan", 0.05f, 5f, 0.01f,
            () => _settings.ParticleLifespan,
            v => _settings.ParticleLifespan = v);

        AddSliderRow(t, font, dim, "Lifespan variance", 0f, 2f, 0.01f,
            () => _settings.ParticleLifespanVariance,
            v => _settings.ParticleLifespanVariance = v);

        AddSliderRow(t, font, dim, "Angle deg", -180f, 180f, 1f,
            () => _settings.AngleDegrees,
            v => _settings.AngleDegrees = v);

        AddSliderRow(t, font, dim, "Angle variance deg", 0f, 180f, 1f,
            () => _settings.AngleVarianceDegrees,
            v => _settings.AngleVarianceDegrees = v);

        AddSliderRow(t, font, dim, "Gravity X", -500f, 500f, 1f,
            () => _settings.GravityX,
            v => _settings.GravityX = v);

        AddSliderRow(t, font, dim, "Gravity Y", -500f, 500f, 1f,
            () => _settings.GravityY,
            v => _settings.GravityY = v);

        AddSliderRow(t, font, dim, "Radial accel", -800f, 800f, 2f,
            () => _settings.RadialAcceleration,
            v => _settings.RadialAcceleration = v);

        AddSliderRow(t, font, dim, "Radial accel var", 0f, 400f, 1f,
            () => _settings.RadialAccelVariance,
            v => _settings.RadialAccelVariance = v);

        AddSliderRow(t, font, dim, "Tangential accel", -800f, 800f, 2f,
            () => _settings.TangentialAcceleration,
            v => _settings.TangentialAcceleration = v);

        AddSliderRow(t, font, dim, "Tangential accel var", 0f, 400f, 1f,
            () => _settings.TangentialAccelVariance,
            v => _settings.TangentialAccelVariance = v);

        t.Add(new Label("Start colour preset", font, dim)).Left();
        t.Row();
        var startPresetRow = new Table();
        for (var i = 0; i < ParticleGraphicsTestPresetColors.Count; i++)
        {
            var idx = i;
            var name = ParticleGraphicsTestPresetColors.Names[i];
            var btn = new AtlasTextButton(name, buttonStyle, Color.Black, new Vector2(1f, 1f), false);
            btn.OnClicked += _ =>
            {
                _settings.StartPresetIndex = idx;
                _settings.ApplyPresetPickRgbOnly();
                SyncEmitter(forceRebuild: false);
            };
            startPresetRow.Add(btn).Pad(2);
            if ((i + 1) % 3 == 0)
                startPresetRow.Row();
        }

        t.Add(startPresetRow).Left().SetPadBottom(6);
        t.Row();

        t.Add(new Label("Finish colour preset", font, dim)).Left();
        t.Row();
        var finishPresetRow = new Table();
        for (var i = 0; i < ParticleGraphicsTestPresetColors.Count; i++)
        {
            var idx = i;
            var name = ParticleGraphicsTestPresetColors.Names[i];
            var btn = new AtlasTextButton(name, buttonStyle, Color.Black, new Vector2(1f, 1f), false);
            btn.OnClicked += _ =>
            {
                _settings.FinishPresetIndex = idx;
                _settings.ApplyPresetPickRgbOnly();
                SyncEmitter(forceRebuild: false);
            };
            finishPresetRow.Add(btn).Pad(2);
            if ((i + 1) % 3 == 0)
                finishPresetRow.Row();
        }

        t.Add(finishPresetRow).Left().SetPadBottom(6);
        t.Row();

        var sameFinish = new CheckBox("Same finish preset as start", _gameSkin);
        sameFinish.IsChecked = _settings.SameFinishAsStart;
        sameFinish.OnChanged += v =>
        {
            _settings.SameFinishAsStart = v;
            _settings.ApplyPresetPickRgbOnly();
            SyncEmitter(forceRebuild: false);
        };
        t.Add(sameFinish).Left().SetPadBottom(8);
        t.Row();

        AddColorVarianceRows(t, font, dim);

        AddSliderRow(t, font, dim, "Base start particle size", 0.2f, 40f, 0.1f,
            () => _settings.BaseStartParticleSize,
            v => _settings.BaseStartParticleSize = v);

        AddSliderRow(t, font, dim, "Base start size variance", 0f, 20f, 0.05f,
            () => _settings.BaseStartParticleSizeVariance,
            v => _settings.BaseStartParticleSizeVariance = v);

        AddSliderRow(t, font, dim, "Base finish particle size", 0.2f, 40f, 0.1f,
            () => _settings.BaseFinishParticleSize,
            v => _settings.BaseFinishParticleSize = v);

        AddSliderRow(t, font, dim, "Base finish size variance", 0f, 20f, 0.05f,
            () => _settings.BaseFinishParticleSizeVariance,
            v => _settings.BaseFinishParticleSizeVariance = v);

        AddSliderRow(t, font, dim, "Rotation start deg", -720f, 720f, 1f,
            () => _settings.RotationStartDegrees,
            v => _settings.RotationStartDegrees = v);

        AddSliderRow(t, font, dim, "Rotation start var deg", 0f, 360f, 1f,
            () => _settings.RotationStartVarianceDegrees,
            v => _settings.RotationStartVarianceDegrees = v);

        AddSliderRow(t, font, dim, "Rotation end deg", -720f, 720f, 1f,
            () => _settings.RotationEndDegrees,
            v => _settings.RotationEndDegrees = v);

        AddSliderRow(t, font, dim, "Rotation end var deg", 0f, 360f, 1f,
            () => _settings.RotationEndVarianceDegrees,
            v => _settings.RotationEndVarianceDegrees = v);

        _radialSection = new Table();
        BuildRadialSection(_radialSection, font, dim);
        t.Add(_radialSection).Left().SetPadBottom(6);
        t.Row();

        ToggleRadialVisibility();

        var colHead = new Label("Collision (demo floor strip active)", font, dim);
        t.Add(colHead).Left().SetPadTop(8);
        t.Row();

        var colEn = new CheckBox("Collision enabled", _gameSkin);
        colEn.IsChecked = _settings.CollisionEnabled;
        colEn.OnChanged += v =>
        {
            _settings.CollisionEnabled = v;
            SyncEmitter(forceRebuild: false);
        };
        t.Add(colEn).Left().SetPadBottom(4);
        t.Row();

        AddSliderRow(t, font, dim, "Collision radius scale", 0.1f, 3f, 0.02f,
            () => _settings.CollisionRadiusScale,
            v => _settings.CollisionRadiusScale = v);

        AddSliderRow(t, font, dim, "Elasticity", 0f, 1f, 0.02f,
            () => _settings.CollisionElasticity,
            v => _settings.CollisionElasticity = v);

        AddSliderRow(t, font, dim, "Friction", 0f, 1f, 0.02f,
            () => _settings.CollisionFriction,
            v => _settings.CollisionFriction = v);

        AddSliderRow(t, font, dim, "Lifetime loss on hit", 0f, 1f, 0.02f,
            () => _settings.CollisionLifetimeLoss,
            v => _settings.CollisionLifetimeLoss = v);

        AddSliderRow(t, font, dim, "Min kill speed sq", 0f, 2500f, 1f,
            () => _settings.CollisionMinKillSpeedSquared,
            v => _settings.CollisionMinKillSpeedSquared = v);

        AddSliderRow(t, font, dim, "Collision gravity X", -800f, 800f, 2f,
            () => _settings.CollisionGravityX,
            v => _settings.CollisionGravityX = v);

        AddSliderRow(t, font, dim, "Collision gravity Y", -800f, 800f, 2f,
            () => _settings.CollisionGravityY,
            v => _settings.CollisionGravityY = v);

        AddSliderRow(t, font, dim, "Collision layer mask", -1f, 255f, 1f,
            () => (float)_settings.CollisionLayersMask,
            v => _settings.CollisionLayersMask = (int)Math.Round(v));

        t.Add(new Label("JSON", font, dim)).Left().SetPadTop(10);
        t.Row();
        _jsonField = new TextField("", _gameSkin);
        _jsonField.SetPreferredWidth(Math.Max(120f, LeftColumnOuterWidthPx() - 24f));
        _jsonField.SetHeight(120);
        t.Add(_jsonField).Left().SetPadBottom(6);
        t.Row();

        var jsonRow = new Table();
        var exportBtn = new AtlasTextButton("Export JSON", buttonStyle, Color.Black, new Vector2(2f, 2f), false);
        exportBtn.OnClicked += _ =>
        {
            try
            {
                var json = ParticleGraphicsTestSerialization.Serialize(_settings);
                _jsonField.SetText(json);
                Clipboard.SetText(json);
            }
            catch (Exception ex)
            {
                Debug.Error(ex.Message);
            }
        };
        var importBtn = new AtlasTextButton("Import JSON", buttonStyle, Color.Black, new Vector2(2f, 2f), false);
        importBtn.OnClicked += _ =>
        {
            try
            {
                var txt = _jsonField.GetText();
                if (string.IsNullOrWhiteSpace(txt))
                    txt = Clipboard.GetText();
                if (string.IsNullOrWhiteSpace(txt))
                    return;
                ParticleGraphicsTestSerialization.DeserializeInto(txt, _settings);
                RefreshUiSelectorsFromSettings();
                SyncEmitter(forceRebuild: true);
            }
            catch (Exception ex)
            {
                Debug.Error($"Import failed: {ex.Message}");
            }
        };
        jsonRow.Add(exportBtn).Pad(4);
        jsonRow.Add(importBtn).Pad(4);
        t.Add(jsonRow).Left();

        _suspendEmitterRefresh = false;
        RefreshUiSelectorsFromSettings();
    }

    void BuildRadialSection(Table t, BitmapFont? font, Color dim)
    {
        if (_gameSkin is null)
            return;

        AddSliderRow(t, font, dim, "Radial max radius", 0f, 400f, 1f,
            () => _settings.RadialMaxRadius,
            v => _settings.RadialMaxRadius = v);

        AddSliderRow(t, font, dim, "Radial max radius var", 0f, 120f, 1f,
            () => _settings.RadialMaxRadiusVariance,
            v => _settings.RadialMaxRadiusVariance = v);

        AddSliderRow(t, font, dim, "Radial min radius", 0f, 400f, 1f,
            () => _settings.RadialMinRadius,
            v => _settings.RadialMinRadius = v);

        AddSliderRow(t, font, dim, "Radial min radius var", 0f, 120f, 1f,
            () => _settings.RadialMinRadiusVariance,
            v => _settings.RadialMinRadiusVariance = v);

        AddSliderRow(t, font, dim, "Rotate per second deg", -1440f, 1440f, 1f,
            () => _settings.RotatePerSecondDegrees,
            v => _settings.RotatePerSecondDegrees = v);

        AddSliderRow(t, font, dim, "Rotate per second var deg", 0f, 720f, 1f,
            () => _settings.RotatePerSecondVarianceDegrees,
            v => _settings.RotatePerSecondVarianceDegrees = v);
    }

    void AddColorVarianceRows(Table t, BitmapFont? font, Color dim)
    {
        AddSliderRow(t, font, dim, "Start colour var R", 0f, 80f, 1f,
            () => _settings.StartColorVariance.R,
            v => _settings.StartColorVariance = new Color((byte)v, _settings.StartColorVariance.G,
                _settings.StartColorVariance.B, _settings.StartColorVariance.A));

        AddSliderRow(t, font, dim, "Start colour var G", 0f, 80f, 1f,
            () => _settings.StartColorVariance.G,
            v => _settings.StartColorVariance = new Color(_settings.StartColorVariance.R,
                (byte)v, _settings.StartColorVariance.B, _settings.StartColorVariance.A));

        AddSliderRow(t, font, dim, "Start colour var B", 0f, 80f, 1f,
            () => _settings.StartColorVariance.B,
            v => _settings.StartColorVariance = new Color(_settings.StartColorVariance.R,
                _settings.StartColorVariance.G, (byte)v, _settings.StartColorVariance.A));

        AddSliderRow(t, font, dim, "Start colour var A", 0f, 120f, 1f,
            () => _settings.StartColorVariance.A,
            v => _settings.StartColorVariance = new Color(_settings.StartColorVariance.R,
                _settings.StartColorVariance.G, _settings.StartColorVariance.B, (byte)v));

        AddSliderRow(t, font, dim, "Finish colour var R", 0f, 80f, 1f,
            () => _settings.FinishColorVariance.R,
            v => _settings.FinishColorVariance = new Color((byte)v, _settings.FinishColorVariance.G,
                _settings.FinishColorVariance.B, _settings.FinishColorVariance.A));

        AddSliderRow(t, font, dim, "Finish colour var G", 0f, 80f, 1f,
            () => _settings.FinishColorVariance.G,
            v => _settings.FinishColorVariance = new Color(_settings.FinishColorVariance.R,
                (byte)v, _settings.FinishColorVariance.B, _settings.FinishColorVariance.A));

        AddSliderRow(t, font, dim, "Finish colour var B", 0f, 80f, 1f,
            () => _settings.FinishColorVariance.B,
            v => _settings.FinishColorVariance = new Color(_settings.FinishColorVariance.R,
                _settings.FinishColorVariance.G, (byte)v, _settings.FinishColorVariance.A));

        AddSliderRow(t, font, dim, "Finish colour var A", 0f, 120f, 1f,
            () => _settings.FinishColorVariance.A,
            v => _settings.FinishColorVariance = new Color(_settings.FinishColorVariance.R,
                _settings.FinishColorVariance.G, _settings.FinishColorVariance.B, (byte)v));
    }

    void ToggleRadialVisibility()
    {
        if (_radialSection is null)
            return;
        var radial = _settings.EmitterType == ParticleEmitterType.Radial;
        _radialSection.SetVisible(radial);
    }

    void RefreshUiSelectorsFromSettings()
    {
        _suspendEmitterRefresh = true;
        try
        {
            _blendSelect?.SetSelectedIndex(Math.Clamp(_settings.BlendPresetIndex, 0,
                ParticleGraphicsTestBlendPresets.Count - 1));

            _emitterTypeSelect?.SetSelectedIndex(_settings.EmitterType == ParticleEmitterType.Radial ? 1 : 0);

            _spriteSelect?.SetSelectedIndex((int)_settings.SpriteMode);
        }
        finally
        {
            _suspendEmitterRefresh = false;
        }

        ToggleRadialVisibility();
    }

    delegate float Getter();

    delegate void Setter(float v);

    void AddSliderRow(Table t, BitmapFont? font, Color dim, string caption, float min, float max, float step,
        Getter get, Setter set)
    {
        if (_gameSkin is null)
            return;

        var style = _gameSkin.Get<SliderStyle>();
        var slider = new Slider(min, max, step, false, style);
        slider.SetValue(get());
        slider.OnChanged += v =>
        {
            set(v);
            if (!_suspendEmitterRefresh)
                SyncEmitter(forceRebuild: NeedsHeavyRebuild());
        };

        t.Add(new Label(caption, font, dim)).Left().GrowX().SetPadBottom(2);
        t.Row();
        t.Add(slider).Left().GrowX().SetMinHeight(22f).SetPadBottom(8);
        t.Row();
    }

    bool NeedsHeavyRebuild()
    {
        return _settings.BlendPresetIndex != _lastBlendIndex
               || _settings.SpriteMode != _lastSpriteMode;
    }

    void AttachSpriteToConfig()
    {
        _config.Sprite = null;
        if (_settings.SpriteMode == ParticleGraphicsTestSpriteMode.SoftCircle && _softCircleTexture is not null)
            _config.Sprite = new Sprite(_softCircleTexture);
        else if (_settings.SpriteMode == ParticleGraphicsTestSpriteMode.Blood && _bloodParticleTexture is not null)
            _config.Sprite = new Sprite(_bloodParticleTexture);
    }

    void SyncEmitter(bool forceRebuild)
    {
        if (_emitterEntity is null)
            return;

        var heavy = forceRebuild || NeedsHeavyRebuild();
        _lastBlendIndex = _settings.BlendPresetIndex;
        _lastSpriteMode = _settings.SpriteMode;

        _settings.ApplyToConfig(_config, _settings.EmitterVisualScale);
        AttachSpriteToConfig();

        if (_emitter is null || heavy)
        {
            if (_emitter is not null)
                _emitterEntity.RemoveComponent(_emitter);

            _emitter = _emitterEntity.AddComponent(new ParticleEmitter(_config, playOnAwake: false));
        }
        else
        {
            _emitter.Clear();
        }

        _emitter.LocalOffset = new Vector2(_settings.LocalOffsetX, _settings.LocalOffsetY);
        _emitter.CollisionConfig.Enabled = _settings.CollisionEnabled;
        _settings.ApplyToCollision(ref _emitter.CollisionConfig);

        _emitter.Play();
    }

    public override void Unload()
    {
        _softCircleTexture?.Dispose();
        _softCircleTexture = null;
        base.Unload();
    }
}
