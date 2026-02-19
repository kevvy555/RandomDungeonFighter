using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Desktop.UI;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Phase 1: Part Library Selection Screen
    /// Allows users to browse and select parts to start crafting.
    /// </summary>
    public sealed class PartLibraryScreen : IScreen
    {
        private readonly SpriteFont _font;
        private readonly StubPartDefinitionService _partService;
        private readonly Action<PartAuthoringDefinition> _onPartSelected;
        private readonly Action _onBack;
        private readonly ControlDrawer _controlDrawer = new();

        private MouseState _prevMouse;
        private PartCategory _selectedCategory = PartCategory.Structural;
        private string _searchText = string.Empty;
        private PartAuthoringDefinition? _hoveredPart;
        private List<PartAuthoringDefinition> _filteredParts = new();

        // UI Regions
        private Rectangle _backButtonRect;
        private Rectangle _categoryStructuralRect;
        private Rectangle _categoryFinishingRect;
        private Rectangle _categoryAugmentRect;
        private Rectangle _searchBoxRect;
        private List<Rectangle> _partListRects = new();

        public PartLibraryScreen(
            SpriteFont font,
            StubPartDefinitionService partService,
            Action<PartAuthoringDefinition> onPartSelected,
            Action onBack)
        {
            _font = font;
            _partService = partService;
            _onPartSelected = onPartSelected;
            _onBack = onBack;
            
            RefreshFilteredParts();
        }

        public void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();

            // Handle back button
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
            {
                if (_backButtonRect.Contains(mouse.Position))
                {
                    _onBack();
                }
                // Category buttons
                else if (_categoryStructuralRect.Contains(mouse.Position))
                {
                    _selectedCategory = PartCategory.Structural;
                    RefreshFilteredParts();
                }
                else if (_categoryFinishingRect.Contains(mouse.Position))
                {
                    _selectedCategory = PartCategory.Finishing;
                    RefreshFilteredParts();
                }
                else if (_categoryAugmentRect.Contains(mouse.Position))
                {
                    _selectedCategory = PartCategory.Augment;
                    RefreshFilteredParts();
                }
                // Part selection
                else
                {
                    for (int i = 0; i < _partListRects.Count; i++)
                    {
                        if (_partListRects[i].Contains(mouse.Position) && i < _filteredParts.Count)
                        {
                            _onPartSelected(_filteredParts[i]);
                            break;
                        }
                    }
                }
            }

            // Track hovered part for preview
            _hoveredPart = null;
            for (int i = 0; i < _partListRects.Count; i++)
            {
                if (_partListRects[i].Contains(mouse.Position) && i < _filteredParts.Count)
                {
                    _hoveredPart = _filteredParts[i];
                    break;
                }
            }

            _prevMouse = mouse;
        }

        public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            var viewport = spriteBatch.GraphicsDevice.Viewport;
            var graphics = spriteBatch.GraphicsDevice;

            // Background
            graphics.Clear(new Color(30, 30, 40));

            spriteBatch.Begin();

            DrawHeader(spriteBatch, viewport);
            DrawCategoryTabs(spriteBatch, viewport);
            DrawPartList(spriteBatch, viewport);
            DrawPartPreview(spriteBatch, viewport);
            DrawBackButton(spriteBatch, viewport);

            spriteBatch.End();
        }

        private void DrawHeader(SpriteBatch spriteBatch, Viewport viewport)
        {
            var titleText = "Part Library - Select a Starting Part";
            var titleSize = _font.MeasureString(titleText);
            var titlePos = new Vector2((viewport.Width - titleSize.X) * 0.5f, 20);
            
            spriteBatch.DrawString(_font, titleText, titlePos, Color.White);
        }

        private void DrawCategoryTabs(SpriteBatch spriteBatch, Viewport viewport)
        {
            var tabY = 60;
            var tabWidth = 150;
            var tabHeight = 40;
            var tabSpacing = 10;
            var startX = 50;

            // Structural tab
            _categoryStructuralRect = new Rectangle(startX, tabY, tabWidth, tabHeight);
            var structColor = _selectedCategory == PartCategory.Structural ? Color.Orange : Color.Gray;
            CraftingUIHelpers.DrawButton(spriteBatch, _categoryStructuralRect, "Structural", _font, structColor);

            // Finishing tab
            _categoryFinishingRect = new Rectangle(startX + tabWidth + tabSpacing, tabY, tabWidth, tabHeight);
            var finishColor = _selectedCategory == PartCategory.Finishing ? Color.Orange : Color.Gray;
            CraftingUIHelpers.DrawButton(spriteBatch, _categoryFinishingRect, "Finishing", _font, finishColor);

            // Augment tab
            _categoryAugmentRect = new Rectangle(startX + (tabWidth + tabSpacing) * 2, tabY, tabWidth, tabHeight);
            var augColor = _selectedCategory == PartCategory.Augment ? Color.Orange : Color.Gray;
            CraftingUIHelpers.DrawButton(spriteBatch, _categoryAugmentRect, "Augment", _font, augColor);
        }

        private void DrawPartList(SpriteBatch spriteBatch, Viewport viewport)
        {
            var listX = 50;
            var listY = 120;
            var listWidth = 400;
            var itemHeight = 60;
            var itemSpacing = 5;

            _partListRects.Clear();

            for (int i = 0; i < _filteredParts.Count; i++)
            {
                var part = _filteredParts[i];
                var itemY = listY + (i * (itemHeight + itemSpacing));
                var itemRect = new Rectangle(listX, itemY, listWidth, itemHeight);

                _partListRects.Add(itemRect);

                // Background
                var bgColor = part == _hoveredPart ? Color.DarkOrange : Color.DarkSlateGray;
                CraftingUIHelpers.DrawButton(spriteBatch, itemRect, string.Empty, _font, bgColor);

                // Part name
                var namePos = new Vector2(itemRect.X + 10, itemRect.Y + 5);
                spriteBatch.DrawString(_font, part.DisplayName, namePos, Color.White);

                // Part category badge
                var categoryText = $"[{part.Category}]";
                var categorySize = _font.MeasureString(categoryText);
                var categoryPos = new Vector2(itemRect.Right - categorySize.X - 10, itemRect.Y + 5);
                spriteBatch.DrawString(_font, categoryText, categoryPos, Color.LightGray);

                var majorAnchors = part.Anchors.Count(a => a.Kind == AnchorKind.Major);
                var augmentAnchors = part.Anchors.Count(a => a.Kind == AnchorKind.Augment);

                // Part info
                var infoText = $"{part.DefaultWidth:F0}x{part.DefaultHeight:F0} | Anchors: {majorAnchors}M / {augmentAnchors}A";
                var infoPos = new Vector2(itemRect.X + 10, itemRect.Y + 30);
                spriteBatch.DrawString(_font, infoText, infoPos, Color.LightGray);
            }
        }

        private void DrawPartPreview(SpriteBatch spriteBatch, Viewport viewport)
        {
            if (_hoveredPart == null)
                return;

            var previewX = 500;
            var previewY = 120;
            var previewWidth = 400;
            var previewHeight = 400;

            var previewRect = new Rectangle(previewX, previewY, previewWidth, previewHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, previewRect, string.Empty, _font, Color.DarkSlateBlue);

            // Preview header
            var headerText = $"Preview: {_hoveredPart.DisplayName}";
            var headerPos = new Vector2(previewRect.X + 10, previewRect.Y + 10);
            spriteBatch.DrawString(_font, headerText, headerPos, Color.White);

            // Description placeholder
            var descPos = new Vector2(previewRect.X + 10, previewRect.Y + 40);
            spriteBatch.DrawString(_font, "Custom part", descPos, Color.LightGray);

            // Properties
            var propsY = previewRect.Y + 80;
            var majorAnchors = _hoveredPart.Anchors.Count(a => a.Kind == AnchorKind.Major);
            var augmentAnchors = _hoveredPart.Anchors.Count(a => a.Kind == AnchorKind.Augment);
            var props = new[]
            {
                $"Category: {_hoveredPart.Category}",
                $"Size: {_hoveredPart.DefaultWidth:F0} x {_hoveredPart.DefaultHeight:F0}",
                $"Major Anchors: {majorAnchors}",
                $"Augment Anchors: {augmentAnchors}"
            };

            for (int i = 0; i < props.Length; i++)
            {
                var propPos = new Vector2(previewRect.X + 10, propsY + (i * 25));
                spriteBatch.DrawString(_font, props[i], propPos, Color.White);
            }

            // Visual representation (simple rectangle for now)
            var visualY = propsY + (props.Length * 25) + 20;
            var scale = Math.Min(200 / _hoveredPart.DefaultWidth, 200 / _hoveredPart.DefaultHeight);
            var visualWidth = (int)(_hoveredPart.DefaultWidth * scale);
            var visualHeight = (int)(_hoveredPart.DefaultHeight * scale);

            var visualRect = new Rectangle(
                previewRect.X + (previewRect.Width - visualWidth) / 2,
                (int)visualY,
                visualWidth,
                visualHeight);

            CraftingUIHelpers.DrawButton(spriteBatch, visualRect, string.Empty, _font, Color.DarkGray);
        }

        private void DrawBackButton(SpriteBatch spriteBatch, Viewport viewport)
        {
            _backButtonRect = new Rectangle(50, viewport.Height - 70, 120, 40);
            CraftingUIHelpers.DrawButton(spriteBatch, _backButtonRect, "Back", _font, Color.Gray);
        }

        private void RefreshFilteredParts()
        {
            _filteredParts = _partService.GetPartsByCategory(_selectedCategory).ToList();

            // Apply search filter if needed (future enhancement)
            if (!string.IsNullOrWhiteSpace(_searchText))
            {
                _filteredParts = _filteredParts
                    .Where(p => p.DisplayName.Contains(_searchText, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
        }
    }
}
