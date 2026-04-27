using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Settings
{
    /// <summary>
    /// Settings scene following the same layout pattern as ForgeScene
    /// </summary>
    public class SettingsScene : Scene
    {
        private readonly Action _onBack;
        private readonly Action<int, int>? _onApplyWindowResolution;
        private readonly Action<bool>? _onFullscreenChanged;
        private readonly Action<float>? _onMasterVolumeChanged;
        private readonly Action<float>? _onMusicVolumeChanged;
        private readonly Action<float>? _onEffectsVolumeChanged;
        private readonly Action<bool>? _onMuteChanged;
        private readonly int _currentWidth;
        private readonly int _currentHeight;
        private readonly bool _currentFullscreen;
        private readonly float _currentMasterVolume;
        private readonly float _currentMusicVolume;
        private readonly float _currentEffectsVolume;
        private readonly bool _currentMuted;

        private int _pendingWindowWidth;
        private int _pendingWindowHeight;

        /// <summary>Windowed client resolutions shown in the settings list (and covered by unit tests for regression).</summary>
        public static (int W, int H, string Label)[] ResolutionOptions { get; } =
        [
            (1280,  720, "1280x720"),
            (1366,  768, "1366x768"),
            (1600,  900, "1600x900"),
            (1920, 1000, "1920x1000"),
            (1920, 1080, "1920x1080"),
            (2560, 1340, "2560x1340"),
            (2560, 1440, "2560x1440"),
            (3840, 2160, "3840x2160"),
        ];

        public SettingsScene(
            Action onBack,
            Action<int, int>? onApplyWindowResolution = null,
            Action<bool>? onFullscreenChanged = null,
            Action<float>? onMasterVolumeChanged = null,
            Action<float>? onMusicVolumeChanged = null,
            Action<float>? onEffectsVolumeChanged = null,
            Action<bool>? onMuteChanged = null,
            int currentWidth = 1920,
            int currentHeight = 1000,
            bool currentFullscreen = false,
            float currentMasterVolume = 0.8f,
            float currentMusicVolume = 0.7f,
            float currentEffectsVolume = 0.8f,
            bool currentMuted = false)
        {
            _onBack = onBack;
            _onApplyWindowResolution = onApplyWindowResolution;
            _onFullscreenChanged = onFullscreenChanged;
            _onMasterVolumeChanged = onMasterVolumeChanged;
            _onMusicVolumeChanged = onMusicVolumeChanged;
            _onEffectsVolumeChanged = onEffectsVolumeChanged;
            _onMuteChanged = onMuteChanged;
            _currentWidth = currentWidth;
            _currentHeight = currentHeight;
            _currentFullscreen = currentFullscreen;
            _currentMasterVolume = currentMasterVolume;
            _currentMusicVolume = currentMusicVolume;
            _currentEffectsVolume = currentEffectsVolume;
            _currentMuted = currentMuted;
            _pendingWindowWidth = currentWidth;
            _pendingWindowHeight = currentHeight;
        }

        public override void Initialize()
        {
            base.Initialize();

            SetDesignResolution(Screen.Width, Screen.Height, SceneResolutionPolicy.None);

            ClearColor = Color.Black;

            SetupUI();
        }

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            var canvas = uiEntity.AddComponent(new UICanvas());
            canvas.IsFullScreen = false;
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
            AddSliderSetting(settingsSection, skin, _currentMasterVolume, _onMasterVolumeChanged);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Music Volume:");
            AddSliderSetting(settingsSection, skin, _currentMusicVolume, _onMusicVolumeChanged);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Effects Volume:");
            AddSliderSetting(settingsSection, skin, _currentEffectsVolume, _onEffectsVolumeChanged);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Mute Audio:");
            AddToggleSetting(settingsSection, skin, _currentMuted, _onMuteChanged);
            settingsSection.Row().SetPadTop(50);

            // Graphics Settings
            AddSettingLabel(settingsSection, skin, "Graphics");
            settingsSection.Row().SetPadTop(15);

            AddSettingRow(settingsSection, skin, "Full Screen:");
            AddToggleSetting(settingsSection, skin, _currentFullscreen, _onFullscreenChanged);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "V-Sync:");
            AddToggleSetting(settingsSection, skin, true);
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Resolution:");
            AddResolutionDropdown(settingsSection, skin);
            settingsSection.Row().SetPadTop(50);

            // Gameplay Settings
            AddSettingLabel(settingsSection, skin, "Gameplay");
            settingsSection.Row().SetPadTop(15);

            AddSettingRow(settingsSection, skin, "Difficulty:");
            AddDifficultyDropdown(settingsSection, skin, "Normal");
            settingsSection.Row().SetPadTop(30);

            AddSettingRow(settingsSection, skin, "Show Tooltips:");
            AddToggleSetting(settingsSection, skin, true);

            // Bottom bar: return + apply
            var backBar = stage.AddElement(new Table());
            backBar.SetFillParent(true);
            backBar.Bottom().PadBottom(30);

            const float bottomBtnW = 150f;
            const float bottomBtnH = 50f;

            var backButtonStyle = skin.Get<TextButtonStyle>().Clone();
            backButtonStyle.FontScaleX = 1.5f;
            backButtonStyle.FontScaleY = 1.5f;

            var applyButtonStyle = skin.Get<TextButtonStyle>().Clone();
            applyButtonStyle.FontScaleX = 1.5f;
            applyButtonStyle.FontScaleY = 1.5f;

            var backButtonCell = backBar.Add(new TextButton("Back", backButtonStyle));
            backButtonCell.Pad(0, 0, 0, 20);
            backButtonCell.SetMinWidth(bottomBtnW).SetMinHeight(bottomBtnH).Width(bottomBtnW).Height(bottomBtnH);

            var backButton = backButtonCell.GetElement<TextButton>();
            backButton.GetLabel().SetAlignment(Align.Center);
            backButton.OnClicked += _ => _onBack();

            var applyButtonCell = backBar.Add(new TextButton("Apply", applyButtonStyle));
            applyButtonCell.SetMinWidth(bottomBtnW).SetMinHeight(bottomBtnH).Width(bottomBtnW).Height(bottomBtnH);
            var applyButton = applyButtonCell.GetElement<TextButton>();
            applyButton.GetLabel().SetAlignment(Align.Center);
            applyButton.OnClicked += _ =>
            {
                _onApplyWindowResolution?.Invoke(_pendingWindowWidth, _pendingWindowHeight);
            };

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

        private void AddSliderSetting(Table parent, Skin skin, float value, Action<float>? onChanged = null)
        {
            var cell = parent.Add(new Slider(0f, 1f, 0.1f, false, skin.Get<SliderStyle>())).Width(200);
            var slider = cell.GetElement<Slider>();
            slider.SetValue(value);
            if (onChanged != null)
                slider.OnChanged += onChanged;
        }

        private void AddToggleSetting(Table parent, Skin skin, bool isEnabled, Action<bool>? onChanged = null)
        {
            var cell = parent.Add(new CheckBox("", skin.Get<CheckBoxStyle>())).Left();
            var checkBox = cell.GetElement<CheckBox>();
            checkBox.IsChecked = isEnabled;
            if (onChanged != null)
                checkBox.OnChanged += onChanged;
        }

        private void AddResolutionDropdown(Table parent, Skin skin)
        {
            var labels = ResolutionOptions.Select(r => r.Label).ToArray();
            var currentLabel = ResolutionOptions.FirstOrDefault(r => r.W == _currentWidth && r.H == _currentHeight).Label
                               ?? $"{_currentWidth}x{_currentHeight}";

            var selectBox = new SelectBox<string>(skin.Get<SelectBoxStyle>());
            selectBox.SetItems(labels);
            selectBox.SetSelected(currentLabel);
            selectBox.OnChanged = label =>
            {
                var match = ResolutionOptions.FirstOrDefault(r => r.Label == label);
                if (match == default) return;
                _pendingWindowWidth = match.W;
                _pendingWindowHeight = match.H;
            };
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
