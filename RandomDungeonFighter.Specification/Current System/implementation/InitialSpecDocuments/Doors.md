Doors

The purpose of this feature is to implement extended doors functionality into the DungeonGameScene which the player and monsters can interact with.

Doors already exist in a basic form and need to be expanded.
Doors must be independent objects rather than world tiles.
Doors must behave as interactive dungeon objects rather than static map geometry.
Doors must support open and closed states.
Doors must also support locked and unlocked states.
Doors must have different graphics to represent whether they are open or closed.
Closed doors block movement.
Closed doors block line of sight.
Open doors allow free movement.
Open doors allow line of sight through them.
Doors can be destroyed.
Doors should use the same damage and destruction rules as tiles.
Monsters can open doors, but only if they have seen the player and are actively chasing them.
If a monster cannot open a door, it can attempt to destroy it.
A locked door cannot be opened until it is unlocked.
A door can be unlocked using a key item.
Key is a new item type that must be added to the game.
Each key is linked to a specific door.
If the player tries to open a locked door while carrying the correct key, the door unlocks automatically.
When a door is unlocked automatically with a key, text is shown saying “Unlocked door with key”
If the player tries to open a locked door without the correct key, text is shown saying “Door locked”
The player can attempt to open a door by colliding with it.
The player can also attempt to open a door by clicking on it.
If the player is allowed to open the door, it swings open.
Doors should open using a smooth swinging animation.
A door can have a variable swing arc up to 180 degrees.
The default swing arc is 180 degrees.
If the player opens the door by pushing into it, the swing angle should follow the player’s movement through the doorway.
In collision-based opening, the farther the player pushes through the doorway, the farther the door opens.
In collision-based opening, the door remains in its current position if the player stops colliding with it.
If the player opens the door by clicking it, the door should swing through its full allowed arc and then stop.
A door should use C:\Users\Kevin\source\repos\RandomDungeonFighter2\RandomDungeonFighter.GraphicsEngine\Content\Images\Dungeon\Furniture\DoorTop.png for its graphic
A door can be positioned on either the room side or corridor side of a doorway and it can open either right or left. Which way these two things happen will be randomly generated when a dungeon is generated and which ever is choosen will be consistent throughout the dungeon.