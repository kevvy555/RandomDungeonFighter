using Microsoft.Xna.Framework;
using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.ControlTesting
{
    public class SelectBoxTestingScene : BaseScene
    {
        private readonly Action _onBack;
        private SpriteAtlas _forgeAtlas;

        private UICanvas _canvas;
        private Table _mainTable;
        private Table _gridTable;
        private Cell _backButtonCell;

        private readonly List<AtlasTextButton> _testButtons = new();

        private static readonly Color ButtonTextColor = new(230, 215, 181);
        private static readonly Color ButtonShadowColor = new(46, 30, 3);
        private static readonly Vector2 ShadowOffset = new(3f, 3f);

        private GameSkin _gameSkin;
        private Table _contentTable;

        public SelectBoxTestingScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeMenuScene();
            ClearColor = Color.Black;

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
            try
            {
                var ui = CreateMenuUi(_forgeAtlas);
                _canvas = ui.Canvas;
                var stage = ui.Stage;
                _gameSkin = ui.Skin as GameSkin ?? new GameSkin();

                _mainTable = new Table();
                _mainTable.SetFillParent(true);
                _mainTable.Pad(40, 40, 40, 40);

                // Title
                var titleStyle = CreateLabelStyle(_gameSkin, Fonts.Count > 3 ? Fonts[3] : null);
                var titleLabel = new Label("SelectBox Testing", titleStyle);
                titleLabel.SetFontScale(1.5f);
                _mainTable.Add(titleLabel).Center().Pad(20).Fill();
                _mainTable.Row();

                // Content container with scroll
                _contentTable = new Table();
                _contentTable.Pad(20);
                
                var scrollPane = new ScrollPane(_contentTable, _gameSkin);
                scrollPane.SetScrollingDisabled(true, false);
                _mainTable.Add(scrollPane).Expand().Fill();
                _mainTable.Row();

                // Add all independent test controls
                AddEmptySelectBoxTest();
                AddPlaceholderTest();
                AddCustomPlaceholderTest();
                AddNoPlaceholderTest();
                AddFewItemsTest();
                AddManyItemsTest();
                AddNarrowSelectBoxTest();
                AddWideSelectBoxTest();
                AddCustomPaddingTest();
                AddFixedHeightTest();
                AddSmallSelectBoxTest();
                AddNumericTierTest();
                AddLongTextTest();

                // Back button
                var backStyle = CreateButtonStyle(_gameSkin, Fonts.Count > 2 ? Fonts[2] : null);
                var backButton = new AtlasTextButton("Back to Menu", backStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
                backButton.OnClicked += _ => _onBack();
                _testButtons.Add(backButton);
                _backButtonCell = _contentTable.Add(backButton).Center().Pad(20).SetMinWidth(300);

                stage.AddElement(_mainTable);
            }
            catch (Exception ex)
            {
                Debug.Error($"SelectBoxTestingScene UI setup failed: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void AddEmptySelectBoxTest()
        {
            AddTestLabel("Empty SelectBox", "No items");
            try
            {
                var items = new List<string>();
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);

                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddPlaceholderTest()
        {
            AddTestLabel("Default Placeholder", "Shows 'Select...' until user picks an item");
            try
            {
                var items = new List<string> { "Copper", "Iron", "Steel", "Gold", "Platinum" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);

                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddCustomPlaceholderTest()
        {
            AddTestLabel("Custom Placeholder", "Custom text and color");
            try
            {
                var items = new List<string> { "Sword", "Shield", "Bow", "Staff" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetPlaceholderText("Choose weapon...");
                selectBox.SetPlaceholderColor(new Color(200, 170, 100));

                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddNoPlaceholderTest()
        {
            AddTestLabel("No Placeholder", "Auto-selects first item (classic behavior)");
            try
            {
                var items = new List<string> { "Fire", "Water", "Earth", "Air" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetShowPlaceholder(false);

                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddFewItemsTest()
        {
            AddTestLabel("Few Items", "5 items, default size");
            try
            {
                var items = new List<string> { "Copper", "Iron", "Steel", "Gold", "Platinum" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetSelected("Iron");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddManyItemsTest()
        {
            AddTestLabel("Many Items (Scrollable)", "30 items, scroll at 200px");
            try
            {
                var items = new List<string>();
                for (int i = 1; i <= 30; i++)
                {
                    items.Add($"Material #{i}");
                }
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetSelected("Material #1");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddNarrowSelectBoxTest()
        {
            AddTestLabel("Narrow Control", "Fixed width 80px");
            try
            {
                var items = new List<string> { "Yes", "No", "Maybe" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetMinSize(80, 44);
                selectBox.SetSelected("Maybe");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddWideSelectBoxTest()
        {
            AddTestLabel("Wide Control", "Default width (fits content)");
            try
            {
                var items = new List<string> { "Process Type A", "Process Type B", "Process Type C" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetSelected("Process Type A");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddCustomPaddingTest()
        {
            AddTestLabel("Custom Padding", "16px horiz, 12px vert padding");
            try
            {
                var items = new List<string> { "Light", "Medium", "Heavy", "Ultra Heavy" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetMinSize(200, 50);  // Custom size instead of padding
                selectBox.SetSelected("Medium");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddFixedHeightTest()
        {
            AddTestLabel("Fixed Height (52px)", "Taller control");
            try
            {
                var items = new List<string> { "Quality 1", "Quality 2", "Quality 3", "Quality 4", "Quality 5" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetMinSize(150, 52);
                selectBox.SetSelected("Quality 3");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddSmallSelectBoxTest()
        {
            AddTestLabel("Small Control", "Compact sizing");
            try
            {
                var items = new List<string> { "A", "B", "C", "D" };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetMinSize(60, 32);
                selectBox.SetSelected("B");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddNumericTierTest()
        {
            AddTestLabel("Numeric Tier Selector", "10 numeric tiers");
            try
            {
                var items = Enumerable.Range(0, 10).Select(i => i.ToString()).ToList();
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetSelected("0");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddLongTextTest()
        {
            AddTestLabel("Long Text Items", "Long text handling");
            try
            {
                var items = new List<string>
                {
                    "This is a very long material name that should wrap",
                    "Another extremely long option here",
                    "Short",
                    "Yet another very long selection option"
                };
                var selectBox = new AtlasSelectBox<string>(items, _gameSkin);
                selectBox.SetSelected("Short");
                
                ConfigureTestControl(selectBox);
            }
            catch (Exception ex)
            {
                AddErrorLabel(ex);
            }
        }

        private void AddTestLabel(string title, string description)
        {
            var titleLabel = new Label(title, _gameSkin.Get<LabelStyle>());
            _contentTable.Add(titleLabel).Left().Pad(10, 10, 5, 10);
            _contentTable.Row();

            var descLabel = new Label(description, _gameSkin.Get<LabelStyle>());
            _contentTable.Add(descLabel).Left().Pad(0, 20, 0, 10);
            _contentTable.Row();
        }

        private void ConfigureTestControl(AtlasSelectBox<string> selectBox)
        {
            // Add control to wrapper for consistent spacing
            var wrapper = new Table();
            wrapper.Add(selectBox).Left().Pad(10).SetMinWidth(20);
            _contentTable.Add(wrapper).Left().Fill().Pad(10);
            _contentTable.Row();

            // Spacer between tests
            _contentTable.Add().Height(20);
            _contentTable.Row();
        }

        private void AddErrorLabel(Exception ex)
        {
            var errorLabel = new Label($"ERROR: {ex.Message}", _gameSkin.Get<LabelStyle>());
            _contentTable.Add(errorLabel).Left().Pad(10);
            _contentTable.Row();
        }

        public override void Update()
        {
            base.Update();

            ApplyDesignResolution();
        }

        private LabelStyle CreateLabelStyle(GameSkin skin, BitmapFont font)
        {
            var style = skin.Get<LabelStyle>().Clone();
            if (font != null)
                style.Font = font;
            return style;
        }

        private TextButtonStyle CreateButtonStyle(GameSkin skin, BitmapFont font)
        {
            var style = skin.Get<TextButtonStyle>().Clone();
            if (font != null)
                style.Font = font;
            return style;
        }
    }
}
