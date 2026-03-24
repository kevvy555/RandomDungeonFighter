using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu
{
    /// <summary>
    /// Pause/save scene accessible from gameplay via the Esc key.
    /// Provides a Save button and a Back button to return to the game.
    /// </summary>
    public class SaveGameScene : BaseScene
    {
        private readonly Action _onSave;
        private readonly Action _onBack;
        private SpriteAtlas _forgeAtlas;

        public SaveGameScene(Action onSave, Action onBack)
        {
            _onSave = onSave;
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();
            InitializeMenuScene();

            try
            {
                _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
            }

            SetupUI();
        }

        private void SetupUI()
        {
            var ui = CreateMenuUi(_forgeAtlas, fontIndex: 2, renderLayer: 999);
            var stage = ui.Stage;
            var buttonStyle = ui.ButtonStyle;

            var table = stage.AddElement(new Table());
            table.SetFillParent(true);
            table.Center();

            // Title
            var skin = CustomSkinHelper.CreateGameSkin(Content);
            var titleStyle = skin.Get<LabelStyle>();
            var title = new FancyLabel("GAME PAUSED", skin);
            title.SetFontColor(new Color(255, 215, 0));
            table.Add(title).Center().SetExpandX().SetPadBottom(40);
            table.Row();

            // Buttons
            const float btnPad = 7.5f;
            const float btnWidth = 300f;

            var saveButton = new AtlasTextButton("Save Game", buttonStyle, Color.Black, new Microsoft.Xna.Framework.Vector2(3f, 3f), enableChecked: false);
            saveButton.OnClicked += _ => _onSave();
            table.Add(saveButton).Center().Pad(btnPad).SetMinWidth(btnWidth);
            table.Row().SetPadTop(15);

            var backButton = new AtlasTextButton("Back to Game", buttonStyle, Color.Black, new Microsoft.Xna.Framework.Vector2(3f, 3f), enableChecked: false);
            backButton.OnClicked += _ => _onBack();
            table.Add(backButton).Center().Pad(btnPad).SetMinWidth(btnWidth);
        }
    }
}
