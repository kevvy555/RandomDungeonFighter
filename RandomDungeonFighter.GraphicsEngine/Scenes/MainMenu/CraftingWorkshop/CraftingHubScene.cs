using Microsoft.Xna.Framework;
using Nez;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    public class CraftingHubScene : Scene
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

        public override void Initialize()
        {
            base.Initialize();

            ClearColor = Color.Black;

            SetupUI();
        }

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            var canvas = uiEntity.AddComponent(new UICanvas());
            canvas.IsFullScreen = true;
            canvas.RenderLayer = 999;

            var stage = canvas.Stage;
            var skin = CustomSkinHelper.CreateGameSkin(Content);

            var mainTable = stage.AddElement(new Table());
            mainTable.SetFillParent(true);

            var titleStyle = skin.Get<TextButtonStyle>().Clone();
            titleStyle.FontScaleX = 3.0f;
            titleStyle.FontScaleY = 3.0f;

            mainTable.Top().PadTop(50);
            var titleLabel = mainTable.Add(new Label("CRAFTING WORKSHOP", skin)).GetElement<Label>();
            titleLabel.SetFontScale(3.0f);
            mainTable.Row().SetPadTop(30);

            var createButtonStyle = skin.Get<TextButtonStyle>().Clone();
            createButtonStyle.FontScaleX = 2.5f;
            createButtonStyle.FontScaleY = 2.5f;
            createButtonStyle.Up = new PrimitiveDrawable(new Color(0, 100, 0), 6, 2);
            createButtonStyle.Over = new PrimitiveDrawable(new Color(0, 150, 0), 6, 2);
            createButtonStyle.Down = new PrimitiveDrawable(new Color(0, 80, 0), 6, 2);

            var createButton = mainTable.Add(new TextButton("Create New Item", createButtonStyle)).SetMinWidth(600).SetMinHeight(100).GetElement<TextButton>();
            createButton.GetLabel().SetAlignment(Align.Center);
            createButton.OnClicked += btn => {
                Debug.Log("Create New Item button clicked");
                _onCreateNewItem();
            };
            mainTable.Row().SetPadTop(15);

            var browseButtonStyle = skin.Get<TextButtonStyle>().Clone();
            browseButtonStyle.FontScaleX = 2.5f;
            browseButtonStyle.FontScaleY = 2.5f;
            browseButtonStyle.Up = new PrimitiveDrawable(new Color(72, 61, 139), 6, 2);
            browseButtonStyle.Over = new PrimitiveDrawable(new Color(106, 90, 205), 6, 2);
            browseButtonStyle.Down = new PrimitiveDrawable(new Color(60, 50, 120), 6, 2);

            var browseButton = mainTable.Add(new TextButton("Browse Templates", browseButtonStyle)).SetMinWidth(600).SetMinHeight(100).GetElement<TextButton>();
            browseButton.GetLabel().SetAlignment(Align.Center);
            browseButton.OnClicked += btn => _onBrowseTemplates();
            mainTable.Row().SetPadTop(15);

            var materialsButtonStyle = skin.Get<TextButtonStyle>().Clone();
            materialsButtonStyle.FontScaleX = 2.5f;
            materialsButtonStyle.FontScaleY = 2.5f;
            materialsButtonStyle.Up = new PrimitiveDrawable(new Color(0, 0, 139), 6, 2);
            materialsButtonStyle.Over = new PrimitiveDrawable(new Color(0, 0, 205), 6, 2);
            materialsButtonStyle.Down = new PrimitiveDrawable(new Color(0, 0, 120), 6, 2);

            var materialsButton = mainTable.Add(new TextButton("Manage Materials", materialsButtonStyle)).SetMinWidth(600).SetMinHeight(100).GetElement<TextButton>();
            materialsButton.GetLabel().SetAlignment(Align.Center);
            materialsButton.OnClicked += btn => _onManageMaterials();
            mainTable.Row().SetPadTop(15);

            var partsButtonStyle = skin.Get<TextButtonStyle>().Clone();
            partsButtonStyle.FontScaleX = 2.5f;
            partsButtonStyle.FontScaleY = 2.5f;
            partsButtonStyle.Up = new PrimitiveDrawable(new Color(128, 128, 128), 6, 2);
            partsButtonStyle.Over = new PrimitiveDrawable(new Color(169, 169, 169), 6, 2);
            partsButtonStyle.Down = new PrimitiveDrawable(new Color(105, 105, 105), 6, 2);

            var partsButton = mainTable.Add(new TextButton("Build Parts", partsButtonStyle)).SetMinWidth(600).SetMinHeight(100).GetElement<TextButton>();
            partsButton.GetLabel().SetAlignment(Align.Center);
            partsButton.OnClicked += btn => _onBuildParts();
            mainTable.Row().SetPadTop(15);

            var forgeButtonStyle = skin.Get<TextButtonStyle>().Clone();
            forgeButtonStyle.FontScaleX = 2.5f;
            forgeButtonStyle.FontScaleY = 2.5f;
            forgeButtonStyle.Up = new PrimitiveDrawable(new Color(139, 69, 19), 6, 2); // Saddle brown for forge theme
            forgeButtonStyle.Over = new PrimitiveDrawable(new Color(205, 92, 92), 6, 2); // Indian red highlight
            forgeButtonStyle.Down = new PrimitiveDrawable(new Color(120, 60, 15), 6, 2);

            var forgeButton = mainTable.Add(new TextButton("Forge", forgeButtonStyle)).SetMinWidth(600).SetMinHeight(100).GetElement<TextButton>();
            forgeButton.GetLabel().SetAlignment(Align.Center);
            forgeButton.OnClicked += btn => _onForge();
            mainTable.Row().SetPadTop(30);

            var instructionsLabel = mainTable.Add(new Label(
                "CRAFTING SYSTEM\n\n" +
                "Create New Item: Assemble items using parts\n" +
                "Browse Templates: View and load saved item templates\n" +
                "Manage Materials: Organize crafting materials (Coming Soon)\n" +
                "Build Parts: Create custom parts for items\n" +
                "Forge: Smelt, enhance, and repair equipment",
                skin)).GetElement<Label>();
            instructionsLabel.SetFontScale(1.5f);
            mainTable.Row().SetPadTop(30);

            var backButtonStyle = skin.Get<TextButtonStyle>().Clone();
            backButtonStyle.FontScaleX = 2.0f;
            backButtonStyle.FontScaleY = 2.0f;

            var backButton = mainTable.Add(new TextButton("Back", backButtonStyle)).SetMinWidth(200).SetMinHeight(80).GetElement<TextButton>();
            backButton.GetLabel().SetAlignment(Align.Center);
            backButton.OnClicked += btn => _onBack();
        }
    }
}
