We need to do a final integration of the arena into the main gameplay scene. The purpose fo this is to have the arena and main gameplay using identical logic as we still seem to get drift between them, so essentially removing anything custom in area and just having the specific key differences for the arena built into the game (arena setup and arena game end)

The arena will load the same way as the main gameplay loads but we will just have it as a static setup.
a) Setup the objective system which the main game uses when the arena loads, the objective will use the current basic objective to kill the boss. There will be a single dungeon and single level.
b)Use a static dungeon generation config (see below) which will generate a single coridoor leading into a room, i will provide the arena setup config.
c)Use the game budget system to load in monsters, we will link the current Monster Count to the maxMonstersPerRoom in the config to limit monsters. maxMonstersPerCorridor will be set to 0. monsterBaseBudget we will set a 100000, but if the monster count slider sets monsters to 0 then we set the budget to 0, so no monsters spawn. monsterMaxPerLevel will be set to same as the monster count slider value.
d) Characters can already be created in the arena but there is a problem with them, when the character gets created it has all the configured stats set, which is fine, but when you enter the arena if you change these settings, then they seem to apply to the character. This shouldn't happen, the config for the player should only be used to create the character and not applied when entering the dungeon.
e) For monster config we should remove the HP Regen as this isnt used anymore.
f)minRoomSize and maxRoomSize will be linked to the room size slider and both be set to the slider value.

We need to merge the dungeongame logic to the arena logic, so the only purpose of the arena flag is to deal with:
a) Game end, the arena routes to the ShowArenaOverlay() in DungeonGameScene.Arena and the main game routes to the C:\Users\Kevin\source\repos\RandomDungeonFighter2\RandomDungeonFighter.GraphicsEngine\Scenes\MainMenu\Gameplay\GameOverScene.cs

b)Configuration of the game play setup as described in 1a above.

Any other game play logic should be identical between the main game and the arena play. Probably the main candidate for merging is in the DungeonMonsterController as we have a split between UpdateDungeon and UpdateArena, there may also be other places where this has happened. The arena logic in terms of combat, movement, animation should be used over anything in the existing gamplay mode as this has advanced further, although i both systems do use essentially the same logic, its just the arena seems to be more integegrated in some thign sover gameplay, this will require some analysis.

Ask any questions, make any suggestions


  "name": "Arena",
  "segmentSizeIndex": 3,
  "roomCount": 1,
  "minRoomCount": 1,
  "minRoomSize": 10,
  "maxRoomSize": 10,
  "minRoomSpacing": 10,
  "maxRoomSpacing": 100,
  "minPassageWidth": 2,
  "maxPassageWidth": 6,
  "minPlanetSize": 2,
  "maxPlanetSize": 4,
  "minLevel": -224,
  "maxLevel": 288,
  "minSegments": 1,
  "maxSegments": 729,
  "allSegments": true,
  "randomSegments": false,
  "minDungeonCount": 1,
  "maxDungeonCount": 1,
  "minDungeonLevels": 1,
  "maxDungeonLevels": 1,
  "minLevelSpacing": 1,
  "maxLevelSpacing": 3,
  "enableCircles": false,
  "enableSquares": true,
  "enableRectangles": false,
  "enablePolygons": false,
  "galaxyName": "Default Galaxy",
  "solarSystemName": "Default System",
  "celestialBodyName": "Dungeon Planet",
  "dungeonName": "The Dungeon",
  "minCorridorLength": 10,
  "maxCorridorLength": 10,
  "minCorridorWidth": 1,
  "maxCorridorWidth": 1,
  "junctionRoomChancePercent": 0,
  "crossJunctionPercent": 0,
  "tJunctionPercent": 0,
  "rightTurnPercent": 0,
  "leftTurnPercent": 0,
  "deadEndPercent": 100,
  "minDoorsPerCorridor": 0,
  "maxDoorsPerCorridor": 0,
  "minDoorsPerRoom": 1,
  "maxDoorsPerRoom": 4,
  "minDoorWidth": 1,
  "maxDoorWidth": 1,
  "minimumDoorSpacing": 3,
  "lockedDoorPercent": 15,
  "doorSwingMode": 2,
  "minPolygonVertices": 5,
  "maxPolygonVertices": 12,
  "minimumStructureSpacing": 2,
  "maxPlacementAttempts": 20,
  "dungeonSeed": 1680518671,
  "stairChancePercent": 15,
  "monsterBaseBudget": 100000,
  "maxMonstersPerRoom": 3,
  "maxMonstersPerCorridor": 1,
  "monsterMaxPerLevel": 3
