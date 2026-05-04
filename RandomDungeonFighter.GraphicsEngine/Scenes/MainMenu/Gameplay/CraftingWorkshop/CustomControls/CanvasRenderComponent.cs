using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop.CustomControls
{
    /// <summary>
    /// Component that renders the assembly canvas with Core ItemInstance
    /// </summary>
    public class CanvasRenderComponent : RenderableComponent
    {
        private readonly ItemInstance _item;
        private readonly IDefinitionStore _definitionStore;
        private EntityId _selectedPartId;
        private Texture2D _pixelTexture;
        private Texture2D _circleTexture;
        private SnapCandidate _snapCandidate;
        
        // Sprite texture cache
        private readonly Dictionary<string, Texture2D> _spriteCache = new Dictionary<string, Texture2D>();
        
        // Visibility flags
        private bool _showAnchors = true;
        
        // Zoom level
        private float _zoomLevel = 1.0f;
        
        public Rectangle CanvasRect { get; set; }
        public Vector2 CanvasCenter { get; set; }

        public override RectangleF Bounds
        {
            get
            {
                if (_areBoundsDirty)
                {
                    _bounds.CalculateBounds(Entity.Transform.Position, _localOffset, Vector2.Zero,
                        Entity.Transform.Scale, Entity.Transform.Rotation, CanvasRect.Width, CanvasRect.Height);
                    _areBoundsDirty = false;
                }
                return _bounds;
            }
        }

        public CanvasRenderComponent(ItemInstance item, IDefinitionStore definitionStore)
        {
            _item = item;
            _definitionStore = definitionStore;
            _selectedPartId = new EntityId(Guid.Empty);
            RenderLayer = 0;
        }

        public override void OnAddedToEntity()
        {
            base.OnAddedToEntity();
            _pixelTexture = new Texture2D(Core.GraphicsDevice, 1, 1);
            _pixelTexture.SetData(new[] { Color.White });
            
            // Create circle texture for anchor points
            _circleTexture = CreateCircleTexture(16);
        }

        private Texture2D CreateCircleTexture(int diameter)
        {
            var texture = new Texture2D(Core.GraphicsDevice, diameter, diameter);
            var colorData = new Color[diameter * diameter];
            
            var radius = diameter / 2f;
            var center = new Vector2(radius, radius);
            
            for (int x = 0; x < diameter; x++)
            {
                for (int y = 0; y < diameter; y++)
                {
                    var pos = new Vector2(x, y);
                    var distance = Vector2.Distance(pos, center);
                    
                    if (distance <= radius - 1)
                    {
                        // Solid center
                        colorData[y * diameter + x] = Color.White;
                    }
                    else if (distance <= radius)
                    {
                        // Anti-aliased edge
                        var alpha = 1.0f - (distance - (radius - 1));
                        colorData[y * diameter + x] = Color.White * alpha;
                    }
                    else
                    {
                        colorData[y * diameter + x] = Color.Transparent;
                    }
                }
            }
            
            texture.SetData(colorData);
            return texture;
        }

        public void SetSelectedPart(EntityId partId)
        {
            _selectedPartId = partId;
        }

        public void SetSnapPreview(SnapCandidate candidate)
        {
            _snapCandidate = candidate;
        }

        public void SetShowAnchors(bool show)
        {
            _showAnchors = show;
        }

        public void SetZoom(float zoom)
        {
            _zoomLevel = zoom;
        }

        public override void Render(Batcher batcher, Camera camera)
        {
            // Clip all canvas drawing to the CanvasRect using the same scissor
            // stack that the Nez UI system uses (Table.Clip, ScrollPane, etc.).
            batcher.FlushBatch();
            if (ScissorStack.PushScissors(CanvasRect))
            {
                batcher.EnableScissorTest(true);

                DrawCanvas(batcher);
                DrawParts(batcher);

                if (_showAnchors)
                {
                    DrawAllConnectionIndicators(batcher);
                    DrawSnapPreview(batcher);
                }

                batcher.FlushBatch();
                batcher.EnableScissorTest(false);
                ScissorStack.PopScissors();
            }
        }

        private void DrawCanvas(Batcher batcher)
        {
            // Background
            DrawRect(batcher, CanvasRect, new Color(35, 40, 45));

            // Grid
            var gridSpacing = 50;
            var gridColor = new Color(50, 55, 60);

            for (int x = (int)CanvasCenter.X % gridSpacing; x < CanvasRect.Width; x += gridSpacing)
            {
                DrawRect(batcher, new Rectangle(CanvasRect.X + x, CanvasRect.Y, 1, CanvasRect.Height), gridColor);
            }

            for (int y = (int)CanvasCenter.Y % gridSpacing; y < CanvasRect.Height; y += gridSpacing)
            {
                DrawRect(batcher, new Rectangle(CanvasRect.X, CanvasRect.Y + y, CanvasRect.Width, 1), gridColor);
            }

            // Origin crosshair
            var size = 10;
            var crossColor = Color.Yellow * 0.5f;
            DrawRect(batcher, new Rectangle((int)CanvasCenter.X - size, (int)CanvasCenter.Y, size * 2, 1), crossColor);
            DrawRect(batcher, new Rectangle((int)CanvasCenter.X, (int)CanvasCenter.Y - size, 1, size * 2), crossColor);

            // Border
            var borderColor = Color.Gray;
            DrawRect(batcher, new Rectangle(CanvasRect.X - 1, CanvasRect.Y - 1, CanvasRect.Width + 2, 2), borderColor);
            DrawRect(batcher, new Rectangle(CanvasRect.X - 1, CanvasRect.Bottom - 1, CanvasRect.Width + 2, 2), borderColor);
            DrawRect(batcher, new Rectangle(CanvasRect.X - 1, CanvasRect.Y - 1, 2, CanvasRect.Height + 2), borderColor);
            DrawRect(batcher, new Rectangle(CanvasRect.Right - 1, CanvasRect.Y - 1, 2, CanvasRect.Height + 2), borderColor);
        }

        private void DrawParts(Batcher batcher)
        {
            foreach (var kvp in _item.Parts)
            {
                var partId = kvp.Key;
                var part = kvp.Value;
                var isSelected = partId.Value == _selectedPartId.Value;

                if (_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                {
                    DrawPart(batcher, partId, part, partDef, isSelected);
                }
            }
        }

        private void DrawPart(Batcher batcher, EntityId partId, ItemPartComponent part, PartDef partDef, bool isSelected)
        {
            var screenPos = CanvasToScreen(new Vector2((float)part.Transform.X, (float)part.Transform.Y));
            var width = Math.Max((float)(partDef.DefaultWidth * part.Transform.ScaleX * _zoomLevel), 12f);
            var height = Math.Max((float)(partDef.DefaultHeight * part.Transform.ScaleY * _zoomLevel), 12f);

            var partColor = partDef.Category switch
            {
                PartCategory.Structural => new Color(100, 120, 180),
                PartCategory.Finishing => new Color(180, 100, 100),
                PartCategory.Augment => new Color(100, 180, 120),
                _ => Color.Gray
            };

            if (isSelected)
            {
                // Selection highlight
                DrawRotatedRect(batcher, screenPos, width + 8, height + 8, (float)part.Transform.RotationDeg, Color.Yellow * 0.6f);
            }

            // Main part body - now using actual sprite textures
            DrawPartWithTexture(batcher, screenPos, width, height, (float)part.Transform.RotationDeg, partColor, partDef);
            
            // Only draw anchors if enabled
            if (_showAnchors)
            {
                DrawAnchors(batcher, partId, part, partDef, isSelected);
            }
        }

        private void DrawPartWithTexture(Batcher batcher, Vector2 center, float width, float height, float rotationDeg, Color fallbackColor, PartDef partDef)
        {
            Texture2D spriteTexture = null;
            
            // Try to load sprite from part definition
            if (partDef.DefaultSprite != null && !string.IsNullOrEmpty(partDef.DefaultSprite.AssetPath))
            {
                spriteTexture = LoadSprite(partDef.DefaultSprite.AssetPath);
            }
            
            // Draw sprite if available, otherwise draw colored rectangle with patterns
            if (spriteTexture != null)
            {
                // Draw the actual sprite texture
                var rotation = MathHelper.ToRadians(rotationDeg);
                var origin = new Vector2(spriteTexture.Width / 2f, spriteTexture.Height / 2f);
                var scale = new Vector2(width / spriteTexture.Width, height / spriteTexture.Height);
                
                batcher.Draw(spriteTexture, center, null, Color.White, rotation, origin, scale, SpriteEffects.None, 0);
            }
            else
            {
                // Fallback: Draw colored rectangle with pattern
                DrawRotatedRect(batcher, center, width, height, rotationDeg, fallbackColor);
                
                // Add category-specific visual patterns for better distinction
                var patternColor = Color.White * 0.3f;
                
                switch (partDef.Category)
                {
                    case PartCategory.Structural:
                        // Structural parts: Cross-hatch pattern
                        DrawRotatedRect(batcher, center, width * 0.7f, 3, rotationDeg, patternColor);
                        DrawRotatedRect(batcher, center, 3, height * 0.7f, rotationDeg, patternColor);
                        break;
                        
                    case PartCategory.Finishing:
                        // Finishing parts: Border accent
                        DrawRotatedRect(batcher, center, width - 6, height - 6, rotationDeg, patternColor);
                        break;
                        
                    case PartCategory.Augment:
                        // Augment parts: Diamond pattern
                        DrawRotatedRect(batcher, center, width * 0.5f, height * 0.5f, rotationDeg + 45, patternColor);
                        break;
                }
            }
        }

        private Texture2D LoadSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return null;

            // Check cache first
            if (_spriteCache.TryGetValue(assetPath, out var cached))
                return cached;

            // Try to load the texture
            try
            {
                var texture = Entity.Scene.Content.LoadTexture(assetPath);
                _spriteCache[assetPath] = texture;
                return texture;
            }
            catch (Exception ex)
            {
                Debug.Error($"Failed to load sprite: {assetPath}, Error: {ex.Message}");
                return null;
            }
        }

        private void DrawAnchors(Batcher batcher, EntityId partId, ItemPartComponent part, PartDef partDef, bool isSelected)
        {
            foreach (var anchorDef in partDef.Anchors)
            {
                var worldPos = GetAnchorWorldPosition(part, partDef, anchorDef);
                var screenPos = CanvasToScreen(worldPos);

                var anchorColor = anchorDef.Kind == AnchorKind.Major
                    ? new Color(255, 200, 0)
                    : new Color(100, 200, 255);

                var anchorSize = (isSelected ? 12 : 10) * _zoomLevel;

                // Background circle (black outline)
                DrawCircle(batcher, screenPos, anchorSize / 2 + 2, Color.Black * 0.7f);

                // Anchor circle
                DrawCircle(batcher, screenPos, anchorSize / 2, anchorColor);
            }
        }

        private void DrawAllConnectionIndicators(Batcher batcher)
        {
            // Draw connection indicators on top of everything so they're always visible
            foreach (var kvp in _item.Parts)
            {
                var partId = kvp.Key;
                var part = kvp.Value;
                var isSelected = partId.Value == _selectedPartId.Value;

                if (!_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                    continue;

                foreach (var anchorDef in partDef.Anchors)
                {
                    // Check if this anchor is used as a parent anchor in any connection
                    var isConnectedAsParent = _item.Connections.Any(c =>
                        c.ParentPartId.Value == partId.Value && 
                        c.AnchorSlotId == anchorDef.AnchorSlotId);

                    if (isConnectedAsParent)
                    {
                        var worldPos = GetAnchorWorldPosition(part, partDef, anchorDef);
                        var screenPos = CanvasToScreen(worldPos);
                        var anchorSize = (isSelected ? 12 : 10) * _zoomLevel;

                        // Green ring to indicate this anchor has children attached
                        DrawCircle(batcher, screenPos, anchorSize / 2 + 4, Color.Lime * 0.5f);
                    }
                }
            }
        }

        private void DrawSnapPreview(Batcher batcher)
        {
            if (_snapCandidate == null)
                return;

            if (!_item.Parts.TryGetValue(_snapCandidate.Slot.PartId, out var targetPart))
                return;

            if (!_definitionStore.TryGetPart(targetPart.DefinitionId, out var targetPartDef))
                return;

            var anchorDef = targetPartDef.Anchors.FirstOrDefault(a => a.AnchorSlotId == _snapCandidate.Slot.AnchorSlotId);
            if (anchorDef == null)
                return;

            var worldPos = GetAnchorWorldPosition(targetPart, targetPartDef, anchorDef);
            var screenPos = CanvasToScreen(worldPos);

            // Pulsing highlight circle
            var pulse = (float)Math.Sin(Time.TotalTime * 5.0) * 0.3f + 0.7f;
            var highlightColor = Color.Cyan * pulse;

            DrawCircle(batcher, screenPos, 10 * _zoomLevel, highlightColor);
        }

        private Vector2 GetAnchorWorldPosition(ItemPartComponent part, PartDef partDef, AnchorDef anchorDef)
        {
            if (anchorDef.Visual == null)
                return new Vector2((float)part.Transform.X, (float)part.Transform.Y);

            // Use pre-computed local coordinates from Visual
            var localX = (float)anchorDef.Visual.LocalX;
            var localY = (float)anchorDef.Visual.LocalY;

            // Apply rotation
            var radians = MathHelper.ToRadians((float)part.Transform.RotationDeg);
            var cos = (float)Math.Cos(radians);
            var sin = (float)Math.Sin(radians);

            var rotatedX = localX * cos - localY * sin;
            var rotatedY = localX * sin + localY * cos;

            return new Vector2(
                (float)part.Transform.X + rotatedX * (float)part.Transform.ScaleX,
                (float)part.Transform.Y + rotatedY * (float)part.Transform.ScaleY);
        }

        private void DrawRotatedRect(Batcher batcher, Vector2 center, float width, float height, float rotationDeg, Color color)
        {
            if (Math.Abs(rotationDeg) < 0.1f)
            {
                DrawRect(batcher, new Rectangle((int)(center.X - width / 2), (int)(center.Y - height / 2), (int)width, (int)height), color);
            }
            else
            {
                // Simple filled rectangle approximation for rotated parts
                DrawRect(batcher, new Rectangle((int)(center.X - width / 2), (int)(center.Y - height / 2), (int)width, (int)height), color * 0.8f);
                
                // Draw outline
                var rotation = MathHelper.ToRadians(rotationDeg);
                var halfW = width / 2;
                var halfH = height / 2;
                var cos = (float)Math.Cos(rotation);
                var sin = (float)Math.Sin(rotation);

                Vector2[] corners = new Vector2[4];
                corners[0] = RotatePoint(new Vector2(-halfW, -halfH), cos, sin, center);
                corners[1] = RotatePoint(new Vector2(halfW, -halfH), cos, sin, center);
                corners[2] = RotatePoint(new Vector2(halfW, halfH), cos, sin, center);
                corners[3] = RotatePoint(new Vector2(-halfW, halfH), cos, sin, center);

                for (int i = 0; i < 4; i++)
                {
                    DrawLine(batcher, corners[i], corners[(i + 1) % 4], color, 2);
                }
            }
        }

        private Vector2 RotatePoint(Vector2 point, float cos, float sin, Vector2 center)
        {
            var x = point.X * cos - point.Y * sin;
            var y = point.X * sin + point.Y * cos;
            return new Vector2(center.X + x, center.Y + y);
        }

        private void DrawRect(Batcher batcher, Rectangle rect, Color color)
        {
            batcher.Draw(_pixelTexture, rect, color);
        }

        private void DrawCircle(Batcher batcher, Vector2 center, float radius, Color color)
        {
            // Draw circle using the circle texture
            var scale = (radius * 2) / _circleTexture.Width;
            var origin = new Vector2(_circleTexture.Width / 2f, _circleTexture.Height / 2f);
            
            batcher.Draw(_circleTexture, center, null, color, 0f, origin, scale, SpriteEffects.None, 0);
        }

        private void DrawLine(Batcher batcher, Vector2 start, Vector2 end, Color color, float thickness = 1)
        {
            var distance = Vector2.Distance(start, end);
            var angle = (float)Math.Atan2(end.Y - start.Y, end.X - start.X);

            batcher.Draw(_pixelTexture, start, null, color, angle, Vector2.Zero,
                new Vector2(distance, thickness), SpriteEffects.None, 0);
        }

        private Vector2 CanvasToScreen(Vector2 canvasPos)
        {
            return new Vector2(
                CanvasCenter.X + canvasPos.X * _zoomLevel, 
                CanvasCenter.Y + canvasPos.Y * _zoomLevel);
        }
    }
}
