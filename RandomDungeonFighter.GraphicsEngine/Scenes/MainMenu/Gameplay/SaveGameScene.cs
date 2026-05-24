using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Threading.Tasks;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay
{
    /// <summary>
    /// Pause/save scene accessible from gameplay via the Esc key.
    /// Provides Save, Back to Game, and Quit (return to lobby). Shows a "Game Saved!" notification on successful save.
    /// </summary>
    public class SaveGameScene : BaseScene
    {
        private readonly Func<Task<bool>> _onSave;
        private readonly Action _onBack;
        private readonly Action _onQuitToLobby;
        private SpriteAtlas _forgeAtlas;
        private Label _notificationLabel;

        public SaveGameScene(Func<Task<bool>> onSave, Action onBack, Action onQuitToLobby)
        {
            _onSave = onSave;
            _onBack = onBack;
            _onQuitToLobby = onQuitToLobby;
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
            var title = new FancyLabel("GAME PAUSED", skin);
            title.SetFontColor(SaveGameScenePolicy.TitleColor);
            table.Add(title).Center().SetExpandX().SetPadBottom(SaveGameScenePolicy.TitlePadBottomPixels);
            table.Row();

            // Buttons
            var btnPad = SaveGameScenePolicy.ButtonPadPixels;
            var btnWidth = SaveGameScenePolicy.ButtonMinWidthPixels;

            var saveButton = new AtlasTextButton("Save Game", buttonStyle, Color.Black, new Microsoft.Xna.Framework.Vector2(3f, 3f), enableChecked: false);
            saveButton.OnClicked += _ => OnSaveClicked();
            table.Add(saveButton).Center().Pad(btnPad).SetMinWidth(btnWidth);
            table.Row().SetPadTop(SaveGameScenePolicy.RowPadTopPixels);

            var backButton = new AtlasTextButton("Back to Game", buttonStyle, Color.Black, new Microsoft.Xna.Framework.Vector2(3f, 3f), enableChecked: false);
            backButton.OnClicked += _ => _onBack();
            table.Add(backButton).Center().Pad(btnPad).SetMinWidth(btnWidth);
            table.Row().SetPadTop(SaveGameScenePolicy.RowPadTopPixels);

            var quitButton = new AtlasTextButton("Quit", buttonStyle, Color.Black, new Microsoft.Xna.Framework.Vector2(3f, 3f), enableChecked: false);
            quitButton.OnClicked += _ => _onQuitToLobby();
            table.Add(quitButton).Center().Pad(btnPad).SetMinWidth(btnWidth);

            // Notification label (hidden initially)
            table.Row().SetPadTop(SaveGameScenePolicy.NotificationRowPadTopPixels);
            _notificationLabel = new Label(SaveGameScenePolicy.FormatSaveNotificationText(true));
            _notificationLabel.SetFontColor(SaveGameScenePolicy.SuccessColor);
            _notificationLabel.SetFontScale(SaveGameScenePolicy.NotificationFontScale);
            _notificationLabel.SetVisible(false);
            table.Add(_notificationLabel).Center();
        }

        private async void OnSaveClicked()
        {
            try
            {
                var success = await _onSave();
                _notificationLabel.SetVisible(true);
                _notificationLabel.SetText(SaveGameScenePolicy.FormatSaveNotificationText(success));
                _notificationLabel.SetFontColor(SaveGameScenePolicy.ResolveSaveNotificationColor(success));
            }
            catch (Exception ex)
            {
                _notificationLabel.SetVisible(true);
                _notificationLabel.SetText(SaveGameScenePolicy.FormatSaveNotificationText(false));
                _notificationLabel.SetFontColor(SaveGameScenePolicy.FailureColor);
                System.Diagnostics.Debug.WriteLine($"Save error: {ex.Message}");
            }
        }
    }
}
