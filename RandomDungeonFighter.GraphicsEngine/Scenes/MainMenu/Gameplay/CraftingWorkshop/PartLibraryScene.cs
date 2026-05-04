using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop
{
    /// <summary>
    /// Part Library Selection Scene - Allows users to browse and select parts to start crafting.
    /// </summary>
    public class PartLibraryScene : Scene
    {
        private StubPartDefinitionService _partService;
        private readonly Action<PartAuthoringDefinition> _onPartSelected;
        private readonly Action _onBack;

        private UICanvas _canvas;
        private Stage _stage;
        private Skin _skin;
        private Texture2D _pixelTexture;

        private PartCategory _selectedCategory = PartCategory.Structural;
        private PartAuthoringDefinition? _selectedPart;
        private List<PartAuthoringDefinition> _filteredParts = new();

        private Table _partListTable;
        private Table _previewTable;
        private Label _previewTitleLabel;
        private Label _previewCategoryLabel;
        private Label _previewSizeLabel;
        private Label _previewMajorAnchorsLabel;
        private Label _previewAugmentAnchorsLabel;
        private Container _previewVisualContainer;

        private TextButton _structuralButton;
        private TextButton _finishingButton;
        private TextButton _augmentButton;

        public PartLibraryScene(
            StubPartDefinitionService partService,
            Action<PartAuthoringDefinition> onPartSelected,
            Action onBack)
        {
            _partService = partService;
            _onPartSelected = onPartSelected;
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            Debug.Log("PartLibraryScene.Initialize() called");

            ClearColor = new Color(30, 30, 40);

            CreatePixelTexture();
            SetupUI();

            if (_partService == null)
            {
                _partService = new StubPartDefinitionService();
            }

            RefreshFilteredParts();
            
            Debug.Log($"PartLibraryScene initialized with {_filteredParts.Count} parts in {_selectedCategory} category");
        }

        private void CreatePixelTexture()
        {
            _pixelTexture = new Texture2D(Core.GraphicsDevice, 1, 1);
            _pixelTexture.SetData(new[] { Color.White });
        }

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            _canvas = uiEntity.AddComponent(new UICanvas());
            _canvas.IsFullScreen = false;
            _canvas.RenderLayer = 999;

            _stage = _canvas.Stage;
            _skin = CustomSkinHelper.CreateGameSkin(Content);

            var root = new Table();
            root.SetFillParent(true);
            root.Pad(20);
            _stage.AddElement(root);

            // Title
            root.Top();
            var titleLabel = root.Add(new Label("Part Library - Select a Starting Part", _skin)).GetElement<Label>();
            titleLabel.SetFontScale(2.5f);
            root.Row().SetPadTop(20);

            // Category tabs
            var categoryTable = new Table();
            
            var categoryButtonStyle = _skin.Get<TextButtonStyle>().Clone();
            categoryButtonStyle.FontScaleX = 2.0f;
            categoryButtonStyle.FontScaleY = 2.0f;

            _structuralButton = new TextButton("Structural", categoryButtonStyle);
            _structuralButton.OnClicked += _ => SelectCategory(PartCategory.Structural);
            categoryTable.Add(_structuralButton).SetMinWidth(200).SetMinHeight(60).SetPadRight(10);

            _finishingButton = new TextButton("Finishing", categoryButtonStyle);
            _finishingButton.OnClicked += _ => SelectCategory(PartCategory.Finishing);
            categoryTable.Add(_finishingButton).SetMinWidth(200).SetMinHeight(60).SetPadRight(10);

            _augmentButton = new TextButton("Augment", categoryButtonStyle);
            _augmentButton.OnClicked += _ => SelectCategory(PartCategory.Augment);
            categoryTable.Add(_augmentButton).SetMinWidth(200).SetMinHeight(60);

            root.Add(categoryTable).Left();
            root.Row().SetPadTop(20);

            // Content area - parts list + preview
            var contentTable = new Table();
            
            // Parts list
            _partListTable = new Table();
            var partListScroll = new ScrollPane(_partListTable, _skin);
            partListScroll.SetFadeScrollBars(false);
            contentTable.Add(partListScroll).Width(500).GrowY().Top();

            // Preview panel
            _previewTable = new Table();
            _previewTable.Pad(20);
            _previewTable.SetBackground(new PrimitiveDrawable(new Color(45, 50, 60)));

            _previewTitleLabel = new Label("Select a part to preview", _skin);
            _previewTitleLabel.SetFontScale(2.0f);
            _previewTable.Add(_previewTitleLabel).Left().Top();
            _previewTable.Row().SetPadTop(15);

            _previewCategoryLabel = new Label("", _skin);
            _previewCategoryLabel.SetFontScale(1.5f);
            _previewTable.Add(_previewCategoryLabel).Left();
            _previewTable.Row().SetPadTop(10);

            _previewSizeLabel = new Label("", _skin);
            _previewSizeLabel.SetFontScale(1.5f);
            _previewTable.Add(_previewSizeLabel).Left();
            _previewTable.Row().SetPadTop(10);

            _previewMajorAnchorsLabel = new Label("", _skin);
            _previewMajorAnchorsLabel.SetFontScale(1.5f);
            _previewTable.Add(_previewMajorAnchorsLabel).Left();
            _previewTable.Row().SetPadTop(10);

            _previewAugmentAnchorsLabel = new Label("", _skin);
            _previewAugmentAnchorsLabel.SetFontScale(1.5f);
            _previewTable.Add(_previewAugmentAnchorsLabel).Left();
            _previewTable.Row().SetPadTop(20);

            _previewVisualContainer = new Container();
            _previewVisualContainer.SetBackground(new PrimitiveDrawable(new Color(70, 75, 80)));
            _previewTable.Add(_previewVisualContainer).Width(400).Height(400);

            contentTable.Add(_previewTable).Width(500).GrowY().SetPadLeft(20).Top();

            root.Add(contentTable).Grow();
            root.Row().SetPadTop(20);

            // Back button
            var backButtonStyle = _skin.Get<TextButtonStyle>().Clone();
            backButtonStyle.FontScaleX = 2.0f;
            backButtonStyle.FontScaleY = 2.0f;

            var backButton = new TextButton("Back", backButtonStyle);
            backButton.OnClicked += _ => _onBack();
            root.Add(backButton).SetMinWidth(200).SetMinHeight(60).Left();

            UpdateCategoryButtonStyles();
        }

        private void SelectCategory(PartCategory category)
        {
            _selectedCategory = category;
            UpdateCategoryButtonStyles();
            RefreshFilteredParts();
        }

        private void UpdateCategoryButtonStyles()
        {
            var selectedStyle = _skin.Get<TextButtonStyle>().Clone();
            selectedStyle.FontScaleX = 2.0f;
            selectedStyle.FontScaleY = 2.0f;
            selectedStyle.Up = new PrimitiveDrawable(Color.Orange, 2);
            selectedStyle.Over = new PrimitiveDrawable(Color.DarkOrange, 2);
            selectedStyle.Down = new PrimitiveDrawable(new Color(200, 100, 0), 2);

            var normalStyle = _skin.Get<TextButtonStyle>().Clone();
            normalStyle.FontScaleX = 2.0f;
            normalStyle.FontScaleY = 2.0f;

            _structuralButton.SetStyle(_selectedCategory == PartCategory.Structural ? selectedStyle : normalStyle);
            _finishingButton.SetStyle(_selectedCategory == PartCategory.Finishing ? selectedStyle : normalStyle);
            _augmentButton.SetStyle(_selectedCategory == PartCategory.Augment ? selectedStyle : normalStyle);
        }

        private void RefreshFilteredParts()
        {
            _filteredParts = _partService.GetPartsByCategory(_selectedCategory).ToList();
            RebuildPartList();
        }

        private void RebuildPartList()
        {
            _partListTable.ClearChildren();
            _partListTable.Defaults().SetPadBottom(5);

            var buttonStyle = _skin.Get<TextButtonStyle>().Clone();
            buttonStyle.FontScaleX = 1.8f;
            buttonStyle.FontScaleY = 1.8f;

            foreach (var part in _filteredParts)
            {
                var partCopy = part; // Capture for closure
                
                // Create a table for the part entry
                var partTable = new Table();
                partTable.SetBackground(new PrimitiveDrawable(Color.DarkSlateGray, 2));
                
                // Create a button that spans the whole area
                var partButtonStyle = _skin.Get<TextButtonStyle>().Clone();
                partButtonStyle.FontScaleX = 1.8f;
                partButtonStyle.FontScaleY = 1.8f;
                partButtonStyle.Up = new PrimitiveDrawable(Color.DarkSlateGray, 2);
                partButtonStyle.Over = new PrimitiveDrawable(Color.DarkOrange, 2);
                partButtonStyle.Down = new PrimitiveDrawable(new Color(150, 75, 0), 2);
                
                var partButton = new TextButton("", partButtonStyle);
                partButton.OnClicked += _ => SelectPart(partCopy);
                
                // Create content table inside the button
                var contentTable = new Table();
                
                var nameLabel = new Label(part.DisplayName, _skin);
                nameLabel.SetFontScale(1.8f);
                contentTable.Add(nameLabel).Left().SetPadLeft(10).Grow();
                
                var categoryBadge = new Label($"[{part.Category}]", _skin);
                categoryBadge.SetFontScale(1.3f);
                categoryBadge.SetColor(Color.LightGray);
                contentTable.Add(categoryBadge).Right().SetPadRight(10);
                
                contentTable.Row();
                
                var majorAnchors = part.Anchors.Count(a => a.Kind == AnchorKind.Major);
                var augmentAnchors = part.Anchors.Count(a => a.Kind == AnchorKind.Augment);
                var infoText = $"{part.DefaultWidth:F2}x{part.DefaultHeight:F2} m | Anchors: {majorAnchors}M / {augmentAnchors}A";
                var infoLabel = new Label(infoText, _skin);
                infoLabel.SetFontScale(1.3f);
                infoLabel.SetColor(Color.LightGray);
                contentTable.Add(infoLabel).Left().SetPadLeft(10).SetColspan(2);
                
                partButton.Add(contentTable).Fill();
                
                _partListTable.Add(partButton).Width(480).Height(80).Top();
                _partListTable.Row();
            }
        }

        private void SelectPart(PartAuthoringDefinition part)
        {
            _selectedPart = part;
            UpdatePreview();
            
            // Trigger selection callback - this will navigate to assembly canvas
            _onPartSelected(part);
        }

        private void UpdatePreview()
        {
            if (_selectedPart == null)
            {
                _previewTitleLabel.SetText("Select a part to preview");
                _previewCategoryLabel.SetText("");
                _previewSizeLabel.SetText("");
                _previewMajorAnchorsLabel.SetText("");
                _previewAugmentAnchorsLabel.SetText("");
                return;
            }

            var majorAnchors = _selectedPart.Anchors.Count(a => a.Kind == AnchorKind.Major);
            var augmentAnchors = _selectedPart.Anchors.Count(a => a.Kind == AnchorKind.Augment);

            _previewTitleLabel.SetText($"Preview: {_selectedPart.DisplayName}");
            _previewCategoryLabel.SetText($"Category: {_selectedPart.Category}");
            _previewSizeLabel.SetText($"Size: {_selectedPart.DefaultWidth:F2} x {_selectedPart.DefaultHeight:F2} m");
            _previewMajorAnchorsLabel.SetText($"Major Anchors: {majorAnchors}");
            _previewAugmentAnchorsLabel.SetText($"Augment Anchors: {augmentAnchors}");
        }

        public override void Unload()
        {
            _pixelTexture?.Dispose();
            base.Unload();
        }
    }
}
