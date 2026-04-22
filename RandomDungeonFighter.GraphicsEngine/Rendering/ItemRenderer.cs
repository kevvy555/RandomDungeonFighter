using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering
{
    /// <summary>
    /// Renders an <see cref="ItemInstance"/> (all parts with material textures) into a
    /// <see cref="RenderTarget2D"/>. Reusable for inventory previews, dropped-part sprites,
    /// and equipped-weapon display.
    /// </summary>
    public sealed class ItemRenderer : IDisposable
    {
        // ── Shared material-texture map (mirrors CanvasElement._materialTextureMap) ──
        private static readonly System.Random _rng = new();
        private static readonly Dictionary<string, string[]> MaterialTextureMap = new(StringComparer.OrdinalIgnoreCase)
        {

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
            { "mat_wood_oak",           new[] { "OakWood" } },
            { "mat_wood_ash",           new[] { "AshWood" } },
            { "mat_wood_yew",           new[] { "Yew" } },
            { "mat_wood_ebony",         new[] { "Ebony" } },
            { "mat_leather",            new[] { "Leather" } },
            { "mat_ogre_bone",          new[] { "Bone" } },
            { "mat_dragonbone",         new[] { "Bone" } },
            { "mat_ground_bone",        new[] { "Bone" } },
        };

        // ── Finishing part texture map (keyed by PartDef definition id) ──────────────
        private static readonly Dictionary<string, string[]> FinishingTextureMap = new(StringComparer.OrdinalIgnoreCase)
        {
            // Short and long blades → sword blade variants
            { "finish_blade_short", new[] { "SwordBlade1", "SwordBlade2", "SwordBlade3", "SwordBlade4" } },
            { "finish_blade_long",  new[] { "SwordBlade5", "SwordBlade6", "SwordBlade7", "SwordBlade8" } },
            // Axe head variants
            { "finish_axe_head",    new[] { "AxeHead", "AxeHead2", "AxeHead3" } },
            // Spear / halberd points
            { "finish_spear_point", new[] { "Spearhead1", "Spearhead2", "Spearhead3", "Spearhead4" } },
        };

        private readonly IDefinitionStore _definitionStore;
        private readonly Dictionary<string, Texture2D> _spriteCache = new();
        private readonly Dictionary<Guid, string> _partTextureAssignment = new();
        private Texture2D _pixelTexture;

        public ItemRenderer(IDefinitionStore definitionStore)
        {
            _definitionStore = definitionStore;
        }

        /// <summary>
        /// Renders the given item into a <see cref="RenderTarget2D"/> of the specified size.
        /// All parts are drawn centred and auto-scaled to fit. Returns null if the item has no parts.
        /// The caller owns the returned RenderTarget2D and should dispose it when done.
        /// </summary>
        public RenderTarget2D RenderItem(ItemInstance item, int width, int height)
        {
            if (item == null || item.Parts.Count == 0)
                return null;

            EnsurePixelTexture();

            // ── 1. Compute bounding box of all parts in canvas space ──
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;

            foreach (var (partId, part) in item.Parts)
            {
                if (!_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                    continue;

                var cx = (float)part.Transform.X;
                var cy = (float)part.Transform.Y;
                var pw = (float)(partDef.DefaultWidth * part.Transform.ScaleX);
                var ph = (float)(partDef.DefaultHeight * part.Transform.ScaleY);

                // Account for rotation: use the bounding circle radius
                var radius = MathF.Sqrt(pw * pw + ph * ph) / 2f;

                minX = MathF.Min(minX, cx - radius);
                minY = MathF.Min(minY, cy - radius);
                maxX = MathF.Max(maxX, cx + radius);
                maxY = MathF.Max(maxY, cy + radius);
            }

            if (minX >= maxX || minY >= maxY)
                return null;

            var boundsW = maxX - minX;
            var boundsH = maxY - minY;
            var centreX = (minX + maxX) / 2f;
            var centreY = (minY + maxY) / 2f;

            // ── 2. Compute scale to fit within the render target with 10% padding ──
            var padded = 0.9f;
            var scale = MathF.Min(width * padded / boundsW, height * padded / boundsH);

            // ── 3. Render into a RenderTarget2D ──
            var gd = Core.GraphicsDevice;
            var rt = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color,
                DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

            var oldTargets = gd.GetRenderTargets();
            gd.SetRenderTarget(rt);
            gd.Clear(Color.Transparent);

            var batcher = Graphics.Instance.Batcher;
            batcher.Begin();

            var halfW = width / 2f;
            var halfH = height / 2f;

            foreach (var (partId, part) in item.Parts)
            {
                if (!_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                    continue;

                // Transform canvas coords → render-target coords
                var screenX = halfW + (float)(part.Transform.X - centreX) * scale;
                var screenY = halfH + (float)(part.Transform.Y - centreY) * scale;
                var pw = MathF.Max((float)(partDef.DefaultWidth * part.Transform.ScaleX) * scale, 4f);
                var ph = MathF.Max((float)(partDef.DefaultHeight * part.Transform.ScaleY) * scale, 4f);

                var screenPos = new Vector2(screenX, screenY);
                var rotDeg = (float)part.Transform.RotationDeg;

                var partColor = partDef.Category switch
                {
                    PartCategory.Structural => new Color(100, 120, 180),
                    PartCategory.Finishing => new Color(180, 100, 100),
                    PartCategory.Augment => new Color(100, 180, 120),
                    _ => Color.Gray
                };

                DrawPartWithTexture(batcher, screenPos, pw, ph, rotDeg, partColor, partDef, part);
            }

            batcher.End();

            // Restore previous render targets
            if (oldTargets != null && oldTargets.Length > 0)
                gd.SetRenderTargets(oldTargets);
            else
                gd.SetRenderTarget(null);

            return rt;
        }

        /// <summary>
        /// Renders a single part into a <see cref="RenderTarget2D"/>.
        /// Used for dropped-part sprites on the dungeon floor.
        /// </summary>
        public RenderTarget2D RenderPart(ItemPartComponent part, int width, int height)
        {
            if (part == null)
                return null;

            if (!_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                return null;

            EnsurePixelTexture();

            var gd = Core.GraphicsDevice;
            var rt = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color,
                DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

            var oldTargets = gd.GetRenderTargets();
            gd.SetRenderTarget(rt);
            gd.Clear(Color.Transparent);

            var batcher = Graphics.Instance.Batcher;
            batcher.Begin();

            var centre = new Vector2(width / 2f, height / 2f);
            var pw = (float)(partDef.DefaultWidth * part.Transform.ScaleX);
            var ph = (float)(partDef.DefaultHeight * part.Transform.ScaleY);
            var scale = MathF.Min(width * 0.85f / pw, height * 0.85f / ph);
            pw *= scale;
            ph *= scale;

            var partColor = partDef.Category switch
            {
                PartCategory.Structural => new Color(100, 120, 180),
                PartCategory.Finishing => new Color(180, 100, 100),
                PartCategory.Augment => new Color(100, 180, 120),
                _ => Color.Gray
            };

            DrawPartWithTexture(batcher, centre, pw, ph, (float)part.Transform.RotationDeg, partColor, partDef, part);

            batcher.End();

            if (oldTargets != null && oldTargets.Length > 0)
                gd.SetRenderTargets(oldTargets);
            else
                gd.SetRenderTarget(null);

            return rt;
        }

        // ════════════════════════════════════════════════════════════════
        //  DRAWING HELPERS (adapted from CanvasElement)
        // ════════════════════════════════════════════════════════════════

        private void DrawPartWithTexture(Batcher batcher, Vector2 center, float w, float h,
            float rotationDeg, Color fallbackColor, PartDef partDef, ItemPartComponent part)
        {
            Texture2D spriteTexture = null;

            // For Structural parts, resolve texture based on the assigned material
            if (partDef.Category == PartCategory.Structural && part != null && !string.IsNullOrEmpty(part.MaterialId.Value))
            {
                spriteTexture = ResolveStructuralMaterialTexture(part);
            }

            // For Finishing parts, resolve texture based on the part definition id
            if (spriteTexture == null && partDef.Category == PartCategory.Finishing && part != null)
            {
                spriteTexture = ResolveFinishingTexture(partDef, part);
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

        private Texture2D ResolveFinishingTexture(PartDef partDef, ItemPartComponent part)
        {
            var defId = partDef.Id.Value;
            if (string.IsNullOrEmpty(defId))
                return null;

            if (!_partTextureAssignment.TryGetValue(part.PartId.Value, out var textureName))
            {
                if (!FinishingTextureMap.TryGetValue(defId, out var textureNames))
                    return null;

                textureName = textureNames.Length == 1
                    ? textureNames[0]
                    : textureNames[_rng.Next(textureNames.Length)];

                _partTextureAssignment[part.PartId.Value] = textureName;
            }

            var assetPath = $"Images/Items/Parts/Finishing/{textureName}";
            return LoadSprite(assetPath);
        }

        private Texture2D ResolveStructuralMaterialTexture(ItemPartComponent part)
        {
            var materialId = part.MaterialId.Value;
            if (string.IsNullOrEmpty(materialId))
                return null;

            if (!_partTextureAssignment.TryGetValue(part.PartId.Value, out var textureName))
            {
                if (!MaterialTextureMap.TryGetValue(materialId, out var textureNames))
                    return null;

                textureName = textureNames.Length == 1
                    ? textureNames[0]
                    : textureNames[_rng.Next(textureNames.Length)];

                _partTextureAssignment[part.PartId.Value] = textureName;
            }

            var assetPath = $"Images/Items/Parts/Structural/{textureName}";
            return LoadSprite(assetPath);
        }

        private Texture2D LoadSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;

            if (_spriteCache.TryGetValue(assetPath, out var cached))
                return cached;

            try
            {
                var texture = Core.Scene?.Content?.LoadTexture(assetPath);
                if (texture != null)
                    _spriteCache[assetPath] = texture;
                return texture;
            }
            catch
            {
                return null;
            }
        }

        private void DrawRotatedRect(Batcher batcher, Vector2 center, float w, float h, float rotationDeg, Color col)
        {
            if (MathF.Abs(rotationDeg) < 0.1f)
            {
                batcher.Draw(_pixelTexture,
                    new Rectangle((int)(center.X - w / 2), (int)(center.Y - h / 2), (int)w, (int)h), col);
            }
            else
            {
                batcher.Draw(_pixelTexture,
                    new Rectangle((int)(center.X - w / 2), (int)(center.Y - h / 2), (int)w, (int)h), col * 0.8f);

                var rotation = MathHelper.ToRadians(rotationDeg);
                var halfW = w / 2;
                var halfH = h / 2;
                var cos = MathF.Cos(rotation);
                var sin = MathF.Sin(rotation);

                var c0 = RotatePoint(new Vector2(-halfW, -halfH), cos, sin, center);
                var c1 = RotatePoint(new Vector2(halfW, -halfH), cos, sin, center);
                var c2 = RotatePoint(new Vector2(halfW, halfH), cos, sin, center);
                var c3 = RotatePoint(new Vector2(-halfW, halfH), cos, sin, center);

                DrawLine(batcher, c0, c1, col, 2);
                DrawLine(batcher, c1, c2, col, 2);
                DrawLine(batcher, c2, c3, col, 2);
                DrawLine(batcher, c3, c0, col, 2);
            }
        }

        private static Vector2 RotatePoint(Vector2 point, float cos, float sin, Vector2 center)
        {
            var rx = point.X * cos - point.Y * sin;
            var ry = point.X * sin + point.Y * cos;
            return new Vector2(center.X + rx, center.Y + ry);
        }

        private void DrawLine(Batcher batcher, Vector2 start, Vector2 end, Color col, float thickness = 1)
        {
            var distance = Vector2.Distance(start, end);
            var angle = MathF.Atan2(end.Y - start.Y, end.X - start.X);
            batcher.Draw(_pixelTexture, start, null, col, angle, Vector2.Zero,
                new Vector2(distance, thickness), SpriteEffects.None, 0);
        }

        private void EnsurePixelTexture()
        {
            if (_pixelTexture != null) return;
            _pixelTexture = new Texture2D(Core.GraphicsDevice, 1, 1);
            _pixelTexture.SetData(new[] { Color.White });
        }

        public void Dispose()
        {
            _pixelTexture?.Dispose();
            _pixelTexture = null;
        }
    }
}
