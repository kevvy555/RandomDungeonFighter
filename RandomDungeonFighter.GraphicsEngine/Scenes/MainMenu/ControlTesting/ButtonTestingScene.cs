using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.BitmapFonts;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.ControlTesting
{
    public class ButtonTestingScene : BaseScene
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
        private static readonly Color AlternateShadowColor = new(80, 20, 20);
        private static readonly Vector2 ShadowOffset = new(3f, 3f);
        private static readonly Vector2 LargeShadowOffset = new(5f, 5f);
        private static readonly Vector2 SmallShadowOffset = new(1f, 1f);

        private readonly List<ButtonTestCase> _testCases = new();

        public ButtonTestingScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            InitializeMenuScene();
            ClearColor = Color.Black;

            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
            InitializeTestCases();
            SetupUI();
        }

        private void InitializeTestCases()
        {
            _testCases.Clear();

            // Row 1: Standard vs Wide Fixed Width
            _testCases.Add(new ButtonTestCase
            {
                Text = "Standard",
                FontIndex = 1,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Pad(5),
                Description = "Default sizing"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Wide Fixed",
                FontIndex = 1,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Width(300).Pad(5),
                Description = "Fixed width 300px"
            });

            // Row 2: Small Font vs Large Font
            _testCases.Add(new ButtonTestCase
            {
                Text = "Small Font",
                FontIndex = 0,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = SmallShadowOffset,
                CellConfig = cell => cell.Pad(5),
                Description = "Smallest font"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Large Font",
                FontIndex = 4,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = LargeShadowOffset,
                CellConfig = cell => cell.Pad(5),
                Description = "Largest font"
            });

            // Row 3: Fill vs Expand
            _testCases.Add(new ButtonTestCase
            {
                Text = "Fill Width",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Fill(1f, 0f).Pad(5),
                Description = "Fills cell width"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Expand",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Expand().Pad(5),
                Description = "Expands in cell"
            });

            // Row 4: Fixed Height Variations
            _testCases.Add(new ButtonTestCase
            {
                Text = "Tall",
                FontIndex = 1,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Height(80).Pad(5),
                Description = "Fixed height 80px"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Short",
                FontIndex = 1,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Height(40).Pad(5),
                Description = "Fixed height 40px"
            });

            // Row 5: Long Text Variations
            _testCases.Add(new ButtonTestCase
            {
                Text = "This is a very long button label for testing",
                FontIndex = 0,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Pad(5),
                Description = "Long text, small font"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Another long label example",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Width(250).Pad(5),
                Description = "Long text, fixed width"
            });

            // Row 6: Padding Variations
            _testCases.Add(new ButtonTestCase
            {
                Text = "Heavy Padding",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Pad(20, 30, 20, 30),
                Description = "Large cell padding"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Minimal Padding",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Pad(2),
                Description = "Minimal cell padding"
            });

            // Row 7: Shadow Variations
            _testCases.Add(new ButtonTestCase
            {
                Text = "Large Shadow",
                FontIndex = 3,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = LargeShadowOffset,
                CellConfig = cell => cell.Pad(5),
                Description = "Large shadow offset"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Red Shadow",
                FontIndex = 3,
                ShadowColor = AlternateShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Pad(5),
                Description = "Alternate shadow color"
            });

            // Row 8: Disabled and Checked States
            _testCases.Add(new ButtonTestCase
            {
                Text = "Disabled Button",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                IsDisabled = true,
                CellConfig = cell => cell.Pad(5),
                Description = "Disabled state"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Checked Button",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                IsChecked = true,
                CellConfig = cell => cell.Pad(5),
                Description = "Checked state"
            });

            // Row 9: Size Combinations
            _testCases.Add(new ButtonTestCase
            {
                Text = "Wide & Tall",
                FontIndex = 3,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Width(350).Height(70).Pad(5),
                Description = "Fixed width & height"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Small",
                FontIndex = 0,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = SmallShadowOffset,
                CellConfig = cell => cell.Width(100).Height(30).Pad(5),
                Description = "Small fixed size"
            });

            // Row 10: Fill Both Axes
            _testCases.Add(new ButtonTestCase
            {
                Text = "Fill Both",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Fill().Pad(5),
                Description = "Fills width & height"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Grow",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Grow().Pad(5),
                Description = "Grows in cell"
            });

            // Row 11: Fancy Font Variations
            _testCases.Add(new ButtonTestCase
            {
                Text = "Fancy Font",
                FontIndex = 5,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Pad(5),
                Description = "Fancy/decorative font"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Fancy Wide",
                FontIndex = 5,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Width(300).Pad(5),
                Description = "Fancy font, fixed width"
            });

            // Row 12: Alignment Tests
            _testCases.Add(new ButtonTestCase
            {
                Text = "Left Aligned",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Left().Width(250).Pad(5),
                Description = "Left-aligned in cell"
            });
            _testCases.Add(new ButtonTestCase
            {
                Text = "Right Aligned",
                FontIndex = 2,
                ShadowColor = ButtonShadowColor,
                ShadowOffset = ShadowOffset,
                CellConfig = cell => cell.Right().Width(250).Pad(5),
                Description = "Right-aligned in cell"
            });
        }

        private void SetupUI()
        {
            try
            {
                // Set debug colors for all tables
                Table.DebugTableColor = new Color(255, 0, 255, 150); // Magenta for table borders
                Table.DebugCellColor = new Color(255, 255, 0, 100); // Yellow for cell borders

                var ui = CreateMenuUi(_forgeAtlas);
                _canvas = ui.Canvas;
                var stage = ui.Stage;
                var skin = ui.Skin;

                _mainTable = new Table();
                _mainTable.SetFillParent(true);
                _mainTable.Pad(40);
                _mainTable.SetDebug(true, true);

                // Title
                var titleStyle = CreateButtonStyle(skin, Fonts.Count > 3 ? Fonts[3] : null);
                var titleLabel = new Label("Button Test Variations", titleStyle.Font, ButtonTextColor);
                titleLabel.SetFontScale(1.2f);
                _mainTable.Add(titleLabel).Center().Pad(10).Expand();
                _mainTable.Row();

                // Scrollable content
                var scrollPane = new ScrollPane(null, skin);
                _gridTable = new Table();
                _gridTable.Pad(10);
                _gridTable.SetDebug(true, true);

                // Add column headers
                var headerFont = Fonts.Count > 1 ? Fonts[1] : null;
                var headerLeft = new Label("Column 1", headerFont, new Color(200, 200, 255));
                var headerRight = new Label("Column 2", headerFont, new Color(200, 200, 255));
                _gridTable.Add(headerLeft).Center().Pad(5).SetMinWidth(300);
                _gridTable.Add(headerRight).Center().Pad(5).SetMinWidth(300);
                _gridTable.Row();

                // Add separator line
                _gridTable.Row().SetPadTop(5).SetPadBottom(5);

                // Add all test cases in pairs (2 columns)
                for (int i = 0; i < _testCases.Count; i += 2)
                {
                    var leftCase = _testCases[i];
                    var rightCase = i + 1 < _testCases.Count ? _testCases[i + 1] : null;

                    // Add buttons
                    AddTestButton(_gridTable, leftCase, skin);
                    if (rightCase != null)
                    {
                        AddTestButton(_gridTable, rightCase, skin);
                    }
                    else
                    {
                        _gridTable.Add().Expand();
                    }
                    _gridTable.Row();

                    // Add description row
                    var leftDesc = new Label(leftCase.Description, Fonts.Count > 0 ? Fonts[0] : null, new Color(180, 180, 180));
                    leftDesc.SetFontScale(0.8f);
                    _gridTable.Add(leftDesc).Center().Pad(2, 2, 8, 2);

                    if (rightCase != null)
                    {
                        var rightDesc = new Label(rightCase.Description, Fonts.Count > 0 ? Fonts[0] : null, new Color(180, 180, 180));
                        rightDesc.SetFontScale(0.8f);
                        _gridTable.Add(rightDesc).Center().Pad(2, 2, 8, 2);
                    }
                    else
                    {
                        _gridTable.Add();
                    }
                    _gridTable.Row();

                    // Add spacing between rows
                    if (i + 2 < _testCases.Count)
                    {
                        _gridTable.Row().SetPadTop(10);
                    }
                }

                scrollPane.SetWidget(_gridTable);
                scrollPane.SetDebug(true);
                _mainTable.Add(scrollPane).Grow().Pad(10);
                _mainTable.Row();

                // Back button
                var backStyle = CreateButtonStyle(skin, Fonts.Count > 1 ? Fonts[1] : null);
                var backButton = new AtlasTextButton("Back to UI Testing", backStyle, ButtonShadowColor, ShadowOffset, enableChecked: false);
                backButton.OnClicked += _ => _onBack();
                _testButtons.Add(backButton);
                _backButtonCell = _mainTable.Add(backButton).Center().Pad(20);

                stage.AddElement(_mainTable);
                stage.SetDebugAll(true);

                ApplyResponsiveLayout();
            }
            catch (Exception ex)
            {
                Debug.Error($"ButtonTestingScene UI setup failed: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void AddTestButton(Table table, ButtonTestCase testCase, Skin skin)
        {
            var fontIndex = Math.Min(testCase.FontIndex, Fonts.Count - 1);
            var font = Fonts.Count > 0 ? Fonts[Math.Max(0, fontIndex)] : null;
            var style = CreateButtonStyle(skin, font);

            var button = new AtlasTextButton(
                testCase.Text,
                style,
                testCase.ShadowColor,
                testCase.ShadowOffset,
                enableChecked: true);

            button.SetPressedOffset(new Vector2(1f, 1f));

            if (testCase.IsDisabled)
                button.SetDisabled(true);

            if (testCase.IsChecked)
                button.IsChecked = true;

            if (testCase.PressedOffset.HasValue)
                button.SetPressedOffset(testCase.PressedOffset.Value);

            _testButtons.Add(button);

            var cell = table.Add(button).Center();
            testCase.CellConfig?.Invoke(cell);
        }

        public override void Update()
        {
            base.Update();

            ApplyDesignResolution();
            ApplyResponsiveLayout();
        }

        private void ApplyResponsiveLayout()
        {
            if (_mainTable == null)
                return;

            var screenWidth = Screen.Width;
            var screenHeight = Screen.Height;
            var padding = Math.Clamp(screenWidth * 0.02f, 20f, 60f);

            _mainTable.Pad(padding);

            if (_backButtonCell != null)
            {
                var buttonPad = Math.Clamp(screenHeight * 0.015f, 10f, 20f);
                _backButtonCell.Pad(buttonPad);
            }

            _mainTable.InvalidateHierarchy();
        }

        private TextButtonStyle CreateButtonStyle(Skin skin, BitmapFont font)
        {
            var style = skin.Get<TextButtonStyle>().Clone();
            style.Font = font;
            return style;
        }

        private class ButtonTestCase
        {
            public string Text { get; set; }
            public int FontIndex { get; set; }
            public Color ShadowColor { get; set; }
            public Vector2 ShadowOffset { get; set; }
            public bool IsDisabled { get; set; }
            public bool IsChecked { get; set; }
            public Vector2? PressedOffset { get; set; }
            public Action<Cell> CellConfig { get; set; }
            public string Description { get; set; }
        }
    }
}
