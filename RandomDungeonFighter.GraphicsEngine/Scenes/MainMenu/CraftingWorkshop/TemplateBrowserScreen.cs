using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    /// <summary>
    /// Scene for browsing and loading saved item templates.
    /// Converted from old Desktop SpriteBatch-based screen to Nez UI scene.
    /// </summary>
    public sealed class TemplateBrowserScene : BaseScene
    {
        private readonly TemplateStorageService _templateStorage;
        private readonly Action<ItemTemplate> _onTemplateSelected;
        private readonly Action _onBack;

        private SpriteAtlas _forgeAtlas;
        private GameSkin _gameSkin;
        private LabelStyle _font22Style;
        private LabelStyle _font28Style;
        private LabelStyle _font48Style;

        // State
        private int _selectedTemplateIndex = -1;

        // Template list UI
        private Table _templateListContainer;
        private ScrollPane _templateListScrollPane;

        // Preview panel UI
        private Table _previewContentTable;
        private FancyLabel _previewHintLabel;
        private FancyLabel _previewNameLabel;
        private FancyLabel _previewPartsCountLabel;
        private FancyLabel _previewMqLabel;
        private FancyLabel _previewAqLabel;
        private FancyLabel _previewCreatedLabel;
        private Table _previewPartsTable;
        private AtlasTextButton _loadButton;

        public TemplateBrowserScene(
            TemplateStorageService templateStorage,
            Action<ItemTemplate> onTemplateSelected,
            Action onBack)
        {
            _templateStorage = templateStorage ?? throw new ArgumentNullException(nameof(templateStorage));
            _onTemplateSelected = onTemplateSelected ?? throw new ArgumentNullException(nameof(onTemplateSelected));
            _onBack = onBack ?? throw new ArgumentNullException(nameof(onBack));
        }

        public override void Initialize()
        {
            base.Initialize();
        }

        public override void OnStart()
        {
            base.OnStart();
            InitializeMenuScene();

            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");

            LoadFontStyles();
            SetupUI();
        }

        private void LoadFontStyles()
        {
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
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(
                _forgeAtlas,
                fontIndex: 1,
                renderLayer: 999,
                backgroundTexturePath: "Images/UI/Backgrounds/TemplateBrowser");

            var stage = ui.Stage;
            var baseSkin = ui.Skin;
            var baseButtonStyle = ui.ButtonStyle;

            _gameSkin = CustomSkinHelper.CreateGameSkin(Core.Content);

            var mainBorder = UIDrawableManager.GetNineSlice(
                "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);

            // Main container
            var mainTable = stage.AddElement(new Table());
            mainTable.SetFillParent(true);
            mainTable.Top();

            // ===== TITLE =====
            mainTable.Add(new Label("Browse Item Templates", _font48Style));
            mainTable.Row().SetPadTop(10);

            // ===== CONTENT: 2-Column Layout (50% / 50%) =====
            var contentTable = new Table();
            var screenWidth = Screen.Width;
            var leftWidth = screenWidth * 0.50f;
            var rightWidth = screenWidth * 0.50f;

            // --- LEFT COLUMN: Template List ---
            var leftColumn = new Table();
            leftColumn.Pad(15);
            if (mainBorder != null) leftColumn.SetBackground(mainBorder);

            var emptyLabel = new FancyLabel("No templates saved yet.", _gameSkin);
            emptyLabel.SetFontColor(Color.Gray);

            _templateListContainer = new Table();
            _templateListContainer.Top();

            _templateListScrollPane = new ScrollPane(_templateListContainer, baseSkin);
            _templateListScrollPane.SetFadeScrollBars(false);
            leftColumn.Add(_templateListScrollPane).Expand().Fill();

            contentTable.Add(WrapWithHeader(leftColumn, "Templates", _gameSkin))
                .SetMinWidth(leftWidth).SetMaxWidth(leftWidth).Fill().Top();

            // --- RIGHT COLUMN: Preview Panel ---
            var rightColumn = new Table();
            rightColumn.Pad(15).PadLeft(20);
            if (mainBorder != null) rightColumn.SetBackground(mainBorder);

            // Hint label shown when no template selected
            _previewHintLabel = new FancyLabel("Select a template to preview", _gameSkin);
            _previewHintLabel.SetFontColor(Color.Gray);

            // Preview content (hidden until a template is selected)
            _previewContentTable = new Table();
            _previewContentTable.Top().Left();

            _previewNameLabel = new FancyLabel("Name: --", _gameSkin);
            _previewContentTable.Add(_previewNameLabel).Left();
            _previewContentTable.Row();

            _previewCreatedLabel = new FancyLabel("Created: --", _gameSkin);
            _previewContentTable.Add(_previewCreatedLabel).Left();
            _previewContentTable.Row();

            _previewPartsCountLabel = new FancyLabel("Parts: --", _gameSkin);
            _previewContentTable.Add(_previewPartsCountLabel).Left();
            _previewContentTable.Row().SetPadTop(5);

            AddSectionHeader(_previewContentTable, "Quality");
            _previewContentTable.Row().SetPadTop(3);

            _previewMqLabel = new FancyLabel("Manufacturing Quality: --", _gameSkin);
            _previewMqLabel.SetFontColor(Color.Cyan);
            _previewContentTable.Add(_previewMqLabel).Left();
            _previewContentTable.Row();

            _previewAqLabel = new FancyLabel("Assembly Quality: --", _gameSkin);
            _previewAqLabel.SetFontColor(Color.Cyan);
            _previewContentTable.Add(_previewAqLabel).Left();
            _previewContentTable.Row().SetPadTop(5);

            AddSectionHeader(_previewContentTable, "Parts");
            _previewContentTable.Row().SetPadTop(3);

            _previewPartsTable = new Table();
            _previewPartsTable.Top().Left();
            _previewContentTable.Add(_previewPartsTable).Left().Expand().Fill();
            _previewContentTable.Row().SetPadTop(10);

            // Load button
            var loadButtonStyle = baseButtonStyle.Clone();
            loadButtonStyle.Font = _font22Style.Font;
            loadButtonStyle.FontColor = Color.White;

            _loadButton = new AtlasTextButton("Load Template", loadButtonStyle, Color.Black, new Vector2(2f, 2f), enableChecked: false);
            _loadButton.OnClicked += _ => OnLoadTemplate();
            _previewContentTable.Add(_loadButton).SetMinWidth(200).SetMinHeight(50).SetMaxHeight(50).Left();

            _previewContentTable.SetVisible(false);

            rightColumn.Add(_previewHintLabel).Expand().Center();
            rightColumn.Row();
            rightColumn.Add(_previewContentTable).Expand().Fill().Top();

            contentTable.Add(WrapWithHeader(rightColumn, "Preview", _gameSkin))
                .SetMinWidth(rightWidth).SetMaxWidth(rightWidth).Fill().Top().SetPadLeft(5);

            mainTable.Add(contentTable).Expand().Fill();
            mainTable.Row();

            // ===== BACK BAR =====
            var backBar = CreateBackBar(baseSkin, baseButtonStyle);
            mainTable.Add(backBar).Fill().SetMinHeight(40);

            // Populate the template list
            RefreshTemplateList();
        }

        private Table CreateBackBar(Skin skin, TextButtonStyle baseButtonStyle)
        {
            var table = new Table();
            table.Pad(10);
            table.Add().Expand();

            var backButtonStyle = baseButtonStyle.Clone();
            backButtonStyle.Font = _font22Style.Font;
            backButtonStyle.FontColor = Color.White;

            var backButton = new AtlasTextButton("Back", backButtonStyle, Color.Black, new Vector2(1.5f, 1.5f), enableChecked: false);
            backButton.OnClicked += _ => _onBack();
            table.Add(backButton).SetMinWidth(100).SetMinHeight(40);

            return table;
        }

        private void RefreshTemplateList()
        {
            _templateListContainer.Clear();

            var templates = _templateStorage.GetAllTemplates();

            if (templates.Count == 0)
            {
                var emptyLabel = new FancyLabel("No templates saved yet.", _gameSkin);
                emptyLabel.SetFontColor(Color.Gray);
                _templateListContainer.Add(emptyLabel).Center().Expand();
                return;
            }

            var buttonBg = UIDrawableManager.GetNineSlice(
                "Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);

            for (int i = 0; i < templates.Count; i++)
            {
                var template = templates[i];
                var index = i;

                var itemTable = new Table();
                itemTable.Pad(10);
                if (buttonBg != null)
                {
                    var bg = UIDrawableManager.GetNineSlice(
                        "Content/Images/UI/ForgeAtlas.atlas", "DropDownListNormal", 6, 6, 6, 6);
                    bg.MinWidth = 0;
                    bg.MinHeight = 0;
                    itemTable.SetBackground(bg);
                }

                // Template name
                var nameLabel = new FancyLabel(template.Name, _gameSkin);
                nameLabel.SetFontColor(Color.White);
                itemTable.Add(nameLabel).Left();
                itemTable.Row();

                // Info line
                var infoText = $"Parts: {template.Parts.Count} | Created: {template.CreatedDate:g}";
                var infoLabel = new FancyLabel(infoText, _gameSkin);
                infoLabel.SetFontColor(Color.LightGray);
                itemTable.Add(infoLabel).Left();
                itemTable.Row();

                // Quality line
                var qualityText = $"MQ: {template.ManufacturingQuality * 100:F0}% | AQ: {template.AssemblyQuality * 100:F0}%";
                var qualityLabel = new FancyLabel(qualityText, _gameSkin);
                qualityLabel.SetFontColor(Color.Cyan);
                itemTable.Add(qualityLabel).Left();

                // Wrap in a button for click handling
                var transparent = new PrimitiveDrawable(new Color(0, 0, 0, 0));
                transparent.MinWidth = 0;
                transparent.MinHeight = 0;
                var itemButtonStyle = new ButtonStyle(transparent, transparent, transparent);
                var itemButton = new Button(itemButtonStyle);
                itemButton.Add(itemTable).Expand().Fill();
                itemButton.OnClicked += _ => OnTemplateItemClicked(index);

                _templateListContainer.Add(itemButton).Fill().SetPadBottom(5);
                _templateListContainer.Row();
            }
        }

        private void OnTemplateItemClicked(int index)
        {
            var templates = _templateStorage.GetAllTemplates();
            if (index < 0 || index >= templates.Count) return;

            _selectedTemplateIndex = index;
            UpdatePreviewPanel(templates[index]);
        }

        private void UpdatePreviewPanel(ItemTemplate template)
        {
            if (template == null)
            {
                _previewHintLabel.SetVisible(true);
                _previewContentTable.SetVisible(false);
                return;
            }

            _previewHintLabel.SetVisible(false);
            _previewContentTable.SetVisible(true);

            _previewNameLabel.SetText($"Name: {template.Name}");
            _previewCreatedLabel.SetText($"Created: {template.CreatedDate:g}");
            _previewPartsCountLabel.SetText($"Parts: {template.Parts.Count}");
            _previewMqLabel.SetText($"Manufacturing Quality: {template.ManufacturingQuality * 100:F0}%");
            _previewAqLabel.SetText($"Assembly Quality: {template.AssemblyQuality * 100:F0}%");

            // Rebuild parts list
            _previewPartsTable.Clear();
            foreach (var part in template.Parts)
            {
                var partText = $"\u2022 {part.PartDefinitionId}";
                if (!string.IsNullOrEmpty(part.MaterialId))
                {
                    partText += $" ({part.MaterialId})";
                }

                var partLabel = new FancyLabel(partText, _gameSkin);
                partLabel.SetFontColor(Color.LightGray);
                _previewPartsTable.Add(partLabel).Left();
                _previewPartsTable.Row();
            }
        }

        private void OnLoadTemplate()
        {
            var templates = _templateStorage.GetAllTemplates();
            if (_selectedTemplateIndex < 0 || _selectedTemplateIndex >= templates.Count) return;

            var template = templates[_selectedTemplateIndex];
            _onTemplateSelected(template);
        }

        private void AddSectionHeader(Table table, string headerText)
        {
            var headerLabel = new FancyLabel(headerText, _gameSkin, showBackground: true);
            table.Add(headerLabel).Left();
        }

        /// <summary>
        /// Wraps a panel Table in a Stack with an overlapping header bar using FancyLabel.
        /// </summary>
        private Stack WrapWithHeader(Table panel, string title, GameSkin gameSkin)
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

            var headerLabel = new FancyLabel(title, gameSkin);
            headerLabel.SetFontColor(Color.Gold);
            headerBar.Add(headerLabel).Center().Expand();

            headerOverlay.Add(new Table()).SetMinHeight(30);
            headerOverlay.Add(headerBar).SetColspan(6).SetMinHeight(30).SetMaxHeight(30).Fill();
            headerOverlay.Add(new Table()).SetMinHeight(30);

            stack.Add(headerOverlay);

            return stack;
        }
    }
}
