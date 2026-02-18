using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Crafting;
using RandomDungeonFighter.Core.Items.Crafting.Facade;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Derived;
using RandomDungeonFighter.Core.Items.Facade;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;
using RandomDungeonFighter.Desktop.UI;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Phase 2: Assembly Canvas Screen
    /// Interactive workspace for placing and connecting parts to build an item.
    /// </summary>
    public sealed class AssemblyCanvasScreen : IScreen
    {
        private readonly SpriteFont _font;
        private readonly StubPartDefinitionService _partService;
        private readonly StubMaterialDefinitionService _materialService;
        private readonly TemplateStorageService _templateStorage;
        private readonly IDefinitionStore _definitionStore;
        private readonly SnapBuilderFacade _snapFacade;
        private readonly ItemSystemFacade _itemFacade;
        private readonly IValidationService _validationService;
        private readonly Action<ItemInstance> _onItemComplete;
        private readonly Action _onBack;

        // Current item being built
        private ItemInstance? _currentItem;
        private List<PlacedPart> _placedParts = new();
        private PlacedPart? _selectedPart;
        private PlacedPart? _draggedPart;

        // UI State
        private MouseState _prevMouse;
        private KeyboardState _prevKeyboard;
        private Vector2 _dragOffset;
        private Rectangle _canvasRect;
        private Rectangle _toolbarRect;
        private Rectangle _propertiesRect;
        private Rectangle _addStructuralButtonRect;
        private Rectangle _addFinishingButtonRect;
        private Rectangle _addAugmentButtonRect;
        private Rectangle _saveButtonRect;
        private Rectangle _saveTemplateButtonRect;
        private Rectangle _backButtonRect;
        
        // Category cycling indices
        private int _structuralIndex = 0;
        private int _finishingIndex = 0;
        private int _augmentIndex = 0;

        // Snap detection
        private const float SnapDistance = 20f; // Distance in canvas units for snap
        private PlacedPart? _snapTargetPart;
        private AnchorPoint? _snapTargetAnchor;

        // Quality controls
        private float _manufacturingQuality = 0.5f; // 0.0 to 1.0 (50% default)
        private float _assemblyQuality = 0.5f; // 0.0 to 1.0 (50% default)

        // Canvas rendering
        private Vector2 _canvasCenter;
        private float _canvasZoom = 1.0f;

        // Builder context for Core services
        private readonly BuilderContext _builderContext;
        
        // Validation and derived stats
        private List<ValidationViolation> _validationErrors = new();
        private ItemDerivedStats? _currentDerivedStats;
        private MaterialDef? _selectedMaterialForNewParts;

        public AssemblyCanvasScreen(
            SpriteFont font,
            StubPartDefinitionService partService,
            StubMaterialDefinitionService materialService,
            TemplateStorageService templateStorage,
            IDefinitionStore definitionStore,
            SnapBuilderFacade snapFacade,
            ItemSystemFacade itemFacade,
            IValidationService validationService,
            PartDefStub? initialPart,
            ItemTemplate? selectedTemplate,
            Action<ItemInstance> onItemComplete,
            Action onBack)
        {
            _font = font;
            _partService = partService;
            _materialService = materialService;
            _templateStorage = templateStorage;
            _definitionStore = definitionStore;
            _snapFacade = snapFacade;
            _itemFacade = itemFacade;
            _validationService = validationService;
            _onItemComplete = onItemComplete;
            _onBack = onBack;

            // Create builder context for Core services
            _builderContext = new BuilderContext(
                Mode: "PvE",
                RequiredDefinitionVersion: definitionStore.DefinitionVersion,
                Limits: definitionStore.Limits
            );

            InitializeItem(initialPart, selectedTemplate);
        }

        private void InitializeItem(PartDefStub? initialPart, ItemTemplate? template)
        {
            // Load from template if provided
            if (template != null)
            {
                LoadFromTemplate(template);
                return;
            }

            // Create empty item using Core service
            if (initialPart != null)
            {
                // Create first part as PartInstance
                var rootPart = CreatePartInstanceFromUI(initialPart, Vector2.Zero);
                
                // Use Core service to create item
                var result = _itemFacade.CreateEmptyItem(
                    rootPart, 
                    new SchemaVersion(1), 
                    _definitionStore.DefinitionVersion
                );
                
                _currentItem = result.Item;
                
                // Sync UI from Core item
                SyncUIFromItemInstance();
                
                // Compute initial stats
                UpdateDerivedStats();
            }
            else
            {
                // No initial part - create completely empty item
                var itemId = EntityId.New();
                var rootPartId = EntityId.New();
                _currentItem = new ItemInstance(
                    new SchemaVersion(1),
                    _definitionStore.DefinitionVersion,
                    itemId,
                    rootPartId
                );
            }
        }

        private void LoadFromTemplate(ItemTemplate template)
        {
            // Set quality values from template
            _manufacturingQuality = template.ManufacturingQuality;
            _assemblyQuality = template.AssemblyQuality;

            // Create first part and initialize item
            if (template.Parts.Count == 0)
                return;

            var firstTemplatePart = template.Parts[0];
            var firstPartDef = _partService.GetPartById(firstTemplatePart.PartDefinitionId);
            if (firstPartDef == null)
                return;

            // Create root part
            var rootPart = new PartInstance(
                partId: EntityId.New(),
                definitionId: new DefinitionId(firstTemplatePart.PartDefinitionId),
                materialId: !string.IsNullOrEmpty(firstTemplatePart.MaterialId) 
                    ? new DefinitionId(firstTemplatePart.MaterialId)
                    : new DefinitionId("mat_iron"),
                mq: (int)(_manufacturingQuality * 100),
                aq: (int)(_assemblyQuality * 100),
                transform: new Transform2D(
                    firstTemplatePart.PositionX,
                    firstTemplatePart.PositionY,
                    firstTemplatePart.Rotation,
                    firstTemplatePart.Scale,
                    firstTemplatePart.Scale
                ),
                durability: new DurabilityState(1.0),
                instability: new InstabilityState(0)
            );

            // Create item with root part
            var createResult = _itemFacade.CreateEmptyItem(
                rootPart,
                new SchemaVersion(1),
                _definitionStore.DefinitionVersion
            );
            _currentItem = createResult.Item;

            // Track part mapping for connections
            var partIndexToEntityId = new Dictionary<int, EntityId>();
            partIndexToEntityId[0] = rootPart.PartId;

            var ctx = CreateValidationContext();

            // Add remaining parts using AttachPart
            for (int i = 1; i < template.Parts.Count; i++)
            {
                var templatePart = template.Parts[i];
                var partDef = _partService.GetPartById(templatePart.PartDefinitionId);
                if (partDef == null)
                    continue;

                // Create PartInstance
                var partInstance = new PartInstance(
                    partId: EntityId.New(),
                    definitionId: new DefinitionId(templatePart.PartDefinitionId),
                    materialId: !string.IsNullOrEmpty(templatePart.MaterialId)
                        ? new DefinitionId(templatePart.MaterialId)
                        : new DefinitionId("mat_iron"),
                    mq: (int)(_manufacturingQuality * 100),
                    aq: (int)(_assemblyQuality * 100),
                    transform: new Transform2D(
                        templatePart.PositionX,
                        templatePart.PositionY,
                        templatePart.Rotation,
                        templatePart.Scale,
                        templatePart.Scale
                    ),
                    durability: new DurabilityState(1.0),
                    instability: new InstabilityState(0)
                );

                // Add part to item (not connected yet)
                _currentItem.Parts[partInstance.PartId] = partInstance;
                partIndexToEntityId[i] = partInstance.PartId;
            }

            // Restore connections using Core's AttachPart
            foreach (var templatePart in template.Parts)
            {
                var partIndex = template.Parts.IndexOf(templatePart);
                if (!partIndexToEntityId.TryGetValue(partIndex, out var childPartId))
                    continue;

                foreach (var connection in templatePart.Connections)
                {
                    if (!partIndexToEntityId.TryGetValue(connection.ConnectedPartIndex, out var parentPartId))
                        continue;

                    // Use AttachPart to create proper connection
                    var attachRequest = new AttachPartRequest(
                        _currentItem.ItemId,
                        parentPartId,
                        childPartId,
                        AnchorKind.Major, // Template doesn't store kind, default to Major
                        null
                    );

                    // This will properly validate and create the connection
                    var result = _itemFacade.AttachPart(_currentItem, attachRequest, _definitionStore, _validationService, ctx);
                    if (result.Validation.IsValid)
                    {
                        _currentItem = result.Item;
                    }
                }
            }

            // Sync UI from loaded item
            SyncUIFromItemInstance();
            UpdateDerivedStats();
        }

        public void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();
            var mousePos = new Vector2(mouse.X, mouse.Y);

            // Handle UI buttons
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
            {
                if (_backButtonRect.Contains(mousePos))
                {
                    _onBack();
                    return;
                }
                else if (_saveButtonRect.Contains(mousePos) && _currentItem != null)
                {
                    // Use Core's FinalizeItem before saving
                    var ctx = CreateValidationContext();
                    var result = _itemFacade.FinalizeItem(_currentItem, _definitionStore, _validationService, ctx);

                    if (result.Validation.IsValid)
                    {
                        _onItemComplete(result.Item);
                        return;
                    }
                    else
                    {
                        // Update validation errors for display
                        UpdateValidationErrors(result.Validation);
                        // Don't save - show errors to user
                    }
                }
                else if (_addStructuralButtonRect.Contains(mousePos))
                {
                    AddPartByCategory(PartCategory.Structural, ref _structuralIndex);
                }
                else if (_addFinishingButtonRect.Contains(mousePos))
                {
                    AddPartByCategory(PartCategory.Finishing, ref _finishingIndex);
                }
                else if (_addAugmentButtonRect.Contains(mousePos))
                {
                    AddPartByCategory(PartCategory.Augment, ref _augmentIndex);
                }
                else if (_saveTemplateButtonRect.Contains(mousePos) && _placedParts.Count > 0)
                {
                    SaveAsTemplate();
                }
                else if (_canvasRect.Contains(mousePos))
                {
                    HandleCanvasClick(mousePos);
                }
            }

            // Handle dragging
            if (mouse.LeftButton == ButtonState.Pressed && _draggedPart != null)
            {
                var canvasPos = ScreenToCanvas(mousePos);
                var newPosition = canvasPos - _dragOffset;
                var delta = newPosition - _draggedPart.Position;
                
                // Move the dragged part
                _draggedPart.Position = newPosition;
                
                // Move all connected parts
                UpdateConnectedPartPositions(_draggedPart, delta, new HashSet<EntityId> { _draggedPart.Id });
                
                // Check for snap targets
                FindSnapTarget(_draggedPart);
            }
            else if (mouse.LeftButton == ButtonState.Released && _draggedPart != null)
            {
                // Apply snap if found
                if (_snapTargetPart != null && _snapTargetAnchor != null)
                {
                    SnapToAnchor(_draggedPart, _snapTargetPart, _snapTargetAnchor);
                }
                
                _draggedPart = null;
                _snapTargetPart = null;
                _snapTargetAnchor = null;
            }

            // Handle keyboard shortcuts
            var keyboard = Keyboard.GetState();
            
            // Quality adjustments (always available)
            float qualityStep = 0.05f;
            
            // Q/A = Adjust Manufacturing Quality
            if (keyboard.IsKeyDown(Keys.Q) && !_prevKeyboard.IsKeyDown(Keys.Q))
            {
                _manufacturingQuality = Math.Clamp(_manufacturingQuality + qualityStep, 0f, 1f);
            }
            if (keyboard.IsKeyDown(Keys.A) && !_prevKeyboard.IsKeyDown(Keys.A))
            {
                _manufacturingQuality = Math.Clamp(_manufacturingQuality - qualityStep, 0f, 1f);
            }
            
            // W/S = Adjust Assembly Quality
            if (keyboard.IsKeyDown(Keys.W) && !_prevKeyboard.IsKeyDown(Keys.W))
            {
                _assemblyQuality = Math.Clamp(_assemblyQuality + qualityStep, 0f, 1f);
            }
            if (keyboard.IsKeyDown(Keys.S) && !_prevKeyboard.IsKeyDown(Keys.S))
            {
                _assemblyQuality = Math.Clamp(_assemblyQuality - qualityStep, 0f, 1f);
            }
            
            // Part-specific shortcuts
            if (_selectedPart != null)
            {
                // R = Rotate
                if (keyboard.IsKeyDown(Keys.R))
                {
                    _selectedPart.Rotation += 1.0f * (float)gameTime.ElapsedGameTime.TotalSeconds * 100f;
                }
                // M = Cycle material
                if (keyboard.IsKeyDown(Keys.M) && !_prevKeyboard.IsKeyDown(Keys.M))
                {
                    CycleMaterial(_selectedPart);
                }
                // Delete = Remove part
                if (keyboard.IsKeyDown(Keys.Delete) && _selectedPart != null)
                {
                    // Use Core's Detach service
                    var ctx = CreateValidationContext();
                    var result = _itemFacade.Detach(
                        _currentItem,
                        _selectedPart.Id,
                        _definitionStore,
                        _validationService,
                        ctx
                    );

                    _currentItem = result.Item;
                    _selectedPart = null;
                    
                    // Sync UI from Core result
                    SyncUIFromItemInstance();
                    UpdateDerivedStats();
                }
            }

            _prevMouse = mouse;
            _prevKeyboard = keyboard;
        }

        public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            var viewport = spriteBatch.GraphicsDevice.Viewport;
            var graphics = spriteBatch.GraphicsDevice;

            // Background
            graphics.Clear(new Color(25, 30, 35));

            spriteBatch.Begin();

            DrawToolbar(spriteBatch, viewport);
            DrawCanvas(spriteBatch, viewport);
            DrawPropertiesPanel(spriteBatch, viewport);
            DrawStatusBar(spriteBatch, viewport);

            spriteBatch.End();
        }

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

            _addAugmentButtonRect = new Rectangle(viewport.Width - 480, buttonY, 120, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _addAugmentButtonRect, "+ Augment", _font, new Color(100, 150, 100));

            _saveTemplateButtonRect = new Rectangle(viewport.Width - 350, buttonY, 120, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _saveTemplateButtonRect, "Save Template", _font, new Color(120, 80, 140));

            _saveButtonRect = new Rectangle(viewport.Width - 220, buttonY, 80, buttonHeight);
            CraftingUIHelpers.DrawButton(spriteBatch, _saveButtonRect, "Save", _font, Color.DarkBlue);

            _backButtonRect = new Rectangle(viewport.Width - 130, buttonY, 80, buttonHeight);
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

            // Draw the rotated part rectangle
            CraftingUIHelpers.DrawRotatedRectangle(
                spriteBatch,
                screenPos,
                width,
                height,
                part.Rotation,
                partColor);

            // Draw border for selected part
            if (isSelected)
            {
                var borderColor = Color.Yellow;
                CraftingUIHelpers.DrawRotatedRectangle(
                    spriteBatch,
                    screenPos,
                    width + 4,
                    height + 4,
                    part.Rotation,
                    borderColor * 0.5f);
            }

            // Part label (always upright, not rotated)
            var labelText = $"{part.Definition.Name} ({part.Rotation:F0}°)";
            var labelSize = _font.MeasureString(labelText);
            var labelPos = new Vector2(screenPos.X - labelSize.X / 2, screenPos.Y - height / 2 - 20);
            spriteBatch.DrawString(_font, labelText, labelPos, Color.White);

            // Draw anchor points
            DrawAnchors(spriteBatch, part, isSelected);
        }

        private Vector2[] GetRotatedRectangleCorners(Vector2 center, float width, float height, float degrees)
        {
            var radians = MathHelper.ToRadians(degrees);
            var cos = (float)Math.Cos(radians);
            var sin = (float)Math.Sin(radians);
            
            var halfW = width / 2;
            var halfH = height / 2;

            return new[]
            {
                RotatePoint(new Vector2(-halfW, -halfH), cos, sin, center),
                RotatePoint(new Vector2(halfW, -halfH), cos, sin, center),
                RotatePoint(new Vector2(halfW, halfH), cos, sin, center),
                RotatePoint(new Vector2(-halfW, halfH), cos, sin, center)
            };
        }

        private Vector2 RotatePoint(Vector2 point, float cos, float sin, Vector2 center)
        {
            return new Vector2(
                point.X * cos - point.Y * sin + center.X,
                point.X * sin + point.Y * cos + center.Y
            );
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

            var yOffset = panelY + 10;

            // Header
            spriteBatch.DrawString(_font, "Properties", new Vector2(panelX + 10, yOffset), Color.White);
            yOffset += 30;

            // Quality Controls Section (always visible)
            DrawQualityControls(spriteBatch, new Vector2(panelX + 10, yOffset), panelWidth - 20);
            yOffset += 160; // Increased space for quality controls (was 120)

            // Selected part properties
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

        private void DrawQualityControls(SpriteBatch spriteBatch, Vector2 startPos, int panelWidth)
        {
            var yOffset = startPos.Y;
            var lineHeight = 25;
            var sliderWidth = panelWidth - 80;

            // Manufacturing Quality
            spriteBatch.DrawString(_font, "Manufacturing Quality:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight;

            var mqPercent = (int)(_manufacturingQuality * 100);
            var mqColor = GetQualityColor(_manufacturingQuality);
            DrawQualitySlider(spriteBatch, new Vector2(startPos.X, yOffset), sliderWidth, _manufacturingQuality, mqColor);
            spriteBatch.DrawString(_font, $"{mqPercent}%", new Vector2(startPos.X + sliderWidth + 10, yOffset - 2), mqColor);
            yOffset += lineHeight + 5;

            // Assembly Quality
            spriteBatch.DrawString(_font, "Assembly Quality:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight;

            var aqPercent = (int)(_assemblyQuality * 100);
            var aqColor = GetQualityColor(_assemblyQuality);
            DrawQualitySlider(spriteBatch, new Vector2(startPos.X, yOffset), sliderWidth, _assemblyQuality, aqColor);
            spriteBatch.DrawString(_font, $"{aqPercent}%", new Vector2(startPos.X + sliderWidth + 10, yOffset - 2), aqColor);
            yOffset += lineHeight + 10;

            // Quality info
            spriteBatch.DrawString(_font, "Use Q/A to adjust MQ", new Vector2(startPos.X, yOffset), Color.Gray);
            yOffset += lineHeight - 5;
            spriteBatch.DrawString(_font, "Use W/S to adjust AQ", new Vector2(startPos.X, yOffset), Color.Gray);
        }

        private void DrawQualitySlider(SpriteBatch spriteBatch, Vector2 position, int width, float value, Color color)
        {
            var height = 12;
            
            // Background track
            var trackRect = new Rectangle((int)position.X, (int)position.Y, width, height);
            CraftingUIHelpers.DrawButton(spriteBatch, trackRect, string.Empty, _font, new Color(60, 65, 70));

            // Filled portion
            var fillWidth = (int)(width * value);
            if (fillWidth > 0)
            {
                var fillRect = new Rectangle((int)position.X, (int)position.Y, fillWidth, height);
                CraftingUIHelpers.DrawButton(spriteBatch, fillRect, string.Empty, _font, color);
            }

            // Border
            var borderColor = new Color(100, 105, 110);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X - 1, (int)position.Y - 1, width + 2, 1), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X - 1, (int)position.Y + height, width + 2, 1), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X - 1, (int)position.Y - 1, 1, height + 2), string.Empty, _font, borderColor);
            CraftingUIHelpers.DrawButton(spriteBatch, new Rectangle((int)position.X + width, (int)position.Y - 1, 1, height + 2), string.Empty, _font, borderColor);
        }

        private Color GetQualityColor(float quality)
        {
            // Low quality = Red, Medium = Yellow, High = Green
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
            var lineHeight = 25;

            // Part info
            spriteBatch.DrawString(_font, $"Name: {_selectedPart.Definition.Name}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, $"Category: {_selectedPart.Definition.Category}", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, $"Position: ({_selectedPart.Position.X:F0}, {_selectedPart.Position.Y:F0})", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, $"Rotation: {_selectedPart.Rotation:F1}°", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            yOffset += 10; // Spacing
            
            // Material assignment section
            spriteBatch.DrawString(_font, "Material:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight;
            
            var materialText = _selectedPart.AssignedMaterial != null 
                ? _selectedPart.AssignedMaterial.DisplayName 
                : "None (Click to assign)";
            var materialColor = _selectedPart.AssignedMaterial != null ? Color.Cyan : Color.Gray;
            
            spriteBatch.DrawString(_font, $"  {materialText}", new Vector2(startPos.X, yOffset), materialColor);
            yOffset += lineHeight;
            
            // Quality control sliders
            yOffset += 10; // Spacing
            
            spriteBatch.DrawString(_font, "Quality Controls", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight;
            
            // Manufacturing quality
            spriteBatch.DrawString(_font, $"Manufacturing: {_manufacturingQuality * 100:F0}%", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            // Assembly quality
            spriteBatch.DrawString(_font, $"Assembly: {_assemblyQuality * 100:F0}%", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            yOffset += 10; // Spacing
            
            // Controls
            spriteBatch.DrawString(_font, "Controls:", new Vector2(startPos.X, yOffset), Color.White);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, "• Drag to move", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, "• R to rotate", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, "• Delete to remove", new Vector2(startPos.X, yOffset), Color.LightGray);
            yOffset += lineHeight;
            
            spriteBatch.DrawString(_font, "• M to change material", new Vector2(startPos.X, yOffset), Color.LightGray);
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

        private void HandleCanvasClick(Vector2 screenPos)
        {
            var canvasPos = ScreenToCanvas(screenPos);

            // Check if clicking on existing part
            for (int i = _placedParts.Count - 1; i >= 0; i--)
            {
                var part = _placedParts[i];
                var width = (float)(part.Definition.DefaultWidth * part.Scale);
                var height = (float)(part.Definition.DefaultHeight * part.Scale);

                var partRect = new RectangleF(
                    (float)(part.Position.X - width / 2),
                    (float)(part.Position.Y - height / 2),
                    width,
                    height);

                if (partRect.Contains(canvasPos.X, canvasPos.Y))
                {
                    _selectedPart = part;
                    _draggedPart = part;
                    _dragOffset = canvasPos - part.Position;
                    return;
                }
            }

            // Clicked on empty space
            _selectedPart = null;
        }

        private void AddPartToCanvas(PartDefStub partDef, Vector2 position)
        {
            // If item is empty, create with this as root part
            if (_currentItem == null || _currentItem.Parts.Count == 0)
            {
                var rootPart = CreatePartInstanceFromUI(partDef, position);
                var result = _itemFacade.CreateEmptyItem(
                    rootPart,
                    new SchemaVersion(1),
                    _definitionStore.DefinitionVersion
                );
                _currentItem = result.Item;
            }
            else
            {
                // Create new part instance
                var newPart = CreatePartInstanceFromUI(partDef, position);
                
                // Add to item (not connected yet - user will snap it)
                _currentItem.Parts[newPart.PartId] = newPart;
            }

            // Sync UI
            SyncUIFromItemInstance();
            UpdateDerivedStats();
            
            // Select the newly added part
            _selectedPart = _placedParts.LastOrDefault();
        }

        private void GenerateAnchors(PlacedPart part)
        {
            part.Anchors.Clear();
            var width = part.Definition.DefaultWidth * part.Scale;
            var height = part.Definition.DefaultHeight * part.Scale;

            // Generate major anchors along the length (top and bottom for vertical parts)
            for (int i = 0; i < part.Definition.MajorAnchorCount; i++)
            {
                var t = part.Definition.MajorAnchorCount > 1 
                    ? i / (float)(part.Definition.MajorAnchorCount - 1) 
                    : 0.5f;
                
                var localY = (float)(-height / 2 + height * t);
                
                part.Anchors.Add(new AnchorPoint
                {
                    Type = AnchorType.Major,
                    LocalPosition = new Vector2(0, localY)
                });
            }

            // Generate augment anchors distributed around the part perimeter
            for (int i = 0; i < part.Definition.AugmentAnchorCount; i++)
            {
                // Distribute evenly around circle, starting at 45 degrees offset
                var angle = (MathHelper.PiOver4) + (i / (float)part.Definition.AugmentAnchorCount) * MathHelper.TwoPi;
                
                // Place anchors slightly outside the part boundary
                var radiusX = (float)(width / 2 + 8);  // 8 pixels outside
                var radiusY = (float)(height / 2 + 8);
                
                var localX = (float)(Math.Cos(angle) * radiusX);
                var localY = (float)(Math.Sin(angle) * radiusY);
                
                part.Anchors.Add(new AnchorPoint
                {
                    Type = AnchorType.Augment,
                    LocalPosition = new Vector2(localX, localY)
                });
            }
        }

        private void AddPartByCategory(PartCategory category, ref int cycleIndex)
        {
            var partsInCategory = _partService.GetPartsByCategory(category);
            if (partsInCategory.Count == 0)
                return;

            var part = partsInCategory[cycleIndex % partsInCategory.Count];
            cycleIndex++;

            var offset = new Vector2(
                (_placedParts.Count % 5 - 2) * 80,
                (_placedParts.Count / 5 - 1) * 80);
            
            AddPartToCanvas(part, offset);
        }

        private Vector2 CanvasToScreen(Vector2 canvasPos)
        {
            return _canvasCenter + (canvasPos * _canvasZoom);
        }

        private Vector2 ScreenToCanvas(Vector2 screenPos)
        {
            return (screenPos - _canvasCenter) / _canvasZoom;
        }

        private void FindSnapTarget(PlacedPart draggedPart)
        {
            _snapTargetPart = null;
            _snapTargetAnchor = null;

            float closestDistance = SnapDistance;

            // Check all other parts for nearby anchors
            foreach (var otherPart in _placedParts)
            {
                if (otherPart == draggedPart)
                    continue;

                foreach (var anchor in otherPart.Anchors)
                {
                    // Skip already connected anchors
                    if (anchor.ConnectedToPartId != null)
                        continue;

                    var anchorWorldPos = GetAnchorWorldPosition(otherPart, anchor);
                    var distance = Vector2.Distance(draggedPart.Position, anchorWorldPos);

                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        _snapTargetPart = otherPart;
                        _snapTargetAnchor = anchor;
                    }
                }
            }
        }

        private void SnapToAnchor(PlacedPart part, PlacedPart targetPart, AnchorPoint targetAnchor)
        {
            // Move part to anchor position (visual feedback)
            var anchorWorldPos = GetAnchorWorldPosition(targetPart, targetAnchor);
            part.Position = anchorWorldPos;

            // Determine anchor kind from type
            var anchorKind = targetAnchor.Type == AnchorType.Major 
                ? AnchorKind.Major 
                : AnchorKind.Augment;

            // Use Core's AttachPart service
            var attachRequest = new AttachPartRequest(
                _currentItem.ItemId,
                targetPart.Id,
                part.Id,
                anchorKind,
                null // AnchorSlotId - will be determined by Core
            );

            var ctx = CreateValidationContext();
            var result = _itemFacade.AttachPart(_currentItem, attachRequest, _definitionStore, _validationService, ctx);

            if (result.Validation.IsValid)
            {
                _currentItem = result.Item;
                
                // Sync UI from Core result
                SyncUIFromItemInstance();
                UpdateDerivedStats();
            }
            else
            {
                // Show validation errors if attachment failed
                UpdateValidationErrors(result.Validation);
                
                // Revert visual position change
                var originalPart = _currentItem.Parts[part.Id];
                part.Position = new Vector2((float)originalPart.Transform.X, (float)originalPart.Transform.Y);
            }
        }

        private Vector2 GetAnchorWorldPosition(PlacedPart part, AnchorPoint anchor)
        {
            // Rotate the local anchor position by the part's rotation
            var radians = MathHelper.ToRadians(part.Rotation);
            var cos = (float)Math.Cos(radians);
            var sin = (float)Math.Sin(radians);

            var rotatedX = anchor.LocalPosition.X * cos - anchor.LocalPosition.Y * sin;
            var rotatedY = anchor.LocalPosition.X * sin + anchor.LocalPosition.Y * cos;

            return new Vector2(
                part.Position.X + rotatedX,
                part.Position.Y + rotatedY);
        }

        private void UpdateConnectedPartPositions(PlacedPart movedPart, Vector2 delta, HashSet<EntityId> visited)
        {
            // Find all parts connected to this one
            foreach (var anchor in movedPart.Anchors)
            {
                if (anchor.ConnectedToPartId == null)
                    continue;

                // Skip if we've already moved this part (prevents infinite recursion)
                if (visited.Contains(anchor.ConnectedToPartId.Value))
                    continue;

                // Find the connected part
                var connectedPart = _placedParts.Find(p => p.Id == anchor.ConnectedToPartId.Value);
                if (connectedPart == null)
                    continue;

                // Mark as visited
                visited.Add(connectedPart.Id);

                // Move the connected part by the same delta
                connectedPart.Position += delta;

                // Recursively update parts connected to this part
                UpdateConnectedPartPositions(connectedPart, delta, visited);
            }
        }

        private void CycleMaterial(PlacedPart part)
        {
            var materials = _materialService.GetAllMaterials();
            if (materials.Count == 0)
                return;

            MaterialDef? newMaterial = null;

            if (part.AssignedMaterial == null)
            {
                // Assign first material
                newMaterial = materials[0];
            }
            else
            {
                // Find current material index and move to next
                var currentIndex = -1;
                for (int i = 0; i < materials.Count; i++)
                {
                    if (materials[i].Id == part.AssignedMaterial.Id)
                    {
                        currentIndex = i;
                        break;
                    }
                }

                if (currentIndex >= 0)
                {
                    var nextIndex = (currentIndex + 1) % materials.Count;
                    newMaterial = materials[nextIndex];
                }
                else
                {
                    // Material not found, assign first
                    newMaterial = materials[0];
                }
            }

            if (newMaterial != null)
            {
                // Update UI part
                part.AssignedMaterial = newMaterial;

                // Update Core PartInstance
                if (_currentItem.Parts.TryGetValue(part.Id, out var partInstance))
                {
                    // Create new PartInstance with updated material (PartInstance is immutable)
                    var updatedPart = new PartInstance(
                        partInstance.PartId,
                        partInstance.DefinitionId,
                        newMaterial.Id, // Updated material
                        partInstance.MQ,
                        partInstance.AQ,
                        partInstance.Transform,
                        partInstance.Durability,
                        partInstance.Instability
                    );

                    _currentItem.Parts[part.Id] = updatedPart;
                    UpdateDerivedStats();
                }
            }
        }

        private void SaveAsTemplate()
        {
            if (_placedParts.Count == 0)
                return;

            // Generate a simple name based on timestamp
            var templateName = $"Item_{DateTime.Now:yyyyMMdd_HHmmss}";

            var template = new ItemTemplate
            {
                Name = templateName,
                ManufacturingQuality = _manufacturingQuality,
                AssemblyQuality = _assemblyQuality,
                Parts = new List<TemplatePart>()
            };

            // Create a mapping of part IDs to indices for connection references
            var partIndexMap = new Dictionary<EntityId, int>();
            for (int i = 0; i < _placedParts.Count; i++)
            {
                partIndexMap[_placedParts[i].Id] = i;
            }

            // Convert placed parts to template parts
            foreach (var part in _placedParts)
            {
                var templatePart = new TemplatePart
                {
                    PartDefinitionId = part.Definition.Id,
                    PositionX = part.Position.X,
                    PositionY = part.Position.Y,
                    Rotation = part.Rotation,
                    Scale = part.Scale,
                    MaterialId = part.AssignedMaterial?.Id.Value,
                    Connections = new List<TemplateAnchorConnection>()
                };

                // Save anchor connections
                for (int anchorIdx = 0; anchorIdx < part.Anchors.Count; anchorIdx++)
                {
                    var anchor = part.Anchors[anchorIdx];
                    if (anchor.ConnectedToPartId != null && partIndexMap.TryGetValue(anchor.ConnectedToPartId.Value, out var connectedPartIdx))
                    {
                        templatePart.Connections.Add(new TemplateAnchorConnection
                        {
                            AnchorIndex = anchorIdx,
                            ConnectedPartIndex = connectedPartIdx,
                            ConnectedAnchorIndex = anchor.ConnectedToAnchorIndex ?? 0
                        });
                    }
                }

                template.Parts.Add(templatePart);
            }

            _templateStorage.SaveTemplate(template);

            // Visual feedback that save succeeded (we'll enhance this later)
            // For now, the template is saved silently
        }

        /// <summary>
        /// Creates a PartInstance from UI part data (used when adding new parts)
        /// </summary>
        private PartInstance CreatePartInstanceFromUI(PartDefStub partDef, Vector2 position)
        {
            // Find the first material by default (we can improve material selection later)
            var defaultMaterialId = new DefinitionId("mat_iron");
            var defaultMaterial = _materialService.GetMaterialById(defaultMaterialId);

            return new PartInstance(
                partId: EntityId.New(),
                definitionId: new DefinitionId(partDef.Id),
                materialId: defaultMaterial?.Id ?? new DefinitionId("mat_iron"),
                mq: (int)(_manufacturingQuality * 100),
                aq: (int)(_assemblyQuality * 100),
                transform: new Transform2D(
                    position.X,
                    position.Y,
                    0,
                    1,
                    1
                ),
                durability: new DurabilityState(1.0),
                instability: new InstabilityState(0)
            );
        }

        private void SyncUIFromItemInstance()
        {
            _placedParts.Clear();

            if (_currentItem == null)
                return;

            var placedById = new Dictionary<EntityId, PlacedPart>();

            foreach (var partInstance in _currentItem.Parts.Values)
            {
                var partDef = _partService.GetPartById(partInstance.DefinitionId.Value);
                if (partDef == null)
                    continue;

                var placedPart = new PlacedPart
                {
                    Id = partInstance.PartId,
                    Definition = partDef,
                    Position = new Vector2((float)partInstance.Transform.X, (float)partInstance.Transform.Y),
                    Rotation = (float)partInstance.Transform.RotationDeg,
                    Scale = (float)partInstance.Transform.ScaleX,
                    AssignedMaterial = _materialService.GetMaterialById(partInstance.MaterialId)
                };

                GenerateAnchors(placedPart);

                _placedParts.Add(placedPart);
                placedById[placedPart.Id] = placedPart;
            }

            foreach (var connection in _currentItem.Connections)
            {
                if (!placedById.TryGetValue(connection.ParentPartId, out var parentPart))
                    continue;
                if (!placedById.TryGetValue(connection.ChildPartId, out var childPart))
                    continue;

                var parentAnchorIndex = FindAvailableAnchorIndex(parentPart, connection.AnchorKind);
                var childAnchorIndex = FindAvailableAnchorIndex(childPart, connection.AnchorKind);

                if (parentAnchorIndex < 0 || childAnchorIndex < 0)
                    continue;

                var parentAnchor = parentPart.Anchors[parentAnchorIndex];
                var childAnchor = childPart.Anchors[childAnchorIndex];

                parentAnchor.ConnectedToPartId = childPart.Id;
                parentAnchor.ConnectedToAnchorIndex = childAnchorIndex;

                childAnchor.ConnectedToPartId = parentPart.Id;
                childAnchor.ConnectedToAnchorIndex = parentAnchorIndex;
            }
        }

        private int FindAvailableAnchorIndex(PlacedPart part, AnchorKind kind)
        {
            var targetType = kind == AnchorKind.Augment ? AnchorType.Augment : AnchorType.Major;

            for (var i = 0; i < part.Anchors.Count; i++)
            {
                var anchor = part.Anchors[i];
                if (anchor.Type == targetType && anchor.ConnectedToPartId == null)
                    return i;
            }

            return -1;
        }

        private void UpdateDerivedStats()
        {
            if (_currentItem == null)
            {
                _currentDerivedStats = null;
                return;
            }

            _currentDerivedStats = _itemFacade.ComputeDerived(_currentItem, null, _definitionStore);
        }

        private void UpdateValidationErrors(ValidationResult validation)
        {
            _validationErrors = validation.Violations.ToList();
        }

        private ValidationContext CreateValidationContext()
        {
            return new ValidationContext(
                GameMode.PvE,
                _definitionStore.DefinitionVersion,
                _definitionStore.Limits,
                ValidationScope.Assembly
            );
        }
    }
}
