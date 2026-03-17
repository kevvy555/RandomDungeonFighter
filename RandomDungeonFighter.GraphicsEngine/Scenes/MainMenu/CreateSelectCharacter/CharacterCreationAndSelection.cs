using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CreateSelectCharacter;

public sealed class CharacterCreationAndSelection : BaseScene
{
    private readonly Action _onBack;
    private readonly ICharacterStore _characterStore;
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore _definitionStore;

    private CharacterSelectionController _controller;
    private SpriteAtlas _forgeAtlas;

    private LabelStyle _font22Style;
    private LabelStyle _font28Style;
    private LabelStyle _font48Style;

    // Race/Class mappings
    private static readonly string[] RaceNames = { "Elf", "Human", "Dwarf" };
    private static readonly string[] ClassNames = { "Wizard", "Warrior" };

    // UI Elements
    private Table _characterListTable;
    private TextField _nameTextField;
    private AtlasSelectBox<string> _raceSelectBox;
    private AtlasSelectBox<string> _classSelectBox;
    private Image _previewImage;
    private Table _previewContainer;
    private Table _actionButtonTable;
    private Table _listActionButtonTable;
    private Table _inventoryTable;

    // Cached styles for list item buttons
    private TextButtonStyle _listItemStyle;
    private TextButtonStyle _listItemSelectedStyle;
    private TextButtonStyle _listItemCurrentStyle;

    public Character? CurrentCharacter => _controller?.CurrentCharacter;

    public CharacterCreationAndSelection(
        ICharacterStore characterStore,
        CharacterService characterService,
        IDefinitionStore definitionStore,
        Action onBack)
    {
        _characterStore = characterStore;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _onBack = onBack;
    }

    public override void Initialize()
    {
        base.Initialize();
    }

    /// <summary>
    /// Called by Nez when this scene becomes the active scene, AFTER the constructor body has run.
    /// Scene.Initialize() is called from the Scene() base constructor before derived constructor
    /// parameters are assigned, so all setup that depends on constructor args must go here.
    /// </summary>
    public override void OnStart()
    {
        base.OnStart();
        InitializeMenuScene();

        _controller = new CharacterSelectionController(_characterStore, _characterService);
        _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");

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

        BuildListItemStyles();
        SetupUI();
        _ = LoadCharactersAsync();
    }

    private void BuildListItemStyles()
    {
        var transparent = new PrimitiveDrawable(new Color(0, 0, 0, 0));
        var hoverBg = new PrimitiveDrawable(new Color(255, 255, 255, 30));

        _listItemStyle = new TextButtonStyle
        {
            Font = _font22Style.Font,
            FontColor = Color.White,
            Up = transparent,
            Over = hoverBg,
            Down = hoverBg
        };

        _listItemSelectedStyle = new TextButtonStyle
        {
            Font = _font22Style.Font,
            FontColor = Color.Yellow,
            Up = transparent,
            Over = hoverBg,
            Down = hoverBg
        };

        _listItemCurrentStyle = new TextButtonStyle
        {
            Font = _font22Style.Font,
            FontColor = Color.LimeGreen,
            Up = transparent,
            Over = hoverBg,
            Down = hoverBg
        };
    }

    private void SetupUI()
    {
        var ui = CreateMenuUi(
            _forgeAtlas,
            fontIndex: 1,
            renderLayer: 999,
            backgroundTexturePath: "Images/UI/Backgrounds/CharacterCreation");

        var stage = ui.Stage;
        var baseSkin = ui.Skin;
        var baseButtonStyle = ui.ButtonStyle;
        var gameSkin = CustomSkinHelper.CreateGameSkin(Core.Content);

        var mainBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);

        var mainTable = stage.AddElement(new Table());
        mainTable.SetFillParent(true);
        mainTable.Top();

        // ===== TITLE =====
        mainTable.Add(new Label("CHARACTER CREATION & SELECTION", _font48Style));
        mainTable.Row().SetPadTop(10);

        // ===== CONTENT ROW: [Character List] [Character Details] [Inventory] =====
        var contentRow = new Table();

        var listBox = CreateCharacterListBox(baseSkin, baseButtonStyle, mainBorder);
        contentRow.Add(WrapWithHeader(listBox, "YOUR CHARACTERS")).SetExpandY().Fill().SetMinWidth(350);

