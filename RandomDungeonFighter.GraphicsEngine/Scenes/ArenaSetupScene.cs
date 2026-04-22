using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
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
    private readonly IDefinitionStore _definitionStore;
    private readonly IDerivedStatsService _derivedStatsService;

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
    private double _playerStaminaMax = 100.0;
    private string _playerWeaponArchetype = "Short Sword";
    private string _playerWeaponMaterial = "mat_iron";

    // Player armour layer toggles
    private bool _playerTorsoCloth, _playerTorsoLeather, _playerTorsoMetal = true;
    private bool _playerHeadCloth, _playerHeadLeather, _playerHeadMetal = true;
    private bool _playerUpperArmCloth, _playerUpperArmLeather;
    private bool _playerLowerArmCloth, _playerLowerArmLeather;
    private bool _playerUpperLegCloth, _playerUpperLegLeather, _playerUpperLegMetal;
    private bool _playerFootCloth, _playerFootLeather;
    private string _playerClothMaterial = "mat_cloth";
    private string _playerLeatherMaterial = "mat_leather";
    private string _playerMetalMaterial = "mat_iron";

    // ── Monster settings ──
    private string _monsterSpeciesId = "orc";
    private MonsterTier _monsterTier = MonsterTier.Normal;
    private float _monsterSpeed = 3f;
    private int _monsterCount = 3;
    private double _monsterStrength = 10.0;
    private double _monsterDexterity = 10.0;
    private double _monsterMaxBloodVolume;
    private double _monsterStaminaMax = 100.0;
    private float _monsterHealthRegen = 1f;
    private ArenaWeaponMode _monsterWeaponMode = ArenaWeaponMode.Random;
    private string _monsterWeaponArchetype = "Short Sword";
    private string _monsterWeaponMaterial = "mat_iron";

    // Monster armour layer toggles
    private bool _monsterTorsoCloth, _monsterTorsoLeather, _monsterTorsoMetal = true;
    private bool _monsterHeadCloth, _monsterHeadLeather, _monsterHeadMetal = true;
    private bool _monsterUpperArmCloth, _monsterUpperArmLeather;
    private bool _monsterLowerArmCloth, _monsterLowerArmLeather;
    private bool _monsterUpperLegCloth, _monsterUpperLegLeather, _monsterUpperLegMetal;
    private bool _monsterFootCloth, _monsterFootLeather;
    private string _monsterClothMaterial = "mat_cloth";
    private string _monsterLeatherMaterial = "mat_leather";
    private string _monsterMetalMaterial = "mat_iron";

    // Weapon stats display labels
    private Label _playerWeaponStatsLabel;
    private Label _monsterWeaponStatsLabel;

    // Species options
    private static readonly string[] SpeciesOptions = { "human", "elf", "dwarf", "orc", "orc_boss", "orc_spider" };
    private static readonly string[] WeaponArchetypeOptions;
    private static readonly string[] WeaponMaterialOptions = { "mat_iron", "mat_steel", "mat_bronze", "mat_mithril", "mat_blacksteel", "mat_platinum" };
    private static readonly string[] ArmourClothMaterials = { "mat_cloth" };
    private static readonly string[] ArmourLeatherMaterials = { "mat_leather" };
    private static readonly string[] ArmourMetalMaterials = { "mat_iron", "mat_steel", "mat_bronze", "mat_mithril", "mat_blacksteel", "mat_platinum" };
    private static readonly string[] SeedModeOptions = { "Reuse", "Increment" };
    private static readonly string[] WeaponModeOptions = { "Random", "Specific" };
    private static readonly string[] TierOptions = { "Normal", "Boss" };

    static ArenaSetupScene()
    {
        WeaponArchetypeOptions = DefaultWeaponCatalog.GetAllEntries().Select(e => e.DisplayName).ToArray();
    }

    public ArenaSetupScene(
        Action<ArenaConfig> onFight,
        Action onCancel,
        IDefinitionStore definitionStore,
        IDerivedStatsService derivedStatsService)
    {
        _onFight = onFight ?? throw new ArgumentNullException(nameof(onFight));
        _onCancel = onCancel ?? throw new ArgumentNullException(nameof(onCancel));
        _definitionStore = definitionStore ?? throw new ArgumentNullException(nameof(definitionStore));
        _derivedStatsService = derivedStatsService ?? throw new ArgumentNullException(nameof(derivedStatsService));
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
        AddSliderRow(box, sliderStyle, "Stamina", (int)_playerStaminaMax, 10, 500, v => _playerStaminaMax = v);

        // ── Weapon Section ──
        var weaponTitle = new Label("Weapon", _font28Style);
        weaponTitle.SetColor(Color.Gold);
        box.Add(weaponTitle).Left();
        box.Row().SetPadTop(6);

        AddSelectRow(box, skin, "Type", WeaponArchetypeOptions, _playerWeaponArchetype, v =>
        {
            _playerWeaponArchetype = v;
            RefreshWeaponStats(_playerWeaponStatsLabel, _playerWeaponArchetype, _playerWeaponMaterial);
        });
        AddSelectRow(box, skin, "Material", WeaponMaterialOptions, _playerWeaponMaterial, v =>
        {
            _playerWeaponMaterial = v;
            RefreshWeaponStats(_playerWeaponStatsLabel, _playerWeaponArchetype, _playerWeaponMaterial);
        });

        _playerWeaponStatsLabel = new Label("", _font22Style);
        _playerWeaponStatsLabel.SetColor(new Color(180, 220, 255));
        _playerWeaponStatsLabel.SetWrap(true);
        box.Add(_playerWeaponStatsLabel).SetExpandX().Fill().Left().SetPadTop(2).SetPadBottom(4);
        box.Row();
        RefreshWeaponStats(_playerWeaponStatsLabel, _playerWeaponArchetype, _playerWeaponMaterial);

        // ── Armour Section ──
        var armourTitle = new Label("Armour", _font28Style);
        armourTitle.SetColor(Color.Gold);
        box.Add(armourTitle).Left();
        box.Row().SetPadTop(6);

        AddSelectRow(box, skin, "Cloth Mat", ArmourClothMaterials, _playerClothMaterial, v => _playerClothMaterial = v);
        AddSelectRow(box, skin, "Leather Mat", ArmourLeatherMaterials, _playerLeatherMaterial, v => _playerLeatherMaterial = v);
        AddSelectRow(box, skin, "Metal Mat", ArmourMetalMaterials, _playerMetalMaterial, v => _playerMetalMaterial = v);

        BuildArmourGrid(box, skin, isPlayer: true);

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
        AddSliderRow(box, sliderStyle, "Strength", (int)_monsterStrength, 1, 100, v => _monsterStrength = v);
        AddSliderRow(box, sliderStyle, "Dexterity", (int)_monsterDexterity, 1, 100, v => _monsterDexterity = v);
        AddSliderRow(box, sliderStyle, "Blood Vol", (int)_monsterMaxBloodVolume, 0, 200, v => _monsterMaxBloodVolume = v);
        AddSliderRow(box, sliderStyle, "Stamina", (int)_monsterStaminaMax, 10, 500, v => _monsterStaminaMax = v);
        AddSliderRow(box, sliderStyle, "HP Regen", (int)_monsterHealthRegen, 0, 20, v => _monsterHealthRegen = v);

        // ── Weapon Section ──
        var weaponTitle = new Label("Weapon", _font28Style);
        weaponTitle.SetColor(Color.Gold);
        box.Add(weaponTitle).Left();
        box.Row().SetPadTop(6);

        AddSelectRow(box, skin, "Mode", WeaponModeOptions, _monsterWeaponMode.ToString(), v => _monsterWeaponMode = v == "Specific" ? ArenaWeaponMode.Specific : ArenaWeaponMode.Random);
        AddSelectRow(box, skin, "Type", WeaponArchetypeOptions, _monsterWeaponArchetype, v =>
        {
            _monsterWeaponArchetype = v;
            RefreshWeaponStats(_monsterWeaponStatsLabel, _monsterWeaponArchetype, _monsterWeaponMaterial);
        });
        AddSelectRow(box, skin, "Material", WeaponMaterialOptions, _monsterWeaponMaterial, v =>
        {
            _monsterWeaponMaterial = v;
            RefreshWeaponStats(_monsterWeaponStatsLabel, _monsterWeaponArchetype, _monsterWeaponMaterial);
        });

        _monsterWeaponStatsLabel = new Label("", _font22Style);
        _monsterWeaponStatsLabel.SetColor(new Color(180, 220, 255));
        _monsterWeaponStatsLabel.SetWrap(true);
        box.Add(_monsterWeaponStatsLabel).SetExpandX().Fill().Left().SetPadTop(2).SetPadBottom(4);
        box.Row();
        RefreshWeaponStats(_monsterWeaponStatsLabel, _monsterWeaponArchetype, _monsterWeaponMaterial);

        // ── Armour Section ──
        var armourTitle = new Label("Armour", _font28Style);
        armourTitle.SetColor(Color.Gold);
        box.Add(armourTitle).Left();
        box.Row().SetPadTop(6);

        AddSelectRow(box, skin, "Cloth Mat", ArmourClothMaterials, _monsterClothMaterial, v => _monsterClothMaterial = v);
        AddSelectRow(box, skin, "Leather Mat", ArmourLeatherMaterials, _monsterLeatherMaterial, v => _monsterLeatherMaterial = v);
        AddSelectRow(box, skin, "Metal Mat", ArmourMetalMaterials, _monsterMetalMaterial, v => _monsterMetalMaterial = v);

        BuildArmourGrid(box, skin, isPlayer: false);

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
    //  Armour Grid Builder
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Body-part rows for the armour grid. MaxSlots determines which layer
    /// checkboxes are available (Metal costs 3 slots, Leather 2, Cloth 1).
    /// </summary>
    private static readonly (string Label, int MaxSlots, bool HasMetal)[] ArmourGridRows =
    {
        ("Torso",    6, true),
        ("Head",     3, true),
        ("UpperArm", 2, false),
        ("LowerArm", 2, false),
        ("UpperLeg", 3, true),
        ("Foot",     2, false),
    };

    private void BuildArmourGrid(Table parent, Skin skin, bool isPlayer)
    {
        // Header row
        var header = new Table();
        header.Add(new Label("", _font22Style)).Width(100);
        var clothHeader = new Label("Cloth", _font22Style);
        clothHeader.SetColor(Color.LightGray);
        header.Add(clothHeader).Width(70).Center();
        var leatherHeader = new Label("Leather", _font22Style);
        leatherHeader.SetColor(Color.LightGray);
        header.Add(leatherHeader).Width(70).Center();
        var metalHeader = new Label("Metal", _font22Style);
        metalHeader.SetColor(Color.LightGray);
        header.Add(metalHeader).Width(70).Center();
        parent.Add(header).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(2);

        foreach (var (label, maxSlots, hasMetal) in ArmourGridRows)
        {
            var row = new Table();

            var nameLabel = new Label(label + ":", _font22Style);
            nameLabel.SetColor(Color.LightGray);
            row.Add(nameLabel).Width(100).Right().SetPadRight(4);

            var cbCloth = new CheckBox("", skin);
            cbCloth.IsChecked = GetArmourToggle(isPlayer, label, "Cloth");
            cbCloth.OnChanged += (isChecked) => SetArmourToggle(isPlayer, label, "Cloth", isChecked);
            row.Add(cbCloth).Width(70).Center();

            var cbLeather = new CheckBox("", skin);
            cbLeather.IsChecked = GetArmourToggle(isPlayer, label, "Leather");
            cbLeather.OnChanged += (isChecked) => SetArmourToggle(isPlayer, label, "Leather", isChecked);
            row.Add(cbLeather).Width(70).Center();

            if (hasMetal)
            {
                var cbMetal = new CheckBox("", skin);
                cbMetal.IsChecked = GetArmourToggle(isPlayer, label, "Metal");
                cbMetal.OnChanged += (isChecked) => SetArmourToggle(isPlayer, label, "Metal", isChecked);
                row.Add(cbMetal).Width(70).Center();
            }
            else
            {
                var disabledLabel = new Label("--", _font22Style);
                disabledLabel.SetColor(Color.DarkGray);
                row.Add(disabledLabel).Width(70).Center();
            }

            parent.Add(row).SetExpandX().Fill().Left();
            parent.Row().SetPadTop(2);
        }
    }

    private bool GetArmourToggle(bool isPlayer, string bodyPart, string layer)
    {
        if (isPlayer)
        {
            return (bodyPart, layer) switch
            {
                ("Torso", "Cloth") => _playerTorsoCloth,
                ("Torso", "Leather") => _playerTorsoLeather,
                ("Torso", "Metal") => _playerTorsoMetal,
                ("Head", "Cloth") => _playerHeadCloth,
                ("Head", "Leather") => _playerHeadLeather,
                ("Head", "Metal") => _playerHeadMetal,
                ("UpperArm", "Cloth") => _playerUpperArmCloth,
                ("UpperArm", "Leather") => _playerUpperArmLeather,
                ("LowerArm", "Cloth") => _playerLowerArmCloth,
                ("LowerArm", "Leather") => _playerLowerArmLeather,
                ("UpperLeg", "Cloth") => _playerUpperLegCloth,
                ("UpperLeg", "Leather") => _playerUpperLegLeather,
                ("UpperLeg", "Metal") => _playerUpperLegMetal,
                ("Foot", "Cloth") => _playerFootCloth,
                ("Foot", "Leather") => _playerFootLeather,
                _ => false,
            };
        }

        return (bodyPart, layer) switch
        {
            ("Torso", "Cloth") => _monsterTorsoCloth,
            ("Torso", "Leather") => _monsterTorsoLeather,
            ("Torso", "Metal") => _monsterTorsoMetal,
            ("Head", "Cloth") => _monsterHeadCloth,
            ("Head", "Leather") => _monsterHeadLeather,
            ("Head", "Metal") => _monsterHeadMetal,
            ("UpperArm", "Cloth") => _monsterUpperArmCloth,
            ("UpperArm", "Leather") => _monsterUpperArmLeather,
            ("LowerArm", "Cloth") => _monsterLowerArmCloth,
            ("LowerArm", "Leather") => _monsterLowerArmLeather,
            ("UpperLeg", "Cloth") => _monsterUpperLegCloth,
            ("UpperLeg", "Leather") => _monsterUpperLegLeather,
            ("UpperLeg", "Metal") => _monsterUpperLegMetal,
            ("Foot", "Cloth") => _monsterFootCloth,
            ("Foot", "Leather") => _monsterFootLeather,
            _ => false,
        };
    }

    private void SetArmourToggle(bool isPlayer, string bodyPart, string layer, bool value)
    {
        if (isPlayer)
        {
            switch (bodyPart, layer)
            {
                case ("Torso", "Cloth"): _playerTorsoCloth = value; break;
                case ("Torso", "Leather"): _playerTorsoLeather = value; break;
                case ("Torso", "Metal"): _playerTorsoMetal = value; break;
                case ("Head", "Cloth"): _playerHeadCloth = value; break;
                case ("Head", "Leather"): _playerHeadLeather = value; break;
                case ("Head", "Metal"): _playerHeadMetal = value; break;
                case ("UpperArm", "Cloth"): _playerUpperArmCloth = value; break;
                case ("UpperArm", "Leather"): _playerUpperArmLeather = value; break;
                case ("LowerArm", "Cloth"): _playerLowerArmCloth = value; break;
                case ("LowerArm", "Leather"): _playerLowerArmLeather = value; break;
                case ("UpperLeg", "Cloth"): _playerUpperLegCloth = value; break;
                case ("UpperLeg", "Leather"): _playerUpperLegLeather = value; break;
                case ("UpperLeg", "Metal"): _playerUpperLegMetal = value; break;
                case ("Foot", "Cloth"): _playerFootCloth = value; break;
                case ("Foot", "Leather"): _playerFootLeather = value; break;
            }
        }
        else
        {
            switch (bodyPart, layer)
            {
                case ("Torso", "Cloth"): _monsterTorsoCloth = value; break;
                case ("Torso", "Leather"): _monsterTorsoLeather = value; break;
                case ("Torso", "Metal"): _monsterTorsoMetal = value; break;
                case ("Head", "Cloth"): _monsterHeadCloth = value; break;
                case ("Head", "Leather"): _monsterHeadLeather = value; break;
                case ("Head", "Metal"): _monsterHeadMetal = value; break;
                case ("UpperArm", "Cloth"): _monsterUpperArmCloth = value; break;
                case ("UpperArm", "Leather"): _monsterUpperArmLeather = value; break;
                case ("LowerArm", "Cloth"): _monsterLowerArmCloth = value; break;
                case ("LowerArm", "Leather"): _monsterLowerArmLeather = value; break;
                case ("UpperLeg", "Cloth"): _monsterUpperLegCloth = value; break;
                case ("UpperLeg", "Leather"): _monsterUpperLegLeather = value; break;
                case ("UpperLeg", "Metal"): _monsterUpperLegMetal = value; break;
                case ("Foot", "Cloth"): _monsterFootCloth = value; break;
                case ("Foot", "Leather"): _monsterFootLeather = value; break;
            }
        }
    }

    // ──────────────────────────────────────────────────────────────
    //  Weapon Stats Preview
    // ──────────────────────────────────────────────────────────────

    private void RefreshWeaponStats(Label label, string archetype, string materialId)
    {
        if (label == null || _definitionStore == null || _derivedStatsService == null)
            return;

        try
        {
            var tempOwner = EntityId.New();
            var item = DefaultWeaponCatalog.Build(archetype, _definitionStore, tempOwner, new DefinitionId(materialId));
            if (item == null)
            {
                label.SetText("(unknown weapon)");
                return;
            }

            var stats = _derivedStatsService.ComputeItem(item, null, _definitionStore);
            var dmgType = "Mixed";
            if (stats.DamagePotentialByPart?.Values.FirstOrDefault() is { } profile)
                dmgType = profile.DamageType.ToString();

            label.SetText($"Dmg:{stats.DamagePotential:F1} | {dmgType} | Reach:{stats.WeaponReachTiles:F2} | Spd:{stats.AttackSpeedFactor:F2} | Mass:{stats.TotalMass:F1}");
        }
        catch
        {
            label.SetText("(stats unavailable)");
        }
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
    //  Armour Config Assembly
    // ──────────────────────────────────────────────────────────────

    private ArenaArmourConfig BuildPlayerArmourConfig()
    {
        return new ArenaArmourConfig(
            ClothMaterialId: _playerClothMaterial,
            LeatherMaterialId: _playerLeatherMaterial,
            MetalMaterialId: _playerMetalMaterial,
            TorsoCloth: _playerTorsoCloth,
            TorsoLeather: _playerTorsoLeather,
            TorsoMetal: _playerTorsoMetal,
            HeadCloth: _playerHeadCloth,
            HeadLeather: _playerHeadLeather,
            HeadMetal: _playerHeadMetal,
            UpperArmCloth: _playerUpperArmCloth,
            UpperArmLeather: _playerUpperArmLeather,
            LowerArmCloth: _playerLowerArmCloth,
            LowerArmLeather: _playerLowerArmLeather,
            UpperLegCloth: _playerUpperLegCloth,
            UpperLegLeather: _playerUpperLegLeather,
            UpperLegMetal: _playerUpperLegMetal,
            FootCloth: _playerFootCloth,
            FootLeather: _playerFootLeather);
    }

    private ArenaArmourConfig BuildMonsterArmourConfig()
    {
        return new ArenaArmourConfig(
            ClothMaterialId: _monsterClothMaterial,
            LeatherMaterialId: _monsterLeatherMaterial,
            MetalMaterialId: _monsterMetalMaterial,
            TorsoCloth: _monsterTorsoCloth,
            TorsoLeather: _monsterTorsoLeather,
            TorsoMetal: _monsterTorsoMetal,
            HeadCloth: _monsterHeadCloth,
            HeadLeather: _monsterHeadLeather,
            HeadMetal: _monsterHeadMetal,
            UpperArmCloth: _monsterUpperArmCloth,
            UpperArmLeather: _monsterUpperArmLeather,
            LowerArmCloth: _monsterLowerArmCloth,
            LowerArmLeather: _monsterLowerArmLeather,
            UpperLegCloth: _monsterUpperLegCloth,
            UpperLegLeather: _monsterUpperLegLeather,
            UpperLegMetal: _monsterUpperLegMetal,
            FootCloth: _monsterFootCloth,
            FootLeather: _monsterFootLeather);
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
            PlayerStaminaMax: _playerStaminaMax,
            PlayerWeaponArchetype: _playerWeaponArchetype,
            PlayerWeaponMaterial: _playerWeaponMaterial,
            PlayerArmour: BuildPlayerArmourConfig(),
            MonsterSpeciesId: _monsterSpeciesId,
            MonsterTier: _monsterTier,
            MonsterSpeed: _monsterSpeed,
            MonsterCount: _monsterCount,
            MonsterStrength: _monsterStrength,
            MonsterDexterity: _monsterDexterity,
            MonsterMaxBloodVolume: _monsterMaxBloodVolume,
            MonsterStaminaMax: _monsterStaminaMax,
            MonsterHealthRegen: _monsterHealthRegen,
            MonsterWeaponMode: _monsterWeaponMode,
            MonsterWeaponArchetype: _monsterWeaponArchetype,
            MonsterWeaponMaterial: _monsterWeaponMaterial,
            MonsterArmour: BuildMonsterArmourConfig()
        );

        _onFight(config);
    }
}
