# UI parity register (initial; all planned)

Native Control/Container scenes, shared Theme/StyleBoxFlat, consistent spacing/status colours, ASCII text. Reuse POC BodyDamage layout, which is static and must bind real state. Every screen has live data/actions/error states, resizing, keyboard focus, and no gameplay input leaking through modal UI. Capture baseline interactions during source audit; no new UI screenshots required during implementation.

| Existing source or UI function | Destination stories |
|---|---|
| MainMenuScene; CharacterCreationAndSelection | S42 |
| SettingsScene; MultiplayerLobbyScene | S43 |
| DungeonGenerationScene; ArenaSetupScene | S44 |
| DungeonGameScene HUD, menus, GameOverScene | S45 |
| InventoryPopupPanel; InventoryTableComponent; equipment | S46 |
| Attributes, stamina, blood, lifeforce, essence, encumbrance, weapon condition | S47 |
| POC.Godot BodyDamage / anatomy and organ inspection | S48 |
| Dungeon browser, objectives, inspection, completion overlay | S49 |
| LimbInspectorPanel, debug window/logs, control testing scenes | S50 |
| CraftingHubScene; PartLibraryScene | S51 |
| ProcessingScene | S52 |
| ForgeScene | S53 |
| PartAuthoringScene | S54 |
| AssemblyCanvasScene; TemplateBrowserScreen | S55 |
| SaveGameScene and resume/error states | S56 (route S45) |
| StatusBar, FancyLabel, AtlasSelectBox, AtlasTextButton, FineSlider, ImagePanel | S41 reusable native replacements |

Normal UI remains 2D; physical previews use embedded interactive 3D viewports. Dev-only retirement requires documented approval. Audit all nested controls, popups, keyboard shortcuts and routes in S02/S08/S59.
