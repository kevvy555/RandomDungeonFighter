using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop.CustomControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop
{
    /// <summary>
    /// Assembly Canvas Scene - Interactive workspace for building items using Core services
    /// </summary>
    public class AssemblyCanvasScene : Scene
    {
        // Core services
        private readonly StubPartDefinitionService _partService;
        private readonly IDefinitionStore _definitionStore;
        private readonly IItemAssemblyService _assemblyService;
        private readonly IAssemblyQueryService _queryService;
        private readonly SnapBuilderFacade _snapFacade;
        private readonly IValidationService _validationService;
        
        // Callbacks
        private readonly Action<ItemInstance> _onItemComplete;
        private readonly Action _onBack;

        // Initial part definition
        private readonly PartAuthoringDefinition _initialPart;

        // Core item being built
        private ItemInstance _item;
        private BuilderContext _builderContext;
        private ValidationContext _validationContext;

        // UI
        private UICanvas _canvas;
        private Label _statusLabel;
        private TextButton _finalizeBtn;
        private Table _partPickerPanel;
        private CheckBox _showAnchorsCheckbox;

        // Material picker state
        private SelectBox<string> _materialSelect;
        private Dictionary<string, DefinitionId> _materialLookup = new();

        // Canvas rendering
        private CanvasRenderComponent _canvasRenderComponent;
        private Rectangle _canvasRect;
        private Vector2 _canvasCenter;

        // Zoom state
        private float _zoomLevel = 1.0f;
        private const float MinZoom = 0.25f;
        private const float MaxZoom = 4.0f;
        private const float ZoomStep = 0.1f;

        // Mouse/drag state
        private bool _isDragging = false;
        private EntityId _selectedPartId;
        private Vector2 _dragStartCanvasPos;
        private Dictionary<EntityId, Transform2D> _dragStartTransforms;
        private MouseState _previousMouseState;

        // Snap state
        private const double SnapDistance = 50.0;  // Max distance from cursor to anchor for snap detection
        private SnapCandidate _currentSnapCandidate;

        private bool _uiInitialized = false;

        public AssemblyCanvasScene(
            StubPartDefinitionService partService,
            IDefinitionStore definitionStore,
            IItemAssemblyService assemblyService,
            IAssemblyQueryService queryService,
            SnapBuilderFacade snapFacade,
            IValidationService validationService,
            PartAuthoringDefinition initialPart,
            Action<ItemInstance> onItemComplete,
            Action onBack)
        {
            _partService = partService;
            _definitionStore = definitionStore;
            _assemblyService = assemblyService;
            _queryService = queryService;
            _snapFacade = snapFacade;
            _validationService = validationService;
            _initialPart = initialPart;
            _onItemComplete = onItemComplete;
            _onBack = onBack;
            
            _selectedPartId = new EntityId(Guid.Empty);
            
            // Initialize contexts
            _builderContext = new BuilderContext(
                Mode: "PvE",
                RequiredDefinitionVersion: new DefinitionVersion("v1.0"),
                Limits: DefaultHardLimits.Create());
            
            _validationContext = new ValidationContext(
                GameMode.PvE,
                new DefinitionVersion("v1.0"),
                DefaultHardLimits.Create(),
                ValidationScope.Assembly);
        }

        public override void Initialize()
        {
            base.Initialize();
            ClearColor = new Color(25, 30, 35);
            _previousMouseState = Mouse.GetState();
        }

        public override void Begin()
        {
            base.Begin();
            
            if (!_uiInitialized)
            {
                CreateInitialItem();
                SetupUI();
                SetupCanvas();
                _uiInitialized = true;
            }
        }

        public override void Update()
        {
            base.Update();
            HandleMouseInput();
        }

        private void CreateInitialItem()
        {
            if (_initialPart == null)
            {
                Debug.Error("Cannot create initial part - definition is null");
                return;
            }

            // Create root PartInstance from definition
            var rootPartInstance = new PartInstance(
                EntityId.New(),
                new DefinitionId(_initialPart.Id.Value),
                new DefinitionId(string.Empty), // No material assigned yet
                0, // MQ
                0, // AQ
                new Transform2D(0, 0, 0, 1.0, 1.0), // At origin
                new DurabilityState(1.0), // Full durability
                new InstabilityState(0)); // No instability

            // Create ItemInstance with root part using Core service
            var result = _assemblyService.CreateEmptyItem(
                rootPartInstance,
                new SchemaVersion(1),
                new DefinitionVersion("v1.0"));

            _item = result.Item;
            _selectedPartId = rootPartInstance.PartId;
            
            Debug.Log("Created item with root part: " + _initialPart.DisplayName);
        }

        private void SetupCanvas()
        {
            var viewport = Screen.Size;
            var leftPanelWidth = 380;
            var middlePanelWidth = 420;
            var canvasX = leftPanelWidth + middlePanelWidth + 30;
            var canvasY = 20;
            var canvasWidth = (int)viewport.X - leftPanelWidth - middlePanelWidth - 50;
            var canvasHeight = (int)viewport.Y - 40;

            _canvasRect = new Rectangle(canvasX, canvasY, canvasWidth, canvasHeight);
            _canvasCenter = new Vector2(_canvasRect.X + _canvasRect.Width / 2, _canvasRect.Y + _canvasRect.Height / 2);

            var canvasEntity = CreateEntity("canvas");
            _canvasRenderComponent = canvasEntity.AddComponent(new CanvasRenderComponent(_item, _definitionStore));
            _canvasRenderComponent.CanvasRect = _canvasRect;
            _canvasRenderComponent.CanvasCenter = _canvasCenter;
            _canvasRenderComponent.SetSelectedPart(_selectedPartId);
        }

        private void HandleMouseInput()
        {
            var mouseState = Mouse.GetState();
            var mousePos = new Vector2(mouseState.X, mouseState.Y);

            // Handle zoom with scroll wheel (when mouse is over canvas)
            if (_canvasRect.Contains(mousePos))
            {
                var scrollDelta = mouseState.ScrollWheelValue - _previousMouseState.ScrollWheelValue;
                if (scrollDelta != 0)
                {
                    HandleZoom(scrollDelta, mousePos);
                }
            }

            if (!_canvasRect.Contains(mousePos))
            {
                if (_isDragging)
                {
                    _isDragging = false;
                    _currentSnapCandidate = null;
                    _canvasRenderComponent?.SetSnapPreview(null);
                }
                _previousMouseState = mouseState;
                return;
            }

            // Mouse button pressed - start drag
            if (mouseState.LeftButton == ButtonState.Pressed && _previousMouseState.LeftButton == ButtonState.Released)
            {
                var canvasPos = ScreenToCanvas(mousePos);
                var clickedPartId = GetPartAtPosition(canvasPos);
                
                if (clickedPartId.HasValue)
                {
                    _selectedPartId = clickedPartId.Value;
                    _canvasRenderComponent?.SetSelectedPart(_selectedPartId);
                    
                    _isDragging = true;
                    _dragStartCanvasPos = canvasPos;
                    _dragStartTransforms = new Dictionary<EntityId, Transform2D>();
                    
                    // Store starting transforms for selected part and all connected parts
                    var connectedParts = _queryService.GetConnectedParts(_item, _selectedPartId);
                    foreach (var partId in connectedParts)
                    {
                        if (_item.Parts.TryGetValue(partId, out var connectedPart))
                        {
                            _dragStartTransforms[partId] = connectedPart.Transform;
                        }
                    }
                    
                    UpdateStatusLabel($"Selected: {GetPartDisplayName(_selectedPartId)} (+{connectedParts.Count - 1} connected)");
                }
                else
                {
                    // Deselect
                    _selectedPartId = new EntityId(Guid.Empty);
                    _canvasRenderComponent?.SetSelectedPart(_selectedPartId);
                    _isDragging = false;
                    UpdateStatusLabel("Ready to build!");
                }
            }

            // Dragging
            if (_isDragging && mouseState.LeftButton == ButtonState.Pressed && !IsEmptyId(_selectedPartId))
            {
                var canvasPos = ScreenToCanvas(mousePos);
                var dragDelta = canvasPos - _dragStartCanvasPos;
                
                // Move part
                foreach (var kvp in _dragStartTransforms)
                {
                    if (_item.Parts.TryGetValue(kvp.Key, out var part))
                    {
                        var startTrans = kvp.Value;
                        part.Transform = new Transform2D(
                            startTrans.X + dragDelta.X,
                            startTrans.Y + dragDelta.Y,
                            startTrans.RotationDeg,
                            startTrans.ScaleX,
                            startTrans.ScaleY);
                    }
                }
                
                // Check snap
                CheckSnapPreview(canvasPos);
                
                if (_currentSnapCandidate != null)
                {
                    UpdateStatusLabel("Snap to " + GetPartDisplayName(_currentSnapCandidate.Slot.PartId));
                }
                else
                {
                    UpdateStatusLabel("Dragging: " + GetPartDisplayName(_selectedPartId));
                }
            }

            // Mouse released - end drag
            if (mouseState.LeftButton == ButtonState.Released && _previousMouseState.LeftButton == ButtonState.Pressed)
            {
                if (_isDragging)
                {
                    _isDragging = false;
                    
                    if (_currentSnapCandidate != null)
                    {
                        ApplySnap();
                    }
                    else if (!IsEmptyId(_selectedPartId))
                    {
                        UpdateStatusLabel("Placed: " + GetPartDisplayName(_selectedPartId));
                    }
                    
                    _currentSnapCandidate = null;
                    _canvasRenderComponent?.SetSnapPreview(null);
                    _dragStartTransforms = null;
                }
            }

            _previousMouseState = mouseState;
        }

        private void CheckSnapPreview(Vector2 mouseCanvasPos)
        {
            if (IsEmptyId(_selectedPartId) || !_item.Parts.ContainsKey(_selectedPartId))
            {
                _currentSnapCandidate = null;
                _canvasRenderComponent?.SetSnapPreview(null);
                return;
            }

            // Determine anchor kind based on the part being dragged
            var anchorKind = GetAnchorKindForPart(_selectedPartId);
            if (!anchorKind.HasValue)
            {
                _currentSnapCandidate = null;
                _canvasRenderComponent?.SetSnapPreview(null);
                return;
            }

            Debug.Log($"CheckSnapPreview: Part={GetPartDisplayName(_selectedPartId)}, AnchorKind={anchorKind.Value}, CursorPos=({mouseCanvasPos.X:F1},{mouseCanvasPos.Y:F1})");
            
            // Log all parts in the item and their positions
            Debug.Log($"  Item has {_item.Parts.Count} parts:");
            foreach (var kvp in _item.Parts)
            {
                if (_definitionStore.TryGetPart(kvp.Value.DefinitionId, out var def))
                {
                    var pos = kvp.Value.Transform;
                    var majorAnchors = def.Anchors.Count(a => a.Kind == AnchorKind.Major);
                    var augAnchors = def.Anchors.Count(a => a.Kind == AnchorKind.Augment);
                    Debug.Log($"    - {def.DisplayName} at ({pos.X:F1},{pos.Y:F1}), Scale=({pos.ScaleX:F2},{pos.ScaleY:F2}), Major:{majorAnchors}, Aug:{augAnchors}");
                    
                    // Log anchor positions and snap radius
                    foreach (var anchor in def.Anchors.Where(a => a.Kind == anchorKind.Value))
                    {
                        var snapRadiusLocal = anchor.Visual?.SnapRadiusLocal ?? 0.25;
                        var radiusWorld = snapRadiusLocal * ((Math.Abs(pos.ScaleX) + Math.Abs(pos.ScaleY)) * 0.5);
                        var anchorLocalX = anchor.Visual?.LocalX ?? 0.0;
                        var anchorLocalY = anchor.Visual?.LocalY ?? 0.0;
                        Debug.Log($"      Anchor {anchor.AnchorSlotId}: LocalPos=({anchorLocalX:F1},{anchorLocalY:F1}), SnapRadiusLocal={snapRadiusLocal:F3}, RadiusWorld={radiusWorld:F3}");
                    }
                }
            }

            var snapQuery = new SnapQuery(
                DraggedChildPartId: _selectedPartId,
                CursorWorldX: mouseCanvasPos.X,
                CursorWorldY: mouseCanvasPos.Y,
                AnchorKind: anchorKind.Value,
                MaxSnapDistanceWorld: SnapDistance,
                MaxResults: 10);

            Debug.Log($"  SnapQuery: MaxSnapDistanceWorld={SnapDistance:F1}");

            var preview = _snapFacade.GetSnapPreview(_item, snapQuery, _builderContext, _definitionStore);
            
            Debug.Log($"  Preview.HasCandidate={preview.HasCandidate}, BestCandidate={(preview.BestCandidate != null ? "Yes" : "No")}");
            
            if (preview.BestCandidate != null)
            {
                Debug.Log($"  Best: Part={GetPartDisplayName(preview.BestCandidate.Slot.PartId)}, Slot={preview.BestCandidate.Slot.AnchorSlotId}, Score={preview.BestCandidate.Score:F3}");
                if (preview.BestCandidate.Reasons.Count > 0)
                {
                    Debug.Log($"  Reasons: {string.Join("; ", preview.BestCandidate.Reasons)}");
                }
            }
            else
            {
                Debug.Log($"  No candidates found - all anchors likely outside snap radius or validation failed");
            }
            
            _currentSnapCandidate = preview.BestCandidate;
            _canvasRenderComponent?.SetSnapPreview(_currentSnapCandidate);
        }

        private AnchorKind? GetAnchorKindForPart(EntityId partId)
        {
            if (!_item.Parts.TryGetValue(partId, out var part))
                return null;

            if (!_definitionStore.TryGetPart(part.DefinitionId, out var partDef))
                return null;

            // Determine anchor kind based on part category
            return partDef.Category switch
            {
                PartCategory.Structural => AnchorKind.Major,
                PartCategory.Finishing => AnchorKind.Major,  // Finishing parts attach to major anchors
                PartCategory.Augment => AnchorKind.Augment,  // Augments use augment anchors
                _ => AnchorKind.Major  // Default to major
            };
        }

        private void ApplySnap()
        {
            if (_currentSnapCandidate == null || IsEmptyId(_selectedPartId))
                return;

            // Determine anchor kind based on the part being dragged
            var anchorKind = GetAnchorKindForPart(_selectedPartId);
            if (!anchorKind.HasValue)
                return;

            var snapQuery = new SnapQuery(
                DraggedChildPartId: _selectedPartId,
                CursorWorldX: 0,
                CursorWorldY: 0,
                AnchorKind: anchorKind.Value,
                MaxSnapDistanceWorld: SnapDistance,
                MaxResults: 10);

            var result = _snapFacade.TryAttachAtBestSnap(_item, snapQuery, _builderContext, _definitionStore);
            
            if (result.Validation.IsValid)
            {
                UpdateStatusLabel("Snapped to " + GetPartDisplayName(_currentSnapCandidate.Slot.PartId));
                Debug.Log("Successfully attached part");
                UpdateFinalizeButtonState();
            }
            else
            {
                var message = "Cannot snap: " + string.Join(", ", result.Validation.Violations.Select(v => v.Message));
                UpdateStatusLabel(message);
            }
        }

        private EntityId? GetPartAtPosition(Vector2 canvasPos)
        {
            EntityId? closestPart = null;
            double closestDistance = double.MaxValue;

            foreach (var kvp in _item.Parts)
            {
                if (!_definitionStore.TryGetPart(kvp.Value.DefinitionId, out var partDef))
                    continue;

                var partPos = new Vector2((float)kvp.Value.Transform.X, (float)kvp.Value.Transform.Y);
                var distance = Vector2.Distance(canvasPos, partPos);
                
                var halfWidth = Math.Max((float)(partDef.DefaultWidth * kvp.Value.Transform.ScaleX / 2.0), 6f);
                var halfHeight = Math.Max((float)(partDef.DefaultHeight * kvp.Value.Transform.ScaleY / 2.0), 6f);

                if (Math.Abs(canvasPos.X - partPos.X) <= halfWidth &&
                    Math.Abs(canvasPos.Y - partPos.Y) <= halfHeight &&
                    distance < closestDistance)
                {
                    closestDistance = distance;
                    closestPart = kvp.Key;
                }
            }

            return closestPart;
        }

        private string GetPartDisplayName(EntityId partId)
        {
            if (!_item.Parts.TryGetValue(partId, out var part))
                return "Unknown";
            
            if (_definitionStore.TryGetPart(part.DefinitionId, out var def))
                return def.DisplayName;
            
            return part.DefinitionId.ToString();
        }

        private void AddPartToCanvas(PartAuthoringDefinition partDef, DefinitionId materialId)
        {
            if (partDef == null)
                return;

            // Calculate placement position
            var placementOffset = new Vector2(100, 100);
            
            if (_item.Parts.Count > 0)
            {
                var offsetIndex = _item.Parts.Count;
                var angle = (offsetIndex * 60) % 360;
                var distance = 150f + (offsetIndex / 6) * 50f;
                var radians = MathHelper.ToRadians(angle);
                
                placementOffset = new Vector2(
                    (float)Math.Cos(radians) * distance,
                    (float)Math.Sin(radians) * distance);
            }

            // Create new PartInstance with selected material
            var newPart = new PartInstance(
                EntityId.New(),
                new DefinitionId(partDef.Id.Value),
                materialId,
                0, // MQ
                0, // AQ
                new Transform2D(placementOffset.X, placementOffset.Y, 0, 1.0, 1.0),
                new DurabilityState(1.0), // Full durability
                new InstabilityState(0)); // No instability

            // Add to item (not connected yet - user must snap it)
            _item.Parts[newPart.PartId] = newPart;
            
            // Select the newly added part
            _selectedPartId = newPart.PartId;
            _canvasRenderComponent?.SetSelectedPart(_selectedPartId);

            // Resolve material name for logging
            var materialName = "(none)";
            if (!string.IsNullOrEmpty(materialId.Value) && _definitionStore.TryGetMaterial(materialId, out var matDef))
                materialName = matDef.DisplayName;

            Debug.Log($"Added {partDef.DisplayName} (Category={partDef.Category}, Material={materialName}) at ({placementOffset.X:F1},{placementOffset.Y:F1})");
            Debug.Log($"  Total parts in item: {_item.Parts.Count}");
            
            // Log all parts with their categories
            foreach (var kvp in _item.Parts)
            {
                if (_definitionStore.TryGetPart(kvp.Value.DefinitionId, out var def))
                {
                    Debug.Log($"    - {def.DisplayName} ({def.Category}), Anchors: {def.Anchors.Count} ({string.Join(", ", def.Anchors.Select(a => $"{a.Kind}:{a.AnchorSlotId}"))})");
                }
            }

            UpdateStatusLabel("Added " + partDef.DisplayName + " - drag to snap");
        }

        private Vector2 CalculatePlacementOffset()
        {
            if (_item.Parts.Count == 0)
                return new Vector2(100, 100);

            var index = _item.Parts.Count;
            var angle = (index * 60) % 360;
            var distance = 150f + (index / 6) * 50f;
            var radians = MathHelper.ToRadians(angle);
            
            return new Vector2(
                (float)Math.Cos(radians) * distance,
                (float)Math.Sin(radians) * distance);
        }

        private void UpdateFinalizeButtonState()
        {
            if (_finalizeBtn == null)
                return;

            var validation = _validationService.ValidateItemGraph(_item, _validationContext);
            _finalizeBtn.SetDisabled(!validation.IsValid);
        }

        private void OnFinalizeItem()
        {
            var result = _assemblyService.Finalize(_item, _definitionStore, _validationService, _validationContext);
            
            if (result.Validation.IsValid)
            {
                UpdateStatusLabel("Item finalized!");
                _onItemComplete?.Invoke(_item);
            }
            else
            {
                var issues = string.Join(", ", result.Validation.Violations.Select(v => v.Message));
                UpdateStatusLabel("Cannot finalize: " + issues);
            }
        }

        private bool IsEmptyId(EntityId id)
        {
            return id.Value == Guid.Empty;
        }

        #region UI Setup

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            _canvas = uiEntity.AddComponent(new UICanvas());
            _canvas.IsFullScreen = true;
            _canvas.RenderLayer = 999;

            var skin = CustomSkinHelper.CreateGameSkin(Content);
            var stage = _canvas.Stage;

            CreateLeftPanel(stage, skin);
            CreateMiddlePanel(stage, skin);
        }

        private void CreateLeftPanel(Stage stage, Skin skin)
        {
            var leftPanel = new Table();
            leftPanel.SetSize(380, Screen.Height);
            leftPanel.SetPosition(10, 10);
            leftPanel.Top().Left();
            stage.AddElement(leftPanel);

            // Title
            var titleLabel = leftPanel.Add(new Label("Assembly Canvas", skin)).GetElement<Label>();
            titleLabel.SetFontScale(2.0f);
            leftPanel.Row().SetPadTop(15);

            // Part info
            if (_initialPart != null)
            {
                var infoLabel = leftPanel.Add(new Label("Building: " + _initialPart.DisplayName, skin)).GetElement<Label>();
                infoLabel.SetFontScale(1.3f);
                infoLabel.SetColor(Color.Yellow);
                leftPanel.Row().SetPadTop(5);

                var catLabel = leftPanel.Add(new Label("Category: " + _initialPart.Category, skin)).GetElement<Label>();
                catLabel.SetFontScale(1.1f);
            }
            leftPanel.Row().SetPadTop(20);

            AddDivider(leftPanel);
            leftPanel.Row().SetPadTop(20);

            // Status
            _statusLabel = new Label("Ready to build!", skin);
            _statusLabel.SetFontScale(1.2f);
            leftPanel.Add(_statusLabel).Left();
            leftPanel.Row().SetPadTop(25);

            // Buttons
            var buttonStyle = skin.Get<TextButtonStyle>().Clone();
            buttonStyle.FontScaleX = 1.5f;
            buttonStyle.FontScaleY = 1.5f;

            AddButton(leftPanel, "+ Structural Part", buttonStyle, () => ShowPartPicker(PartCategory.Structural));
            AddButton(leftPanel, "+ Finishing Part", buttonStyle, () => ShowPartPicker(PartCategory.Finishing));
            AddButton(leftPanel, "+ Augment Part", buttonStyle, () => ShowPartPicker(PartCategory.Augment));

            leftPanel.Row().SetPadTop(30);
            AddDivider(leftPanel);
            leftPanel.Row().SetPadTop(20);

            var saveBtn = new TextButton("Save as Template", buttonStyle);
            saveBtn.SetDisabled(true);
            leftPanel.Add(saveBtn).SetFillX().Height(50);
            leftPanel.Row().SetPadTop(10);

            _finalizeBtn = new TextButton("Finalize Item", buttonStyle);
            _finalizeBtn.SetDisabled(true);
            _finalizeBtn.OnClicked += _ => OnFinalizeItem();
            leftPanel.Add(_finalizeBtn).SetFillX().Height(50);
            leftPanel.Row().SetPadTop(30);

            AddDivider(leftPanel);
            leftPanel.Row().SetPadTop(20);

            var backBtn = new TextButton("Back to Hub", buttonStyle);
            backBtn.OnClicked += _ => _onBack();
            leftPanel.Add(backBtn).SetFillX().Height(50);

            // Instructions
            leftPanel.Row().SetExpandY().SetPadTop(20);
            var instructions = new Label("Canvas on right ->\n\nClick to select\nDrag to move\nSnap to connect", skin);
            instructions.SetFontScale(1.0f);
            instructions.SetAlignment(Align.TopLeft);
            leftPanel.Add(instructions).Left().Top();
            leftPanel.Row().SetPadTop(20);

            // Show Anchors checkbox
            _showAnchorsCheckbox = new CheckBox("Show Anchor Points", skin);
            _showAnchorsCheckbox.IsChecked = true; // Default to showing anchors
            _showAnchorsCheckbox.OnChanged += isChecked =>
            {
                _canvasRenderComponent?.SetShowAnchors(isChecked);
            };
            leftPanel.Add(_showAnchorsCheckbox).Left();
        }

        private void CreateMiddlePanel(Stage stage, Skin skin)
        {
            _partPickerPanel = new Table();
            _partPickerPanel.SetSize(400, Screen.Height - 20);
            _partPickerPanel.SetPosition(390, 10);
            _partPickerPanel.SetBackground(new PrimitiveDrawable(new Color(30, 35, 40)));
            _partPickerPanel.Top();
            stage.AddElement(_partPickerPanel);

            var welcomeLabel = new Label("<- Click a button\nto add parts", skin);
            welcomeLabel.SetFontScale(1.5f);
            welcomeLabel.SetAlignment(Align.Center);
            _partPickerPanel.Add(welcomeLabel).Expand().Center();
        }

        private void AddButton(Table panel, string text, TextButtonStyle style, Action onClick)
        {
            var btn = new TextButton(text, style);
            btn.OnClicked += _ => onClick();
            panel.Add(btn).SetFillX().Height(50);
            panel.Row().SetPadTop(10);
        }

        private void AddDivider(Table panel)
        {
            var divider = new Container();
            divider.SetBackground(new PrimitiveDrawable(Color.Gray));
            panel.Add(divider).SetFillX().Height(2);
        }

        private void ShowPartPicker(PartCategory category)
        {
            var availableParts = _partService.GetPartsByCategory(category);
            if (availableParts.Count == 0)
            {
                UpdateStatusLabel("No " + category + " parts available!");
                return;
            }

            _partPickerPanel.ClearChildren();
            _partPickerPanel.Pad(20);

            var skin = CustomSkinHelper.CreateGameSkin(Content);

            var titleLabel = new Label("Select " + category + " Part", skin);
            titleLabel.SetFontScale(1.8f);
            titleLabel.SetColor(Color.Yellow);
            _partPickerPanel.Add(titleLabel).Left();
            _partPickerPanel.Row().SetPadTop(15);

            var subtitleLabel = new Label(availableParts.Count + " parts available:", skin);
            subtitleLabel.SetFontScale(1.2f);
            _partPickerPanel.Add(subtitleLabel).Left();
            _partPickerPanel.Row().SetPadTop(15);

            // Material dropdown
            var materialLabel = new Label("Material:", skin);
            materialLabel.SetFontScale(1.2f);
            _partPickerPanel.Add(materialLabel).Left();
            _partPickerPanel.Row().SetPadTop(5);

            _materialLookup.Clear();
            var materialNames = new List<string> { "(None)" };
            _materialLookup["(None)"] = new DefinitionId(string.Empty);

            foreach (var mat in _definitionStore.GetAllMaterials())
            {
                materialNames.Add(mat.DisplayName);
                _materialLookup[mat.DisplayName] = mat.Id;
            }

            _materialSelect = new SelectBox<string>(skin);
            _materialSelect.SetItems(materialNames);
            _materialSelect.SetSelected("(None)");
            _partPickerPanel.Add(_materialSelect).Width(360).Height(40);
            _partPickerPanel.Row().SetPadTop(20);

            var scrollPane = new ScrollPane(null, skin);
            var partsTable = new Table();
            partsTable.Pad(5);

            var btnStyle = skin.Get<TextButtonStyle>().Clone();
            btnStyle.FontScaleX = 1.4f;
            btnStyle.FontScaleY = 1.4f;

            foreach (var part in availableParts)
            {
                var partBtn = new TextButton(part.DisplayName, btnStyle);
                var partToAdd = part;
                partBtn.OnClicked += _ => OnPartPickerSelection(partToAdd);
                partsTable.Add(partBtn).SetFillX().SetMinHeight(50).SetPadBottom(8);
                partsTable.Row();
            }

            scrollPane.SetWidget(partsTable);
            _partPickerPanel.Add(scrollPane).Width(360).Height(400);
            _partPickerPanel.Row().SetPadTop(20);

            var cancelBtn = new TextButton("Cancel", btnStyle);
            cancelBtn.OnClicked += _ => ClosePartPicker();
            _partPickerPanel.Add(cancelBtn).Width(200).Height(50);

            UpdateStatusLabel("Select a " + category + " part to add");
        }

        private void OnPartPickerSelection(PartAuthoringDefinition selectedPart)
        {
            // Read material choice before clearing the picker panel
            var materialId = new DefinitionId(string.Empty);
            if (_materialSelect != null)
            {
                var selected = _materialSelect.GetSelected() ?? "(None)";
                if (_materialLookup.TryGetValue(selected, out var id))
                    materialId = id;
            }

            ClosePartPicker();
            AddPartToCanvas(selectedPart, materialId);
        }

        private void ClosePartPicker()
        {
            _partPickerPanel.ClearChildren();
            _partPickerPanel.Pad(0);

            var skin = CustomSkinHelper.CreateGameSkin(Content);
            var welcomeLabel = new Label("<- Click a button\nto add parts", skin);
            welcomeLabel.SetFontScale(1.5f);
            welcomeLabel.SetAlignment(Align.Center);
            _partPickerPanel.Add(welcomeLabel).Expand().Center();

            UpdateStatusLabel("Ready to build!");
        }

        #endregion

        #region Part Manipulation

        private Vector2 ScreenToCanvas(Vector2 screenPos)
        {
            return new Vector2(
                (screenPos.X - _canvasCenter.X) / _zoomLevel,
                (screenPos.Y - _canvasCenter.Y) / _zoomLevel);
        }

        private void UpdateStatusLabel(string message)
        {
            if (_statusLabel != null && message != null)
            {
                _statusLabel.SetText(message);
            }
        }

        private void HandleZoom(int scrollDelta, Vector2 mouseScreenPos)
        {
            // Calculate new zoom level
            var oldZoom = _zoomLevel;
            var zoomChange = scrollDelta > 0 ? ZoomStep : -ZoomStep;
            _zoomLevel = Math.Clamp(_zoomLevel + zoomChange, MinZoom, MaxZoom);

            // If zoom actually changed, adjust pan to zoom towards mouse cursor
            if (Math.Abs(_zoomLevel - oldZoom) > 0.001f)
            {
                // Get mouse position in canvas space before zoom
                var mouseCanvasBefore = ScreenToCanvasWithZoom(mouseScreenPos, oldZoom);
                
                // Get mouse position in canvas space after zoom
                var mouseCanvasAfter = ScreenToCanvasWithZoom(mouseScreenPos, _zoomLevel);
                
                // Adjust center to keep mouse position stable
                var delta = mouseCanvasAfter - mouseCanvasBefore;
                _canvasCenter = new Vector2(
                    _canvasCenter.X + delta.X * _zoomLevel,
                    _canvasCenter.Y + delta.Y * _zoomLevel);

                // Update render component with new zoom and center
                if (_canvasRenderComponent != null)
                {
                    _canvasRenderComponent.SetZoom(_zoomLevel);
                    _canvasRenderComponent.CanvasCenter = _canvasCenter;
                }
                
                UpdateStatusLabel($"Zoom: {(_zoomLevel * 100):F0}%");
            }
        }

        private Vector2 ScreenToCanvasWithZoom(Vector2 screenPos, float zoom)
        {
            return new Vector2(
                (screenPos.X - _canvasCenter.X) / zoom,
                (screenPos.Y - _canvasCenter.Y) / zoom);
        }

        #endregion
    }
}
