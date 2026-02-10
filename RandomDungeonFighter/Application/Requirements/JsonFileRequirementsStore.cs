using System.Text;
using System.Text.Json;

namespace RandomDungeonFighter.Application.Requirements;

public sealed class JsonFileRequirementsStore : IRequirementsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly IWebHostEnvironment _env;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonFileRequirementsStore(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task RestoreSeedAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var path = GetStorePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var seeded = GetSeedDocument();
            await SaveInternalAsync(path, seeded, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<RequirementsDocument> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var path = GetStorePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            if (!File.Exists(path))
            {
                var seeded = GetSeedDocument();
                await SaveInternalAsync(path, seeded, cancellationToken);
                return seeded;
            }

            await using var stream = File.OpenRead(path);
            var doc = await JsonSerializer.DeserializeAsync<RequirementsDocument>(stream, JsonOptions, cancellationToken);
            return doc ?? new RequirementsDocument();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(RequirementsDocument doc, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var path = GetStorePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await SaveInternalAsync(path, doc, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static async Task SaveInternalAsync(string path, RequirementsDocument doc, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(doc, JsonOptions);
        var tmp = path + ".tmp";
        await File.WriteAllTextAsync(tmp, json, Encoding.UTF8, cancellationToken);
        File.Copy(tmp, path, overwrite: true);
        File.Delete(tmp);
    }

    private string GetStorePath()
    {
        return Path.Combine(_env.ContentRootPath, "App_Data", "requirements.json");
    }

    private static RequirementsDocument GetSeedDocument()
    {
        return new RequirementsDocument
        {
            RootSections =
            [
                new SectionNode
                {
                    Title = "1. Product Overview",
                    Requirements =
                    [
                        new RequirementItem
                        {
                            Code = "1.1",
                            Title = "Single-player browser-based dungeon crawler",
                            Details = "Each playthrough is a single run. Player explores, loots, fights, and defeats a final boss. Completing runs increases difficulty over time."
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "2. Game Structure and Progression",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "2.1 Run Structure",
                            Requirements =
                            [
                                new RequirementItem { Code = "2.1.1", Title = "Each playthrough is a single run" },
                                new RequirementItem { Code = "2.1.2", Title = "Run contains 1–10 dungeon levels" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "2.2 Dungeon Persistence Within a Run",
                            Requirements =
                            [
                                new RequirementItem { Code = "2.2.1", Title = "Generated dungeon persists until complete" },
                                new RequirementItem { Code = "2.2.2", Title = "On completion: archive dungeon, generate new harder dungeon, advance to next level" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "2.3 Scaling During a Run",
                            Requirements =
                            [
                                new RequirementItem { Code = "2.3.1", Title = "Amount of dungeons increases with player level" },
                                new RequirementItem { Code = "2.3.2", Title = "Damage and survivability scale with progression" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "2.4 Win / Loss Conditions",
                            Requirements =
                            [
                                new RequirementItem { Code = "2.4.1", Title = "Win: defeat final boss on boss level" },
                                new RequirementItem { Code = "2.4.2", Title = "Loss: player HP reaches 0 ends run and player is archived" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "2.5 Persistent Difficulty Across Runs",
                            Requirements =
                            [
                                new RequirementItem { Code = "2.5.1", Title = "Completing a run increases difficulty for future runs" },
                                new RequirementItem { Code = "2.5.2", Title = "Future runs have stronger monsters" },
                                new RequirementItem { Code = "2.5.3", Title = "Future runs have stronger loot" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "3. Settings and Tuning",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "3.1 Settings Access",
                            Requirements = [ new RequirementItem { Code = "3.1.1", Title = "Provide option to go to Game Settings" } ]
                        },
                        new SectionNode
                        {
                            Title = "3.2 Tuning",
                            Requirements = [ new RequirementItem { Code = "3.2.1", Title = "Ability to tune every configurable item" } ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "4. UI and Visual Design",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "4.1 Theme",
                            Requirements = [ new RequirementItem { Code = "4.1.1", Title = "Use light grey colours" } ]
                        },
                        new SectionNode
                        {
                            Title = "4.2 Map Colour Palette",
                            Requirements =
                            [
                                new RequirementItem { Code = "4.2.1", Title = "Walls are light grey" },
                                new RequirementItem { Code = "4.2.2", Title = "Corridors are dark grey" },
                                new RequirementItem { Code = "4.2.3", Title = "Rooms use varied colours" },
                                new RequirementItem { Code = "4.2.4", Title = "Doors are brown" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "4.3 Camera and Zoom",
                            Requirements =
                            [
                                new RequirementItem { Code = "4.3.1", Title = "Player stays centered" },
                                new RequirementItem { Code = "4.3.2", Title = "Map moves with player movement" },
                                new RequirementItem { Code = "4.3.3", Title = "Support zoom in/out" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "4.4 Fullscreen",
                            Requirements = [ new RequirementItem { Code = "4.4.1", Title = "Support full browser screen" } ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "5. Input, Controls, and Movement",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "5.1 Keyboard Movement",
                            Requirements =
                            [
                                new RequirementItem { Title = "Movement uses W/A/S/D" },
                                new RequirementItem { Title = "Player width is exactly 1 tile" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "5.2 Mouse Interaction",
                            Requirements = [ new RequirementItem { Title = "Mouse click is used for interactions and combat" } ]
                        },
                        new SectionNode
                        {
                            Title = "5.3 Quit / Abandon Run",
                            Requirements =
                            [
                                new RequirementItem { Title = "Player can quit at any time" },
                                new RequirementItem { Title = "Quitting loses all progress and requires starting a new dungeon" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "5.4 Movement System Requirements",
                            Requirements =
                            [
                                new RequirementItem { Title = "Player movement is smooth pixel-by-pixel" },
                                new RequirementItem { Title = "Monster movement is smooth pixel-by-pixel" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "6. Player",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "6.1 Starting State",
                            Requirements = [ new RequirementItem { Title = "Player starts in a corridor on a stairs down tile" } ]
                        },
                        new SectionNode
                        {
                            Title = "6.2 Race",
                            Requirements =
                            [
                                new RequirementItem { Title = "Player can have a race" },
                                new RequirementItem { Title = "Provide 10 random races" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "6.3 Class",
                            Requirements =
                            [
                                new RequirementItem { Title = "Classes: Warrior" },
                                new RequirementItem { Title = "Classes: Thief" },
                                new RequirementItem { Title = "Classes: Wizard" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "6.4 Class Restrictions",
                            Requirements =
                            [
                                new RequirementItem { Title = "Only Wizards can use spells" },
                                new RequirementItem { Title = "Wizards cannot wear armour" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "7. Player Actions (Mouse-Driven)",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "7.1 Combat Actions",
                            Requirements =
                            [
                                new RequirementItem { Title = "Left click monster to attack" },
                                new RequirementItem { Title = "Right click to shoot arrow if ranged weapon is equipped" },
                                new RequirementItem { Title = "One click equals one attack" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "7.2 World Interactions",
                            Requirements =
                            [
                                new RequirementItem { Title = "Click door to open" },
                                new RequirementItem { Title = "Click door to close" },
                                new RequirementItem { Title = "Click chest to loot" },
                                new RequirementItem { Title = "Click furniture to loot" },
                                new RequirementItem { Title = "Click stairs to move levels" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "7.3 Inventory Interactions",
                            Requirements =
                            [
                                new RequirementItem { Title = "Click inventory item to select" },
                                new RequirementItem { Title = "Click inventory item to use" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "8. Dungeon, Level Generation, and Persistence",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "8.1 Level Rules",
                            Requirements =
                            [
                                new RequirementItem { Title = "Levels are randomly generated" },
                                new RequirementItem { Title = "Each level has stairs down" },
                                new RequirementItem { Title = "Levels generate only when needed" },
                                new RequirementItem { Title = "Player can return to previous levels" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "8.2 Dungeon Identity",
                            Requirements = [ new RequirementItem { Title = "Dungeons have interesting names and descriptions" } ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "9. Map Layout and Topology",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "9.1 Structural Components",
                            Requirements =
                            [
                                new RequirementItem { Title = "Levels contain rooms" },
                                new RequirementItem { Title = "Levels contain corridors" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "9.2 Corridor Rules",
                            Requirements =
                            [
                                new RequirementItem { Title = "Corridors are always 2 tiles wide" },
                                new RequirementItem { Title = "Rooms connect only to corridors" },
                                new RequirementItem { Title = "Corridor end never leads directly into a room" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "9.3 Walls and Collision",
                            Requirements =
                            [
                                new RequirementItem { Title = "Room walls cannot be passed through" },
                                new RequirementItem { Title = "Corridor walls cannot be passed through" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "10. Rooms",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "10.1 Room Geometry",
                            Requirements =
                            [
                                new RequirementItem { Title = "Minimum room size is 2x2" },
                                new RequirementItem { Title = "Maximum room size is 30x30" },
                                new RequirementItem { Title = "Rooms may be square" },
                                new RequirementItem { Title = "Rooms may be rectangular" },
                                new RequirementItem { Title = "Rooms may be long and thin" },
                                new RequirementItem { Title = "Rooms may be random shapes" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "10.2 Doors and Exits",
                            Requirements =
                            [
                                new RequirementItem { Title = "Each room has exactly one door" },
                                new RequirementItem { Title = "Rooms never have multiple exits" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "11. Doors",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "11.1 Placement",
                            Requirements =
                            [
                                new RequirementItem { Title = "Doors appear only on the side of a corridor" },
                                new RequirementItem { Title = "A room always has a door to access it" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "11.2 Interaction and Movement",
                            Requirements =
                            [
                                new RequirementItem { Title = "Doors toggle open/closed on click" },
                                new RequirementItem { Title = "Closed doors block movement" },
                                new RequirementItem { Title = "Open doors allow movement" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "12. Combat System",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "12.1 Interaction Model",
                            Requirements =
                            [
                                new RequirementItem { Title = "Combat is click-based" },
                                new RequirementItem { Title = "Clicking a monster attacks it" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "12.2 Health and Scaling",
                            Requirements =
                            [
                                new RequirementItem { Title = "Player health minimum is 1" },
                                new RequirementItem { Title = "Player health maximum is 1000" },
                                new RequirementItem { Title = "Damage scales with progression" },
                                new RequirementItem { Title = "Survivability scales with progression" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "12.3 Ranged Feedback",
                            Requirements = [ new RequirementItem { Title = "Arrow shot is represented by 3 moving pixels" } ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "13. Monsters",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "13.1 Presence and Distribution",
                            Requirements =
                            [
                                new RequirementItem { Title = "Rooms can contain monsters" },
                                new RequirementItem { Title = "50% of rooms should contain monsters" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "13.2 Variety and Procedural Generation",
                            Requirements =
                            [
                                new RequirementItem { Title = "Hundreds of monster types exist (procedurally generated)" },
                                new RequirementItem { Title = "Monster stats are random" },
                                new RequirementItem { Title = "Weaker monsters are more common and appear in greater numbers" },
                                new RequirementItem { Title = "Stronger monsters are rarer and appear in fewer numbers" },
                                new RequirementItem { Title = "Monsters can have ranged weapons and fire toward the player" },
                                new RequirementItem { Title = "Monsters can have spells and cast on the player" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "13.3 Visual Identity",
                            Requirements =
                            [
                                new RequirementItem { Title = "15 visual monster types represented by different colours" },
                                new RequirementItem { Title = "Harder monsters use darker colours" },
                                new RequirementItem { Title = "Tougher monsters are generally larger" },
                                new RequirementItem { Title = "Size scales smoothly with strength" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "13.4 Monster AI (Behavior)",
                            Requirements =
                            [
                                new RequirementItem { Title = "Monsters move toward the player and swarm" },
                                new RequirementItem { Title = "Zombie-like movement; no tactics" },
                                new RequirementItem { Title = "Monsters pursue only when player is in line of sight" },
                                new RequirementItem { Title = "Room walls block line of sight" },
                                new RequirementItem { Title = "Corridor walls block line of sight" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "14. Loot and Items",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "14.1 Loot Generation",
                            Requirements =
                            [
                                new RequirementItem { Title = "Loot is procedurally generated at runtime" },
                                new RequirementItem { Title = "Thousands of loot items exist" },
                                new RequirementItem { Title = "Loot stats are random" },
                                new RequirementItem { Title = "Loot quality tiers exist with low quality common and high quality rare" },
                                new RequirementItem { Title = "Most containers yield a few items; rarely many" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "14.2 Loot Categories",
                            Requirements =
                            [
                                new RequirementItem { Title = "Weapon" },
                                new RequirementItem { Title = "Ranged weapon" },
                                new RequirementItem { Title = "Arrows" },
                                new RequirementItem { Title = "Armour" },
                                new RequirementItem { Title = "Talisman" },
                                new RequirementItem { Title = "Amulet" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "14.3 Container Persistence and UI",
                            Requirements =
                            [
                                new RequirementItem { Title = "Loot not taken remains in the container" },
                                new RequirementItem { Title = "Explored chest tooltip shows what is left" },
                                new RequirementItem { Title = "Loot popup allows selecting items to take; remainder stays" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "15. Loot Sources and World Props",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "15.1 Spawn Sources",
                            Requirements =
                            [
                                new RequirementItem { Title = "Rooms may contain loot objects" },
                                new RequirementItem { Title = "Rooms may contain chests" },
                                new RequirementItem { Title = "Chests vary in size (1–10 items)" },
                                new RequirementItem { Title = "Rooms may contain furniture" },
                                new RequirementItem { Title = "Furniture varies in size" },
                                new RequirementItem { Title = "Hundreds of furniture types" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "15.2 Interaction and Tooltips",
                            Requirements =
                            [
                                new RequirementItem { Title = "Looting requires mouse click" },
                                new RequirementItem { Title = "Hover over loot source shows tooltip (chest, furniture, etc.)" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "16. Spells",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "16.1 Spell Generation and Effects",
                            Requirements =
                            [
                                new RequirementItem { Title = "Randomly generated spells" },
                                new RequirementItem { Title = "Spells can fight (damage)" },
                                new RequirementItem { Title = "Spells can pass through walls" },
                                new RequirementItem { Title = "Spells can heal" },
                                new RequirementItem { Title = "Spells can apply other enhancement effects" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "16.2 Class Restriction",
                            Requirements = [ new RequirementItem { Title = "Only Wizards can use spells" } ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "17. Boss Level",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "17.1 Structure",
                            Requirements =
                            [
                                new RequirementItem { Title = "Final level has a large room containing the boss" },
                                new RequirementItem { Title = "Final level contains one boss" },
                                new RequirementItem { Title = "Final level contains a large chest" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "17.2 Rewards",
                            Requirements =
                            [
                                new RequirementItem { Title = "Boss loot is higher quality" },
                                new RequirementItem { Title = "Boss loot is better than early loot" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "18. Lobby and Character Management",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "18.1 Lobby Purpose",
                            Requirements =
                            [
                                new RequirementItem { Title = "Player starts in the lobby" },
                                new RequirementItem { Title = "Lobby is separate from dungeon" },
                                new RequirementItem { Title = "Lobby is used before each run" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "18.2 Lobby Features",
                            Requirements =
                            [
                                new RequirementItem { Title = "Restart campaign clears existing dungeon and regenerates" },
                                new RequirementItem { Title = "Ability to create new characters" },
                                new RequirementItem { Title = "Players start with random characteristics" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "19. Upgrades and Purchases",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "19.1 Upgrades",
                            Requirements =
                            [
                                new RequirementItem { Title = "Upgrade Health" },
                                new RequirementItem { Title = "Upgrade Attack" },
                                new RequirementItem { Title = "Upgrade Defence" },
                                new RequirementItem { Title = "Upgrade Speed" },
                                new RequirementItem { Title = "Upgrade Weapons" },
                                new RequirementItem { Title = "Upgrade Ranged skill (chance to hit)" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "19.2 Purchases",
                            Requirements =
                            [
                                new RequirementItem { Title = "Potions of varying types (100s)" },
                                new RequirementItem { Title = "Food of varying types (1000s)" },
                                new RequirementItem { Title = "Drinks of varying types (100s)" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "19.3 UI Requirement",
                            Requirements = [ new RequirementItem { Title = "Upgrades use a dedicated UI" } ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "20. Inventory",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "20.1 Inventory Core",
                            Requirements =
                            [
                                new RequirementItem { Title = "Player has an inventory" },
                                new RequirementItem { Title = "Inventory stores equipment and consumables" },
                                new RequirementItem { Title = "Items can be selected and used" },
                                new RequirementItem { Title = "Equipped items modify stats" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "20.2 Equipment Rules",
                            Requirements =
                            [
                                new RequirementItem { Title = "Single weapon equipped at a time" },
                                new RequirementItem { Title = "Ability to equip a weapon" },
                                new RequirementItem { Title = "Maximum of three armour pieces" },
                                new RequirementItem { Title = "Arrows are ammo and run out; must be tracked" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "20.3 Capacity Rules",
                            Requirements =
                            [
                                new RequirementItem { Title = "Start carry limit is 20 items" },
                                new RequirementItem { Title = "Carry limit can be upgraded via strength, magic items, or better bags" }
                            ]
                        },
                        new SectionNode
                        {
                            Title = "20.4 Inventory UI",
                            Requirements =
                            [
                                new RequirementItem { Title = "Filter inventory items by category" },
                                new RequirementItem { Title = "Section for items currently in use" },
                                new RequirementItem { Title = "Items displayed in list with attributes in columns" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "21. Audio Requirements",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "21.1 Sound Effects Triggers",
                            Requirements =
                            [
                                new RequirementItem { Title = "Sound effect when player hits enemy" },
                                new RequirementItem { Title = "Sound effect when player shoots bow" },
                                new RequirementItem { Title = "Sound effect when arrow hits enemy" },
                                new RequirementItem { Title = "Monsters randomly grumble" }
                            ]
                        }
                    ]
                },
                new SectionNode
                {
                    Title = "22. Dungeon Exit Rules",
                    Children =
                    [
                        new SectionNode
                        {
                            Title = "22.1 Exit Constraints",
                            Requirements =
                            [
                                new RequirementItem { Title = "Player may leave at any time" },
                                new RequirementItem { Title = "Player must return to level 1" },
                                new RequirementItem { Title = "Player must use starting stairs" },
                                new RequirementItem { Title = "No instant exit" },
                                new RequirementItem { Title = "Teleporting out is not allowed" }
                            ]
                        }
                    ]
                }
            ]
        };
    }
}
