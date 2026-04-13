using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes;

/// <summary>
/// Arena setup scene — lets the player configure all <see cref="ArenaConfig"/> fields
/// and launch a fight. Follows the same Nez UI patterns as <see cref="DungeonGenerationScene"/>.
/// </summary>
public sealed class ArenaSetupScene : BaseScene
{
    private readonly Action<ArenaConfig> _onFight;
    private readonly Action _onCancel;

    private SpriteAtlas _forgeAtlas;
    private LabelStyle _font22Style;
    private LabelStyle _font28Style;
    private LabelStyle _font48Style;
    private TextButtonStyle _buttonStyle;

    // ── Fight settings ──
    private int _seed;
    private ArenaSeedMode _seedMode = ArenaSeedMode.Reuse;
    private int _roomSize = 20;

    // ── Player settings ──
    private string _playerSpeciesId = "human";
    private double _playerStrength = 10.0;
    private double _playerDexterity = 10.0;
    private double _playerMaxBloodVolume;
    private float _playerHealthRegen = 1f;
    private double _playerStaminaMax = 100.0;
    private string _playerWeaponStructural = "struct_handle";
    private string _playerWeaponFinishing = "finish_blade_short";
    private string _playerWeaponMaterial = "mat_iron";
    private int _playerArmourCoverage = 50;
    private string _playerArmourMaterial = "mat_iron";

    // ── Monster settings ──
    private string _monsterSpeciesId = "orc";
    private MonsterTier _monsterTier = MonsterTier.Normal;
    private float _monsterSpeed = 3f;
    private int _monsterCount = 3;
    private ArenaWeaponMode _monsterWeaponMode = ArenaWeaponMode.Random;
    private string _monsterWeaponStructural = "struct_handle";
    private string _monsterWeaponFinishing = "finish_blade_short";
    private string _monsterWeaponMaterial = "mat_iron";
    private int _monsterArmourCoverage = 50;
    private string _monsterArmourMaterial = "mat_iron";
    private double? _monsterBaseDamageOverride;
    private float? _monsterAttackCooldownOverride;
    private float? _monsterAttackRangeOverride;

    // Species options
    private static readonly string[] SpeciesOptions = { "human", "elf", "dwarf", "orc", "orc_boss" };
    private static readonly string[] StructuralPartOptions = { "struct_handle", "struct_pole_short", "struct_pole_long" };
    private static readonly string[] FinishingPartOptions = { "finish_blade_short", "finish_blade_long", "finish_axe_head", "finish_spear_point" };
    private static readonly string[] MaterialOptions = { "mat_iron", "mat_copper", "mat_bronze" };
    private static readonly string[] SeedModeOptions = { "Reuse", "Increment" };
    private static readonly string[] WeaponModeOptions = { "Random", "Specific" };
    private static readonly string[] TierOptions = { "Normal", "Boss" };

    public ArenaSetupScene(Action<ArenaConfig> onFight, Action onCancel)
    {
        _onFight = onFight ?? throw new ArgumentNullException(nameof(onFight));
        _onCancel = onCancel ?? throw new ArgumentNullException(nameof(onCancel));
        _seed = new System.Random().Next(0, 99999);
    }

    public override void OnStart()
    {
        base.OnStart();
        InitializeMenuScene();

        try
        {
            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
        }
        catch (Exception ex)
        {
            Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
        }

        try
        {
            var font22 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_22.fnt");
            var font28 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_28.fnt");
            var font48 = Content.LoadBitmapFont("Content/Fonts/CormorantBold_48.fnt");

            _font22Style = font22 != null ? new LabelStyle { Font = font22 } : new LabelStyle();
            _font28Style = font28 != null ? new LabelStyle { Font = font28 } : new LabelStyle();
            _font48Style = font48 != null ? new LabelStyle { Font = font48 } : new LabelStyle();
        }
        catch (Exception ex)
        {
            Debug.Error($"Error loading fonts: {ex.Message}");
            _font22Style = new LabelStyle();
            _font28Style = new LabelStyle();
            _font48Style = new LabelStyle();
        }

        SetupUI();
    }

    // ──────────────────────────────────────────────────────────────
    //  UI Layout: left=player config, middle=monster config, right=fight settings
    // ──────────────────────────────────────────────────────────────

    private void SetupUI()
    {
        var ui = CreateMenuUi(_forgeAtlas, fontIndex: 1, renderLayer: 999);
        var stage = ui.Stage;
        var skin = ui.Skin;
        var buttonStyle = ui.ButtonStyle;
        _buttonStyle = buttonStyle;

        var mainBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);

