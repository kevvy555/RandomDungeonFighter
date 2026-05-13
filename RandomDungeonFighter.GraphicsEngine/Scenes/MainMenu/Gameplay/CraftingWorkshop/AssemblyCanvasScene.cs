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
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Services;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop.CustomControls;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop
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
        private readonly IPartFabricationService _fabricationService;
        private readonly IAssemblyAnalysisService _analysisService;
        private readonly Character _character;

        // Callbacks
        private readonly Action<ItemInstance> _onItemComplete;
        private readonly Action _onBack;

        // Initial part definition
        private readonly PartAuthoringDefinition _initialPart;

        // Core item being built
        private ItemInstance _item;
        private BuilderContext _builderContext;
        private ValidationContext _validationContext;

        // Derived stats services (instantiated locally — no DI required)
        private readonly DerivedStatsService _derivedStatsService;
        private readonly MaterialAggregationService _materialAggregationService;

        // UI
        private UICanvas _canvas;
        private Label _statusLabel;
        private TextField _itemNameTextField;
        private Label _itemNameErrorLabel;
        private TextButton _finalizeBtn;
        private Table _partPickerPanel;
        private CheckBox _showAnchorsCheckbox;

        // Left panel part picker controls
        private SelectBox<string> _categorySelect;
        private Table _partPickerInlineArea;

        // Material picker state
        private InventoryTableComponent<MaterialSummary> _materialTableComponent;
        private MaterialSummary _selectedMaterialSummary;
        private Dictionary<string, DefinitionId> _materialLookup = new();

        // Part picker state
        private SelectBox<string> _partSelect;
        private Dictionary<string, PartAuthoringDefinition> _partPickerLookup = new();
        private PartAuthoringDefinition _selectedPickerPartDef;
        private Label _partPreviewLabel;
        private Image _partPreviewImage;
        private Label _partPickerErrorLabel;
        private PartCategory _currentPickerCategory;

        // Summary panel
        private Table _summaryPanel;
        // General Info
        private Label _sumNumParts;
        private Label _sumMaxTolerance;
        private Label _sumComplexityScore;
        private Label _sumInstabilityRisk;
        // Magic
        private Label _sumCurrentEnergy;
        private Label _sumMaxEnergy;
        private Label _sumInstabilityLevel;
        private Label _sumMagicDependentJoints;
        private Label _sumIsMagicDependent;
        private Label _sumPassiveDrainEstimate;
        private Label _sumMagicalAffinity;
        private Label _sumMagicalConductivity;
        private Label _sumInherentEssence;
        // Attributes
        private Label _sumDurability;
        private Label _sumDensity;
        private Label _sumStructuralStrength;
        private Label _sumFlexibility;
        private Label _sumDamagePotential;
        private Label _sumAttackSpeedFactor;
        private Label _sumEstDrainPerHit;
        private Label _sumEstPassiveDrainPerMin;
        // Quality
        private Label _sumAssemblyQuality;
        private Label _sumMaterialQuality;
        private Label _sumInstability;
        private Label _sumStability;
        // Weight
        private Label _sumTotalMass;
        private Label _sumCenterOfMass;
        private Label _sumRotationalInertia;
        private Label _sumHandlingDemand;
        // Encumbrance
        private Label _sumTotalCarriedMass;
        private Label _sumEncumbranceRatio;
        private Label _sumMovementSpeed;
        private Label _sumStaminaRegen;
        private Label _sumLifeforceRegen;
        // Lifecycle
        private Label _sumLifecycleState;
        // Analysis
        private Label _sumGravityStress;
        private Label _sumDesignLoadStress;
        private Label _sumStressHeadroom;
        private Label _sumStressRating;
        private Label _sumReinforcementCost;
        private Label _sumInstabilityRating;
        private Label _sumInstabilityHeadroom;
        // Event log
        private Label _sumEventLog;
        private readonly List<string> _eventLogEntries = new();

        // Collapsible section collapsed state
        private readonly Dictionary<string, bool> _sectionCollapsed = new();
        private Skin _summarySkin;
        private int _summaryColW;

        // Canvas rendering
        private CanvasElement _canvasElement;

        // Zoom state
        private float _zoomLevel = 1.0f;
        private const float MinZoom = 0.25f;
        private const float MaxZoom = 4.0f;
        private const float ZoomStep = 0.1f;

        // Mouse/drag state
        private bool _isDragging = false;
        private bool _isPanning = false;
        private Vector2 _panStartScreenPos;
        private Vector2 _panStartCanvasCenter;
        private EntityId _selectedPartId;
        private Vector2 _dragStartCanvasPos;
        private Dictionary<EntityId, Transform2D> _dragStartTransforms;
        private MouseState _previousMouseState;

        // Snap state
        private const double SnapDistance = 50.0;  // Max distance from cursor to anchor for snap detection
        private SnapCandidate _currentSnapCandidate;

        // Keyboard state
        private KeyboardState _previousKeyboardState;

        private bool _uiInitialized = false;

        public AssemblyCanvasScene(
            StubPartDefinitionService partService,
            IDefinitionStore definitionStore,
            IItemAssemblyService assemblyService,
            IAssemblyQueryService queryService,
            SnapBuilderFacade snapFacade,
            IValidationService validationService,
            IPartFabricationService fabricationService,
            IAssemblyAnalysisService analysisService,
            PartAuthoringDefinition initialPart,
            Character character,
            Action<ItemInstance> onItemComplete,
            Action onBack)
        {
            _partService = partService;
            _definitionStore = definitionStore;
            _assemblyService = assemblyService;
            _queryService = queryService;
            _snapFacade = snapFacade;
            _validationService = validationService;
            _fabricationService = fabricationService;
            _analysisService = analysisService;
            _initialPart = initialPart;
            _character = character;
            _onItemComplete = onItemComplete;
            _onBack = onBack;
            
            _selectedPartId = new EntityId(Guid.Empty);
            _materialAggregationService = new MaterialAggregationService();
            _derivedStatsService = new DerivedStatsService(_materialAggregationService);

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
            _previousKeyboardState = Keyboard.GetState();
            // DefaultRenderer is auto-added by Scene.Begin when no renderers are present.
            // All rendering (canvas + UI) happens in a single pass via the UICanvas.
        }

        public override void Begin()
        {
            base.Begin();

            if (!_uiInitialized)
            {
                CreateInitialItem();
                SetupUI();
                _uiInitialized = true;
            }
        }

        public override void Update()
        {
            base.Update();
            HandleMouseInput();
            HandleKeyboardInput();
        }

        private void HandleKeyboardInput()
        {
            var keyboardState = Keyboard.GetState();

            // Delete key — remove selected part
            if (keyboardState.IsKeyDown(Keys.Delete) && !_previousKeyboardState.IsKeyDown(Keys.Delete))
            {
                DeleteSelectedPart();
            }

            // R key — rotate selected part left (counter-clockwise) 1° per frame (continuous)
            if (keyboardState.IsKeyDown(Keys.R) && !_isDragging)
            {
                RotateSelectedPart(-1.0);
            }

            // T key — rotate selected part right (clockwise) 1° per frame (continuous)
            if (keyboardState.IsKeyDown(Keys.T) && !_isDragging)
            {
                RotateSelectedPart(1.0);
            }

            _previousKeyboardState = keyboardState;
        }

        private void DeleteSelectedPart()
        {
            if (_item == null || IsEmptyId(_selectedPartId))
                return;

            // Prevent deletion of the root part
            if (_selectedPartId == _item.RootPartId)
            {
                UpdateStatusLabel("Cannot delete root part");
                return;
            }

            if (!_item.Parts.TryGetValue(_selectedPartId, out var partToDelete))
                return;

            var partName = GetPartDisplayName(_selectedPartId);

            // Check if the part is connected (has any connections referencing it)
            var isConnected = _item.Connections.Any(c =>
                c.ParentPartId == _selectedPartId || c.ChildPartId == _selectedPartId);

            if (isConnected)
            {
                // Use the Core Engine Detach service which handles orphan detection and cleanup
                var result = _assemblyService.Detach(_item, _selectedPartId, _definitionStore, _validationService, _validationContext);
                _item = result.Item;
            }
            else
            {
                // Loose unconnected part — remove directly
                _item.Parts.Remove(_selectedPartId);
            }

            // Material refund — return the part's material to the character's resource chunks
            if (!string.IsNullOrEmpty(partToDelete.MaterialId.Value) && _character != null)
            {
                if (_definitionStore.TryGetPart(partToDelete.DefinitionId, out var partDef))
                {
                    var cost = Math.Max(1.0, partDef.DefaultWidth * partDef.DefaultHeight * 100.0);
                    var density = _definitionStore.TryGetMaterial(partToDelete.MaterialId, out var matDef)
                        ? matDef.BaseProps.Density : 1.0;
                    var refundChunk = ResourceChunkService.CreateFromMass(
                        partToDelete.MaterialId, cost, density,
                        purity: partToDelete.MQ / 100.0);
                    _character.AddResourceChunk(refundChunk);
                }
            }

            // Deselect and refresh
            _selectedPartId = _item.RootPartId;
            _canvasElement?.SetSelectedPart(_selectedPartId);
            _eventLogEntries.Add($"[Deleted] {partName} (materials refunded)");
            UpdateFinalizeButtonState();
            RefreshSummary();
            RefreshMaterialPicker();
            UpdateStatusLabel($"Deleted {partName}");
        }

        private void RotateSelectedPart(double degrees)
        {
            if (_item == null || IsEmptyId(_selectedPartId))
                return;

            if (!_item.Parts.TryGetValue(_selectedPartId, out var selectedPart))
                return;

            var pivot = new Vector2((float)selectedPart.Transform.X, (float)selectedPart.Transform.Y);
            var connectedParts = _queryService.GetConnectedParts(_item, _selectedPartId);

            foreach (var partId in connectedParts)
            {
                if (!_item.Parts.TryGetValue(partId, out var part))
                    continue;

                var t = part.Transform;
                if (partId == _selectedPartId)
                {
                    // Rotate in place
                    part.Transform2D = new Transform2D(t.X, t.Y, (t.RotationDeg + degrees) % 360, t.ScaleX, t.ScaleY);
                }
                else
                {
                    // Rotate around the pivot (selected part's origin)
                    var rad = MathHelper.ToRadians((float)degrees);
                    var cos = (float)Math.Cos(rad);
                    var sin = (float)Math.Sin(rad);
                    var dx = (float)t.X - pivot.X;
                    var dy = (float)t.Y - pivot.Y;
                    var newX = pivot.X + dx * cos - dy * sin;
                    var newY = pivot.Y + dx * sin + dy * cos;
                    part.Transform2D = new Transform2D(newX, newY, (t.RotationDeg + degrees) % 360, t.ScaleX, t.ScaleY);
                }
            }

            RefreshSummary();
            UpdateStatusLabel($"{GetPartDisplayName(_selectedPartId)} rotation: {selectedPart.Transform.RotationDeg:F0} deg");
        }

        private void CreateInitialItem()
        {
            if (_initialPart == null)
            {
                // No initial part — create a blank empty item so the canvas can load safely.
                // The user will add parts via the part picker.
                var blankItemId = EntityId.New();
                var emptyRootId = new EntityId(Guid.Empty);
                _item = new ItemInstance(
                    new SchemaVersion(1),
                    new DefinitionVersion("v1.0"),
                    blankItemId,
                    emptyRootId);
                Debug.Log("AssemblyCanvasScene: no initial part supplied – starting with empty canvas.");
                return;
            }

            // Create root PartInstance from definition
            var rootPartInstance = new ItemPartComponent(
                EntityId.New(),
                new DefinitionId(_initialPart.Id.Value),
                new DefinitionId(string.Empty), // No material assigned yet
                0, // MQ
                0, // AQ
                Transform3D.Identity,
                new DurabilityState(1.0), // Full durability
                new InstabilityState(0),  // No instability
                width: 1.0, height: 1.0, depth: 1.0);

            // Create ItemInstance with root part using Core service
            var result = _assemblyService.CreateEmptyItem(
                rootPartInstance,
                new SchemaVersion(1),
                new DefinitionVersion("v1.0"));

            _item = result.Item;
            _selectedPartId = rootPartInstance.PartId;
            
            Debug.Log("Created item with root part: " + _initialPart.DisplayName);
        }

        private const int PanelMargin = 10;
        private const int PanelGap = 8;
        private int _summaryPanelWidth;
        private int _leftPanelWidth;
        private int _leftPanelX;
        private int _canvasPanelX;
        private int _summaryPanelX;

        private void HandleMouseInput()
        {
            var mouseState = Mouse.GetState();
            var mousePos = new Vector2(mouseState.X, mouseState.Y);

            var canvasRect = _canvasElement?.CanvasRect ?? Rectangle.Empty;

            // Handle zoom with scroll wheel (when mouse is over canvas)
            if (canvasRect.Contains(mousePos))
            {
                var scrollDelta = mouseState.ScrollWheelValue - _previousMouseState.ScrollWheelValue;
                if (scrollDelta != 0)
                {
                    HandleZoom(scrollDelta, mousePos);
                }
            }

            if (!canvasRect.Contains(mousePos))
            {
                if (_isDragging)
                {
                    _isDragging = false;
                    _currentSnapCandidate = null;
                    _canvasElement?.SetSnapPreview(null);
                }
                if (_isPanning)
                    _isPanning = false;
                _previousMouseState = mouseState;
                return;
            }

            // ── Right-click pan ──────────────────────────────────────
            if (mouseState.RightButton == ButtonState.Pressed && _previousMouseState.RightButton == ButtonState.Released)
            {
                _isPanning = true;
                _panStartScreenPos = mousePos;
                _panStartCanvasCenter = _canvasElement?.CanvasCenter ?? Vector2.Zero;
            }

            if (_isPanning && mouseState.RightButton == ButtonState.Pressed && _canvasElement != null)
            {
                var delta = mousePos - _panStartScreenPos;
                _canvasElement.CanvasCenter = _panStartCanvasCenter + delta;
            }

            if (mouseState.RightButton == ButtonState.Released && _previousMouseState.RightButton == ButtonState.Pressed)
            {
                _isPanning = false;
            }

            // Mouse button pressed - start drag
            if (mouseState.LeftButton == ButtonState.Pressed && _previousMouseState.LeftButton == ButtonState.Released)
            {
                var canvasPos = ScreenToCanvas(mousePos);
                var clickedPartId = GetPartAtPosition(canvasPos);

                if (clickedPartId.HasValue)
                {
                    _selectedPartId = clickedPartId.Value;
                    _canvasElement?.SetSelectedPart(_selectedPartId);

                    _isDragging = true;
                    _dragStartCanvasPos = canvasPos;
                    _dragStartTransforms = new Dictionary<EntityId, Transform2D>();

                    // Store starting transforms for selected part and all connected parts
                    var connectedParts = _queryService.GetConnectedParts(_item, _selectedPartId);
                    foreach (var partId in connectedParts)
                    {
                        if (_item.Parts.TryGetValue(partId, out var connectedPart))
                        {
                            _dragStartTransforms[partId] = connectedPart.Transform2D;
                        }
                    }

                    UpdateStatusLabel($"Selected: {GetPartDisplayName(_selectedPartId)} (+{connectedParts.Count - 1} connected)");
                }
                else
                {
                    // Deselect
                    _selectedPartId = new EntityId(Guid.Empty);
                    _canvasElement?.SetSelectedPart(_selectedPartId);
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
                        part.Transform2D = new Transform2D(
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
                    _canvasElement?.SetSnapPreview(null);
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
                _canvasElement?.SetSnapPreview(null);
                return;
            }

            // Determine anchor kind based on the part being dragged
            var anchorKind = GetAnchorKindForPart(_selectedPartId);
            if (!anchorKind.HasValue)
            {
                _currentSnapCandidate = null;
                _canvasElement?.SetSnapPreview(null);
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
            _canvasElement?.SetSnapPreview(_currentSnapCandidate);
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
                _eventLogEntries.Add($"[Snapped] {GetPartDisplayName(_selectedPartId)} -> {GetPartDisplayName(_currentSnapCandidate.Slot.PartId)}");
                Debug.Log("Successfully attached part");
                UpdateFinalizeButtonState();
                RefreshSummary();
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

        private void AddPartToCanvas(PartAuthoringDefinition partDef, MaterialSummary materialSummary)
        {
            if (partDef == null)
                return;

            var materialId = materialSummary?.MaterialId ?? new DefinitionId(string.Empty);
            var materialMQ = materialSummary?.MQ ?? 0;

            // Material consumption — deduct mass from character's resource chunks
            if (_character != null && materialSummary != null && !string.IsNullOrEmpty(materialId.Value))
            {
                var materialCost = Math.Max(1.0, partDef.DefaultWidth * partDef.DefaultHeight * 100.0);
                if (materialSummary.TotalMass < materialCost)
                {
                    UpdateStatusLabel($"Insufficient material (need {materialCost:F1}, have {materialSummary.TotalMass:F1})");
                    return;
                }

                var consumed = _character.DeductChunkMass(materialId, materialCost);
                if (consumed < materialCost * 0.99)
                {
                    UpdateStatusLabel("Failed to deduct material");
                    return;
                }

                // Refresh material picker to show updated quantities
                RefreshMaterialPicker();
            }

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

            // Create new PartInstance via fabrication service
            var craftingAQ = (int)Math.Clamp(_character?.CraftingSkill ?? 0, 0, 100);
            var craftRequest = new CraftPartRequest(
                CrafterId: _character?.Id ?? new EntityId(Guid.Empty),
                PartDefId: new DefinitionId(partDef.Id.Value),
                PrimaryMaterialId: materialId,
                MaterialMQ: materialMQ,
                AdditionalChunkIds: Array.Empty<EntityId>(),
                StationItemId: null,
                OptionalMagicInfusionAmount: 0,
                BuildParameters: new PartBuildParameters(
                    new Transform2D(placementOffset.X, placementOffset.Y, 0, 1.0, 1.0),
                    Array.Empty<AnchorDefOverride>()));

            CraftPartResult craftResult;
            try
            {
                craftResult = _fabricationService.Craft(craftRequest, _definitionStore);
            }
            catch (InvalidOperationException ex)
            {
                UpdateStatusLabel(ex.Message);
                // Refund material on fabrication failure
                if (_character != null && materialSummary != null && !string.IsNullOrEmpty(materialId.Value))
                {
                    var materialCostRefund = Math.Max(1.0, partDef.DefaultWidth * partDef.DefaultHeight * 100.0);
                    var density = _definitionStore.TryGetMaterial(materialId, out var rMatDef)
                        ? rMatDef.BaseProps.Density : 1.0;
                    var refundChunk = ResourceChunkService.CreateFromMass(
                        materialId, materialCostRefund, density,
                        purity: materialMQ / 100.0);
                    _character.AddResourceChunk(refundChunk);
                    RefreshMaterialPicker();
                }
                return;
            }

            var newPart = craftResult.Part;
            // Override AQ with character's crafting skill (fabrication used MQ for AQ validation)
            newPart.AQ = craftingAQ;

            // Add to item (not connected yet - user must snap it)
            _item.Parts[newPart.PartId] = newPart;

            // Promote to root if the item has no valid root yet
            if (!_item.Parts.ContainsKey(_item.RootPartId))
                _item.RootPartId = newPart.PartId;

            // Select the newly added part
            _selectedPartId = newPart.PartId;
            _canvasElement?.SetSelectedPart(_selectedPartId);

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

            // Collect fabrication events into activity log
            foreach (var evt in craftResult.Events)
                _eventLogEntries.Add($"[{evt.EventType}] {string.Join(", ", evt.Data.Values)}");

            UpdateStatusLabel("Added " + partDef.DisplayName + " - drag to snap");
            UpdateFinalizeButtonState();
            RefreshSummary();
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
            var name = _itemNameTextField?.GetText()?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(name))
            {
                _itemNameErrorLabel?.SetText("Name is required.");
                return;
            }

            if (_item.LifecycleState == ItemLifecycleState.Invalid ||
                _item.LifecycleState == ItemLifecycleState.Broken)
            {
                UpdateStatusLabel($"Cannot finalize: item is {_item.LifecycleState}");
                return;
            }

            _itemNameErrorLabel?.SetText("");

            var result = _assemblyService.Finalize(_item, _definitionStore, _validationService, _validationContext);

            if (result.Validation.IsValid)
            {
                _item.Name = name;
                _eventLogEntries.Add($"[Finalized] \"{name}\" ({_item.Parts.Count} parts)");
                UpdateStatusLabel("Item finalized!");
                _onItemComplete?.Invoke(_item);
            }
            else
            {
                var issues = string.Join(", ", result.Validation.Violations.Select(v => v.Message));
                _eventLogEntries.Add($"[Finalize Failed] {issues}");
                UpdateStatusLabel("Cannot finalize: " + issues);
            }
        }

        private bool IsEmptyId(EntityId id)
        {
            return id.Value == Guid.Empty;
        }

        private void RefreshMaterialPicker()
        {
            if (_materialTableComponent == null || _character == null)
                return;

            var summaries = _character.GetMaterialSummaries()
                .Where(s => s.TotalMass > 0).ToList();

            // Filter by AllowedMaterialCategories of the currently selected part
            var allowed = _selectedPickerPartDef?.AllowedMaterialCategories;
            if (allowed != null)
            {
                summaries = summaries.Where(s =>
                    _definitionStore.TryGetMaterial(s.MaterialId, out var matDef) &&
                    allowed.Contains(matDef.Category)).ToList();
            }

            _materialTableComponent.SetItems(summaries);

            // Clear selection if the previously selected material is no longer available
            if (_selectedMaterialSummary != null)
            {
                var stillExists = summaries.Any(s =>
                    s.MaterialId == _selectedMaterialSummary.MaterialId &&
                    s.TotalMass > 0);
                if (!stillExists)
                    _selectedMaterialSummary = null;
            }
        }

        #region UI Setup

        private void SetupUI()
        {
            var uiEntity = CreateEntity("ui");
            _canvas = uiEntity.AddComponent(new UICanvas());
            _canvas.IsFullScreen = false;

            var skin = CustomSkinHelper.CreateGameSkin(Content);
            var stage = _canvas.Stage;

            var screenW = (int)Screen.Size.X;
            var screenH = (int)Screen.Size.Y;

            // Layout: 25% left | 37.5% canvas | 37.5% summary
            var totalGap = PanelMargin * 2 + PanelGap * 2;
            var usable = screenW - totalGap;
            _leftPanelWidth    = (int)(usable * 0.25);
            var canvasW        = (int)(usable * 0.375);
            _summaryPanelWidth = usable - _leftPanelWidth - canvasW;
            _leftPanelX        = PanelMargin;
            _canvasPanelX      = _leftPanelX + _leftPanelWidth + PanelGap;
            _summaryPanelX     = _canvasPanelX + canvasW + PanelGap;

            CreateLeftPanel(stage, skin);
            CreateCanvasColumn(stage, canvasW, screenH);
            CreateSummaryPanel(stage, skin);
        }

        private void CreateCanvasColumn(Stage stage, int canvasW, int screenH)
        {
            // Middle column: the interactive canvas element inside a container
            var canvasContainer = new Table();
            canvasContainer.SetSize(canvasW, screenH - 20);
            canvasContainer.SetPosition(_canvasPanelX, 10);
            canvasContainer.Top().Left();
            canvasContainer.Clip = true;

            _canvasElement = new CanvasElement(_item, _definitionStore);
            _canvasElement.SetSelectedPart(_selectedPartId);
            canvasContainer.Add(_canvasElement).Expand().Fill();

            stage.AddElement(canvasContainer);
        }

        private void CreateLeftPanel(Stage stage, Skin skin)
        {
            // Outer container with fixed position, opaque background, and clipping
            var outerPanel = new Table();
            outerPanel.SetSize(_leftPanelWidth, Screen.Height - 20);
            outerPanel.SetPosition(_leftPanelX, 10);
            outerPanel.SetBackground(new PrimitiveDrawable(new Color(28, 33, 38)));
            outerPanel.Top().Left();
            outerPanel.Clip = true;
            stage.AddElement(outerPanel);

            // Inner content table (can grow taller than screen)
            var leftPanel = new Table();
            leftPanel.Top().Left();
            leftPanel.Pad(5);

            var btnStyle = skin.Get<TextButtonStyle>().Clone();
            btnStyle.FontScaleX = 1.2f;
            btnStyle.FontScaleY = 1.2f;

            // Reduce the minimum width on all 9-slice drawables so buttons can shrink
            // to fit 3-across inside the narrow left panel.
            ReduceDrawableMinWidth(btnStyle.Up, 10);
            ReduceDrawableMinWidth(btnStyle.Down, 10);
            ReduceDrawableMinWidth(btnStyle.Over, 10);
            ReduceDrawableMinWidth(btnStyle.Checked, 10);
            ReduceDrawableMinWidth(btnStyle.CheckedOver, 10);
            ReduceDrawableMinWidth(btnStyle.Disabled, 10);

            var innerW = _leftPanelWidth - 20;

            // ── Action buttons (side-by-side) ────────────────────────────
            var buttonRow = new Table();

            var saveBtn = new TextButton("Save", btnStyle);
            saveBtn.SetDisabled(true);
            buttonRow.Add(saveBtn).Expand().Fill().Height(46).SetPadRight(4);

            _finalizeBtn = new TextButton("Create", btnStyle);
            _finalizeBtn.SetDisabled(true);
            _finalizeBtn.OnClicked += _ => OnFinalizeItem();
            buttonRow.Add(_finalizeBtn).Expand().Fill().Height(46).SetPadRight(4);

            var backBtn = new TextButton("Back", btnStyle);
            backBtn.OnClicked += _ => _onBack();
            buttonRow.Add(backBtn).Expand().Fill().Height(46);

            leftPanel.Add(buttonRow).Width(innerW);
            leftPanel.Row().SetPadTop(14);

            AddDivider(leftPanel);
            leftPanel.Row().SetPadTop(14);

            // ── Item name ─────────────────────────────────────────────
            leftPanel.Add(new Label("Item Name:", skin)).Left();
            leftPanel.Row().SetPadTop(4);

            var textFieldStyle = skin.Get<TextFieldStyle>();
            _itemNameTextField = new TextField("", textFieldStyle);
            _itemNameTextField.SetMaxLength(64);
            leftPanel.Add(_itemNameTextField).Width(innerW).Height(38);
            leftPanel.Row().SetPadTop(3);

            _itemNameErrorLabel = new Label("", skin);
            _itemNameErrorLabel.SetColor(Color.Red);
            leftPanel.Add(_itemNameErrorLabel).Left();
            leftPanel.Row().SetPadTop(14);

            AddDivider(leftPanel);
            leftPanel.Row().SetPadTop(14);

            // ── Status ────────────────────────────────────────────────
            _statusLabel = new Label("Ready to build!", skin);
            _statusLabel.SetFontScale(1.1f);
            leftPanel.Add(_statusLabel).Left().SetMaxWidth(innerW);
            leftPanel.Row().SetPadTop(14);

            AddDivider(leftPanel);
            leftPanel.Row().SetPadTop(14);

            // ── Show Anchors checkbox ─────────────────────────────────
            _showAnchorsCheckbox = new CheckBox("Show Anchor Points", skin);
            _showAnchorsCheckbox.IsChecked = true;
            _showAnchorsCheckbox.OnChanged += isChecked => _canvasElement?.SetShowAnchors(isChecked);
            leftPanel.Add(_showAnchorsCheckbox).Left();
            leftPanel.Row().SetPadTop(14);

            AddDivider(leftPanel);
            leftPanel.Row().SetPadTop(14);

            // ── Add Part section (label + dropdown inline) ──────────────
            var addPartRow = new Table();
            addPartRow.Add(new Label("Add Part:", skin)).Left().SetPadRight(8);

            var categories = new List<string> { "(Select Category)", "Structural", "Finishing", "Augment" };
            _categorySelect = new SelectBox<string>(skin);
            _categorySelect.SetItems(categories);
            _categorySelect.SetSelected("(Select Category)");
            _categorySelect.SetMaxListCount(6);
            addPartRow.Add(_categorySelect).SetExpandX().SetFillX().SetMaxWidth(innerW - 100).Height(40);

            leftPanel.Add(addPartRow).Width(innerW);
            leftPanel.Row().SetPadTop(10);

            // ── Inline part picker area (shown/hidden by dropdown) ────
            _partPickerInlineArea = new Table();
            _partPickerInlineArea.Top().Left();
            leftPanel.Add(_partPickerInlineArea).Width(innerW).Expand().Fill().Top().Left();

            _categorySelect.OnChanged += catName =>
            {
                if (catName == "Structural")       ShowPartPickerInline(PartCategory.Structural, skin, innerW);
                else if (catName == "Finishing")   ShowPartPickerInline(PartCategory.Finishing,  skin, innerW);
                else if (catName == "Augment")     ShowPartPickerInline(PartCategory.Augment,    skin, innerW);
                else                               HidePartPickerInline();
            };

            // Add leftPanel directly to outerPanel (no ScrollPane — everything must fit on screen)
            outerPanel.Add(leftPanel).Expand().Fill();
        }

        private void HidePartPickerInline()
        {
            _partPickerInlineArea?.ClearChildren();
            _partSelect = null;
            _partPreviewLabel = null;
            _partPreviewImage = null;
            _partPickerErrorLabel = null;
            _materialTableComponent = null;
            _selectedMaterialSummary = null;
        }

        private void AddDivider(Table panel)
        {
            var divider = new Container();
            divider.SetBackground(new PrimitiveDrawable(Color.Gray));
            panel.Add(divider).SetFillX().Height(2);
        }

        private static void ReduceDrawableMinWidth(object drawable, float minWidth)
        {
            if (drawable is NinePatchDrawable npd)
                npd.MinWidth = minWidth;
            else if (drawable is PrimitiveDrawable pd)
                pd.MinWidth = minWidth;
        }

        private void ShowPartPickerInline(PartCategory category, Skin skin, int innerW)
        {
            var availableParts = _partService.GetPartsByCategory(category);
            if (availableParts.Count == 0)
            {
                UpdateStatusLabel("No " + category + " parts available!");
                HidePartPickerInline();
                return;
            }

            _currentPickerCategory = category;
            _partPickerInlineArea.ClearChildren();
            _partPickerInlineArea.Top().Left();

            // ── Part label + dropdown (inline) ───────────────────────
            var partRow = new Table();
            var partLabel = new Label("Part:", skin);
            partLabel.SetFontScale(1.2f);
            partRow.Add(partLabel).Left().SetPadRight(8);

            _partPickerLookup.Clear();
            var partNames = new List<string> { "(Select Part)" };
            foreach (var p in availableParts)
            {
                partNames.Add(p.DisplayName);
                _partPickerLookup[p.DisplayName] = p;
            }

            _partSelect = new SelectBox<string>(skin);
            _partSelect.SetItems(partNames);
            _partSelect.SetSelected("(Select Part)");
            _partSelect.SetMaxListCount(8);
            partRow.Add(_partSelect).SetExpandX().SetFillX().SetMaxWidth(innerW - 80).Height(40);

            _partPickerInlineArea.Add(partRow).Width(innerW);
            _partPickerInlineArea.Row().SetPadTop(8);

            // ── Preview area: image + details side-by-side ───────────
            var previewRow = new Table();
            previewRow.Left();

            _partPreviewImage = new Image();
            _partPreviewImage.SetVisible(false);
            previewRow.Add(_partPreviewImage).Width(80).Height(80).Left().Top().SetPadRight(8);

            _partPreviewLabel = new Label("No part selected", skin);
            _partPreviewLabel.SetFontScale(1.0f);
            _partPreviewLabel.SetColor(Color.LightGray);
            _partPreviewLabel.SetWrap(true);
            previewRow.Add(_partPreviewLabel).SetExpandX().SetFillX().Left().Top();

            _partPickerInlineArea.Add(previewRow).SetFillX();
            _partPickerInlineArea.Row().SetPadTop(8);

            // Wire up part selection -> update preview
            _partSelect.OnChanged += selectedPartName =>
            {
                _partPickerErrorLabel?.SetText("");
                if (_partPickerLookup.TryGetValue(selectedPartName ?? "", out var selectedDef))
                {
                    _selectedPickerPartDef = selectedDef;
                    var materialCost = Math.Max(1.0, selectedDef.DefaultWidth * selectedDef.DefaultHeight * 100.0);
                    var previewText = $"{selectedDef.DisplayName}\nCategory: {selectedDef.Category}\nSize: {selectedDef.DefaultWidth:F2}x{selectedDef.DefaultHeight:F2} m\nAnchors: {selectedDef.Anchors.Count}\nMaterial Cost: {materialCost:F1}";
                    _partPreviewLabel?.SetText(previewText);

                    // Filter material list by allowed categories for this part
                    RefreshMaterialPicker();

                    if (selectedDef.DefaultSprite != null && !string.IsNullOrEmpty(selectedDef.DefaultSprite.AssetPath))
                    {
                        try
                        {
                            var texture = Content.LoadTexture(selectedDef.DefaultSprite.AssetPath);
                            if (texture != null)
                            {
                                _partPreviewImage?.SetDrawable(new SpriteDrawable(texture));
                                _partPreviewImage?.SetVisible(true);
                            }
                            else
                            {
                                _partPreviewImage?.SetVisible(false);
                            }
                        }
                        catch
                        {
                            _partPreviewImage?.SetVisible(false);
                        }
                    }
                    else
                    {
                        _partPreviewImage?.SetVisible(false);
                    }
                }
                else
                {
                    _selectedPickerPartDef = null;
                    _partPreviewLabel?.SetText("No part selected");
                    _partPreviewImage?.SetVisible(false);
                    RefreshMaterialPicker();
                }
            };

            // ── Material label ───────────────────────────────────────
            var materialLabel = new Label("Material:", skin);
            materialLabel.SetFontScale(1.2f);
            _partPickerInlineArea.Add(materialLabel).Left();
            _partPickerInlineArea.Row().SetPadTop(4);

            // ── Material inventory table (Build before SetItems) ─────
            _selectedMaterialSummary = null;
            var gameSkin = CustomSkinHelper.CreateGameSkin(Core.Content);
            var materialColumns = new ColumnDefinition<MaterialSummary>[]
            {
                new("Name", 80,
                    s => _definitionStore.TryGetMaterial(s.MaterialId, out var d) ? d.DisplayName : s.MaterialId.Value,
                    s => _definitionStore.TryGetMaterial(s.MaterialId, out var d) ? (IComparable)d.DisplayName : s.MaterialId.Value),
                new("Volume", 52, s => PhysicalQuantityFormatter.FormatVolumeM3(s.TotalVolume), s => (IComparable)s.TotalVolume),
                new("Weight", 52, s => PhysicalQuantityFormatter.FormatMassKg(s.TotalMass), s => (IComparable)s.TotalMass),
                new("MQ",  30, s => s.MQ.ToString(),     s => (IComparable)s.MQ),
            };
            _materialTableComponent = new InventoryTableComponent<MaterialSummary>(
                materialColumns, gameSkin,
                (s, text) => string.IsNullOrEmpty(text)
                    || (_definitionStore.TryGetMaterial(s.MaterialId, out var d) && d.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase)));
            _materialTableComponent.OnItemSelected += summary =>
            {
                _selectedMaterialSummary = summary;
                _partPickerErrorLabel?.SetText("");
            };

            // Build first so _tableContainer exists, then populate items
            var materialTable = _materialTableComponent.Build();

            var summaries = _character?.GetMaterialSummaries()
                .Where(s => s.TotalMass > 0).ToList()
                ?? new List<MaterialSummary>();
            _materialTableComponent.SetItems(summaries);

            _partPickerInlineArea.Add(materialTable).SetFillX().Expand().Fill();
            _partPickerInlineArea.Row().SetPadTop(6);

            // Error label
            _partPickerErrorLabel = new Label("", skin);
            _partPickerErrorLabel.SetColor(Color.Red);
            _partPickerErrorLabel.SetWrap(true);
            _partPickerInlineArea.Add(_partPickerErrorLabel).SetFillX().Left();
            _partPickerInlineArea.Row().SetPadTop(6);

            // Add button
            var addBtnStyle = skin.Get<TextButtonStyle>().Clone();
            addBtnStyle.FontScaleX = 1.2f;
            addBtnStyle.FontScaleY = 1.2f;
            ReduceDrawableMinWidth(addBtnStyle.Up, 10);
            ReduceDrawableMinWidth(addBtnStyle.Down, 10);
            ReduceDrawableMinWidth(addBtnStyle.Over, 10);
            ReduceDrawableMinWidth(addBtnStyle.Checked, 10);
            ReduceDrawableMinWidth(addBtnStyle.CheckedOver, 10);
            ReduceDrawableMinWidth(addBtnStyle.Disabled, 10);

            var addBtn = new TextButton("Add Part", addBtnStyle);
            addBtn.OnClicked += _ =>
            {
                var selectedPartName = _partSelect?.GetSelected() ?? "";
                var partValid = _partPickerLookup.TryGetValue(selectedPartName, out var partDef);
                var materialValid = _selectedMaterialSummary != null
                                    && !string.IsNullOrEmpty(_selectedMaterialSummary.MaterialId.Value);

                if (!partValid || !materialValid)
                {
                    _partPickerErrorLabel?.SetText("Part and Material must be selected.");
                    return;
                }

                // Capture full material summary before ClosePartPicker nullifies _selectedMaterialSummary
                var capturedSummary = _selectedMaterialSummary;
                ClosePartPicker();
                AddPartToCanvas(partDef, capturedSummary);
            };
            _partPickerInlineArea.Add(addBtn).SetFillX().Height(50);

            UpdateStatusLabel("Select a " + category + " part to add");
        }



        private void ClosePartPicker()
        {
            _categorySelect?.SetSelected("(Select Category)");
            HidePartPickerInline();
            UpdateStatusLabel("Ready to build!");
        }

        private void CreateSummaryPanel(Stage stage, Skin skin)
        {
            _summarySkin = skin;

            // Outer container with fixed position and background
            var outerPanel = new Table();
            outerPanel.SetSize(_summaryPanelWidth, Screen.Height - 20);
            outerPanel.SetPosition(_summaryPanelX, 10);
            outerPanel.SetBackground(new PrimitiveDrawable(new Color(28, 33, 38)));
            outerPanel.Top().Left();
            stage.AddElement(outerPanel);

            // Inner content table that can grow beyond visible area
            _summaryPanel = new Table();
            _summaryPanel.Top().Left();
            _summaryPanel.Pad(10);

            // Column widths: name col and value col each get exactly half the inner width
            var innerW = _summaryPanelWidth - 20;
            _summaryColW = innerW / 2;

            // Build initial content
            RebuildSummaryContent();

            // Wrap content in a scroll pane
            var scrollPane = new ScrollPane(_summaryPanel, skin);
            scrollPane.SetScrollingDisabled(true, false);
            scrollPane.SetFadeScrollBars(false);
            outerPanel.Add(scrollPane).Expand().Fill();
        }

        private bool IsSectionCollapsed(string section)
        {
            return _sectionCollapsed.TryGetValue(section, out var c) && c;
        }

        private void ToggleSection(string section)
        {
            _sectionCollapsed[section] = !IsSectionCollapsed(section);
            RebuildSummaryContent();
            RefreshSummary();
        }

        private void RebuildSummaryContent()
        {
            _summaryPanel.ClearChildren();

            var skin = _summarySkin;
            var colW = _summaryColW;

            // ── Local helpers ─────────────────────────────────────────

            void SectionHeader(string title, string sectionKey)
            {
                var headerBtn = new TextButton(title, skin);
                headerBtn.GetLabel().SetFontScale(1.15f);
                headerBtn.GetLabel().SetColor(Color.Yellow);
                headerBtn.SetBackground(new PrimitiveDrawable(new Color(40, 46, 52)));

                headerBtn.OnClicked += _ => ToggleSection(sectionKey);

                _summaryPanel.Add(headerBtn).SetFillX().Height(60).SetColspan(2);
                _summaryPanel.Row().SetPadTop(3);
            }

            Label SummaryRow(string fieldName)
            {
                var rowTable = new Table();
                rowTable.Left();

                var nameLabel = new Label(fieldName + ":", skin);
                nameLabel.SetColor(Color.LightGray);
                rowTable.Add(nameLabel).Width(colW).Left();

                var valLabel = new Label("-", skin);
                valLabel.SetColor(Color.White);
                rowTable.Add(valLabel).Width(colW).Right();

                _summaryPanel.Add(rowTable).SetFillX().SetColspan(2);
                _summaryPanel.Row().SetPadTop(1);

                return valLabel;
            }

            // ── Title ─────────────────────────────────────────────────
            var title = new Label("Item Summary", skin);
            title.SetFontScale(1.4f);
            _summaryPanel.Add(title).Left().SetColspan(2);
            _summaryPanel.Row().SetPadTop(8);

            // ── General Info ─────────────────────────────────────────
            SectionHeader("General Info", "general");
            if (!IsSectionCollapsed("general"))
            {
                _sumNumParts        = SummaryRow("Parts");
                _sumLifecycleState  = SummaryRow("State");
                _sumMaxTolerance    = SummaryRow("Max Tolerance");
                _sumComplexityScore = SummaryRow("Complexity");
                _sumInstabilityRisk = SummaryRow("Instability Risk");
            }

            // ── Magic ─────────────────────────────────────────────────
            SectionHeader("Magic", "magic");
            if (!IsSectionCollapsed("magic"))
            {
                _sumCurrentEnergy        = SummaryRow("Current Energy");
                _sumMaxEnergy            = SummaryRow("Max Energy");
                _sumInstabilityLevel     = SummaryRow("Instability Level");
                _sumMagicDependentJoints = SummaryRow("Magic Dep. Joints");
                _sumIsMagicDependent     = SummaryRow("Magic Dependent");
                _sumPassiveDrainEstimate = SummaryRow("Passive Drain/Min");
                _sumMagicalAffinity      = SummaryRow("Magical Affinity");
                _sumMagicalConductivity  = SummaryRow("Conductivity");
                _sumInherentEssence      = SummaryRow("Inherent Essence");
            }

            // ── Attributes ───────────────────────────────────────────
            SectionHeader("Attributes", "attributes");
            if (!IsSectionCollapsed("attributes"))
            {
                _sumDurability         = SummaryRow("Durability");
                _sumDensity            = SummaryRow("Density");
                _sumStructuralStrength = SummaryRow("Str. Strength");
                _sumFlexibility        = SummaryRow("Flexibility");
                _sumDamagePotential    = SummaryRow("Damage Potential");
                _sumAttackSpeedFactor  = SummaryRow("Attack Speed");
                _sumEstDrainPerHit     = SummaryRow("Est. Drain/Hit");
                _sumEstPassiveDrainPerMin = SummaryRow("Est. Passive Drain");
            }

            // ── Quality ──────────────────────────────────────────────
            SectionHeader("Quality", "quality");
            if (!IsSectionCollapsed("quality"))
            {
                _sumAssemblyQuality = SummaryRow("Assembly Quality");
                _sumMaterialQuality = SummaryRow("Material Quality");
                _sumInstability     = SummaryRow("Instability");
                _sumStability       = SummaryRow("Stability");
            }

            // ── Weight ───────────────────────────────────────────────
            SectionHeader("Weight", "weight");
            if (!IsSectionCollapsed("weight"))
            {
                _sumTotalMass         = SummaryRow("Total Mass");
                _sumCenterOfMass      = SummaryRow("Center of Mass");
                _sumRotationalInertia = SummaryRow("Rot. Inertia");
                _sumHandlingDemand    = SummaryRow("Handling Demand");
            }

            // ── Encumbrance ──────────────────────────────────────────
            SectionHeader("Encumbrance", "encumbrance");
            if (!IsSectionCollapsed("encumbrance"))
            {
                _sumTotalCarriedMass = SummaryRow("Carried Mass");
                _sumEncumbranceRatio = SummaryRow("Encumbrance");
                _sumMovementSpeed    = SummaryRow("Movement Speed");
                _sumStaminaRegen     = SummaryRow("Stamina Regen");
                _sumLifeforceRegen   = SummaryRow("Lifeforce Regen");
            }

            // ── Design Analysis ──────────────────────────────────────
            SectionHeader("Design Analysis", "analysis");
            if (!IsSectionCollapsed("analysis"))
            {
                _sumGravityStress       = SummaryRow("Gravity Stress");
                _sumDesignLoadStress    = SummaryRow("Design Load");
                _sumStressHeadroom      = SummaryRow("Stress Headroom");
                _sumStressRating        = SummaryRow("Stress Rating");
                _sumReinforcementCost   = SummaryRow("Reinf. Cost/Hit");
                _sumInstabilityRating   = SummaryRow("Instab. Rating");
                _sumInstabilityHeadroom = SummaryRow("Instab. Headroom");
            }

            // ── Activity Log ─────────────────────────────────────────
            SectionHeader("Activity Log", "activitylog");
            if (!IsSectionCollapsed("activitylog"))
            {
                _sumEventLog = new Label("", skin);
                _sumEventLog.SetFontScale(0.9f);
                _sumEventLog.SetColor(Color.LightGray);
                _sumEventLog.SetWrap(true);
                _summaryPanel.Add(_sumEventLog).SetFillX().SetColspan(2).Left();
                _summaryPanel.Row().SetPadTop(2);
            }
        }

        #endregion

        #region Summary Refresh

        private void RefreshSummary()
        {
            if (_item == null) return;

            // ── General Info ─────────────────────────────────────────
            _sumNumParts?.SetText(_item.Parts.Count.ToString());
            _sumMaxTolerance?.SetText(_item.StressState.MaxTolerance.ToString("F1"));

            ItemDerivedStats derived = null;
            try { derived = _derivedStatsService.ComputeItem(_item, null, _definitionStore); }
            catch { /* definition store may be incomplete during draft */ }

            if (derived != null)
            {
                _sumComplexityScore?.SetText(derived.ComplexityScore.ToString());
                _sumInstabilityRisk?.SetText(derived.InstabilityRiskIndicator.ToString());

                // Weight
                _sumTotalMass?.SetText(derived.TotalMass.ToString("F3"));
                _sumCenterOfMass?.SetText($"({derived.CenterOfMassX:F1}, {derived.CenterOfMassY:F1})");
                _sumRotationalInertia?.SetText(derived.RotationalInertia.ToString("F2"));
                _sumHandlingDemand?.SetText(derived.HandlingDemand.ToString("F2"));

                // Item-level attributes
                _sumDamagePotential?.SetText(derived.DamagePotential.ToString("F2"));
                _sumAttackSpeedFactor?.SetText(derived.AttackSpeedFactor.ToString("F3"));
                _sumEstDrainPerHit?.SetText(derived.EstimatedLifeforceDrainPerHit.ToString("F3"));
                _sumEstPassiveDrainPerMin?.SetText(derived.EstimatedPassiveDrainPerMinute.ToString("F3"));

                // Per-part averages from material aggregation
                double totalDensity = 0, totalStrength = 0, totalDur = 0, totalFlex = 0;
                double totalAffinity = 0, totalConductivity = 0, totalStability = 0, totalEssence = 0;
                double totalMQ = 0, totalAQ = 0, totalInstab = 0;
                int partCount = _item.Parts.Count;

                foreach (var part in _item.Parts.Values)
                {
                    try
                    {
                        var agg = _materialAggregationService.AggregateForPart(part, null, _definitionStore);
                        totalDensity      += agg.Effective.Density;
                        totalStrength     += agg.Effective.StructuralStrength;
                        totalDur          += agg.Effective.Durability;
                        totalFlex         += agg.Effective.Flexibility;
                        totalAffinity     += agg.Effective.MagicalAffinity;
                        totalConductivity += agg.Effective.MagicalConductivity;
                        totalStability    += agg.Effective.Stability;
                        totalEssence      += agg.Effective.InherentEssence;
                    }
                    catch { /* skip parts with unresolvable materials */ }

                    totalMQ     += part.MQ;
                    totalAQ     += part.AQ;
                    totalInstab += part.Instability.Current;
                }

                if (partCount > 0)
                {
                    double avg(double sum) => sum / partCount;
                    _sumDensity?.SetText(avg(totalDensity).ToString("F3"));
                    _sumStructuralStrength?.SetText(avg(totalStrength).ToString("F2"));
                    _sumDurability?.SetText(avg(totalDur).ToString("F2"));
                    _sumFlexibility?.SetText(avg(totalFlex).ToString("F3"));
                    _sumMagicalAffinity?.SetText(avg(totalAffinity).ToString("F3"));
                    _sumMagicalConductivity?.SetText(avg(totalConductivity).ToString("F3"));
                    _sumStability?.SetText(avg(totalStability).ToString("F3"));
                    _sumInherentEssence?.SetText(avg(totalEssence).ToString("F3"));
                    _sumMaterialQuality?.SetText(avg(totalMQ).ToString("F1"));
                    _sumAssemblyQuality?.SetText(avg(totalAQ).ToString("F1"));
                    _sumInstability?.SetText(avg(totalInstab).ToString("F1"));
                }

                // Encumbrance (character-based)
                if (_character != null)
                {
                    try
                    {
                        var enc = _derivedStatsService.ComputeEncumbrance(_character, new[] { _item }, _definitionStore);
                        _sumTotalCarriedMass?.SetText(enc.TotalCarriedMass.ToString("F3"));
                        _sumEncumbranceRatio?.SetText((enc.EncumbranceRatio * 100).ToString("F1") + "%");
                        _sumMovementSpeed?.SetText((enc.MovementSpeedMultiplier * 100).ToString("F1") + "%");
                        _sumStaminaRegen?.SetText((enc.StaminaRegenMultiplier * 100).ToString("F1") + "%");
                        _sumLifeforceRegen?.SetText((enc.LifeforceRegenMultiplier * 100).ToString("F1") + "%");
                    }
                    catch { /* skip if character data incomplete */ }
                }
            }

            // Magic state — direct from instance
            _sumCurrentEnergy?.SetText(_item.MagicState.CurrentEnergy.ToString("F1"));
            _sumMaxEnergy?.SetText(_item.MagicState.MaxEnergy.ToString("F1"));
            _sumInstabilityLevel?.SetText((_item.MagicState.InstabilityLevel * 100).ToString("F1") + "%");
            _sumMagicDependentJoints?.SetText(_item.MagicState.MagicDependentJoints.Count.ToString());
            _sumIsMagicDependent?.SetText(_item.MagicState.IsMagicDependent ? "Yes" : "No");
            _sumPassiveDrainEstimate?.SetText(_item.MagicState.PassiveDrainPerMinuteEstimate.ToString("F3"));

            // Lifecycle state
            _sumLifecycleState?.SetText(_item.LifecycleState.ToString());
            if (_sumLifecycleState != null)
            {
                _sumLifecycleState.SetColor(_item.LifecycleState switch
                {
                    ItemLifecycleState.Draft => Color.Yellow,
                    ItemLifecycleState.Finalized => Color.LimeGreen,
                    ItemLifecycleState.Invalid => Color.OrangeRed,
                    ItemLifecycleState.Broken => Color.Red,
                    _ => Color.White
                });
            }

            // Activity log
            if (_sumEventLog != null && _eventLogEntries.Count > 0)
            {
                var recentEntries = _eventLogEntries.Count > 10
                    ? _eventLogEntries.GetRange(_eventLogEntries.Count - 10, 10)
                    : _eventLogEntries;
                _sumEventLog.SetText(string.Join("\n", recentEntries));
            }

            // Design analysis
            if (_analysisService != null && _item.Parts.Count > 0)
            {
                try
                {
                    var analysis = _analysisService.Analyze(_item, _character, _definitionStore);

                    _sumGravityStress?.SetText(analysis.GravityStress.ToString("F2"));
                    _sumDesignLoadStress?.SetText(analysis.DesignLoadStress.ToString("F2"));
                    _sumStressHeadroom?.SetText(analysis.StressHeadroom.ToString("F2"));
                    _sumStressRating?.SetText(analysis.StressRating);
                    if (_sumStressRating != null)
                    {
                        _sumStressRating.SetColor(analysis.StressRating switch
                        {
                            "FAIL" => Color.Red,
                            "High" => Color.OrangeRed,
                            "Moderate" => Color.Yellow,
                            _ => Color.LimeGreen
                        });
                    }

                    _sumReinforcementCost?.SetText(analysis.EstimatedReinforcementCostPerHit.ToString("F3"));
                    _sumInstabilityRating?.SetText(analysis.InstabilityRating);
                    if (_sumInstabilityRating != null)
                    {
                        _sumInstabilityRating.SetColor(analysis.InstabilityRating switch
                        {
                            "COLLAPSE" => Color.Red,
                            "CRITICAL" => Color.OrangeRed,
                            "Elevated" => Color.Yellow,
                            _ => Color.LimeGreen
                        });
                    }

                    _sumInstabilityHeadroom?.SetText(analysis.InstabilityHeadroom.ToString("F1"));
                }
                catch { /* analysis may fail during incomplete draft */ }
            }
        }
        #endregion

        #region Part Manipulation

        private Vector2 ScreenToCanvas(Vector2 screenPos)
        {
            if (_canvasElement != null)
                return _canvasElement.ScreenToCanvas(screenPos);

            return Vector2.Zero;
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
            if (Math.Abs(_zoomLevel - oldZoom) > 0.001f && _canvasElement != null)
            {
                var canvasCenter = _canvasElement.CanvasCenter;

                // Get mouse position in canvas space before zoom
                var mouseCanvasBefore = new Vector2(
                    (mouseScreenPos.X - canvasCenter.X) / oldZoom,
                    (mouseScreenPos.Y - canvasCenter.Y) / oldZoom);

                // Get mouse position in canvas space after zoom
                var mouseCanvasAfter = new Vector2(
                    (mouseScreenPos.X - canvasCenter.X) / _zoomLevel,
                    (mouseScreenPos.Y - canvasCenter.Y) / _zoomLevel);

                // Adjust center to keep mouse position stable
                var delta = mouseCanvasAfter - mouseCanvasBefore;
                _canvasElement.CanvasCenter = new Vector2(
                    canvasCenter.X + delta.X * _zoomLevel,
                    canvasCenter.Y + delta.Y * _zoomLevel);

                _canvasElement.SetZoom(_zoomLevel);

                UpdateStatusLabel($"Zoom: {(_zoomLevel * 100):F0}%");
            }
        }

        #endregion
    }
}