        var detailsBox = CreateCharacterDetailsBox(baseSkin, gameSkin, baseButtonStyle, mainBorder);
        contentRow.Add(WrapWithHeader(detailsBox, "CHARACTER DETAILS")).Expand().Fill().SetPadLeft(10);

        var inventoryBox = CreateInventoryBox(baseSkin, mainBorder);
        contentRow.Add(WrapWithHeader(inventoryBox, "INVENTORY")).SetExpandY().Fill().SetMinWidth(300).SetPadLeft(10);

        mainTable.Add(contentRow).Expand().Fill();
        mainTable.Row().SetPadTop(10);

        // ===== BACK BUTTON BAR =====
        var backBarTable = new Table();
        var backStyle = baseButtonStyle.Clone();
        var backButton = new AtlasTextButton("Back", backStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        backButton.OnClicked += _ => _onBack();
        backBarTable.Add(backButton).SetMinWidth(200).SetMinHeight(60).Left();

        mainTable.Add(backBarTable).Fill().Left();
    }

    private Table CreateCharacterListBox(Skin baseSkin, TextButtonStyle baseButtonStyle, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(15).PadTop(25);
        if (border != null) box.SetBackground(border);

        _characterListTable = new Table();
        _characterListTable.Top().Left();

        var scrollPane = new ScrollPane(_characterListTable, baseSkin);
        scrollPane.SetFadeScrollBars(false);
        box.Add(scrollPane).Expand().Fill();
        box.Row().SetPadTop(10);

        _listActionButtonTable = new Table();
        box.Add(_listActionButtonTable).Left();

        return box;
    }

    private Table CreateCharacterDetailsBox(Skin baseSkin, GameSkin gameSkin, TextButtonStyle baseButtonStyle, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(15).PadTop(25);
        if (border != null) box.SetBackground(border);

        var formTable = new Table();
        formTable.Top();

        // Name row
        formTable.Add(new Label("Name:", _font28Style)).Right().SetPadRight(10);
        _nameTextField = new TextField("", baseSkin.Get<TextFieldStyle>());
        _nameTextField.SetPreferredWidth(250);
        formTable.Add(_nameTextField).SetMinWidth(250).SetMinHeight(32).Left().SetExpandX();
        formTable.Row().SetPadTop(10);

        // Race row
        formTable.Add(new Label("Race:", _font28Style)).Right().SetPadRight(10);
        _raceSelectBox = new AtlasSelectBox<string>(RaceNames, gameSkin);
        _raceSelectBox.SetSelectedIndex(1);
        _raceSelectBox.OnChanged += _ => UpdateImagePreview();
        formTable.Add(_raceSelectBox).SetMinWidth(200).Left();
        formTable.Row().SetPadTop(10);

        // Class row
        formTable.Add(new Label("Class:", _font28Style)).Right().SetPadRight(10);
        _classSelectBox = new AtlasSelectBox<string>(ClassNames, gameSkin);
        _classSelectBox.SetSelectedIndex(1);
        _classSelectBox.OnChanged += _ => UpdateImagePreview();
        formTable.Add(_classSelectBox).SetMinWidth(200).Left();
        formTable.Row().SetPadTop(15);

        box.Add(formTable).SetExpandX().Fill().Top();
        box.Row().SetPadTop(10);

        // Image preview
        _previewContainer = new Table();
        var innerBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
        if (innerBorder != null) _previewContainer.SetBackground(innerBorder);

        _previewImage = new Image();
        _previewImage.SetScaling(Scaling.Fit);
        _previewContainer.Add(_previewImage).Expand().Fill();

        box.Add(_previewContainer).SetMinHeight(300).SetMinWidth(200);
        box.Row().SetPadTop(15);

        // Action buttons
        _actionButtonTable = new Table();
        box.Add(_actionButtonTable);

        return box;
    }

    private Table CreateInventoryBox(Skin baseSkin, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(15).PadTop(25);
        if (border != null) box.SetBackground(border);

        _inventoryTable = new Table();
        _inventoryTable.Top().Left();

        var noItemsLabel = new Label("No items yet", _font22Style);
        noItemsLabel.SetColor(Color.Gray);
        _inventoryTable.Add(noItemsLabel).Left();

        var scrollPane = new ScrollPane(_inventoryTable, baseSkin);
        scrollPane.SetFadeScrollBars(false);
        box.Add(scrollPane).Expand().Fill();

        return box;
    }