        var mainTable = stage.AddElement(new Table());
        mainTable.SetFillParent(true);
        mainTable.Top().Pad(8).PadLeft(12).PadRight(12);

        // ===== TITLE =====
        var titleRow = new Table();
        titleRow.Add(new Label("ARENA SETUP", _font48Style)).SetExpandX();
        mainTable.Add(titleRow).SetExpandX().Fill();
        mainTable.Row().SetPadTop(4);

        // ===== CONTENT ROW: 3 columns =====
        var contentRow = new Table();

        var leftPanel = CreatePlayerPanel(skin, mainBorder);
        contentRow.Add(leftPanel).SetExpandY().Fill().Width(Value.PercentWidth(0.33f, mainTable));

        var middlePanel = CreateMonsterPanel(skin, mainBorder);
        contentRow.Add(middlePanel).SetExpandY().Fill().Width(Value.PercentWidth(0.33f, mainTable)).SetPadLeft(7);

        var rightPanel = CreateFightPanel(skin, mainBorder);
        contentRow.Add(rightPanel).SetExpandY().Fill().Width(Value.PercentWidth(0.33f, mainTable)).SetPadLeft(7);

        mainTable.Add(contentRow).Expand().Fill();
        mainTable.Row().SetPadTop(7);

        // ===== BUTTON BAR =====
        var buttonBar = new Table();

