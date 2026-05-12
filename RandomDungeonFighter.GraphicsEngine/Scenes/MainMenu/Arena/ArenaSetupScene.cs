using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.SinglePlayer;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Arena;

/// <summary>
/// Arena setup scene — lets the player configure all <see cref="ArenaConfig"/> fields
/// and launch a fight. Follows the same Nez UI patterns as <see cref="DungeonGenerationScene"/>.
/// </summary>
public sealed class ArenaSetupScene : BaseScene
{
    private readonly Action<GameStartRequest, ArenaConfig> _onFight;
    private readonly Action _onCancel;
    private readonly IDefinitionStore _definitionStore;
    private readonly IDerivedStatsService _derivedStatsService;
    private readonly ICharacterStore _characterStore;
    private readonly CharacterService _characterService;
    private readonly SpeciesDefinitionStore _speciesStore;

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

    // Player armour layer toggles (keyed by BodyPartType + side + layer)
    private readonly Dictionary<string, bool> _playerArmourToggles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CheckBox> _playerArmourCheckboxes = new(StringComparer.Ordinal);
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

    // Monster armour layer toggles (keyed by BodyPartType + side + layer)
    private readonly Dictionary<string, bool> _monsterArmourToggles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CheckBox> _monsterArmourCheckboxes = new(StringComparer.Ordinal);
    private string _monsterClothMaterial = "mat_cloth";
    private string _monsterLeatherMaterial = "mat_leather";
    private string _monsterMetalMaterial = "mat_iron";

    // Weapon stats display labels
    private Label _playerWeaponStatsLabel;
    private Label _monsterWeaponStatsLabel;

