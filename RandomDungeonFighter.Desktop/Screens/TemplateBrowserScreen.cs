using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.UI;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Screen for browsing and loading saved item templates
    /// </summary>
    public sealed class TemplateBrowserScreen : IScreen
    {
        private readonly SpriteFont _font;
        private readonly TemplateStorageService _templateStorage;
        private readonly Action<ItemTemplate> _onTemplateSelected;
        private readonly Action _onBack;

        private MouseState _prevMouse;
        private int _selectedTemplateIndex = -1;
        private Rectangle _backButtonRect;
        private Rectangle _loadButtonRect;
        private Viewport _lastViewport;

        public TemplateBrowserScreen(
            SpriteFont font,
            TemplateStorageService templateStorage,
            Action<ItemTemplate> onTemplateSelected,
            Action onBack)
        {
            _font = font;
            _templateStorage = templateStorage;
            _onTemplateSelected = onTemplateSelected;
            _onBack = onBack;
        }

        public void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();
            var mousePos = new Vector2(mouse.X, mouse.Y);

            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
            {
                if (_backButtonRect.Contains(mousePos))
                {
                    _onBack();
                    return;
                }

                // Check template list clicks
                HandleTemplateListClick(mousePos);
            }

            _prevMouse = mouse;
        }

        public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            var viewport = spriteBatch.GraphicsDevice.Viewport;
            _lastViewport = viewport;
            var graphics = spriteBatch.GraphicsDevice;

            graphics.Clear(new Color(25, 30, 35));

            spriteBatch.Begin();

            DrawHeader(spriteBatch, viewport);
            DrawTemplateList(spriteBatch, viewport);
            DrawTemplatePreview(spriteBatch, viewport);

            spriteBatch.End();
        }

        private void DrawHeader(SpriteBatch spriteBatch, Viewport viewport)
        {
            var headerRect = new Rectangle(0, 0, viewport.Width, 60);
            CraftingUIHelpers.DrawButton(spriteBatch, headerRect, string.Empty, _font, new Color(40, 45, 50));

            var titleText = "Browse Item Templates";
            var titlePos = new Vector2(20, 20);
            spriteBatch.DrawString(_font, titleText, titlePos, Color.White);

            _backButtonRect = new Rectangle(viewport.Width - 120, 15, 100, 30);
            CraftingUIHelpers.DrawButton(spriteBatch, _backButtonRect, "Back", _font, Color.Gray);
        }

        private void DrawTemplateList(SpriteBatch spriteBatch, Viewport viewport)
        {
            var listX = 20;
            var listY = 80;
            var listWidth = viewport.Width / 2 - 40;
            var listHeight = viewport.Height - 120;

            var listRect = new Rectangle(listX, listY, listWidth, listHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, listRect, string.Empty, _font, new Color(35, 40, 45));

            var templates = _templateStorage.GetAllTemplates();
            
            if (templates.Count == 0)
            {
                var noTemplatesText = "No templates saved yet.";
                var textSize = _font.MeasureString(noTemplatesText);
                var textPos = new Vector2(
                    listX + (listWidth - textSize.X) / 2,
                    listY + (listHeight - textSize.Y) / 2);
                spriteBatch.DrawString(_font, noTemplatesText, textPos, Color.Gray);
                return;
            }

            var yOffset = listY + 10;
            var itemHeight = 80;

            for (int i = 0; i < templates.Count; i++)
            {
                var template = templates[i];
                var isSelected = i == _selectedTemplateIndex;
                
                var itemRect = new Rectangle(listX + 5, yOffset, listWidth - 10, itemHeight);
                var itemColor = isSelected ? new Color(60, 80, 100) : new Color(45, 50, 55);
                CraftingUIHelpers.DrawButton(spriteBatch, itemRect, string.Empty, _font, itemColor);

                // Template name
                spriteBatch.DrawString(_font, template.Name, new Vector2(itemRect.X + 10, itemRect.Y + 10), Color.White);

                // Template info
                var infoText = $"Parts: {template.Parts.Count} | Created: {template.CreatedDate:g}";
                spriteBatch.DrawString(_font, infoText, new Vector2(itemRect.X + 10, itemRect.Y + 35), Color.LightGray);

                // Quality info
                var qualityText = $"MQ: {template.ManufacturingQuality * 100:F0}% | AQ: {template.AssemblyQuality * 100:F0}%";
                spriteBatch.DrawString(_font, qualityText, new Vector2(itemRect.X + 10, itemRect.Y + 55), Color.Cyan);

                yOffset += itemHeight + 5;
            }
        }

        private void DrawTemplatePreview(SpriteBatch spriteBatch, Viewport viewport)
        {
            var previewX = viewport.Width / 2 + 20;
            var previewY = 80;
            var previewWidth = viewport.Width / 2 - 40;
            var previewHeight = viewport.Height - 120;

            var previewRect = new Rectangle(previewX, previewY, previewWidth, previewHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, previewRect, string.Empty, _font, new Color(35, 40, 45));

            if (_selectedTemplateIndex < 0 || _selectedTemplateIndex >= _templateStorage.GetAllTemplates().Count)
            {
                var hintText = "← Select a template to preview";
                var textSize = _font.MeasureString(hintText);
                var textPos = new Vector2(
                    previewX + (previewWidth - textSize.X) / 2,
                    previewY + 40);
                spriteBatch.DrawString(_font, hintText, textPos, Color.Gray);
                return;
            }

            var template = _templateStorage.GetAllTemplates()[_selectedTemplateIndex];

            // Preview header
            spriteBatch.DrawString(_font, "Template Preview", new Vector2(previewX + 10, previewY + 10), Color.White);

            // Load button
            var loadButtonRect = new Rectangle(previewX + previewWidth - 120, previewY + 10, 110, 30);
            _loadButtonRect = loadButtonRect;
            CraftingUIHelpers.DrawButton(spriteBatch, loadButtonRect, "Load Template", _font, Color.DarkGreen);

            // Template details
            var yOffset = previewY + 60;
            spriteBatch.DrawString(_font, $"Name: {template.Name}", new Vector2(previewX + 10, yOffset), Color.LightGray);
            yOffset += 25;
            
            spriteBatch.DrawString(_font, $"Parts: {template.Parts.Count}", new Vector2(previewX + 10, yOffset), Color.LightGray);
            yOffset += 25;
            
            spriteBatch.DrawString(_font, $"MQ: {template.ManufacturingQuality * 100:F0}%", new Vector2(previewX + 10, yOffset), Color.Cyan);
            yOffset += 25;
            
            spriteBatch.DrawString(_font, $"AQ: {template.AssemblyQuality * 100:F0}%", new Vector2(previewX + 10, yOffset), Color.Cyan);
            yOffset += 35;

            spriteBatch.DrawString(_font, "Parts:", new Vector2(previewX + 10, yOffset), Color.White);
            yOffset += 25;

            foreach (var part in template.Parts)
            {
                var partText = $"• {part.PartDefinitionId}";
                if (!string.IsNullOrEmpty(part.MaterialId))
                {
                    partText += $" ({part.MaterialId})";
                }
                spriteBatch.DrawString(_font, partText, new Vector2(previewX + 20, yOffset), Color.LightGray);
                yOffset += 20;
            }
        }

        private void HandleTemplateListClick(Vector2 mousePos)
        {
            var listX = 20;
            var listY = 80;
            var listWidth = _lastViewport.Width / 2 - 40;
            var itemHeight = 80;

            var templates = _templateStorage.GetAllTemplates();
            var yOffset = listY + 10;

            for (int i = 0; i < templates.Count; i++)
            {
                var itemRect = new Rectangle(listX + 5, yOffset, listWidth - 10, itemHeight);
                
                if (itemRect.Contains(mousePos))
                {
                    _selectedTemplateIndex = i;
                    return;
                }

                yOffset += itemHeight + 5;
            }
            
            // Check load button
            if (_selectedTemplateIndex >= 0 && _loadButtonRect.Contains(mousePos))
            {
                var template = _templateStorage.GetAllTemplates()[_selectedTemplateIndex];
                _onTemplateSelected(template);
            }
        }
    }
}
