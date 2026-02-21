using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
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
        private SnapCandidate _snapCandidate;
        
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
        }

        public void SetSelectedPart(EntityId partId)
        {
            _selectedPartId = partId;
        }

        public void SetSnapPreview(SnapCandidate candidate)
        {
            _snapCandidate = candidate;
        }

        public override void Render(Batcher batcher, Camera camera)
        {
            batcher.Begin(BlendState.AlphaBlend, Core.DefaultSamplerState, DepthStencilState.None, null);

            DrawCanvas(batcher);
            DrawParts(batcher);
            DrawAllConnectionIndicators(batcher);
            DrawSnapPreview(batcher);

            batcher.End();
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

        private void DrawPart(Batcher batcher, EntityId partId, PartInstance part, PartDef partDef, bool isSelected)
        {
            var screenPos = CanvasToScreen(new Vector2((float)part.Transform.X, (float)part.Transform.Y));
            var width = Math.Max((float)(partDef.DefaultWidth * part.Transform.ScaleX), 12f);
            var height = Math.Max((float)(partDef.DefaultHeight * part.Transform.ScaleY), 12f);

            var partColor = partDef.Category switch
            {
                PartCategory.Structural => new Color(100, 100, 150),
                PartCategory.Finishing => new Color(150, 100, 100),
                PartCategory.Augment => new Color(100, 150, 100),
                _ => Color.Gray
            };

            if (isSelected)
            {
                partColor = Color.Orange;
                DrawRotatedRect(batcher, screenPos, width + 8, height + 8, (float)part.Transform.RotationDeg, Color.Yellow * 0.6f);
            }

            DrawRotatedRect(batcher, screenPos, width, height, (float)part.Transform.RotationDeg, partColor);
            DrawAnchors(batcher, partId, part, partDef, isSelected);
        }

        private void DrawAnchors(Batcher batcher, EntityId partId, PartInstance part, PartDef partDef, bool isSelected)
        {
            foreach (var anchorDef in partDef.Anchors)
            {
                var worldPos = GetAnchorWorldPosition(part, partDef, anchorDef);
                var screenPos = CanvasToScreen(worldPos);

                var anchorColor = anchorDef.Kind == AnchorKind.Major
                    ? new Color(255, 200, 0)
                    : new Color(100, 200, 255);

                var anchorSize = isSelected ? 10 : 8;

                // Background
                DrawRect(batcher,
                    new Rectangle((int)(screenPos.X - anchorSize / 2 - 1), (int)(screenPos.Y - anchorSize / 2 - 1), anchorSize + 2, anchorSize + 2),
                    Color.Black * 0.7f);

                // Anchor
                DrawRect(batcher,
                    new Rectangle((int)(screenPos.X - anchorSize / 2), (int)(screenPos.Y - anchorSize / 2), anchorSize, anchorSize),
                    anchorColor);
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
                        var anchorSize = isSelected ? 10 : 8;

                        // Green outline to indicate this anchor has children attached
                        DrawRect(batcher,
                            new Rectangle((int)(screenPos.X - anchorSize / 2 - 3), (int)(screenPos.Y - anchorSize / 2 - 3), anchorSize + 6, anchorSize + 6),
                            Color.Lime * 0.5f);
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

            // Pulsing highlight
            var pulse = (float)Math.Sin(Time.TotalTime * 5.0) * 0.3f + 0.7f;
            var highlightColor = Color.Cyan * pulse;

            var size = 16;
            DrawRect(batcher,
                new Rectangle((int)(screenPos.X - size / 2), (int)(screenPos.Y - size / 2), size, size),
                highlightColor);
        }

        private Vector2 GetAnchorWorldPosition(PartInstance part, PartDef partDef, AnchorDef anchorDef)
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

        private void DrawLine(Batcher batcher, Vector2 start, Vector2 end, Color color, float thickness = 1)
        {
            var distance = Vector2.Distance(start, end);
            var angle = (float)Math.Atan2(end.Y - start.Y, end.X - start.X);

            batcher.Draw(_pixelTexture, start, null, color, angle, Vector2.Zero,
                new Vector2(distance, thickness), SpriteEffects.None, 0);
        }

        private Vector2 CanvasToScreen(Vector2 canvasPos)
        {
            return new Vector2(CanvasCenter.X + canvasPos.X, CanvasCenter.Y + canvasPos.Y);
        }
    }
}