    // Roster (shared character store; species filter uses _playerSpeciesId)
    private CharacterSelectionController? _rosterController;
    private SelectBox<string>? _rosterCharacterSelect;
    private readonly List<(string Label, EntityId? Id)> _rosterDropdownEntries = new();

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
        Action<GameStartRequest, ArenaConfig> onFight,
        Action onCancel,
        IDefinitionStore definitionStore,
        IDerivedStatsService derivedStatsService,
        ICharacterStore characterStore,
        CharacterService characterService,
        SpeciesDefinitionStore speciesStore)
    {
        _onFight = onFight ?? throw new ArgumentNullException(nameof(onFight));
        _onCancel = onCancel ?? throw new ArgumentNullException(nameof(onCancel));
        _definitionStore = definitionStore ?? throw new ArgumentNullException(nameof(definitionStore));
        _derivedStatsService = derivedStatsService ?? throw new ArgumentNullException(nameof(derivedStatsService));
        _characterStore = characterStore ?? throw new ArgumentNullException(nameof(characterStore));
        _characterService = characterService ?? throw new ArgumentNullException(nameof(characterService));
        _speciesStore = speciesStore ?? throw new ArgumentNullException(nameof(speciesStore));
        _seed = new System.Random().Next(0, 99999);
        InitialiseDefaultArmourSelections(_playerArmourToggles);
        InitialiseDefaultArmourSelections(_monsterArmourToggles);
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

        _rosterController = new CharacterSelectionController(_characterStore, _characterService, _definitionStore, _speciesStore);
        SetupUI();
        _ = LoadRosterUiAsync();
    }

    private async Task LoadRosterUiAsync()
    {
        if (_rosterController is null) return;
        try
        {
            await _rosterController.LoadCharactersAsync().ConfigureAwait(true);
            RefreshRosterCharacterDropdown();
        }
        catch (Exception ex)
        {
            Debug.Error($"Arena roster load failed: {ex.Message}");
        }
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

        AddSelectRow(box, skin, "Species", SpeciesOptions, _playerSpeciesId, v =>
        {
            _playerSpeciesId = v;
            RefreshRosterCharacterDropdown();
        });

        var charPickRow = new Table();
        var charLabel = new Label("Character:", _font22Style);
        charLabel.SetColor(Color.LightGray);
        charPickRow.Add(charLabel).Width(100).Right().SetPadRight(8);
        _rosterCharacterSelect = new SelectBox<string>(skin);
        charPickRow.Add(_rosterCharacterSelect).SetMinWidth(200).Left();
        box.Add(charPickRow).SetExpandX().Fill().Left();
        box.Row().SetPadTop(4);

        if (_forgeAtlas is not null)
        {
            var createBtn = new AtlasTextButton("Create", _buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            createBtn.SetTextPadding(8f, 2f);
            createBtn.OnClicked += _ => StartCreateRosterCharacterFromPanel();
            box.Add(createBtn).Width(100).Height(50).SetExpandX().Center();
            box.Row().SetPadTop(4);
        }

        AddSliderRow(box, sliderStyle, "Strength", (int)_playerStrength, 1, 2000, v => _playerStrength = v);
        AddSliderRow(box, sliderStyle, "Dexterity", (int)_playerDexterity, 1, 100, v => _playerDexterity = v);
        AddSliderRow(box, sliderStyle, "Blood Vol", (int)_playerMaxBloodVolume, 0, 200, v => _playerMaxBloodVolume = v);
        AddSliderRow(box, sliderStyle, "Stamina", (int)_playerStaminaMax, 10, 1000, v => _playerStaminaMax = v);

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
        AddSliderRow(box, sliderStyle, "Count", _monsterCount, 0, 100, v => _monsterCount = (int)v);
        AddSliderRow(box, sliderStyle, "Strength", (int)_monsterStrength, 1, 100, v => _monsterStrength = v);
        AddSliderRow(box, sliderStyle, "Dexterity", (int)_monsterDexterity, 1, 100, v => _monsterDexterity = v);
        AddSliderRow(box, sliderStyle, "Blood Vol", (int)_monsterMaxBloodVolume, 0, 200, v => _monsterMaxBloodVolume = v);
        AddSliderRow(box, sliderStyle, "Stamina", (int)_monsterStaminaMax, 10, 1000, v => _monsterStaminaMax = v);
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

    private sealed record ArmourGridRow(BodyPartType PartType, string Label, bool SplitSides);

    private static readonly ArmourGridRow[] ArmourGridRows =
    {
        new(BodyPartType.Torso, "Torso", false),
        new(BodyPartType.Head, "Head", false),
        new(BodyPartType.Hand, "Hand", true),
        new(BodyPartType.Finger, "Finger", true),
        new(BodyPartType.UpperArm, "Upper Arm", true),
        new(BodyPartType.LowerArm, "Lower Arm", true),
        new(BodyPartType.UpperLeg, "Upper Leg", true),
        new(BodyPartType.LowerLeg, "Lower Leg", true),
        new(BodyPartType.Foot, "Foot", true),
    };

    private void BuildArmourGrid(Table parent, Skin skin, bool isPlayer)
    {
        var checkboxMap = isPlayer ? _playerArmourCheckboxes : _monsterArmourCheckboxes;
        checkboxMap.Clear();

        AddLayerBulkToggleRows(parent, skin, isPlayer);

        var header = new Table();
        header.Add(new Label("", _font22Style)).Width(118);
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

        foreach (var row in ArmourGridRows)
        {
            if (row.SplitSides)
            {
                AddArmourToggleRow(parent, skin, isPlayer, row.PartType, 0, $"{row.Label} L");
                AddArmourToggleRow(parent, skin, isPlayer, row.PartType, 1, $"{row.Label} R");
            }
            else
            {
                AddArmourToggleRow(parent, skin, isPlayer, row.PartType, null, row.Label);
            }
        }
    }

    private void AddArmourToggleRow(Table parent, Skin skin, bool isPlayer, BodyPartType partType, int? sideIndex, string rowLabel)
    {
        var checkboxMap = isPlayer ? _playerArmourCheckboxes : _monsterArmourCheckboxes;
        var row = new Table();

        var nameLabel = new Label(rowLabel + ":", _font22Style);
        nameLabel.SetColor(Color.LightGray);
        row.Add(nameLabel).Width(118).Right().SetPadRight(4);

        var cbCloth = new CheckBox("", skin);
        var clothKey = BuildToggleKey(partType, sideIndex, "Cloth");
        cbCloth.IsChecked = GetArmourToggle(isPlayer, partType, sideIndex, "Cloth");
        cbCloth.OnChanged += isChecked => SetArmourToggle(isPlayer, partType, sideIndex, "Cloth", isChecked);
        row.Add(cbCloth).Width(70).Center();
        checkboxMap[clothKey] = cbCloth;

        var cbLeather = new CheckBox("", skin);
        var leatherKey = BuildToggleKey(partType, sideIndex, "Leather");
        cbLeather.IsChecked = GetArmourToggle(isPlayer, partType, sideIndex, "Leather");
        cbLeather.OnChanged += isChecked => SetArmourToggle(isPlayer, partType, sideIndex, "Leather", isChecked);
        row.Add(cbLeather).Width(70).Center();
        checkboxMap[leatherKey] = cbLeather;

        var cbMetal = new CheckBox("", skin);
        var metalKey = BuildToggleKey(partType, sideIndex, "Metal");
        cbMetal.IsChecked = GetArmourToggle(isPlayer, partType, sideIndex, "Metal");
        cbMetal.OnChanged += isChecked => SetArmourToggle(isPlayer, partType, sideIndex, "Metal", isChecked);
        row.Add(cbMetal).Width(70).Center();
        checkboxMap[metalKey] = cbMetal;

        parent.Add(row).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(2);
    }

    private bool GetArmourToggle(bool isPlayer, BodyPartType bodyPart, int? sideIndex, string layer)
    {
        var key = BuildToggleKey(bodyPart, sideIndex, layer);
        var source = isPlayer ? _playerArmourToggles : _monsterArmourToggles;
        return source.TryGetValue(key, out var value) && value;
    }

    private void SetArmourToggle(bool isPlayer, BodyPartType bodyPart, int? sideIndex, string layer, bool value)
    {
        var key = BuildToggleKey(bodyPart, sideIndex, layer);
        if (isPlayer)
            _playerArmourToggles[key] = value;
        else
            _monsterArmourToggles[key] = value;
    }

    private static string BuildToggleKey(BodyPartType bodyPart, int? sideIndex, string layer)
    {
        var sideToken = sideIndex.HasValue
            ? sideIndex.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : "*";
        return string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{bodyPart}:{sideToken}:{layer}");
    }

    private void InitialiseDefaultArmourSelections(Dictionary<string, bool> toggles)
    {
        toggles[BuildToggleKey(BodyPartType.Torso, null, "Metal")] = true;
        toggles[BuildToggleKey(BodyPartType.Head, null, "Metal")] = true;
    }

    private void AddLayerBulkToggleRows(Table parent, Skin skin, bool isPlayer)
    {
        AddSingleLayerBulkToggleRow(parent, skin, isPlayer, "Cloth");
        AddSingleLayerBulkToggleRow(parent, skin, isPlayer, "Leather");
        AddSingleLayerBulkToggleRow(parent, skin, isPlayer, "Metal");
    }

    private void AddSingleLayerBulkToggleRow(Table parent, Skin skin, bool isPlayer, string layer)
    {
        var row = new Table();
        var label = new Label($"{layer}:", _font22Style);
        label.SetColor(Color.LightGray);
        row.Add(label).Width(118).Right().SetPadRight(6);

        var onButton = new TextButton("All On", skin);
        onButton.OnClicked += _ => SetAllLayerToggles(isPlayer, layer, true);
        row.Add(onButton).Width(100).Height(30).Left().SetPadRight(8);

        var offButton = new TextButton("All Off", skin);
        offButton.OnClicked += _ => SetAllLayerToggles(isPlayer, layer, false);
        row.Add(offButton).Width(100).Height(30).Left();

        parent.Add(row).SetExpandX().Fill().Left();
        parent.Row().SetPadTop(2);
    }

    private void SetAllLayerToggles(bool isPlayer, string layer, bool enabled)
    {
        var toggles = isPlayer ? _playerArmourToggles : _monsterArmourToggles;
        var checkboxMap = isPlayer ? _playerArmourCheckboxes : _monsterArmourCheckboxes;

        foreach (var row in ArmourGridRows)
        {
            var sides = row.SplitSides ? new int?[] { 0, 1 } : new int?[] { null };
            foreach (var side in sides)
            {
                var key = BuildToggleKey(row.PartType, side, layer);
                toggles[key] = enabled;
                if (checkboxMap.TryGetValue(key, out var cb))
                    cb.IsChecked = enabled;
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
        var layerSelections = BuildLayerSelectionsFromToggles(_playerArmourToggles);
        return new ArenaArmourConfig(
            ClothMaterialId: _playerClothMaterial,
            LeatherMaterialId: _playerLeatherMaterial,
            MetalMaterialId: _playerMetalMaterial,
            LayerSelections: layerSelections);
    }

    private ArenaArmourConfig BuildMonsterArmourConfig()
    {
        var layerSelections = BuildLayerSelectionsFromToggles(_monsterArmourToggles);
        return new ArenaArmourConfig(
            ClothMaterialId: _monsterClothMaterial,
            LeatherMaterialId: _monsterLeatherMaterial,
            MetalMaterialId: _monsterMetalMaterial,
            LayerSelections: layerSelections);
    }

    private static Dictionary<string, ArenaArmourLayerSelection> BuildLayerSelectionsFromToggles(IReadOnlyDictionary<string, bool> toggles)
    {
        var result = new Dictionary<string, ArenaArmourLayerSelection>(StringComparer.Ordinal);
        foreach (var row in ArmourGridRows)
        {
            var sides = row.SplitSides ? new int?[] { 0, 1 } : new int?[] { null };
            foreach (var side in sides)
            {
                var cloth = TryGetToggle(toggles, row.PartType, side, "Cloth");
                var leather = TryGetToggle(toggles, row.PartType, side, "Leather");
                var metal = TryGetToggle(toggles, row.PartType, side, "Metal");
                if (!cloth && !leather && !metal)
                    continue;

                result[ArenaArmourConfig.BuildSelectionKey(row.PartType, side)] = new ArenaArmourLayerSelection(
                    Cloth: cloth,
                    Leather: leather,
                    Metal: metal);
            }
        }
        return result;
    }

    private static bool TryGetToggle(IReadOnlyDictionary<string, bool> toggles, BodyPartType bodyPart, int? side, string layer)
    {
        var sideToken = side.HasValue
            ? side.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : "*";
        var key = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{bodyPart}:{sideToken}:{layer}");
        return toggles.TryGetValue(key, out var enabled) && enabled;
    }

    // ──────────────────────────────────────────────────────────────
    //  Launch
    // ──────────────────────────────────────────────────────────────

    private void LaunchFight()
    {
        EntityId? rosterId = null;
        if (_rosterCharacterSelect is not null && _rosterDropdownEntries.Count > 0)
        {
            var idx = _rosterCharacterSelect.GetSelectedIndex();
            if (idx >= 0 && idx < _rosterDropdownEntries.Count)
                rosterId = _rosterDropdownEntries[idx].Id;
        }

        if (rosterId is null)
        {
            Debug.Error("Arena launch requires a selected roster character.");
            return;
        }

        var config = new ArenaConfig(
            Seed: _seed,
            SeedMode: _seedMode,
            RoomSize: _roomSize,
            PlayerLoadout: BuildPlayerCreatureBlueprint(),
            PlayerRosterCharacterId: rosterId,
            MonsterSpeciesId: _monsterSpeciesId,
            MonsterTier: _monsterTier,
            MonsterSpeed: _monsterSpeed,
            MonsterCount: _monsterCount,
            MonsterStrength: _monsterStrength,
            MonsterDexterity: _monsterDexterity,
            MonsterMaxBloodVolume: _monsterMaxBloodVolume,
            MonsterStaminaMax: _monsterStaminaMax,
            MonsterWeaponMode: _monsterWeaponMode,
            MonsterWeaponArchetype: _monsterWeaponArchetype,
            MonsterWeaponMaterial: _monsterWeaponMaterial,
            MonsterArmour: BuildMonsterArmourConfig()
        );
        var request = new GameStartRequest(
            CharacterId: rosterId.Value,
            SessionSeed: _seed,
            Config: BuildArenaSessionConfig(_seed, _roomSize, _monsterCount),
            RunMode: GameRunMode.Arena,
            MinPlanetSize: 2,
            MaxPlanetSize: 4);

        _onFight(request, config);
    }

    private static SessionConfig BuildArenaSessionConfig(int seed, int roomSize, int monsterCount)
    {
        var monsterBaseBudget = monsterCount == 0 ? 0 : 100000;
        return new SessionConfig(
            SegmentSizeTiles: SegmentSize.AtIndex(3),
            Seed: seed,
            PlayerSpeedTilesPerSecond: 5f,
            RoomCount: 1,
            MinRoomCount: 1,
            MinRoomSize: roomSize,
            MaxRoomSize: roomSize,
            MinRoomSpacing: 10,
            MaxRoomSpacing: 100,
            EnableCircles: false,
            EnableSquares: true,
            EnableRectangles: false,
            EnablePolygons: false,
            MinPassageWidth: 2,
            MaxPassageWidth: 6,
            MinCorridorLength: 10,
            MaxCorridorLength: 10,
            MinCorridorWidth: 1,
            MaxCorridorWidth: 1,
            JunctionRoomChancePercent: 0,
            CrossJunctionPercent: 0,
            TJunctionPercent: 0,
            RightTurnPercent: 0,
            LeftTurnPercent: 0,
            DeadEndPercent: 100,
            MinDoorsPerCorridor: 0,
            MaxDoorsPerCorridor: 0,
            MinDoorsPerRoom: 1,
            MaxDoorsPerRoom: 4,
            MinDoorWidth: 1,
            MaxDoorWidth: 1,
            MinimumDoorSpacing: 3,
            LockedDoorPercent: 15,
            DoorSwingMode: 2,
            MinPolygonVertices: 5,
            MaxPolygonVertices: 12,
            MinimumStructureSpacing: 2,
            MaxPlacementAttempts: 20,
            DungeonSeed: 1680518671,
            MinLevelSpacing: 1,
            MaxLevelSpacing: 3,
            MinLevel: -224,
            MaxLevel: 288,
            MinSegments: 1,
            MaxSegments: 729,
            AllSegments: true,
            RandomSegments: false,
            MinDungeonCount: 1,
            MaxDungeonCount: 1,
            MinDungeonLevels: 1,
            MaxDungeonLevels: 1,
            StairChancePercent: 15,
            MonsterBaseBudget: monsterBaseBudget,
            MaxMonstersPerRoom: monsterCount,
            MaxMonstersPerCorridor: 0,
            MonsterMaxPerLevel: monsterCount,
            MinLevelCount: 1,
            MaxLevelCount: 1,
            MinDungeonWidth: 1,
            MaxDungeonWidth: 1,
            MinDungeonLength: 1,
            MaxDungeonLength: 1,
            MinDungeonHeight: 1,
            MaxDungeonHeight: 1,
            MaxDungeonSegments: 1,
            GalaxyName: "Default Galaxy",
            SolarSystemName: "Default System",
            CelestialBodyName: "Dungeon Planet",
            DungeonName: "Arena");
    }

    private CreatureBlueprint BuildPlayerCreatureBlueprint()
    {
        var arenaArmour = BuildPlayerArmourConfig();
        return new CreatureBlueprint(
            Kind: CharacterKind.Player,
            SpeciesId: _playerSpeciesId,
            Strength: _playerStrength,
            Dexterity: _playerDexterity,
            MaxBloodVolumeOverride: _playerMaxBloodVolume,
            StaminaMax: _playerStaminaMax,
            WeaponMode: CreatureWeaponEquipmentMode.Catalog,
            WeaponArchetypeDisplayName: _playerWeaponArchetype,
            WeaponMaterialId: _playerWeaponMaterial,
            ArmourMode: arenaArmour.HasAnyArmour
                ? CreatureArmourEquipmentMode.ArenaLayered
                : CreatureArmourEquipmentMode.None,
            ArenaArmour: arenaArmour,
            ArenaArmourSeed: _seed);
    }

    private void RefreshRosterCharacterDropdown()
    {
        if (_rosterCharacterSelect is null || _rosterController is null)
            return;

        _rosterDropdownEntries.Clear();
        foreach (var c in _rosterController.Characters)
        {
            if (!string.Equals(c.SpeciesId, _playerSpeciesId, StringComparison.OrdinalIgnoreCase))
                continue;
            _rosterDropdownEntries.Add((c.Name, c.Id));
        }

        if (_rosterDropdownEntries.Count == 0)
            _rosterDropdownEntries.Add(("(none)", null));

        _rosterCharacterSelect.SetItems(_rosterDropdownEntries.ConvertAll(e => e.Label).ToArray());
        _rosterCharacterSelect.SetSelectedIndex(0);
    }

    private void StartCreateRosterCharacterFromPanel()
    {
        _ = CreateRosterCharacterFromPanelAsync();
    }

    private async Task CreateRosterCharacterFromPanelAsync()
    {
        if (_rosterController is null) return;

        try
        {
            var blueprint = BuildPlayerCreatureBlueprint();
            var existing = _rosterController.Characters.Select(c => c.Name).ToList();
            var name = TrainingCharacterNameGenerator.GenerateUnique(_playerSpeciesId, new System.Random(), existing);
            var ok = await _rosterController.CreateCharacterFromCreatureBlueprintAsync(
                name,
                blueprint,
                _seed,
                CharacterClass.Warrior,
                startWithMaterials: false).ConfigureAwait(true);
            if (ok)
                RefreshRosterCharacterDropdown();
        }
        catch (Exception ex)
        {
            Debug.Error($"Create roster character failed: {ex.Message}");
        }
    }
}