    private void RefreshInventoryList()
    {
        _inventoryTable.Clear();

        var character = _controller?.SelectedCharacter;
        if (character == null || character.Inventory.Count == 0)
        {
            var noItemsLabel = new Label("No items yet", _font22Style);
            noItemsLabel.SetColor(Color.Gray);
            _inventoryTable.Add(noItemsLabel).Left();
            return;
        }

        var items = _characterService.GetInventoryItems(character);
        if (items.Count == 0)
        {
            var noItemsLabel = new Label("No items yet", _font22Style);
            noItemsLabel.SetColor(Color.Gray);
            _inventoryTable.Add(noItemsLabel).Left();
            return;
        }

        var equippedMainHand = character.Equipment.GetSlot(EquipmentSlot.MainHand);

        foreach (var item in items)
        {
            var displayName = BuildItemDisplayName(item);
            var stateText = item.LifecycleState.ToString();
            var partsCount = item.Parts.Count;
            var isEquipped = equippedMainHand.HasValue && equippedMainHand.Value == item.ItemId;

            var itemRow = new Table();
            itemRow.Left();

            // Top row: name + equip/unequip button
            var topRow = new Table();
            topRow.Left();

            var nameText = isEquipped ? $"[MainHand] {displayName}" : displayName;
            var nameLabel = new Label(nameText, _font22Style);
            nameLabel.SetColor(isEquipped ? Color.LimeGreen : Color.White);
            topRow.Add(nameLabel).Left().SetExpandX();

            var capturedItem = item;
            if (isEquipped)
            {
                var unequipBtn = CreateActionButton("Unequip");
                unequipBtn.OnClicked += btn => { _ = OnUnequipClicked(); };
                topRow.Add(unequipBtn).SetMinWidth(90).SetMinHeight(30).SetPadLeft(8).Right();
            }
            else
            {
                var equipBtn = CreateActionButton("Equip");
                equipBtn.OnClicked += btn => { _ = OnEquipClicked(capturedItem.ItemId); };
                topRow.Add(equipBtn).SetMinWidth(90).SetMinHeight(30).SetPadLeft(8).Right();
            }

            itemRow.Add(topRow).Left().SetExpandX().Fill();
            itemRow.Row();

            var detailLabel = new Label($"  {partsCount} parts | {stateText}", _font22Style);
            detailLabel.SetColor(new Color(180, 180, 180));
            itemRow.Add(detailLabel).Left();

            _inventoryTable.Add(itemRow).Left().SetExpandX().Fill().SetPadBottom(6);
            _inventoryTable.Row();
        }
    }

    private string BuildItemDisplayName(ItemInstance item)
    {
        if (_definitionStore.TryGetPart(item.Parts[item.RootPartId].DefinitionId, out var rootDef))
        {
            var materialSuffix = "";
            var rootPart = item.Parts[item.RootPartId];
            if (!string.IsNullOrEmpty(rootPart.MaterialId.Value) &&
                _definitionStore.TryGetMaterial(rootPart.MaterialId, out var matDef))
            {
                materialSuffix = $" ({matDef.DisplayName})";
            }
            return rootDef.DisplayName + materialSuffix;
        }
        return $"Item {item.ItemId.Value.ToString()[..8]}...";
    }

    private Stack WrapWithHeader(Table panel, string title)
    {
        var stack = new Stack();
        stack.Add(panel);

        var headerOverlay = new Table();
        headerOverlay.Top();

        for (var i = 0; i < 8; i++)
            headerOverlay.Add(new Table()).SetExpandX().SetMinHeight(0).SetMaxHeight(0);
        headerOverlay.Row();

        var bg = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
        bg.MinHeight = 30;

        var headerBar = new Table();
        headerBar.SetBackground(bg);

        var headerLabel = new Label(title, _font22Style);
        headerLabel.SetColor(Color.Gold);
        headerBar.Add(headerLabel).Center().Expand();

        headerOverlay.Add(new Table()).SetMinHeight(30);
        headerOverlay.Add(headerBar).SetColspan(6).SetMinHeight(30).SetMaxHeight(30).Fill();
        headerOverlay.Add(new Table()).SetMinHeight(30);

        stack.Add(headerOverlay);
        return stack;
    }

    // ===== Business Logic =====

    private async Task LoadCharactersAsync()
    {
        await _controller.LoadCharactersAsync();

        if (_controller.Characters.Count == 0)
            CreateNewCharacter();
        else
            SelectCharacter(0);

        RefreshCharacterList();
        UpdateActionButtons();
    }

