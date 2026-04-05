using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop.CustomControls
{
    /// <summary>
    /// A Nez UI Element that renders the assembly canvas (grid, parts, anchors, snap previews).
    /// Lives inside the Stage's layout system so it shares the same render pass and Z-ordering
    /// as all other UI elements — no separate RenderableComponent or render layers required.
    /// </summary>
    public class CanvasElement : Element
    {
        private readonly ItemInstance _item;
        private readonly IDefinitionStore _definitionStore;
        private EntityId _selectedPartId;
        private Texture2D _pixelTexture;
        private Texture2D _circleTexture;
        private SnapCandidate _snapCandidate;

        // Sprite texture cache
        private readonly Dictionary<string, Texture2D> _spriteCache = new Dictionary<string, Texture2D>();

        // Material → structural texture name mapping
        // Maps material ID prefixes/names to texture filenames under Images/Items/Parts/Structural/
        private static readonly System.Random _textureRng = new System.Random();
        private static readonly Dictionary<string, string[]> _materialTextureMap = new(StringComparer.OrdinalIgnoreCase)
        {
            // Metals
            { "mat_iron",               new[] { "Iron" } },
            { "mat_iron_ingot",         new[] { "Iron" } },
            { "mat_refined_iron_ingot", new[] { "Iron" } },
            { "mat_pure_iron",          new[] { "Iron" } },
            { "mat_steel",              new[] { "Steel" } },
            { "mat_copper_ingot",       new[] { "Copper" } },
            { "mat_gold_ingot",         new[] { "Gold1", "Gold2", "Gold3", "Gold4" } },
            { "mat_mithril",            new[] { "Mithril" } },
            { "mat_bronze",             new[] { "Bronze" } },
            { "mat_silver",             new[] { "Silver" } },
            { "mat_platinum",           new[] { "Platinum" } },
            { "mat_orichalcum",         new[] { "Orichalcum" } },
            { "mat_blacksteel",         new[] { "Blacksteel" } },
            { "mat_tin",                new[] { "Tin" } },
            // Woods
            { "mat_wood_oak",           new[] { "OakWood" } },
            { "mat_wood_ash",           new[] { "AshWood" } },
            { "mat_wood_yew",           new[] { "Yew" } },
            { "mat_wood_ebony",         new[] { "Ebony" } },
            // Organic
            { "mat_leather",            new[] { "Leather" } },
            { "mat_ogre_bone",          new[] { "Bone" } },
            { "mat_dragonbone",         new[] { "Bone" } },
            { "mat_ground_bone",        new[] { "Bone" } },
        };

        // Per-part texture assignment cache (so Gold doesn't flicker each frame)
        private readonly Dictionary<Guid, string> _partTextureAssignment = new();

        // Visibility flags
        private bool _showAnchors = true;

        // Zoom level
        private float _zoomLevel = 1.0f;

        /// <summary>
        /// Canvas center in screen coordinates. Set by the scene after layout.
        /// </summary>
        public Vector2 CanvasCenter { get; set; }

        /// <summary>
        /// The screen-space rectangle occupied by this element. Computed during Draw.
        /// </summary>
        public Rectangle CanvasRect { get; private set; }

        public CanvasElement(ItemInstance item, IDefinitionStore definitionStore)
        {
            _item = item;
            _definitionStore = definitionStore;
            _selectedPartId = new EntityId(Guid.Empty);
            touchable = Touchable.Disabled; // mouse input handled by the scene
        }

        /// <summary>
        /// Call once after the element is added to the stage to create GPU textures.
        /// </summary>
        public void InitializeTextures()
        {
            if (_pixelTexture != null)
                return;

            _pixelTexture = new Texture2D(Core.GraphicsDevice, 1, 1);
            _pixelTexture.SetData(new[] { Color.White });
            _circleTexture = CreateCircleTexture(16);
        }

        #region Public setters (called by the scene)

        public void SetSelectedPart(EntityId partId) => _selectedPartId = partId;
        public void SetSnapPreview(SnapCandidate candidate) => _snapCandidate = candidate;
        public void SetShowAnchors(bool show) => _showAnchors = show;
        public void SetZoom(float zoom) => _zoomLevel = zoom;

        #endregion

        #region ILayout overrides

        public override float PreferredWidth => 400;
        public override float PreferredHeight => 400;

        #endregion

        #region Draw

        public override void Draw(Batcher batcher, float parentAlpha)
        {
            Validate();
            InitializeTextures();

            // Compute the screen-space rectangle for this element
            var rect = new Rectangle((int)x, (int)y, (int)width, (int)height);
            CanvasRect = rect;

            // Update CanvasCenter to the center of this element
            CanvasCenter = new Vector2(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);

            // Clip all drawing to this element's bounds
            batcher.FlushBatch();
            if (ClipBegin(batcher))
            {
                DrawCanvas(batcher, rect);
                DrawParts(batcher);

                if (_showAnchors)
                {
                    DrawAllConnectionIndicators(batcher);
                    DrawSnapPreview(batcher);
                }

                batcher.FlushBatch();
                ClipEnd(batcher);
            }
        }

        #endregion

        #region Canvas rendering

        private void DrawCanvas(Batcher batcher, Rectangle rect)
        {
            // Background
            DrawRect(batcher, rect, new Color(35, 40, 45));

            // Grid
            var gridSpacing = 50;
            var gridColor = new Color(50, 55, 60);

            for (int gx = (int)CanvasCenter.X % gridSpacing; gx < rect.Width; gx += gridSpacing)
            {
                DrawRect(batcher, new Rectangle(rect.X + gx, rect.Y, 1, rect.Height), gridColor);
            }

            for (int gy = (int)CanvasCenter.Y % gridSpacing; gy < rect.Height; gy += gridSpacing)
            {
                DrawRect(batcher, new Rectangle(rect.X, rect.Y + gy, rect.Width, 1), gridColor);
            }

            // Origin crosshair
            var size = 10;
            var crossColor = Color.Yellow * 0.5f;
            DrawRect(batcher, new Rectangle((int)CanvasCenter.X - size, (int)CanvasCenter.Y, size * 2, 1), crossColor);
            DrawRect(batcher, new Rectangle((int)CanvasCenter.X, (int)CanvasCenter.Y - size, 1, size * 2), crossColor);

            // Border
            var borderColor = Color.Gray;
            DrawRect(batcher, new Rectangle(rect.X, rect.Y, rect.Width, 2), borderColor);
            DrawRect(batcher, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), borderColor);
            DrawRect(batcher, new Rectangle(rect.X, rect.Y, 2, rect.Height), borderColor);
            DrawRect(batcher, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), borderColor);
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
            var w = Math.Max((float)(partDef.DefaultWidth * part.Transform.ScaleX * _zoomLevel), 12f);
            var h = Math.Max((float)(partDef.DefaultHeight * part.Transform.ScaleY * _zoomLevel), 12f);

            var partColor = partDef.Category switch
            {
                PartCategory.Structural => new Color(100, 120, 180),
                PartCategory.Finishing => new Color(180, 100, 100),
                PartCategory.Augment => new Color(100, 180, 120),
                _ => Color.Gray
            };

            if (isSelected)
            {
                DrawRotatedRect(batcher, screenPos, w + 8, h + 8, (float)part.Transform.RotationDeg, Color.Yellow * 0.6f);
            }

            DrawPartWithTexture(batcher, screenPos, w, h, (float)part.Transform.RotationDeg, partColor, partDef, part);

            if (_showAnchors)
            {
                DrawAnchors(batcher, partId, part, partDef, isSelected);
            }
        }

        private void DrawPartWithTexture(Batcher batcher, Vector2 center, float w, float h, float rotationDeg, Color fallbackColor, PartDef partDef, ItemPartComponent part)
        {
            Texture2D spriteTexture = null;

            // For Structural parts, resolve texture based on the assigned material
            if (partDef.Category == PartCategory.Structural && part != null && !string.IsNullOrEmpty(part.MaterialId.Value))
            {
                spriteTexture = ResolveStructuralMaterialTexture(part);
            }

            // Fall back to the part definition's default sprite
            if (spriteTexture == null && partDef.DefaultSprite != null && !string.IsNullOrEmpty(partDef.DefaultSprite.AssetPath))
            {
                spriteTexture = LoadSprite(partDef.DefaultSprite.AssetPath);
            }

            if (spriteTexture != null)
            {
                var rotation = MathHelper.ToRadians(rotationDeg);
                var origin = new Vector2(spriteTexture.Width / 2f, spriteTexture.Height / 2f);
                var scale = new Vector2(w / spriteTexture.Width, h / spriteTexture.Height);
                batcher.Draw(spriteTexture, center, null, Color.White, rotation, origin, scale, SpriteEffects.None, 0);
            }
            else
            {
                DrawRotatedRect(batcher, center, w, h, rotationDeg, fallbackColor);

                var patternColor = Color.White * 0.3f;
                switch (partDef.Category)
                {
                    case PartCategory.Structural:
                        DrawRotatedRect(batcher, center, w * 0.7f, 3, rotationDeg, patternColor);
                        DrawRotatedRect(batcher, center, 3, h * 0.7f, rotationDeg, patternColor);
                        break;
                    case PartCategory.Finishing:
                        DrawRotatedRect(batcher, center, w - 6, h - 6, rotationDeg, patternColor);
                        break;
                    case PartCategory.Augment:
                        DrawRotatedRect(batcher, center, w * 0.5f, h * 0.5f, rotationDeg + 45, patternColor);
                        break;
                }
            }
        }

        /// <summary>
        /// Resolves the correct structural texture for a part based on its MaterialId.
        /// Uses a stable per-part random choice for materials with multiple texture variants (e.g. Gold).
        /// </summary>
        private Texture2D ResolveStructuralMaterialTexture(ItemPartComponent part)
        {
            var materialId = part.MaterialId.Value;
            if (string.IsNullOrEmpty(materialId))
                return null;

            // Check if we already assigned a texture name for this part instance
            if (!_partTextureAssignment.TryGetValue(part.PartId.Value, out var textureName))
            {
                if (!_materialTextureMap.TryGetValue(materialId, out var textureNames))
                    return null;

                textureName = textureNames.Length == 1
                    ? textureNames[0]
                    : textureNames[_textureRng.Next(textureNames.Length)];

                _partTextureAssignment[part.PartId.Value] = textureName;
            }

            var assetPath = $"Images/Items/Parts/Structural/{textureName}";
            return LoadSprite(assetPath);
        }

        private Texture2D LoadSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return null;

            if (_spriteCache.TryGetValue(assetPath, out var cached))
                return cached;

            try
            {
                var texture = Core.Scene?.Content?.LoadTexture(assetPath);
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

                DrawCircle(batcher, screenPos, anchorSize / 2 + 2, Color.Black * 0.7f);
                DrawCircle(batcher, screenPos, anchorSize / 2, anchorColor);
            }
        }

        private void DrawAllConnectionIndicators(Batcher batcher)
        {
            foreach (var kvp in _item.Parts)
            {
                var partId = kvp.Key;
                var part = kvp.Value;
                var isSelected = partId.Value == _selectedPartId.Value;

                if (!_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                    continue;

                foreach (var anchorDef in partDef.Anchors)
                {
                    var isConnectedAsParent = _item.Connections.Any(c =>
                        c.ParentPartId.Value == partId.Value &&
                        c.AnchorSlotId == anchorDef.AnchorSlotId);

                    if (isConnectedAsParent)
                    {
                        var worldPos = GetAnchorWorldPosition(part, partDef, anchorDef);
                        var screenPos = CanvasToScreen(worldPos);
                        var anchorSize = (isSelected ? 12 : 10) * _zoomLevel;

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

            var pulse = (float)Math.Sin(Time.TotalTime * 5.0) * 0.3f + 0.7f;
            var highlightColor = Color.Cyan * pulse;

            DrawCircle(batcher, screenPos, 10 * _zoomLevel, highlightColor);
        }

        #endregion

        #region Coordinate helpers

        private Vector2 GetAnchorWorldPosition(ItemPartComponent part, PartDef partDef, AnchorDef anchorDef)
        {
            if (anchorDef.Visual == null)
                return new Vector2((float)part.Transform.X, (float)part.Transform.Y);

            var localX = (float)anchorDef.Visual.LocalX;
            var localY = (float)anchorDef.Visual.LocalY;

            var radians = MathHelper.ToRadians((float)part.Transform.RotationDeg);
            var cos = (float)Math.Cos(radians);
            var sin = (float)Math.Sin(radians);

            var rotatedX = localX * cos - localY * sin;
            var rotatedY = localX * sin + localY * cos;

            return new Vector2(
                (float)part.Transform.X + rotatedX * (float)part.Transform.ScaleX,
                (float)part.Transform.Y + rotatedY * (float)part.Transform.ScaleY);
        }

        public Vector2 CanvasToScreen(Vector2 canvasPos)
        {
            return new Vector2(
                CanvasCenter.X + canvasPos.X * _zoomLevel,
                CanvasCenter.Y + canvasPos.Y * _zoomLevel);
        }

        public Vector2 ScreenToCanvas(Vector2 screenPos)
        {
            return new Vector2(
                (screenPos.X - CanvasCenter.X) / _zoomLevel,
                (screenPos.Y - CanvasCenter.Y) / _zoomLevel);
        }

        #endregion

        #region Primitive drawing helpers

        private Texture2D CreateCircleTexture(int diameter)
        {
            var texture = new Texture2D(Core.GraphicsDevice, diameter, diameter);
            var colorData = new Color[diameter * diameter];

            var radius = diameter / 2f;
            var center = new Vector2(radius, radius);

            for (int cx = 0; cx < diameter; cx++)
            {
                for (int cy = 0; cy < diameter; cy++)
                {
                    var pos = new Vector2(cx, cy);
                    var distance = Vector2.Distance(pos, center);

                    if (distance <= radius - 1)
                        colorData[cy * diameter + cx] = Color.White;
                    else if (distance <= radius)
                    {
                        var alpha = 1.0f - (distance - (radius - 1));
                        colorData[cy * diameter + cx] = Color.White * alpha;
                    }
                    else
                        colorData[cy * diameter + cx] = Color.Transparent;
                }
            }

            texture.SetData(colorData);
            return texture;
        }

        private void DrawRotatedRect(Batcher batcher, Vector2 center, float w, float h, float rotationDeg, Color col)
        {
            if (Math.Abs(rotationDeg) < 0.1f)
            {
                DrawRect(batcher, new Rectangle((int)(center.X - w / 2), (int)(center.Y - h / 2), (int)w, (int)h), col);
            }
            else
            {
                DrawRect(batcher, new Rectangle((int)(center.X - w / 2), (int)(center.Y - h / 2), (int)w, (int)h), col * 0.8f);

                var rotation = MathHelper.ToRadians(rotationDeg);
                var halfW = w / 2;
                var halfH = h / 2;
                var cos = (float)Math.Cos(rotation);
                var sin = (float)Math.Sin(rotation);

                var corners = new Vector2[4];
                corners[0] = RotatePoint(new Vector2(-halfW, -halfH), cos, sin, center);
                corners[1] = RotatePoint(new Vector2(halfW, -halfH), cos, sin, center);
                corners[2] = RotatePoint(new Vector2(halfW, halfH), cos, sin, center);
                corners[3] = RotatePoint(new Vector2(-halfW, halfH), cos, sin, center);

                for (int i = 0; i < 4; i++)
                    DrawLine(batcher, corners[i], corners[(i + 1) % 4], col, 2);
            }
        }

        private Vector2 RotatePoint(Vector2 point, float cos, float sin, Vector2 center)
        {
            var rx = point.X * cos - point.Y * sin;
            var ry = point.X * sin + point.Y * cos;
            return new Vector2(center.X + rx, center.Y + ry);
        }

        private void DrawRect(Batcher batcher, Rectangle rect, Color col)
        {
            batcher.Draw(_pixelTexture, rect, col);
        }

        private void DrawCircle(Batcher batcher, Vector2 center, float radius, Color col)
        {
            var scale = (radius * 2) / _circleTexture.Width;
            var origin = new Vector2(_circleTexture.Width / 2f, _circleTexture.Height / 2f);
            batcher.Draw(_circleTexture, center, null, col, 0f, origin, scale, SpriteEffects.None, 0);
        }

        private void DrawLine(Batcher batcher, Vector2 start, Vector2 end, Color col, float thickness = 1)
        {
            var distance = Vector2.Distance(start, end);
            var angle = (float)Math.Atan2(end.Y - start.Y, end.X - start.X);
            batcher.Draw(_pixelTexture, start, null, col, angle, Vector2.Zero,
                new Vector2(distance, thickness), SpriteEffects.None, 0);
        }

        #endregion
    }
}
