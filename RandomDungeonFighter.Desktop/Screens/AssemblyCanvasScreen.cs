using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.Desktop.UI;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Phase 2: Assembly Canvas Screen
    /// Interactive workspace for placing and connecting parts to build an item.
    /// </summary>
    public sealed partial class AssemblyCanvasScreen : IScreen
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
            PartAuthoringDefinition? initialPart,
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
    }
}