    private void RefreshCharacterList()
    {
        _characterListTable.Clear();

        if (_controller.Characters.Count == 0)
        {
            var noCharsLabel = new Label("No characters yet", _font22Style);
            noCharsLabel.SetColor(Color.Gray);
            _characterListTable.Add(noCharsLabel).Left();
            return;
        }

        for (var i = 0; i < _controller.Characters.Count; i++)
        {
            var character = _controller.Characters[i];
            var index = i;

            var isSelected = i == _controller.SelectedCharacterIndex;
            var isCurrent = _controller.CurrentCharacter?.Id == character.Id;

            var itemText = $"> {character.Name} ({character.Race} {character.Class})";
            var style = isSelected ? _listItemSelectedStyle : (isCurrent ? _listItemCurrentStyle : _listItemStyle);

            var itemButton = new TextButton(itemText, style.Clone());
            itemButton.GetLabel().SetAlignment(Align.Left);
            itemButton.OnClicked += _ => OnCharacterItemClicked(index);

            _characterListTable.Add(itemButton).SetExpandX().Fill().Left().SetPadBottom(2);
            _characterListTable.Row();
        }
    }

    private void UpdateActionButtons()
    {
        // Update details action buttons
        _actionButtonTable.Clear();

        if (_controller.Mode != CharacterSelectionMode.Create && _controller.Characters.Count > 0)
        {
            var createNewBtn = CreateActionButton("Create New");
            createNewBtn.OnClicked += _ => CreateNewCharacter();
            _actionButtonTable.Add(createNewBtn).SetMinWidth(140).SetMinHeight(45).SetPadRight(10);
        }

        if (_controller.Mode == CharacterSelectionMode.Create)
        {
            var createBtn = CreateActionButton("Create");
            createBtn.OnClicked += btn => { _ = CreateCharacter(); };
            _actionButtonTable.Add(createBtn).SetMinWidth(120).SetMinHeight(45);
        }

        if (_controller.Mode == CharacterSelectionMode.Edit)
        {
            var updateBtn = CreateActionButton("Update");
            updateBtn.OnClicked += btn => { _ = UpdateCharacter(); };
            _actionButtonTable.Add(updateBtn).SetMinWidth(120).SetMinHeight(45);
        }

        // Update list action buttons
        _listActionButtonTable.Clear();

        if (_controller.Mode == CharacterSelectionMode.Edit)
        {
            var setCurrentBtn = CreateActionButton("Set Current");
            setCurrentBtn.OnClicked += _ => SetAsCurrentCharacter();
            _listActionButtonTable.Add(setCurrentBtn).SetMinWidth(140).SetMinHeight(40).SetPadRight(10);

            var deleteBtn = CreateActionButton("Delete");
            deleteBtn.OnClicked += btn => { _ = DeleteCharacter(); };
            _listActionButtonTable.Add(deleteBtn).SetMinWidth(100).SetMinHeight(40);
        }
    }

    private AtlasTextButton CreateActionButton(string text)
    {
        var style = new TextButtonStyle
        {
            Font = _font22Style.Font,
            FontColor = new Color(230, 215, 181)
        };

        var atlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
        if (atlas != null)
        {
            style.Up = UIDrawableManager.GetNineSlice(atlas, "NotClickedButton2", 20, 20, 15, 15);
            style.Over = UIDrawableManager.GetNineSlice(atlas, "ButtonHover2", 20, 20, 15, 15);
            style.Down = UIDrawableManager.GetNineSlice(atlas, "ClickedButton2", 20, 20, 15, 15);
        }

        return new AtlasTextButton(text, style, Color.Black, new Vector2(2f, 2f), enableChecked: false);
    }

    private void OnCharacterItemClicked(int index)
    {
        SelectCharacter(index);
        RefreshCharacterList();
        UpdateActionButtons();
    }

    private void SelectCharacter(int index)
    {
        var draft = _controller.SelectCharacter(index);

        _nameTextField?.SetText(draft.Name);
        _raceSelectBox?.SetSelectedIndex((int)draft.Race);
        _classSelectBox?.SetSelectedIndex((int)draft.Class);

        UpdateImagePreview();
        RefreshInventoryList();
    }

    private void CreateNewCharacter()
    {
        var draft = _controller.CreateNewCharacter();

        _nameTextField?.SetText(draft.Name);
        _raceSelectBox?.SetSelectedIndex((int)draft.Race);
        _classSelectBox?.SetSelectedIndex((int)draft.Class);

        UpdateImagePreview();
        RefreshCharacterList();
        UpdateActionButtons();
        RefreshInventoryList();
    }

