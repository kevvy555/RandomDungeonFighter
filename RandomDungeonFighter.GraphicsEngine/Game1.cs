using System;
using Microsoft.Xna.Framework;
using Nez;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.CraftingWorkshop;

namespace RandomDungeonFighter.GraphicsEngine
{
    public class Game1 : Core
    {
        private StubPartDefinitionService _partService;

        public Game1() : base(
            width: 1920,
            height: 1080,
            isFullScreen: false,
            windowTitle: "Random Dungeon Fighter",
            contentDirectory: "Content"
        )
        {
        }

        protected override void Initialize()
        {
            base.Initialize();

            // Initialize services
            System.Diagnostics.Debug.WriteLine("Game1.Initialize(): Starting service initialization...");
            try
            {
                System.Diagnostics.Debug.WriteLine("Game1.Initialize(): Creating StubPartDefinitionService...");
                _partService = new StubPartDefinitionService();
                System.Diagnostics.Debug.WriteLine("Game1.Initialize(): StubPartDefinitionService created successfully!");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Game1.Initialize(): FAILED to initialize StubPartDefinitionService!");
                System.Diagnostics.Debug.WriteLine($"Exception: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
            }

            System.Diagnostics.Debug.WriteLine($"Game1.Initialize(): _partService is {(_partService == null ? "NULL" : "NOT NULL")}");

            // Set the window to allow user resizing
            Window.AllowUserResizing = true;
            
            // Enable mouse visibility (already set in Core, but can override)
            IsMouseVisible = true;

            // Start with the main menu scene
            GoToMainMenu();
        }

        private void GoToMainMenu()
        {
            Scene = new MainMenuScene(
                startSinglePlayer: OnStartSinglePlayer,
                startMultiplayer: OnStartMultiplayer,
                createSelectCharacter: OnCreateSelectCharacter,
                openCrafting: OnOpenCrafting,
                quit: Exit
            );
        }

        private void OnStartSinglePlayer()
        {
            System.Diagnostics.Debug.WriteLine("Single Player clicked - not yet implemented");
            // TODO: Navigate to single player scene
        }

        private void OnStartMultiplayer()
        {
            System.Diagnostics.Debug.WriteLine("Multiplayer clicked - not yet implemented");
            // TODO: Navigate to multiplayer lobby scene
        }

        private void OnCreateSelectCharacter()
        {
            System.Diagnostics.Debug.WriteLine("Create/Select Character clicked - not yet implemented");
            // TODO: Navigate to character selection scene
        }

        private void OnOpenCrafting()
        {
            System.Diagnostics.Debug.WriteLine("Opening Crafting Hub");
            GoToCraftingHub();
        }

        private void GoToCraftingHub()
        {
            Scene = new CraftingHubScene(
                onCreateNewItem: OnCreateNewItem,
                onBrowseTemplates: OnBrowseTemplates,
                onManageMaterials: OnManageMaterials,
                onBuildParts: OnBuildParts,
                onBack: GoToMainMenu
            );
        }

        private void OnCreateNewItem()
        {
            System.Diagnostics.Debug.WriteLine("Create New Item clicked - navigating to Part Library");
            GoToPartLibrary();
        }

        private void GoToPartLibrary()
        {
            Scene = new PartLibraryScene(
                partService: _partService,
                onPartSelected: OnPartSelected,
                onBack: GoToCraftingHub
            );
        }

        private void OnPartSelected(PartAuthoringDefinition part)
        {
            System.Diagnostics.Debug.WriteLine($"Part selected: {part.DisplayName} - navigating to Assembly Canvas");
            // TODO: Navigate to assembly canvas with selected part
            // GoToAssemblyCanvas(part);
        }

        private void OnBrowseTemplates()
        {
            System.Diagnostics.Debug.WriteLine("Browse Templates clicked - not yet implemented");
            // TODO: Navigate to template browser
        }

        private void OnManageMaterials()
        {
            System.Diagnostics.Debug.WriteLine("Manage Materials clicked - coming soon");
            // TODO: Phase 4 - Material management
        }

        private void OnBuildParts()
        {
            System.Diagnostics.Debug.WriteLine($"Build Parts clicked - _partService is {(_partService == null ? "NULL" : "NOT NULL")}");
            
            // Safety check - ensure service is initialized
            if (_partService == null)
            {
                System.Diagnostics.Debug.WriteLine("ERROR: _partService is null! Attempting to create it now...");
                
                // Try to initialize it now with detailed error reporting
                try
                {
                    System.Diagnostics.Debug.WriteLine("Creating StubPartDefinitionService...");
                    _partService = new StubPartDefinitionService();
                    System.Diagnostics.Debug.WriteLine("Success! Service created.");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"FAILED: {ex.GetType().Name}: {ex.Message}");
                    System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                    if (ex.InnerException != null)
                    {
                        System.Diagnostics.Debug.WriteLine($"Inner: {ex.InnerException.Message}");
                    }
                    return;
                }
            }
            
            System.Diagnostics.Debug.WriteLine("Creating PartAuthoringScene...");
            Scene = new PartAuthoringScene(_partService, GoToCraftingHub);
            System.Diagnostics.Debug.WriteLine("PartAuthoringScene created successfully.");
        }
    }
}
