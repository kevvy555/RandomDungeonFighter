using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using System;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    public class CraftingHubScene : BaseScene
    {
        private readonly Action _onCreateNewItem;
        private readonly Action _onBrowseTemplates;
        private readonly Action _onManageMaterials;
        private readonly Action _onBuildParts;
        private readonly Action _onForge;
        private readonly Action _onBack;

        public CraftingHubScene(
            Action onCreateNewItem,
            Action onBrowseTemplates,
            Action onManageMaterials,
            Action onBuildParts,
            Action onForge,
            Action onBack)
        {
            _onCreateNewItem = onCreateNewItem;
            _onBrowseTemplates = onBrowseTemplates;
            _onManageMaterials = onManageMaterials;
            _onBuildParts = onBuildParts;
            _onForge = onForge;
            _onBack = onBack;
        }

        private SpriteAtlas _forgeAtlas;

        public override void Initialize()
        {
            base.Initialize();

            InitializeMenuScene();

            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");

            SetupUI();
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(_forgeAtlas, fontIndex: 2, renderLayer: 999);
            var stage = ui.Stage;
            var skin = ui.Skin;
            var baseButtonStyle = ui.ButtonStyle;

            var mainTable = stage.AddElement(new Table());
            mainTable.SetFillParent(true);

            mainTable.Top().PadTop(50);
            var titleLabel = mainTable.Add(new Label("CRAFTING WORKSHOP", skin)).GetElement<Label>();
            titleLabel.SetFontScale(3.0f);
            mainTable.Row().SetPadTop(30);

            var createButtonStyle = baseButtonStyle.Clone();
            var createButton = new AtlasTextButton("Create New Item", createButtonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            createButton.OnClicked += _ => {
                Debug.Log("Create New Item button clicked");
                _onCreateNewItem();
            };
            mainTable.Add(createButton).SetMinWidth(600).SetMinHeight(100);
            mainTable.Row().SetPadTop(15);

            var browseButtonStyle = baseButtonStyle.Clone();
            var browseButton = new AtlasTextButton("Browse Templates", browseButtonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            browseButton.OnClicked += _ => _onBrowseTemplates();
            mainTable.Add(browseButton).SetMinWidth(600).SetMinHeight(100);
            mainTable.Row().SetPadTop(15);

            var materialsButtonStyle = baseButtonStyle.Clone();
            var materialsButton = new AtlasTextButton("Manage Materials", materialsButtonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            materialsButton.OnClicked += _ => _onManageMaterials();
            mainTable.Add(materialsButton).SetMinWidth(600).SetMinHeight(100);
            mainTable.Row().SetPadTop(15);

            var partsButtonStyle = baseButtonStyle.Clone();
            var partsButton = new AtlasTextButton("Build Parts", partsButtonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            partsButton.OnClicked += _ => _onBuildParts();
            mainTable.Add(partsButton).SetMinWidth(600).SetMinHeight(100);
            mainTable.Row().SetPadTop(15);

            var forgeButtonStyle = baseButtonStyle.Clone();
            var forgeButton = new AtlasTextButton("Forge", forgeButtonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            forgeButton.OnClicked += _ => _onForge();
            mainTable.Add(forgeButton).SetMinWidth(600).SetMinHeight(100);
            mainTable.Row().SetPadTop(30);

            var instructionsLabel = mainTable.Add(new Label(
                "CRAFTING SYSTEM\n\n" +
                "Create New Item: Assemble items using parts\n" +
                "Browse Templates: View and load saved item templates\n" +
                "Manage Materials: Process raw materials, refine, and extract essence\n" +
                "Build Parts: Create custom parts for items\n" +
                "Forge: Smelt, enhance, and repair equipment",
                skin)).GetElement<Label>();
            instructionsLabel.SetFontScale(1.5f);
            mainTable.Row().SetPadTop(30);

            var backButtonStyle = baseButtonStyle.Clone();
            var backButton = new AtlasTextButton("Back", backButtonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            backButton.OnClicked += _ => _onBack();
            mainTable.Add(backButton).SetMinWidth(200).SetMinHeight(80);
        }
    }
}