    private async Task CreateCharacter()
    {
        var raceIndex = _raceSelectBox?.GetSelectedIndex() ?? 1;
        var classIndex = _classSelectBox?.GetSelectedIndex() ?? 1;

        var created = await _controller.CreateCharacterAsync(
            _nameTextField?.GetText() ?? "",
            (CharacterRace)raceIndex,
            (CharacterClass)classIndex);

        if (created)
        {
            SelectCharacter(_controller.SelectedCharacterIndex);
            RefreshCharacterList();
            UpdateActionButtons();
        }
    }

    private async Task UpdateCharacter()
    {
        var raceIndex = _raceSelectBox?.GetSelectedIndex() ?? 1;
        var classIndex = _classSelectBox?.GetSelectedIndex() ?? 1;

        await _controller.UpdateSelectedCharacterAsync(
            _nameTextField?.GetText() ?? "",
            (CharacterRace)raceIndex,
            (CharacterClass)classIndex);

        RefreshCharacterList();
    }

    private async Task DeleteCharacter()
    {
        var deleted = await _controller.DeleteSelectedCharacterAsync();
        if (!deleted)
            return;

        if (_controller.Mode == CharacterSelectionMode.Create)
        {
            CreateNewCharacter();
        }
        else if (_controller.Characters.Count > 0)
        {
            SelectCharacter(0);
        }

        RefreshCharacterList();
        UpdateActionButtons();
    }

    private void SetAsCurrentCharacter()
    {
        _controller.SetCurrentCharacter();
        RefreshCharacterList();
    }

    private async Task OnEquipClicked(EntityId itemId)
    {
        var success = await _controller.EquipToMainHandAsync(itemId);
        if (success)
            RefreshInventoryList();
    }

    private async Task OnUnequipClicked()
    {
        var success = await _controller.UnequipMainHandAsync();
        if (success)
            RefreshInventoryList();
    }

    private void UpdateImagePreview()
    {
        if (_raceSelectBox == null || _classSelectBox == null || _previewImage == null)
            return;

        var race = (CharacterRace)_raceSelectBox.GetSelectedIndex();
        var charClass = (CharacterClass)_classSelectBox.GetSelectedIndex();
        var imagePath = GetImagePathForCharacter(race, charClass);

        try
        {
            var texture = Content.LoadTexture(imagePath);
            if (texture != null)
            {
                _previewImage.SetDrawable(new SpriteDrawable(new Sprite(texture)));
                return;
            }
        }
        catch (Exception ex)
        {
            Debug.Warn($"Failed to load character image '{imagePath}': {ex.Message}");
        }

        _previewImage.SetDrawable(null);
    }

    private static string GetImagePathForCharacter(CharacterRace race, CharacterClass charClass)
    {
        return charClass switch
        {
            CharacterClass.Warrior => race switch
            {
                CharacterRace.Dwarf => "Images/Players/DwarfWarriorFront",
                CharacterRace.Elf => "Images/Players/ElfWarriorFront",
                CharacterRace.Human => "Images/Players/HumanWarriorFront",
                _ => "Images/Players/DwarfWarriorFront"
            },
            CharacterClass.Wizard => "Images/Old/Wizard",
            _ => "Images/Old/Wizard"
        };
    }

    private static string GetImagePathForCharacter(CharacterRace race, CharacterClass charClass, bool useBackImage)
    {
        if (!useBackImage)
            return GetImagePathForCharacter(race, charClass);

        return charClass switch
        {
            CharacterClass.Warrior => race switch
            {
                CharacterRace.Dwarf => "Images/Players/DwarfWarriorBack",
                CharacterRace.Elf => "Images/Players/ElfWarriorBack",
                CharacterRace.Human => "Images/Players/HumanWarriorBack",
                _ => "Images/Players/DwarfWarriorBack"
            },
            CharacterClass.Wizard => "Images/Old/Wizard",
            _ => "Images/Old/Wizard"
        };
    }

    public string? GetCurrentCharacterBackImagePath()
    {
        if (_controller?.CurrentCharacter == null)
            return null;

        return GetImagePathForCharacter(
            _controller.CurrentCharacter.Race,
            _controller.CurrentCharacter.Class,
            useBackImage: true);
    }
}
