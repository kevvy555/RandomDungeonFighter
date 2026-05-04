using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop
{
    /// <summary>
    /// Part Authoring Scene - build and edit custom parts for the global library.
    /// </summary>
    public class PartAuthoringScene : Scene
    {
        private StubPartDefinitionService _partService;
        private readonly Action _onBack;

        private UICanvas _canvas;
        private Stage _stage;
        private Skin _skin;
        private Texture2D _pixelTexture;
        private Container _previewContainer;

        private ListBox<PartAuthoringDefinition> _partList;
        private ListBox<string> _spriteList;
        private TextField _nameField;
        private TextField _widthField;
        private TextField _heightField;
        private SelectBox<string> _categorySelect;
        private SelectBox<string> _spriteSelect;
        private TextField _anchorXField;
        private TextField _anchorYField;
        private TextButton _saveButton;
        private TextButton _newButton;
        private TextButton _deleteButton;
        private TextButton _backButton;
        private TextButton _applyAnchorButton;
        private TextButton _removeAnchorButton;
        private TextButton _majorModeButton;
        private TextButton _augmentModeButton;

        private readonly List<string> _spriteOptions = new();
        private Dictionary<string, Texture2D> _spriteTextures = new();
        private Texture2D _currentSpriteTexture;
        private Rectangle _previewRect;
        private RectangleF _partPreviewRect;
        private MouseState _prevMouse;
        private PartAuthoringDefinition? _selectedPart;
        private PartAuthoringDefinition _workingPart = new PartAuthoringDefinition(
            Id: new DefinitionId("default_temp"),
            DisplayName: "New Part",
            Category: PartCategory.Structural,
            DefaultWidth: 40,
            DefaultHeight: 120,
            DefaultDepth: 1.0,
            Anchors: new List<AnchorAuthoringDef>(),
            DefaultSprite: null);
        private int _selectedAnchorIndex = -1;
        private AnchorKind _placementKind = AnchorKind.Major;
        private bool _isNewPart;

        public PartAuthoringScene(
            StubPartDefinitionService partService,
            Action onBack)
        {
            _partService = partService;
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();

            // Set background color
            ClearColor = new Color(22, 25, 30);

            // Create pixel texture for drawing
            CreatePixelTexture();

            // Create UI first
            SetupUI();

            // Add a default renderer for the scene (this will render UICanvas)
            var defaultRenderer = AddRenderer(new DefaultRenderer());

            // Add preview renderer that draws AFTER the default renderer
            var previewRenderer = new PartAuthoringRenderer(this, _pixelTexture);
            AddRenderer(previewRenderer);

            // Load data
            LoadSpriteOptions();

            if(_partService == null)
            {
                _partService = new StubPartDefinitionService();
            }

            RefreshPartList();
        }

        private void CreatePixelTexture()
        {
            _pixelTexture = new Texture2D(Core.GraphicsDevice, 1, 1);
            _pixelTexture.SetData(new[] { Color.White });
        }

        private void LoadSpriteOptions()
        {
            _spriteOptions.Clear();
            _spriteOptions.Add("(None)");

            // Determine category folder
            var categoryValue = _categorySelect?.GetSelected() ?? PartCategory.Structural.ToString();
            var category = Enum.TryParse<PartCategory>(categoryValue, out var cat)
                ? cat
                : PartCategory.Structural;

            var categoryPath = Path.Combine(AppContext.BaseDirectory, "Content", "Images", "Items", "Parts", category.ToString());
            
            if (Directory.Exists(categoryPath))
            {
                foreach (var file in Directory.GetFiles(categoryPath, "*.xnb"))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    var relativePath = $"Images/Items/Parts/{category}/{name}";
                    _spriteOptions.Add(relativePath);
                }
            }

            // Update sprite list if it exists
            if (_spriteList != null)
            {
                _spriteList.SetItems(_spriteOptions);
                if (_spriteOptions.Count > 0)
                    _spriteList.SetSelected(_spriteOptions[0]);
            }
            
            // Update sprite select dropdown
            if (_spriteSelect != null)
            {
                _spriteSelect.SetItems(_spriteOptions);
                _spriteSelect.SetSelected("(None)");
            }
        }

        private void SetupUI()
        {
            // Create UI entity
            var uiEntity = CreateEntity("ui");
            _canvas = uiEntity.AddComponent(new UICanvas());
            _canvas.IsFullScreen = false;

            _stage = _canvas.Stage;
            _skin = CustomSkinHelper.CreateGameSkin(Content);

            var root = new Table();
            root.SetFillParent(true);
            root.Pad(10);
            _stage.AddElement(root);

            // FOUR COLUMN LAYOUT: Parts List | Sprite List | Editor | Preview

            ////// COLUMN 1: Part list panel (LEFT SIDE - fixed width)
            _partList = new ListBox<PartAuthoringDefinition>(_skin);
            var listScroll = new ScrollPane(_partList, _skin);
            listScroll.SetFadeScrollBars(false);

            var listPanel = new Table();
            listPanel.Add(new Label("Parts", _skin)).Left();
            listPanel.Row();
            listPanel.Add(listScroll).Grow();

            root.Add(listPanel).Width(200).GrowY().Left();

            ////// COLUMN 2: Sprite list panel (scrollable image selector)
            _spriteList = new ListBox<string>(_skin);
            var spriteScroll = new ScrollPane(_spriteList, _skin);
            spriteScroll.SetFadeScrollBars(false);

            var spritePanel = new Table();
            spritePanel.Add(new Label("Sprites", _skin)).Left();
            spritePanel.Row();
            spritePanel.Add(spriteScroll).Grow();

            root.Add(spritePanel).Width(200).GrowY().Left().SetPadLeft(10);

            ////// COLUMN 3: Editor panel (MIDDLE - compact)
            var editorPanel = new Table();
            editorPanel.Defaults().SetPadBottom(6).Left();

            // TextFields now use the bitmap font from the custom skin
            _nameField = new TextField("", _skin);
            _widthField = new TextField("40", _skin);
            _heightField = new TextField("120", _skin);

            _categorySelect = new SelectBox<string>(_skin);
            _categorySelect.SetItems(Enum.GetNames(typeof(PartCategory)).ToList());

            _spriteSelect = new SelectBox<string>(_skin);

            editorPanel.Add(new Label("Name", _skin));
            editorPanel.Add(_nameField).Width(240).Height(50);
            editorPanel.Row();

            editorPanel.Add(new Label("Category", _skin));
            editorPanel.Add(_categorySelect).Width(240).Height(40);
            editorPanel.Row();

            editorPanel.Add(new Label("Width", _skin));
            editorPanel.Add(_widthField).Width(120).Height(50);
            editorPanel.Row();

            editorPanel.Add(new Label("Height", _skin));
            editorPanel.Add(_heightField).Width(120).Height(50);
            editorPanel.Row();

            editorPanel.Add(new Label("Sprite", _skin));
            editorPanel.Add(_spriteSelect).Width(240).Height(40);
            editorPanel.Row();

            _majorModeButton = new TextButton("Place Major", _skin);
            _augmentModeButton = new TextButton("Place Augment", _skin);
            _removeAnchorButton = new TextButton("Remove Anchor", _skin);

            var anchorButtons = new Table();
            anchorButtons.Add(_majorModeButton).SetPadRight(6);
            anchorButtons.Add(_augmentModeButton).SetPadRight(6);
            anchorButtons.Add(_removeAnchorButton);

            editorPanel.Add(new Label("Anchor Placement", _skin)).SetColspan(2);
            editorPanel.Row();
            editorPanel.Add(anchorButtons).SetColspan(2).SetPadTop(10).SetPadBottom(10);
            editorPanel.Row();

            _anchorXField = new TextField("0.50", _skin);
            _anchorYField = new TextField("0.50", _skin);
            _applyAnchorButton = new TextButton("Apply Anchor", _skin);

            editorPanel.Add(new Label("Anchor X (0..1)", _skin));
            editorPanel.Add(_anchorXField).Width(120).Height(50);
            editorPanel.Row();
            editorPanel.Add(new Label("Anchor Y (0..1)", _skin));
            editorPanel.Add(_anchorYField).Width(120).Height(50);
            editorPanel.Row();
            editorPanel.Add(_applyAnchorButton).SetColspan(2).SetPadTop(10).SetPadBottom(10);
            editorPanel.Row();

            _saveButton = new TextButton("Save", _skin);
            _newButton = new TextButton("New", _skin);
            _deleteButton = new TextButton("Delete", _skin);
            _backButton = new TextButton("Back", _skin);

            var actionButtons = new Table();
            actionButtons.Add(_saveButton).SetPadRight(6);
            actionButtons.Add(_newButton).SetPadRight(6);
            actionButtons.Add(_deleteButton).SetPadRight(6);
            actionButtons.Add(_backButton);

            editorPanel.Add(actionButtons).SetColspan(2).SetPadTop(20);
            editorPanel.Row();

            root.Add(editorPanel).Grow().Left().SetPadLeft(10).SetPadRight(10);

            ////// COLUMN 4: Preview panel (RIGHT SIDE - fixed width)
            var previewPanel = new Container();
            
            root.Add(previewPanel).Width(480).GrowY().Right();

            //Wire up events
            _partList.OnChanged += SelectPart;
            _saveButton.OnClicked += _ => SavePart();
            _newButton.OnClicked += _ => CreateNewPart();
            _deleteButton.OnClicked += _ => DeleteSelectedPart();
            _backButton.OnClicked += _ => _onBack();
            _applyAnchorButton.OnClicked += _ => ApplyAnchorEdits();
            _removeAnchorButton.OnClicked += _ => RemoveSelectedAnchor();
            _majorModeButton.OnClicked += _ => _placementKind = AnchorKind.Major;
            _augmentModeButton.OnClicked += _ => _placementKind = AnchorKind.Augment;
            
            // Category change reloads sprite list for that category
            _categorySelect.OnChanged += _ => LoadSpriteOptions();
            
            // Sprite selection loads and displays the sprite texture
            _spriteList.OnChanged += OnSpriteSelected;
            
            // Wire up width and height fields to update preview in real-time
            _widthField.OnTextChanged += (field, text) => UpdateWorkingPartDimensions();
            _heightField.OnTextChanged += (field, text) => UpdateWorkingPartDimensions();

            // Store the preview panel so we can calculate its screen position
            _previewContainer = previewPanel;
        }

        private void OnSpriteSelected(string spritePath)
        {
            if (string.IsNullOrEmpty(spritePath) || spritePath == "(None)")
            {
                _currentSpriteTexture = null;
                _workingPart = _workingPart with { DefaultSprite = null };
                return;
            }

            // Load the texture if not already cached
            if (!_spriteTextures.TryGetValue(spritePath, out var texture))
            {
                try
                {
                    texture = Content.LoadTexture(spritePath);
                    _spriteTextures[spritePath] = texture;
                }
                catch (Exception ex)
                {
                    Debug.Error($"Failed to load sprite texture: {spritePath}, Error: {ex.Message}");
                    return;
                }
            }

            _currentSpriteTexture = texture;
            _workingPart = _workingPart with { DefaultSprite = new SpriteRef(spritePath) };
            
            // Update the sprite select dropdown to match
            _spriteSelect.SetSelected(spritePath);
        }



        private void UpdateWorkingPartDimensions()
        {
            var width = _workingPart.DefaultWidth;
            var height = _workingPart.DefaultHeight;

            if (TryParseDouble(_widthField.GetText(), out var newWidth) && newWidth > 0)
                width = newWidth;

            if (TryParseDouble(_heightField.GetText(), out var newHeight) && newHeight > 0)
                height = newHeight;

            // Only update if dimensions actually changed
            if (Math.Abs(width - _workingPart.DefaultWidth) > 0.001 || 
                Math.Abs(height - _workingPart.DefaultHeight) > 0.001)
            {
                _workingPart = _workingPart with 
                { 
                    DefaultWidth = width, 
                    DefaultHeight = height 
                };
            }
        }



        private void RefreshPartList()
        {
            var allParts = _partService.GetAllParts();
            var parts = allParts != null
                ? allParts.OrderBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase).ToList()
                : new List<PartAuthoringDefinition>();

            _partList.SetItems(parts);

            if (parts.Count > 0)
            {
                SelectPart(parts[0]);
                _partList.SetSelected(parts[0]);
            }
            else
            {
                CreateNewPart();
            }
        }

        private void SelectPart(PartAuthoringDefinition part)
        {
            _selectedPart = part;
            _workingPart = part with { Anchors = part.Anchors.ToList() };
            _isNewPart = false;

            _nameField.SetText(_workingPart.DisplayName);
            _widthField.SetText(_workingPart.DefaultWidth.ToString("0.##", CultureInfo.InvariantCulture));
            _heightField.SetText(_workingPart.DefaultHeight.ToString("0.##", CultureInfo.InvariantCulture));
            _categorySelect.SetSelected(_workingPart.Category.ToString());
            
            // Load sprites for the category, then select the part's sprite
            LoadSpriteOptions();
            
            var spritePath = _workingPart.DefaultSprite?.AssetPath ?? "(None)";
            _spriteSelect.SetSelected(spritePath);
            
            if (spritePath != "(None)")
            {
                _spriteList.SetSelected(spritePath);
                OnSpriteSelected(spritePath);
            }
            else
            {
                _currentSpriteTexture = null;
            }

            _selectedAnchorIndex = -1;
        }

        private void CreateNewPart()
        {
            _workingPart = new PartAuthoringDefinition(
                Id: new DefinitionId($"custom_{Guid.NewGuid():N}"),
                DisplayName: "New Part",
                Category: PartCategory.Structural,
                DefaultWidth: 40,
                DefaultHeight: 120,
                DefaultDepth: 1.0,
                Anchors: new List<AnchorAuthoringDef>(),
                DefaultSprite: null);

            _selectedPart = null;
            _isNewPart = true;

            _nameField.SetText(_workingPart.DisplayName);
            _widthField.SetText(_workingPart.DefaultWidth.ToString("0.##", CultureInfo.InvariantCulture));
            _heightField.SetText(_workingPart.DefaultHeight.ToString("0.##", CultureInfo.InvariantCulture));
            _categorySelect.SetSelected(_workingPart.Category.ToString());
            
            // Reload sprites for the category
            LoadSpriteOptions();
            
            _spriteSelect.SetSelected("(None)");
            _currentSpriteTexture = null;

            _selectedAnchorIndex = -1;
        }

        private void SavePart()
        {
            var name = _nameField.GetText().Trim();
            if (string.IsNullOrWhiteSpace(name))
                name = "Unnamed Part";

            if (!TryParseDouble(_widthField.GetText(), out var width))
                width = _workingPart.DefaultWidth;

            if (!TryParseDouble(_heightField.GetText(), out var height))
                height = _workingPart.DefaultHeight;

            if (width <= 0) width = 1;
            if (height <= 0) height = 1;

            var categoryValue = _categorySelect.GetSelected() ?? PartCategory.Structural.ToString();
            var category = Enum.TryParse<PartCategory>(categoryValue, out var cat)
                ? cat
                : PartCategory.Structural;

            var spritePath = _spriteSelect.GetSelected();
            var spriteRef = string.IsNullOrWhiteSpace(spritePath) || spritePath == "(None)"
                ? null
                : new SpriteRef(spritePath);

            var id = _isNewPart
                ? new DefinitionId(CreateIdFromName(name))
                : _workingPart.Id;

            var anchors = NormalizeAnchorSlots(_workingPart.Anchors);

            var saved = new PartAuthoringDefinition(
                Id: id,
                DisplayName: name,
                Category: category,
                DefaultWidth: width,
                DefaultHeight: height,
                DefaultDepth: _workingPart.DefaultDepth,
                Anchors: anchors,
                DefaultSprite: spriteRef);

            _partService.SavePart(saved);
            RefreshPartList();
            SelectPart(saved);
        }

        private void DeleteSelectedPart()
        {
            if (_selectedPart == null)
                return;

            _partService.DeletePart(_selectedPart.Id);
            RefreshPartList();
        }

        private void ApplyAnchorEdits()
        {
            if (_selectedAnchorIndex < 0 || _selectedAnchorIndex >= _workingPart.Anchors.Count)
                return;

            if (!TryParseDouble(_anchorXField.GetText(), out var x))
                return;

            if (!TryParseDouble(_anchorYField.GetText(), out var y))
                return;

            x = Math.Clamp(x, 0, 1);
            y = Math.Clamp(y, 0, 1);

            var anchors = _workingPart.Anchors.ToList();
            var anchor = anchors[_selectedAnchorIndex];
            anchors[_selectedAnchorIndex] = anchor with { NormalizedX = x, NormalizedY = y };
            _workingPart = _workingPart with { Anchors = anchors };
        }

        private void RemoveSelectedAnchor()
        {
            if (_selectedAnchorIndex < 0 || _selectedAnchorIndex >= _workingPart.Anchors.Count)
                return;

            var anchors = _workingPart.Anchors.ToList();
            anchors.RemoveAt(_selectedAnchorIndex);
            _workingPart = _workingPart with { Anchors = anchors };
            _selectedAnchorIndex = -1;
        }





        private static string CreateIdFromName(string name)
        {
            var chars = name.Trim().ToLowerInvariant()
                .Select(c => char.IsLetterOrDigit(c) ? c : '_')
                .ToArray();
            var cleaned = new string(chars).Trim('_');
            return string.IsNullOrWhiteSpace(cleaned) ? $"custom_{Guid.NewGuid():N}" : cleaned;
        }

        private static List<AnchorAuthoringDef> NormalizeAnchorSlots(IReadOnlyList<AnchorAuthoringDef> anchors)
        {
            var result = new List<AnchorAuthoringDef>();
            var majorIndex = 0;
            var augmentIndex = 0;

            foreach (var anchor in anchors)
            {
                var slotId = anchor.Kind == AnchorKind.Major
                    ? $"major_{majorIndex++}"
                    : $"augment_{augmentIndex++}";

                result.Add(anchor with { AnchorSlotId = slotId });
            }

            return result;
        }

        private static bool TryParseDouble(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public override void Update()
        {
            base.Update();

            UpdatePreviewRect();
            HandlePreviewInput();
        }

        private void HandlePreviewInput()
        {
            var mouse = Mouse.GetState();
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
            {
                var mousePos = mouse.Position.ToVector2();
                var stagePos = _stage.ScreenToStageCoordinates(mousePos);
                if (_stage.Hit(stagePos) == null && _previewRect.Contains(mouse.Position))
                {
                    HandlePreviewClick(mousePos);
                }
            }

            _prevMouse = mouse;
        }

        private void HandlePreviewClick(Vector2 mousePos)
        {
            if (_partPreviewRect.Width <= 0 || _partPreviewRect.Height <= 0)
                return;

            var anchorIndex = FindAnchorAtPosition(mousePos);
            if (anchorIndex >= 0)
            {
                SelectAnchor(anchorIndex);
                return;
            }

            if (!_partPreviewRect.Contains(mousePos.X, mousePos.Y))
                return;

            var normalizedX = (mousePos.X - _partPreviewRect.X) / _partPreviewRect.Width;
            var normalizedY = (mousePos.Y - _partPreviewRect.Y) / _partPreviewRect.Height;
            normalizedX = Math.Clamp(normalizedX, 0, 1);
            normalizedY = Math.Clamp(normalizedY, 0, 1);

            var anchors = _workingPart.Anchors.ToList();
            anchors.Add(new AnchorAuthoringDef(
                AnchorSlotId: string.Empty,
                Kind: _placementKind,
                NormalizedX: normalizedX,
                NormalizedY: normalizedY,
                AllowsMultipleChildren: false,
                MaxChildren: 1));

            _workingPart = _workingPart with { Anchors = anchors };
            SelectAnchor(anchors.Count - 1);
        }

        private int FindAnchorAtPosition(Vector2 mousePos)
        {
            const float selectionRadius = 10f;

            for (var i = 0; i < _workingPart.Anchors.Count; i++)
            {
                var anchor = _workingPart.Anchors[i];
                var screenX = _partPreviewRect.X + (float)(anchor.NormalizedX * _partPreviewRect.Width);
                var screenY = _partPreviewRect.Y + (float)(anchor.NormalizedY * _partPreviewRect.Height);
                var dist = Vector2.Distance(mousePos, new Vector2(screenX, screenY));
                if (dist <= selectionRadius)
                    return i;
            }

            return -1;
        }

        private void SelectAnchor(int index)
        {
            if (index < 0 || index >= _workingPart.Anchors.Count)
                return;

            _selectedAnchorIndex = index;
            var anchor = _workingPart.Anchors[index];
            _anchorXField.SetText(anchor.NormalizedX.ToString("0.###", CultureInfo.InvariantCulture));
            _anchorYField.SetText(anchor.NormalizedY.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private void UpdatePreviewRect()
        {
            // Use the preview container's bounds for positioning
            if (_previewContainer == null)
                return;

            // Get the screen position and size of the preview container
            var x = _previewContainer.GetX();
            var y = _previewContainer.GetY();
            var width = _previewContainer.GetWidth();
            var height = _previewContainer.GetHeight();

            _previewRect = new Rectangle((int)x, (int)y, (int)width, (int)height);

            // Calculate part preview rect with padding
            const int padding = 20;
            var availableWidth = _previewRect.Width - (padding * 2);
            var availableHeight = _previewRect.Height - (padding * 2);

            var partWidth = Math.Max(1, _workingPart.DefaultWidth);
            var partHeight = Math.Max(1, _workingPart.DefaultHeight);
            var scale = Math.Min(availableWidth / partWidth, availableHeight / partHeight);

            var scaledWidth = (float)(partWidth * scale);
            var scaledHeight = (float)(partHeight * scale);

            _partPreviewRect = new RectangleF(
                _previewRect.X + (_previewRect.Width - scaledWidth) / 2f,
                _previewRect.Y + (_previewRect.Height - scaledHeight) / 2f,
                scaledWidth,
                scaledHeight);
        }

        internal void DrawPreview(SpriteBatch spriteBatch, Texture2D pixelTexture)
        {
            // Safety check
            if (_workingPart == null)
                return;

            // Draw preview background
            DrawFilledRect(spriteBatch, pixelTexture, _previewRect, new Color(35, 40, 45));
            DrawRectBorder(spriteBatch, pixelTexture, _previewRect, Color.Gray, 2);

            // Draw part rectangle
            var partRect = new Rectangle(
                (int)_partPreviewRect.X,
                (int)_partPreviewRect.Y,
                (int)_partPreviewRect.Width,
                (int)_partPreviewRect.Height);

            // If we have a sprite texture, draw it; otherwise draw a placeholder
            if (_currentSpriteTexture != null)
            {
                spriteBatch.Draw(_currentSpriteTexture, partRect, Color.White);
            }
            else
            {
                DrawFilledRect(spriteBatch, pixelTexture, partRect, new Color(70, 75, 80));
                DrawRectBorder(spriteBatch, pixelTexture, partRect, Color.White, 1);
            }

            // Draw anchors on top of the sprite/part
            for (var i = 0; i < _workingPart.Anchors.Count; i++)
            {
                var anchor = _workingPart.Anchors[i];
                var screenX = _partPreviewRect.X + (float)(anchor.NormalizedX * _partPreviewRect.Width);
                var screenY = _partPreviewRect.Y + (float)(anchor.NormalizedY * _partPreviewRect.Height);

                var color = anchor.Kind == AnchorKind.Major ? new Color(255, 200, 0) : new Color(100, 200, 255);
                if (i == _selectedAnchorIndex)
                    color = Color.Orange;

                var rect = new Rectangle((int)screenX - 4, (int)screenY - 4, 8, 8);
                DrawFilledRect(spriteBatch, pixelTexture, rect, color);
            }
        }

        private void DrawFilledRect(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, Color color)
        {
            spriteBatch.Draw(pixel, rect, color);
        }

        private void DrawRectBorder(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, Color color, int thickness)
        {
            // Top
            spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
            // Bottom
            spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
            // Left
            spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
            // Right
            spriteBatch.Draw(pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
        }

        public override void Unload()
        {
            _pixelTexture?.Dispose();
            
            // Dispose cached sprite textures
            foreach (var texture in _spriteTextures.Values)
            {
                texture?.Dispose();
            }
            _spriteTextures.Clear();
            
            base.Unload();
        }

        // Custom Renderer for the preview panel
        private class PartAuthoringRenderer : Renderer
        {
            private readonly PartAuthoringScene _scene;
            private readonly Texture2D _pixelTexture;
            private SpriteBatch _spriteBatch;

            public PartAuthoringRenderer(PartAuthoringScene scene, Texture2D pixelTexture) : base(1)  // Render order 1 (after DefaultRenderer which is 0)
            {
                _scene = scene;
                _pixelTexture = pixelTexture;
            }

            public override void OnAddedToScene(Scene scene)
            {
                base.OnAddedToScene(scene);
                _spriteBatch = new SpriteBatch(Core.GraphicsDevice);
            }

            public override void Render(Scene scene)
            {
                _spriteBatch.Begin();
                _scene.DrawPreview(_spriteBatch, _pixelTexture);
                _spriteBatch.End();
            }

            public override void Unload()
            {
                _spriteBatch?.Dispose();
                base.Unload();
            }
        }
    }
}
