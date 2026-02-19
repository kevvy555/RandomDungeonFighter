using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.Desktop.UI;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Assembly Canvas Screen - Drawing and rendering methods
    /// </summary>
    public sealed partial class AssemblyCanvasScreen : IScreen
    {
        private void DrawToolbar(SpriteBatch spriteBatch, Viewport viewport)
        {
            _toolbarRect = new Rectangle(0, 0, viewport.Width, 60);
            CraftingUIHelpers.DrawButton(spriteBatch, _toolbarRect, string.Empty, _font, new Color(40, 45, 50));

            // Title
            var titleText = "Assembly Canvas - Build Your Item";
            var titleSize = _font.MeasureString(titleText);
            var titlePos = new Vector2(20, 20);
            spriteBatch.DrawString(_font, titleText, titlePos, Color.White);

            // Buttons
            var buttonY = 15;
            var buttonHeight = 30;
            var buttonSpacing = 10;

            _addStructuralButtonRect = new Rectangle(viewport.Width - 770, buttonY, 140, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _addStructuralButtonRect, "+ Structural", _font, new Color(100, 100, 150));

            _addFinishingButtonRect = new Rectangle(viewport.Width - 620, buttonY, 130, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _addFinishingButtonRect, "+ Finishing", _font, new Color(150, 100, 100));

            _addAugmentButtonRect = new Rectangle(viewport.Width - 480, buttonY, 150, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _addAugmentButtonRect, "+ Augment", _font, new Color(100, 150, 100));

            _saveTemplateButtonRect = new Rectangle(viewport.Width - 320, buttonY, 150, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _saveTemplateButtonRect, "Save Template", _font, new Color(120, 80, 140));

            _saveButtonRect = new Rectangle(viewport.Width - 160, buttonY, 80, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _saveButtonRect, "Save", _font, Color.DarkBlue);

            _backButtonRect = new Rectangle(viewport.Width - 80, buttonY, 80, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _backButtonRect, "Back", _font, Color.Gray);
        }

        private void DrawCanvas(SpriteBatch spriteBatch, Viewport viewport)
        {
            var canvasX = 20;
            var canvasY = 70;
            var canvasWidth = viewport.Width - 420;
            var canvasHeight = viewport.Height - 120;

            _canvasRect = new Rectangle(canvasX, canvasY, canvasWidth, canvasHeight);
            _canvasCenter = new Vector2(_canvasRect.X + _canvasRect.Width / 2, _canvasRect.Y + _canvasRect.Height / 2);

            // Canvas background
            CraftingUIHelpers.DrawButton(spriteBatch, _canvasRect, string.Empty, _font, new Color(35, 40, 45));

            // Grid lines
            DrawGrid(spriteBatch);

            // Origin crosshair
            DrawOriginCrosshair(spriteBatch);

            // Draw all placed parts
            foreach (var part in _placedParts)
            {
                DrawPart(spriteBatch, part, part == _selectedPart);
            }

            // Draw snap preview if hovering near anchor
            if (_snapTargetPart != null && _snapTargetAnchor != null)
            {
                DrawSnapPreview(spriteBatch);
            }

            // Canvas border
            var borderColor = Color.Gray;
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle(_canvasRect.X - 1, _canvasRect.Y - 1, _canvasRect.Width + 2, 2), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle(_canvasRect.X - 1, _canvasRect.Bottom - 1, _canvasRect.Width + 2, 2), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle(_canvasRect.X - 1, _canvasRect.Y - 1, 2, _canvasRect.Height + 2), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle(_canvasRect.Right - 1, _canvasRect.Y - 1, 2, _canvasRect.Height + 2), string.Empty, _font, borderColor);
        }

        private void DrawGrid(SpriteBatch spriteBatch)
        {
            var gridSpacing = 50;
            var gridColor = new Color(50, 55, 60);

            // Vertical lines
            for (int x = (int)_canvasCenter.X % gridSpacing; x < _canvasRect.Width; x += gridSpacing)
            {
                var lineX = _canvasRect.X + x;
                CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle(lineX, _canvasRect.Y, 1, _canvasRect.Height), string.Empty, _font, gridColor);
            }

            // Horizontal lines
            for (int y = (int)_canvasCenter.Y % gridSpacing; y < _canvasRect.Height; y += gridSpacing)
            {
                var lineY = _canvasRect.Y + y;
                CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle(_canvasRect.X, lineY, _canvasRect.Width, 1), string.Empty, _font, gridColor);
            }
        }

        private void DrawOriginCrosshair(SpriteBatch spriteBatch)
        {
            var size = 10;
            var color = Color.Yellow * 0.5f;
            
            // Horizontal line
            CraftingUIHelpers.DrawButton(spriteBatch, 
                new Rectangle((int)_canvasCenter.X - size, (int)_canvasCenter.Y, size * 2, 1), 
                string.Empty, _font, color);
            
            // Vertical line
            CraftingUIHelpers.DrawButton(spriteBatch, 
                new Rectangle((int)_canvasCenter.X, (int)_canvasCenter.Y - size, 1, size * 2), 
                string.Empty, _font, color);
        }

        private void DrawPart(SpriteBatch spriteBatch, PlacedPart part, bool isSelected)
        {
            var screenPos = CanvasToScreen(part.Position);
            var width = (float)(part.Definition.DefaultWidth * part.Scale);
            var height = (float)(part.Definition.DefaultHeight * part.Scale);

            // Ensure minimum visual size for very small parts (like augments)
            const float minVisualSize = 12f;
            var displayWidth = Math.Max(width, minVisualSize);
            var displayHeight = Math.Max(height, minVisualSize);

            // Part color based on category
            var partColor = part.Definition.Category switch
            {
                PartCategory.Structural => new Color(100, 100, 150),
                PartCategory.Finishing => new Color(150, 100, 100),
                PartCategory.Augment => new Color(100, 150, 100),
                _ => Color.Gray
            };

            if (isSelected)
            {
                partColor = Color.Orange;
            }

            // Draw the rotated part rectangle (using display size, not actual size)
            CraftingUIHelpers.DrawRotatedRectangle(
                spriteBatch,
                screenPos,
                displayWidth,
                displayHeight,
                part.Rotation,
                partColor);

            // Draw border for selected part
            if (isSelected)
            {
                var borderColor = Color.Yellow;
                CraftingUIHelpers.DrawRotatedRectangle(
                    spriteBatch,
                    screenPos,
                    displayWidth + 4,
                    displayHeight + 4,
                    part.Rotation,
                    borderColor * 0.5f);
            }

            // Part label (always upright, not rotated)
            var labelText = $"{part.Definition.DisplayName} ({part.Rotation:F0}°)";
            var labelSize = _font.MeasureString(labelText);
            var labelPos = new Vector2(screenPos.X - labelSize.X / 2, screenPos.Y - displayHeight / 2 - 20);
            spriteBatch.DrawString(_font, labelText, labelPos, Color.White);

            // Draw anchor points
            DrawAnchors(spriteBatch, part, isSelected);
        }

        private void DrawAnchors(SpriteBatch spriteBatch, PlacedPart part, bool isSelected)
        {
            foreach (var anchor in part.Anchors)
            {
                var worldPos = GetAnchorWorldPosition(part, anchor);
                var screenPos = CanvasToScreen(worldPos);

                // Anchor color based on type
                var anchorColor = anchor.Type == AnchorType.Major 
                    ? new Color(255, 200, 0)  // Gold for major
                    : new Color(100, 200, 255); // Cyan for augment

                // Draw slightly larger if part is selected
                var anchorSize = isSelected ? 6 : 4;
                
                // Draw anchor as a small circle (using a filled rectangle as approximation)
                var anchorRect = new Rectangle(
                    (int)(screenPos.X - anchorSize / 2),
                    (int)(screenPos.Y - anchorSize / 2),
                    anchorSize,
                    anchorSize);
                
                CraftingUIHelpers.DrawButton(spriteBatch, anchorRect, string.Empty, _font, anchorColor);

                // Draw connection indicator if connected
                if (anchor.ConnectedToPartId != null)
                {
                    var connectedColor = Color.Lime;
                    var connectedRect = new Rectangle(
                        (int)(screenPos.X - anchorSize / 2 - 2),
                        (int)(screenPos.Y - anchorSize / 2 - 2),
                        anchorSize + 4,
                        anchorSize + 4);
                    
                    CraftingUIHelpers.DrawButton(spriteBatch, connectedRect, string.Empty, _font, connectedColor * 0.5f);
                }
            }
        }

        private void DrawSnapPreview(SpriteBatch spriteBatch)
        {
            if (_snapTargetPart == null || _snapTargetAnchor == null)
                return;

            var anchorWorldPos = GetAnchorWorldPosition(_snapTargetPart, _snapTargetAnchor);
            var screenPos = CanvasToScreen(anchorWorldPos);

            // Draw a yellow pulsing circle around the snap target
            var pulseSize = 12 + (int)(Math.Sin(DateTime.Now.Minute / 10.0) * 3);
            var snapRect = new Rectangle(
                (int)(screenPos.X - pulseSize / 2),
                (int)(screenPos.Y - pulseSize / 2),
                pulseSize,
                pulseSize);

            CraftingUIHelpers.DrawButton(spriteBatch, snapRect, string.Empty, _font, Color.Yellow * 0.7f);
        }

        private void DrawPropertiesPanel(SpriteBatch spriteBatch, Viewport viewport)
        {
            var panelX = viewport.Width - 380;
            var panelY = 70;
            var panelWidth = 360;
            var panelHeight = viewport.Height - 120;

            _propertiesRect = new Rectangle(panelX, panelY, panelWidth, panelHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _propertiesRect, string.Empty, _font, new Color(40, 45, 50));

            var yOffset = (float)panelY + 10;

            // Header
            spriteBatch.DrawString(_font, "Properties", new Vector2(panelX + 10, yOffset), Color.White);
            yOffset += 30;

            // Quality Controls Section (always visible)
            DrawQualityControls(spriteBatch, new Vector2(panelX + 10, yOffset), panelWidth - 20);
            yOffset += 215f;

            // Show validation errors if any
            if (_validationErrors.Count > 0)
            {
                yOffset += 5;
                yOffset = DrawValidationErrors(spriteBatch, new Vector2(panelX + 10, yOffset), panelWidth - 20);
                yOffset += 10;
            }

            // Item Stats section
            yOffset += 5;
            DrawItemStats(spriteBatch, new Vector2(panelX + 10, yOffset));
            yOffset += 235;

            // Selected part properties
            yOffset += 5;
            if (_selectedPart != null)
            {
                DrawSelectedPartProperties(spriteBatch, new Vector2(panelX + 10, yOffset));
            }
            else
            {
                var noSelectionText = "No part selected";
                spriteBatch.DrawString(_font, noSelectionText, new Vector2(panelX + 10, yOffset), Color.Gray);
            }
        }

        private float DrawValidationErrors(SpriteBatch spriteBatch, Vector2 startPos, int panelWidth)
        {
            var yOffset = startPos.Y;
            var lineHeight = 18;

            spriteBatch.DrawString(_font, "Errors:", new Vector2(startPos.X, yOffset), Color.Red);
            yOffset += lineHeight;

            foreach (var error in _validationErrors.Take(5))
            {
                var errorText = $"• {error.Code}";
                spriteBatch.DrawString(_font, errorText, new Vector2(startPos.X, yOffset), Color.OrangeRed);
                yOffset += lineHeight - 5;

                if (!string.IsNullOrEmpty(error.Message))
                {
                    var msgLines = WrapText(error.Message, panelWidth - 30);
                    foreach (var line in msgLines)
                    {
                        spriteBatch.DrawString(_font, line, new Vector2(startPos.X + 10, yOffset), Color.LightGray);
                        yOffset += lineHeight - 5;
                    }
                }
            }

            return yOffset + 10;
        }

        private List<string> WrapText(string text, int maxWidth)
        {
            var result = new List<string>();
            var words = text.Split(' ');
            var currentLine = "";

            foreach (var word in words)
            {
                var testLine = string.IsNullOrEmpty(currentLine) ? word : $"{currentLine} {word}";
                var size = _font.MeasureString(testLine);

                if (size.X > maxWidth && !string.IsNullOrEmpty(currentLine))
                {
                    result.Add(currentLine);
                    currentLine = word;
                }
                else
                {
                    currentLine = testLine;
                }
            }

            if (!string.IsNullOrEmpty(currentLine))
                result.Add(currentLine);

            return result;
        }

        private void DrawItemStats(SpriteBatch spriteBatch, Vector2 startPos)
        {
            var yOffset = startPos.Y;
            var lineHeight = 20;

            spriteBatch.DrawString(_font, "Item Stats", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight + 5;

            if (_currentDerivedStats == null)
            {
                spriteBatch.DrawString(_font, "No item stats", new Vector2(startPos.X, yOffset), Color.Gray);
                return;
            }

            spriteBatch.DrawString(_font, $"Mass: {_currentDerivedStats.TotalMass:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"CofM: ({_currentDerivedStats.CenterOfMassX:F1}, {_currentDerivedStats.CenterOfMassY:F1})", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"Inertia: {_currentDerivedStats.RotationalInertia:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"Complexity: {_currentDerivedStats.ComplexityScore}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"Handling: {_currentDerivedStats.HandlingDemand:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"Magic: {(_currentDerivedStats.IsMagicDependent ? "Yes" : "No")}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"Damage: {_currentDerivedStats.DamagePotential:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"AtkSpd: {_currentDerivedStats.AttackSpeedFactor:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"LF/Hit: {_currentDerivedStats.EstimatedLifeforceDrainPerHit:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"LF/Min: {_currentDerivedStats.EstimatedPassiveDrainPerMinute:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            spriteBatch.DrawString(_font, $"Instability: {_currentDerivedStats.InstabilityRiskIndicator}", new Vector2(startPos.X, yOffset), Color.LightGray);
        }

        private void DrawQualityControls(SpriteBatch spriteBatch, Vector2 startPos, int panelWidth)
        {
            var yOffset = startPos.Y;
            var lineHeight = 26;
            var sliderWidth = panelWidth - 80;

            spriteBatch.DrawString(_font, "Manufacturing Quality:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight;

            var mqPercent = (int)(_manufacturingQuality * 100);
            var mqColor = GetQualityColor(_manufacturingQuality);
            DrawQualitySlider(spriteBatch, new Vector2(startPos.X, yOffset), sliderWidth, _manufacturingQuality, mqColor);
            spriteBatch.DrawString(_font, $"{mqPercent}%", new Vector2(startPos.X + sliderWidth + 10, yOffset - 2), mqColor);
            yOffset += lineHeight + 10;

            spriteBatch.DrawString(_font, "Assembly Quality:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight;

            var aqPercent = (int)(_assemblyQuality * 100);
            var aqColor = GetQualityColor(_assemblyQuality);
            DrawQualitySlider(spriteBatch, new Vector2(startPos.X, yOffset), sliderWidth, _assemblyQuality, aqColor);
            spriteBatch.DrawString(_font, $"{aqPercent}%", new Vector2(startPos.X + sliderWidth + 10, yOffset - 2), aqColor);
            yOffset += lineHeight + 15;

            spriteBatch.DrawString(_font, "Q/A: MQ  |  W/S: AQ", new Vector2(startPos.X, yOffset), Color.Gray);
        }

        private void DrawQualitySlider(SpriteBatch spriteBatch, Vector2 position, int width, float value, Color color)
        {
            var height = 12;
            
            var trackRect = new Rectangle((int)position.X, (int)position.Y, width, height);
            CraftingUIHelpers.DrawButton(spriteBatch, trackRect, string.Empty, _font, new Color(60, 65, 70));

            var fillWidth = (int)(width * value);
            if (fillWidth > 0)
            {
                var fillRect = new Rectangle((int)position.X, (int)position.Y, fillWidth, height);
                CraftingUIHelpers.DrawButton(spriteBatch, fillRect, string.Empty, _font, color);
            }

            var borderColor = new Color(100, 105, 110);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X - 1, (int)position.Y - 1, width + 2, 1), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X - 1, (int)position.Y + height, width + 2, 1), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X - 1, (int)position.Y - 1, 1, height + 2), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X + width, (int)position.Y - 1, 1, height + 2), string.Empty, _font, borderColor);
        }

        private Color GetQualityColor(float quality)
        {
            if (quality < 0.33f)
                return Color.Lerp(Color.Red, Color.Orange, quality / 0.33f);
            else if (quality < 0.67f)
                return Color.Lerp(Color.Orange, Color.Yellow, (quality - 0.33f) / 0.34f);
            else
                return Color.Lerp(Color.Yellow, Color.Lime, (quality - 0.67f) / 0.33f);
        }

        private void DrawSelectedPartProperties(SpriteBatch spriteBatch, Vector2 startPos)
        {
            if (_selectedPart == null) return;

            var yOffset = startPos.Y;
            var lineHeight = 22;
            var smallLineHeight = 20;

            // Part basics
            spriteBatch.DrawString(_font, $"Part: {_selectedPart.Definition.DisplayName}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, $"Category: {_selectedPart.Definition.Category}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, $"Pos: ({_selectedPart.Position.X:F0}, {_selectedPart.Position.Y:F0})", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, $"Rotation: {_selectedPart.Rotation:F1}°", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight + 8;
            
            // Material
            spriteBatch.DrawString(_font, "Material:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += smallLineHeight + 5;
            
            var materialText = _selectedPart.AssignedMaterial != null 
                ? _selectedPart.AssignedMaterial.DisplayName 
                : "(None)";
            var materialColor = _selectedPart.AssignedMaterial != null ? Color.Cyan : Color.Gray;
            
            spriteBatch.DrawString(_font, $"  {materialText}", new Vector2(startPos.X, yOffset), materialColor);
            yOffset += smallLineHeight;

            if (_selectedPart.AssignedMaterial != null)
            {
                var props = _selectedPart.AssignedMaterial.BaseProps;
                spriteBatch.DrawString(_font, "Mat Stats:", new Vector2(startPos.X, yOffset), Color.White);
                yOffset += smallLineHeight + 4;
                
                spriteBatch.DrawString(_font, $"  Density: {props.Density:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
                yOffset += smallLineHeight;
                spriteBatch.DrawString(_font, $"  Strength: {props.StructuralStrength:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
                yOffset += smallLineHeight;
                spriteBatch.DrawString(_font, $"  Durability: {props.Durability:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
                yOffset += smallLineHeight;
                spriteBatch.DrawString(_font, $"  Flexibility: {props.Flexibility:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
                yOffset += smallLineHeight;
                spriteBatch.DrawString(_font, $"  Affinity: {props.MagicalAffinity:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
                yOffset += smallLineHeight;
                spriteBatch.DrawString(_font, $"  Conductivity: {props.MagicalConductivity:F2}", new Vector2(startPos.X, yOffset), Color.LightGray);
                yOffset += lineHeight + 6;
            }
            else
            {
                yOffset += lineHeight + 6;
            }
            
            // Controls info
            spriteBatch.DrawString(_font, "Controls:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += smallLineHeight + 4;
            spriteBatch.DrawString(_font, "  Drag, R=Rotate", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += smallLineHeight;
            spriteBatch.DrawString(_font, "  M=Material, Del=Remove", new Vector2(startPos.X, yOffset), Color.LightGray);
        }

        private void DrawStatusBar(SpriteBatch spriteBatch, Viewport viewport)
        {
            var statusY = viewport.Height - 40;
            var statusRect = new Rectangle(0, statusY, viewport.Width, 40);
            CraftingUIHelpers.DrawButton(spriteBatch, statusRect, string.Empty, _font, new Color(40, 45, 50));

            var mqPercent = (int)(_manufacturingQuality * 100);
            var aqPercent = (int)(_assemblyQuality * 100);
            var mqColor = GetQualityColor(_manufacturingQuality);
            var aqColor = GetQualityColor(_assemblyQuality);

            var statusText = $"Parts: {_placedParts.Count} | MQ: ";
            spriteBatch.DrawString(_font, statusText, new Vector2(20, statusY + 10), Color.LightGray);
            
            var textWidth = _font.MeasureString(statusText).X;
            spriteBatch.DrawString(_font, $"{mqPercent}%", new Vector2(20 + textWidth, statusY + 10), mqColor);
            
            textWidth += _font.MeasureString($"{mqPercent}%").X;
            var aqText = " | AQ: ";
            spriteBatch.DrawString(_font, aqText, new Vector2(20 + textWidth, statusY + 10), Color.LightGray);
            
            textWidth += _font.MeasureString(aqText).X;
            spriteBatch.DrawString(_font, $"{aqPercent}%", new Vector2(20 + textWidth, statusY + 10), aqColor);
            
            textWidth += _font.MeasureString($"{aqPercent}%").X;
            var tipText = $" | Zoom: {_canvasZoom:F1}x | Q/A=MQ, W/S=AQ, R=Rotate, M=Material";
            spriteBatch.DrawString(_font, tipText, new Vector2(20 + textWidth, statusY + 10), Color.Gray);
        }
    }
}