        var backButton = new AtlasTextButton("Back", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        backButton.SetTextPadding(8f, 2f);
        backButton.OnClicked += _ => _onCancel();
        buttonBar.Add(backButton).SetMinWidth(200).Left().SetPadRight(20);

        var fightButton = new AtlasTextButton("FIGHT!", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        fightButton.SetTextPadding(8f, 2f);
        fightButton.OnClicked += _ => LaunchFight();
        buttonBar.Add(fightButton).SetMinWidth(300).SetExpandX().Right();

        mainTable.Add(buttonBar).SetExpandX().Fill();
    }

    // ──────────────────────────────────────────────────────────────
    //  Player Panel
    // ──────────────────────────────────────────────────────────────

    private Table CreatePlayerPanel(Skin skin, NinePatchDrawable border)
    {
        var scroll = new ScrollPane(null);
        scroll.SetScrollingDisabled(true, false);

        var box = new Table();
        box.Pad(9).PadTop(14);
        if (border != null) box.SetBackground(border);
        box.Top().Left();

        var title = new Label("Player", _font28Style);
        title.SetColor(Color.Gold);
        box.Add(title).Left();
        box.Row().SetPadTop(6);

        var sliderStyle = skin.Get<SliderStyle>();

        AddSelectRow(box, skin, "Species", SpeciesOptions, _playerSpeciesId, v => _playerSpeciesId = v);
        AddSliderRow(box, sliderStyle, "Strength", (int)_playerStrength, 1, 100, v => _playerStrength = v);
        AddSliderRow(box, sliderStyle, "Dexterity", (int)_playerDexterity, 1, 100, v => _playerDexterity = v);
        AddSliderRow(box, sliderStyle, "Blood Vol", (int)_playerMaxBloodVolume, 0, 200, v => _playerMaxBloodVolume = v);
        AddSliderRow(box, sliderStyle, "HP Regen", (int)_playerHealthRegen, 0, 20, v => _playerHealthRegen = v);
        AddSliderRow(box, sliderStyle, "Stamina", (int)_playerStaminaMax, 10, 500, v => _playerStaminaMax = v);

        var weaponTitle = new Label("Weapon", _font28Style);
        weaponTitle.SetColor(Color.Gold);
        box.Add(weaponTitle).Left();
        box.Row().SetPadTop(6);

        AddSelectRow(box, skin, "Structural", StructuralPartOptions, _playerWeaponStructural, v => _playerWeaponStructural = v);
        AddSelectRow(box, skin, "Finishing", FinishingPartOptions, _playerWeaponFinishing, v => _playerWeaponFinishing = v);
        AddSelectRow(box, skin, "Material", MaterialOptions, _playerWeaponMaterial, v => _playerWeaponMaterial = v);

        var armourTitle = new Label("Armour", _font28Style);
        armourTitle.SetColor(Color.Gold);
        box.Add(armourTitle).Left();
        box.Row().SetPadTop(6);

        AddSliderRow(box, sliderStyle, "Coverage %", _playerArmourCoverage, 0, 100, v => _playerArmourCoverage = (int)v);
        AddSelectRow(box, skin, "Material", MaterialOptions, _playerArmourMaterial, v => _playerArmourMaterial = v);

        scroll.SetWidget(box);

        var wrapper = new Table();
        wrapper.Add(scroll).Expand().Fill();
        return wrapper;
    }

    // ──────────────────────────────────────────────────────────────
    //  Monster Panel
    // ──────────────────────────────────────────────────────────────

    private Table CreateMonsterPanel(Skin skin, NinePatchDrawable border)
    {
        var scroll = new ScrollPane(null);
        scroll.SetScrollingDisabled(true, false);

        var box = new Table();
        box.Pad(9).PadTop(14);
        if (border != null) box.SetBackground(border);
        box.Top().Left();

        var title = new Label("Monster", _font28Style);
        title.SetColor(Color.Gold);
        box.Add(title).Left();
        box.Row().SetPadTop(6);

        var sliderStyle = skin.Get<SliderStyle>();

        AddSelectRow(box, skin, "Species", SpeciesOptions, _monsterSpeciesId, v => _monsterSpeciesId = v);
        AddSelectRow(box, skin, "Tier", TierOptions, _monsterTier.ToString(), v => _monsterTier = v == "Boss" ? MonsterTier.Boss : MonsterTier.Normal);
        AddSliderRow(box, sliderStyle, "Speed", (int)_monsterSpeed, 1, 20, v => _monsterSpeed = v);
        AddSliderRow(box, sliderStyle, "Count", _monsterCount, 1, 100, v => _monsterCount = (int)v);

        var weaponTitle = new Label("Weapon", _font28Style);
        weaponTitle.SetColor(Color.Gold);
        box.Add(weaponTitle).Left();
        box.Row().SetPadTop(6);

        AddSelectRow(box, skin, "Mode", WeaponModeOptions, _monsterWeaponMode.ToString(), v => _monsterWeaponMode = v == "Specific" ? ArenaWeaponMode.Specific : ArenaWeaponMode.Random);
        AddSelectRow(box, skin, "Structural", StructuralPartOptions, _monsterWeaponStructural, v => _monsterWeaponStructural = v);
        AddSelectRow(box, skin, "Finishing", FinishingPartOptions, _monsterWeaponFinishing, v => _monsterWeaponFinishing = v);
        AddSelectRow(box, skin, "Material", MaterialOptions, _monsterWeaponMaterial, v => _monsterWeaponMaterial = v);

        var armourTitle = new Label("Armour", _font28Style);
        armourTitle.SetColor(Color.Gold);
        box.Add(armourTitle).Left();
        box.Row().SetPadTop(6);

        AddSliderRow(box, sliderStyle, "Coverage %", _monsterArmourCoverage, 0, 100, v => _monsterArmourCoverage = (int)v);
        AddSelectRow(box, skin, "Material", MaterialOptions, _monsterArmourMaterial, v => _monsterArmourMaterial = v);

        var overridesTitle = new Label("Overrides", _font28Style);
        overridesTitle.SetColor(Color.Gold);
        box.Add(overridesTitle).Left();
        box.Row().SetPadTop(6);

        AddSliderRow(box, sliderStyle, "Base Dmg", 0, 0, 200, v => _monsterBaseDamageOverride = v > 0 ? v : null);
        AddSliderRow(box, sliderStyle, "Atk CD", 0, 0, 50, v => _monsterAttackCooldownOverride = v > 0 ? v / 10f : null, () => v => v == 0 ? "Auto" : (v / 10f).ToString("0.0"));
        AddSliderRow(box, sliderStyle, "Atk Range", 0, 0, 50, v => _monsterAttackRangeOverride = v > 0 ? v / 10f : null, () => v => v == 0 ? "Auto" : (v / 10f).ToString("0.0"));

        scroll.SetWidget(box);

        var wrapper = new Table();
        wrapper.Add(scroll).Expand().Fill();
        return wrapper;
    }

    // ──────────────────────────────────────────────────────────────
    //  Fight Settings Panel
    // ──────────────────────────────────────────────────────────────

    private Table CreateFightPanel(Skin skin, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(9).PadTop(14);
        if (border != null) box.SetBackground(border);
        box.Top().Left();

        var title = new Label("Fight Settings", _font28Style);
        title.SetColor(Color.Gold);
        box.Add(title).Left();
        box.Row().SetPadTop(6);

        var sliderStyle = skin.Get<SliderStyle>();

        AddSliderRow(box, sliderStyle, "Seed", _seed, 0, 99999, v => _seed = (int)v);
        AddSelectRow(box, skin, "Seed Mode", SeedModeOptions, _seedMode.ToString(), v => _seedMode = v == "Increment" ? ArenaSeedMode.Increment : ArenaSeedMode.Reuse);
        AddSliderRow(box, sliderStyle, "Room Size", _roomSize, 10, 60, v => _roomSize = (int)v);

        return box;
    }

    // ──────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────

    private void AddSliderRow(Table parent, SliderStyle sliderStyle, string label, int initialValue, int min, int max, Action<float> onChanged, Func<Func<int, string>> formatterFactory = null)
    {
        var row = new Table();

        var nameLabel = new Label(label + ":", _font22Style);
        nameLabel.SetColor(Color.LightGray);
        row.Add(nameLabel).Width(100).Right().SetPadRight(8);

        var slider = new FineSlider(min, max, sliderStyle, _buttonStyle);
        slider.SetValue(initialValue);
        row.Add(slider).SetExpandX().Fill().SetPadRight(8);

        var formatter = formatterFactory?.Invoke();
        var displayText = formatter != null ? formatter(initialValue) : initialValue.ToString();
        var valueLabel = new Label(displayText, _font22Style);
        valueLabel.SetColor(Color.Yellow);
        row.Add(valueLabel).Width(60).Left();

        slider.OnChanged += value =>
        {
            var intValue = (int)value;
            valueLabel.SetText(formatter != null ? formatter(intValue) : intValue.ToString());
            onChanged(intValue);
        };

        parent.Add(row).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(4);
    }

    private void AddSelectRow(Table parent, Skin skin, string label, string[] options, string selected, Action<string> onChanged)
    {
        var row = new Table();

        var nameLabel = new Label(label + ":", _font22Style);
        nameLabel.SetColor(Color.LightGray);
        row.Add(nameLabel).Width(100).Right().SetPadRight(8);

        var selectBox = new SelectBox<string>(skin);
        selectBox.SetItems(options);

        var selectedIndex = Array.IndexOf(options, selected);
        if (selectedIndex >= 0)
            selectBox.SetSelectedIndex(selectedIndex);

        selectBox.OnChanged = item => onChanged(item);
        row.Add(selectBox).SetMinWidth(200).Left();

        parent.Add(row).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(4);
    }

    // ──────────────────────────────────────────────────────────────
    //  Launch
    // ──────────────────────────────────────────────────────────────

    private void LaunchFight()
    {
        var config = new ArenaConfig(
            Seed: _seed,
            SeedMode: _seedMode,
            RoomSize: _roomSize,
            PlayerSpeciesId: _playerSpeciesId,
            PlayerStrength: _playerStrength,
            PlayerDexterity: _playerDexterity,
            PlayerMaxBloodVolume: _playerMaxBloodVolume,
            PlayerHealthRegen: _playerHealthRegen,
            PlayerStaminaMax: _playerStaminaMax,
            PlayerWeaponStructuralPartId: _playerWeaponStructural,
            PlayerWeaponFinishingPartId: _playerWeaponFinishing,
            PlayerWeaponMaterial: _playerWeaponMaterial,
            PlayerArmourCoveragePercent: _playerArmourCoverage,
            PlayerArmourMaterial: _playerArmourMaterial,
            MonsterSpeciesId: _monsterSpeciesId,
            MonsterTier: _monsterTier,
            MonsterSpeed: _monsterSpeed,
            MonsterCount: _monsterCount,
            MonsterWeaponMode: _monsterWeaponMode,
            MonsterWeaponStructuralPartId: _monsterWeaponStructural,
            MonsterWeaponFinishingPartId: _monsterWeaponFinishing,
            MonsterWeaponMaterial: _monsterWeaponMaterial,
            MonsterArmourCoveragePercent: _monsterArmourCoverage,
            MonsterArmourMaterial: _monsterArmourMaterial,
            MonsterBaseDamageOverride: _monsterBaseDamageOverride,
            MonsterAttackCooldownOverride: _monsterAttackCooldownOverride,
            MonsterAttackRangeOverride: _monsterAttackRangeOverride
        );

        _onFight(config);
    }
}
