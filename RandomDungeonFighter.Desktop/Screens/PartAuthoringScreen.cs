using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Desktop.UI;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Part Authoring Screen - build and edit custom parts for the global library.
    /// </summary>
    public sealed class PartAuthoringScreen : IScreen
    {
        private readonly SpriteFont _font;
        private readonly StubPartDefinitionService _partService;
        private readonly Action _onBack;
        private readonly GraphicsDevice _graphicsDevice;
        private readonly Stage _stage;
        private readonly Skin _skin;
        private readonly Camera _camera;

        private readonly ListBox<PartAuthoringDefinition> _partList;
        private readonly TextField _nameField;
        private readonly TextField _widthField;
        private readonly TextField _heightField;
        private readonly SelectBox<string> _categorySelect;
        private readonly SelectBox<string> _spriteSelect;
        private readonly TextField _anchorXField;
        private readonly TextField _anchorYField;
        private readonly TextButton _saveButton;
        private readonly TextButton _newButton;
        private readonly TextButton _deleteButton;
        private readonly TextButton _backButton;
        private readonly TextButton _applyAnchorButton;
        private readonly TextButton _removeAnchorButton;
        private readonly TextButton _majorModeButton;
        private readonly TextButton _augmentModeButton;

        private readonly List<string> _spriteOptions = new();
        private Rectangle _previewRect;
        private RectangleF _partPreviewRect;
        private MouseState _prevMouse;
        private PartAuthoringDefinition? _selectedPart;
        private PartAuthoringDefinition _workingPart;
        private int _selectedAnchorIndex = -1;
        private AnchorKind _placementKind = AnchorKind.Major;
        private bool _isNewPart;

        public PartAuthoringScreen(
            SpriteFont font,
            StubPartDefinitionService partService,
            Action onBack,
            GraphicsDevice graphicsDevice)
        {
            _font = font;
            _partService = partService;
            _onBack = onBack;
            _graphicsDevice = graphicsDevice;

            _camera = new Camera
            {
                Entity = new Entity()
            };

            _skin = Skin.CreateDefaultSkin();
            _stage = new Stage();

            var root = new Table();
            root.SetFillParent(true);
            root.Pad(20);
            _stage.AddElement(root);

            _partList = new ListBox<PartAuthoringDefinition>(_skin);
            var listScroll = new ScrollPane(_partList, _skin);
            listScroll.SetFadeScrollBars(false);

            var listPanel = new Table();
            listPanel.Add(new Label("Parts", _skin)).Left();
            listPanel.Row();
            listPanel.Add(listScroll).Width(260).GrowY();

            var editorPanel = new Table();
            editorPanel.Defaults().SetPadBottom(6).Left();

            _nameField = new TextField(string.Empty, _skin);
            _widthField = new TextField("40", _skin);
            _heightField = new TextField("120", _skin);

            _categorySelect = new SelectBox<string>(_skin);
            _categorySelect.SetItems(Enum.GetNames(typeof(PartCategory)).ToList());

            _spriteSelect = new SelectBox<string>(_skin);

            editorPanel.Add(new Label("Name", _skin));
            editorPanel.Add(_nameField).Width(240);
            editorPanel.Row();

            editorPanel.Add(new Label("Category", _skin));
            editorPanel.Add(_categorySelect).Width(240);
            editorPanel.Row();

            editorPanel.Add(new Label("Width", _skin));
            editorPanel.Add(_widthField).Width(120);
            editorPanel.Row();

            editorPanel.Add(new Label("Height", _skin));
            editorPanel.Add(_heightField).Width(120);
            editorPanel.Row();

            editorPanel.Add(new Label("Sprite", _skin));
            editorPanel.Add(_spriteSelect).Width(240);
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
            editorPanel.Add(anchorButtons).SetColspan(2);
            editorPanel.Row();

            _anchorXField = new TextField("0.50", _skin);
            _anchorYField = new TextField("0.50", _skin);
            _applyAnchorButton = new TextButton("Apply Anchor", _skin);

            editorPanel.Add(new Label("Anchor X (0..1)", _skin));
            editorPanel.Add(_anchorXField).Width(120);
            editorPanel.Row();
            editorPanel.Add(new Label("Anchor Y (0..1)", _skin));
            editorPanel.Add(_anchorYField).Width(120);
            editorPanel.Row();
            editorPanel.Add(_applyAnchorButton).SetColspan(2);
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

            editorPanel.Add(actionButtons).SetColspan(2).SetPadTop(10);
            editorPanel.Row();

            root.Add(listPanel).GrowY().Left().SetPadRight(20);
            root.Add(editorPanel).Grow().Left();

            _partList.OnChanged += SelectPart;
            _saveButton.OnClicked += _ => SavePart();
            _newButton.OnClicked += _ => CreateNewPart();
            _deleteButton.OnClicked += _ => DeleteSelectedPart();
            _backButton.OnClicked += _ => _onBack();
            _applyAnchorButton.OnClicked += _ => ApplyAnchorEdits();
            _removeAnchorButton.OnClicked += _ => RemoveSelectedAnchor();
            _majorModeButton.OnClicked += _ => _placementKind = AnchorKind.Major;
            _augmentModeButton.OnClicked += _ => _placementKind = AnchorKind.Augment;

            _categorySelect.OnChanged += _ => { };

            LoadSpriteOptions();
            RefreshPartList();
        }

        public void Update(GameTime gameTime)
        {
            if (Graphics.Instance == null)
                return;

            Nez.Input.Update();
            _stage.Update();

            UpdatePreviewRect();
            HandlePreviewInput();
        }

        public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            if (Graphics.Instance == null)
                return;

            _graphicsDevice.Clear(new Color(22, 25, 30));

            spriteBatch.Begin();
            DrawPreview(spriteBatch);
            spriteBatch.End();

            var batcher = Graphics.Instance.Batcher;
            batcher.Begin();
            _stage.Render(batcher, _camera);
            batcher.End();
        }

        private void RefreshPartList()
        {
            var parts = _partService.GetAllParts()
                .OrderBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();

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
            _spriteSelect.SetSelected(_workingPart.DefaultSprite?.AssetPath ?? "(None)");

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
                Anchors: new List<AnchorAuthoringDef>(),
                DefaultSprite: null);

            _selectedPart = null;
            _isNewPart = true;

            _nameField.SetText(_workingPart.DisplayName);
            _widthField.SetText(_workingPart.DefaultWidth.ToString("0.##", CultureInfo.InvariantCulture));
            _heightField.SetText(_workingPart.DefaultHeight.ToString("0.##", CultureInfo.InvariantCulture));
            _categorySelect.SetSelected(_workingPart.Category.ToString());
            _spriteSelect.SetSelected("(None)");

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
            var viewport = _graphicsDevice.Viewport;
            _previewRect = new Rectangle(viewport.Width - 520, 120, 460, 460);

            var width = Math.Max(1, _workingPart.DefaultWidth);
            var height = Math.Max(1, _workingPart.DefaultHeight);
            var scale = Math.Min((_previewRect.Width - 40) / width, (_previewRect.Height - 40) / height);

            var partWidth = (float)(width * scale);
            var partHeight = (float)(height * scale);

            _partPreviewRect = new RectangleF(
                _previewRect.X + (_previewRect.Width - partWidth) / 2f,
                _previewRect.Y + (_previewRect.Height - partHeight) / 2f,
                partWidth,
                partHeight);
        }

        private void DrawPreview(SpriteBatch spriteBatch)
        {
            CraftingUIHelpers.DrawButton(spriteBatch, _previewRect, string.Empty, _font, new Color(35, 40, 45));

            var titlePos = new Vector2(_previewRect.X + 10, _previewRect.Y - 30);
            spriteBatch.DrawString(_font, "Part Preview", titlePos, Color.White);

            var partRect = new Rectangle(
                (int)_partPreviewRect.X,
                (int)_partPreviewRect.Y,
                (int)_partPreviewRect.Width,
                (int)_partPreviewRect.Height);

            CraftingUIHelpers.DrawButton(spriteBatch, partRect, string.Empty, _font, new Color(70, 75, 80));

            for (var i = 0; i < _workingPart.Anchors.Count; i++)
            {
                var anchor = _workingPart.Anchors[i];
                var screenX = _partPreviewRect.X + (float)(anchor.NormalizedX * _partPreviewRect.Width);
                var screenY = _partPreviewRect.Y + (float)(anchor.NormalizedY * _partPreviewRect.Height);

                var color = anchor.Kind == AnchorKind.Major ? new Color(255, 200, 0) : new Color(100, 200, 255);
                if (i == _selectedAnchorIndex)
                    color = Color.Orange;

                var rect = new Rectangle((int)screenX - 4, (int)screenY - 4, 8, 8);
                CraftingUIHelpers.DrawButton(spriteBatch, rect, string.Empty, _font, color);
            }

            var hintText = "Click to place anchors. Select an anchor to edit coordinates.";
            spriteBatch.DrawString(_font, hintText, new Vector2(_previewRect.X, _previewRect.Bottom + 10), Color.LightGray);
        }

        private void LoadSpriteOptions()
        {
            _spriteOptions.Clear();
            _spriteOptions.Add("(None)");

            var contentRoot = Path.Combine(AppContext.BaseDirectory, "Content", "images");
            if (Directory.Exists(contentRoot))
            {
                foreach (var file in Directory.GetFiles(contentRoot, "*.xnb"))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    _spriteOptions.Add($"images/{name}");
                }
            }

            _spriteSelect.SetItems(_spriteOptions);
            _spriteSelect.SetSelected("(None)");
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
    }
}
