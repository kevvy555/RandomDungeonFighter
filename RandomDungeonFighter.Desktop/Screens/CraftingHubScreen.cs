using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Desktop.UI;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Phase 1: Crafting Hub Screen - Main entry point for item crafting.
    /// Provides access to crafting, templates, and material management.
    /// </summary>
    public sealed class CraftingHubScreen : IScreen
    {
        private readonly SpriteFont _font;
        private readonly Action _onCreateNewItem;
        private readonly Action _onBrowseTemplates;
        private readonly Action _onManageMaterials;
        private readonly Action _onBuildParts;
        private readonly Action _onBack;
        private readonly ControlDrawer _controlDrawer = new();

        private MouseState _prevMouse;
        private Rectangle _createNewRect;
        private Rectangle _buildPartsRect;
        private Rectangle _templatesRect;
        private Rectangle _materialsRect;
        private Rectangle _backButtonRect;

        public CraftingHubScreen(
            SpriteFont font,
            Action onCreateNewItem,
            Action onBrowseTemplates,
            Action onManageMaterials,
            Action onBuildParts,
            Action onBack)
        {
            _font = font;
            _onCreateNewItem = onCreateNewItem;
            _onBrowseTemplates = onBrowseTemplates;
            _onManageMaterials = onManageMaterials;
            _onBuildParts = onBuildParts;
            _onBack = onBack;
        }

        public void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();

            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
            {
                if (_createNewRect.Contains(mouse.Position))
                    _onCreateNewItem();
                else if (_buildPartsRect.Contains(mouse.Position))
                    _onBuildParts();
                else if (_templatesRect.Contains(mouse.Position))
                    _onBrowseTemplates();
                else if (_materialsRect.Contains(mouse.Position))
                    _onManageMaterials();
                else if (_backButtonRect.Contains(mouse.Position))
                    _onBack();
            }

            _prevMouse = mouse;
        }

        public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            var viewport = spriteBatch.GraphicsDevice.Viewport;
            var graphics = spriteBatch.GraphicsDevice;

            // Background
            graphics.Clear(new Color(20, 25, 35));

            spriteBatch.Begin();

            DrawTitle(spriteBatch, viewport);
            DrawMainMenu(spriteBatch, viewport);
            DrawInstructions(spriteBatch, viewport);
            DrawBackButton(spriteBatch, viewport);

            spriteBatch.End();
        }

        private void DrawTitle(SpriteBatch spriteBatch, Viewport viewport)
        {
            var titleText = "Crafting Workshop";
            var titleSize = _font.MeasureString(titleText);
            var titlePos = new Vector2((viewport.Width - titleSize.X) * 0.5f, 40);
            
            spriteBatch.DrawString(_font, titleText, titlePos, Color.Orange);

            var subtitleText = "Modular Part-Based Item Construction";
            var subtitleSize = _font.MeasureString(subtitleText);
            var subtitlePos = new Vector2((viewport.Width - subtitleSize.X) * 0.5f, 70);
            
            spriteBatch.DrawString(_font, subtitleText, subtitlePos, Color.LightGray);
        }

        private void DrawMainMenu(SpriteBatch spriteBatch, Viewport viewport)
        {
            var centerX = viewport.Width * 0.5f;
            var centerY = viewport.Height * 0.5f;

            var buttonWidth = 400;
            var buttonHeight = 60;
            var buttonSpacing = 20;

            // Create New Item button
            _createNewRect = new Rectangle(
                (int)(centerX - buttonWidth * 0.5f),
                (int)(centerY - (buttonHeight * 1.5f) - (buttonSpacing * 1.5f)),
                buttonWidth,
                buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _createNewRect, "Create New Item", _font, Color.DarkGreen);

            // Build Parts button
            _buildPartsRect = new Rectangle(
                (int)(centerX - buttonWidth * 0.5f),
                (int)(centerY - buttonHeight * 0.5f),
                buttonWidth,
                buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _buildPartsRect, "Build Parts", _font, Color.DarkSlateBlue);

            // Browse Templates button (Phase 6 - grayed out for now)
            _templatesRect = new Rectangle(
                (int)(centerX - buttonWidth * 0.5f),
                (int)(centerY + buttonHeight + buttonSpacing),
                buttonWidth,
                buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _templatesRect, "Browse Templates", _font, Color.DarkBlue);

            // Manage Materials button (Phase 4 - grayed out for now)
            _materialsRect = new Rectangle(
                (int)(centerX - buttonWidth * 0.5f),
                (int)(centerY + (buttonHeight * 2) + (buttonSpacing * 2)),
                buttonWidth,
                buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _materialsRect, "Manage Materials (Coming Soon)", _font, Color.DarkGray);
        }

        private void DrawInstructions(SpriteBatch spriteBatch, Viewport viewport)
        {
            var instructionsY = viewport.Height - 150;
            var instructions = new[]
            {
                "CRAFTING SYSTEM:",
                "• Build items from modular parts (Structural → Finishing → Augments)",
                "• No predefined weapon templates - pure emergent construction",
                "• Stats derive from topology, materials, and quality",
                "• Magic-dependent builds require energy to stay intact"
            };

            for (int i = 0; i < instructions.Length; i++)
            {
                var pos = new Vector2(50, instructionsY + (i * 22));
                var color = i == 0 ? Color.White : Color.LightGray;
                spriteBatch.DrawString(_font, instructions[i], pos, color);
            }
        }

        private void DrawBackButton(SpriteBatch spriteBatch, Viewport viewport)
        {
            _backButtonRect = new Rectangle(50, viewport.Height - 70, 120, 40);
            CraftingUIHelpers.DrawButton(spriteBatch, _backButtonRect, "Back", _font, Color.Gray);
        }
    }
}
