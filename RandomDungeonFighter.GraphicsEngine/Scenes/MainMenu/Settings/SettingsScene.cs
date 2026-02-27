using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Settings
{
    /// <summary>
    /// Settings scene following the same layout pattern as ForgeScene
    /// </summary>
    public class SettingsScene : Scene
    {
        private readonly Action _onBack;

        public SettingsScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            // Use Nez's design resolution for consistent scaling across all resolutions
            SetDesignResolution(1920, 1080, SceneResolutionPolicy.ShowAllPixelPerfect);

            ClearColor = Color.Black;

            SetupUI();
        }

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            var canvas = uiEntity.AddComponent(new UICanvas());
            canvas.IsFullScreen = true;
            canvas.RenderLayer = 0;

            var stage = canvas.Stage;

            // Title
            var titleTable = stage.AddElement(new Table());
            titleTable.SetFillParent(true);
            titleTable.Top().PadTop(40);

            var skin = CustomSkinHelper.CreateGameSkin(Content);
            var titleStyle = skin.Get<LabelStyle>();

            var titleLabel = titleTable.Add(new Label("Settings", titleStyle)).GetElement<Label>();
            titleLabel.SetFontScale(3.0f);

            // Main content table with padding
            var contentTable = stage.AddElement(new Table());
            contentTable.SetFillParent(true);
            contentTable.Pad(100, 80, 110, 80);
            contentTable.Top();

            // Settings sections
            var settingsSection = new Table();
            contentTable.Add(settingsSection).Fill().Expand();

            // Audio Settings
            AddSettingRow(settingsSection, skin, "Master Volume:");
            AddSliderSetting(settingsSection, skin, 0.8f);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Music Volume:");
            AddSliderSetting(settingsSection, skin, 0.7f);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Effects Volume:");
            AddSliderSetting(settingsSection, skin, 0.8f);
            settingsSection.Row().SetPadTop(50);

            // Graphics Settings
            AddSettingLabel(settingsSection, skin, "Graphics");
            settingsSection.Row().SetPadTop(15);

            AddSettingRow(settingsSection, skin, "Full Screen:");
            AddToggleSetting(settingsSection, skin, true);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "V-Sync:");
            AddToggleSetting(settingsSection, skin, true);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Resolution:");
            AddResolutionDropdown(settingsSection, skin, "1920x1080");
            settingsSection.Row().SetPadTop(50);

            // Gameplay Settings
            AddSettingLabel(settingsSection, skin, "Gameplay");
            settingsSection.Row().SetPadTop(15);

            AddSettingRow(settingsSection, skin, "Difficulty:");
            AddDifficultyDropdown(settingsSection, skin, "Normal");
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Show Tooltips:");
            AddToggleSetting(settingsSection, skin, true);

            // Back button
            var backBar = stage.AddElement(new Table());
            backBar.SetFillParent(true);
            backBar.Bottom().PadBottom(30);

            var backButtonStyle = skin.Get<TextButtonStyle>().Clone();
            backButtonStyle.FontScaleX = 2.0f;
            backButtonStyle.FontScaleY = 2.0f;

            var backButtonCell = backBar.Add(new TextButton("Back to Menu", backButtonStyle));
            backButtonCell.SetMinWidth(320).SetMinHeight(70);

            var backButton = backButtonCell.GetElement<TextButton>();
            backButton.GetLabel().SetAlignment(Align.Center);
            backButton.OnClicked += _ => _onBack();

            Debug.Log("SettingsScene UI setup complete");
        }

        private void AddSettingLabel(Table parent, Skin skin, string text)
        {
            var label = parent.Add(new Label(text, skin)).GetElement<Label>();
            label.SetFontScale(2.0f);
        }

        private void AddSettingRow(Table parent, Skin skin, string label)
        {
            var labelWidget = parent.Add(new Label(label, skin)).Width(300).GetElement<Label>();
            labelWidget.SetFontScale(1.5f);
        }

        private void AddSliderSetting(Table parent, Skin skin, float value)
        {
            var slider = parent.Add(new Slider(0f, 1f, 0.1f, false, skin.Get<SliderStyle>())).Width(200);
            slider.GetElement<Slider>().SetValue(value);
        }

        private void AddToggleSetting(Table parent, Skin skin, bool isEnabled)
        {
            var checkBox = parent.Add(new CheckBox("", skin.Get<CheckBoxStyle>())).Left();
            checkBox.GetElement<CheckBox>().IsChecked = isEnabled;
        }

        private void AddResolutionDropdown(Table parent, Skin skin, string currentResolution)
        {
            var selectBox = new SelectBox<string>(skin.Get<SelectBoxStyle>());
            selectBox.SetItems("1280x720", "1920x1080", "2560x1440", "3840x2160");
            selectBox.SetSelected(currentResolution);
            parent.Add(selectBox).Width(200);
        }

        private void AddDifficultyDropdown(Table parent, Skin skin, string currentDifficulty)
        {
            var selectBox = new SelectBox<string>(skin.Get<SelectBoxStyle>());
            selectBox.SetItems("Easy", "Normal", "Hard", "Hardcore");
            selectBox.SetSelected(currentDifficulty);
            parent.Add(selectBox).Width(200);
        }
    }
}
