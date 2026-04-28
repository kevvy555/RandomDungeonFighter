using System;
using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

/// <summary>
/// Generates orc-themed names for dungeon monsters and bosses.
/// Boss names use three parts (first + middle + last).
/// Normal monster names use a single first-name part.
/// Names are unique within a dungeon run.
/// </summary>
public static class OrcNameGenerator
{
    // 100 guttural, harsh-sounding first names
    private static readonly string[] FirstNames =
    [
        "Grak", "Thog", "Murg", "Brak", "Drog", "Grum", "Skag", "Vork", "Zugk", "Blarg",
        "Krug", "Narg", "Tusk", "Grot", "Snar", "Brog", "Drak", "Gruk", "Mok", "Rug",
        "Slog", "Thrak", "Urk", "Vrag", "Warg", "Yag", "Zog", "Ash", "Bul", "Crag",
        "Dag", "Fang", "Gash", "Hork", "Ig", "Jag", "Krag", "Lug", "Mash", "Nog",
        "Org", "Pug", "Rak", "Skar", "Targ", "Ug", "Vak", "Wok", "Yug", "Zug",
        "Azog", "Bolg", "Carn", "Durz", "Erg", "Frug", "Gorb", "Hurk", "Izg", "Jurk",
        "Klug", "Lurk", "Mork", "Nurk", "Ozg", "Prak", "Qurg", "Rusk", "Snag", "Trug",
        "Ulk", "Vruk", "Wurg", "Xarg", "Yurk", "Zurk", "Agar", "Bazg", "Cruk", "Durg",
        "Esk", "Forg", "Gurg", "Harg", "Irg", "Jork", "Kusk", "Lork", "Murg", "Nusk",
        "Osk", "Pruk", "Qask", "Rorg", "Skur", "Tork", "Uzg", "Vusk", "Wurk", "Zark"
    ];

    // 100 middle name parts (clan/tribe/title fragments)
    private static readonly string[] MiddleNames =
    [
        "Mog", "Gor", "Nar", "Dak", "Zul", "Bor", "Kul", "Rak", "Tal", "Vog",
        "Gul", "Mak", "Sog", "Tor", "Urg", "Bal", "Dol", "Gok", "Hul", "Jor",
        "Kal", "Lak", "Mag", "Nok", "Pog", "Rok", "Sul", "Tul", "Vak", "Wog",
        "Yol", "Zak", "Bol", "Dok", "Gal", "Hok", "Jol", "Kok", "Lol", "Mol",
        "Nol", "Pol", "Rol", "Sol", "Tok", "Uol", "Vol", "Wol", "Yak", "Zol",
        "Ash", "Bul", "Cog", "Dug", "Esh", "Fog", "Gush", "Hag", "Ish", "Jug",
        "Kosh", "Lug", "Mush", "Nag", "Osh", "Pug", "Rash", "Sug", "Tash", "Ush",
        "Vog", "Wush", "Yash", "Zug", "Arg", "Bug", "Crug", "Drog", "Erug", "Frug",
        "Grog", "Hrug", "Irug", "Krog", "Lrug", "Mrog", "Nrog", "Orug", "Prog", "Rrug",
        "Srog", "Trug", "Urug", "Vrog", "Wrug", "Xrog", "Yrog", "Zrog", "Arug", "Brug"
    ];

    // 100 last names (epithets, clan names, fearsome titles)
    private static readonly string[] LastNames =
    [
        "Skullrender", "Bonecrusher", "Bloodfist", "Ironjaw", "Goreclaw",
        "Doomhammer", "Fleshripper", "Gutspiller", "Darkblade", "Warfang",
        "Stonefist", "Deathgrip", "Axebreaker", "Ragefist", "Hellmaw",
        "Facesmasher", "Blacktusk", "Steelgut", "Rotfang", "Spinebreaker",
        "Bonesplitter", "Throatcutter", "Shieldcracker", "Skullsplitter", "Warbringer",
        "Grimfang", "Nightblade", "Gorecloak", "Ragetusk", "Bloodaxe",
        "Ashenmaul", "Dreadclaw", "Flamewalker", "Ironfist", "Stormhowl",
        "Thunderjaw", "Venomtusk", "Bilebreath", "Chainbreaker", "Dustcrusher",
        "Earthshaker", "Firebrander", "Gravethorn", "Havocborn", "Icefang",
        "Jadeclaw", "Kneebreaker", "Lungripper", "Mauljaw", "Nightstalker",
        "Oathbreaker", "Pitfighter", "Quakefist", "Reavertooth", "Slagjaw",
        "Tombcrusher", "Underking", "Vileblade", "Wargstomper", "Xenobasher",
        "Yieldhammer", "Zealclaw", "Ashwalker", "Blightfang", "Cragthorn",
        "Dirgehowl", "Emberclaw", "Fellfist", "Grimstone", "Harbinger",
        "Infernojaw", "Juggersmash", "Killclaw", "Lordsplitter", "Marrowgnaw",
        "Nethertusk", "Orcbane", "Plaguefist", "Quartzclaw", "Ruinfang",
        "Steelcrusher", "Terrorclaw", "Unbreaker", "Voidfist", "Warcrusher",
        "Xenoclaw", "Yieldbreaker", "Zealbreaker", "Ashfang", "Brimstone",
        "Corpsegrinder", "Doombringer", "Eviscera", "Flamejaw", "Gravedigger",
        "Hellraiser", "Ironmaul", "Jawbreaker", "Knifetooth", "Lashclaw"
    ];

    /// <summary>
    /// Generates a unique 3-part boss name (e.g. "Grak Mog Skullrender").
    /// </summary>
    /// <param name="rng">Seeded random generator.</param>
    /// <param name="usedNames">Set of names already assigned in this dungeon. The generated name is added.</param>
    /// <returns>A unique 3-part orc boss name.</returns>
    public static string GenerateBossName(Random rng, HashSet<string> usedNames)
    {
        const int maxAttempts = 500;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var first = FirstNames[rng.Next(FirstNames.Length)];
            var middle = MiddleNames[rng.Next(MiddleNames.Length)];
            var last = LastNames[rng.Next(LastNames.Length)];
            var name = $"{first} {middle} {last}";

            if (usedNames.Add(name))
                return name;
        }

        // Fallback: append numeric suffix for guaranteed uniqueness
        var fallback = $"{FirstNames[rng.Next(FirstNames.Length)]} {MiddleNames[rng.Next(MiddleNames.Length)]} {LastNames[rng.Next(LastNames.Length)]} {usedNames.Count}";
        usedNames.Add(fallback);
        return fallback;
    }

    /// <summary>
    /// Generates a unique 1-part monster name (e.g. "Thog").
    /// </summary>
    /// <param name="rng">Seeded random generator.</param>
    /// <param name="usedNames">Set of names already assigned in this dungeon. The generated name is added.</param>
    /// <returns>A unique 1-part orc name.</returns>
    public static string GenerateMonsterName(Random rng, HashSet<string> usedNames)
    {
        const int maxAttempts = 200;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var name = FirstNames[rng.Next(FirstNames.Length)];
            if (usedNames.Add(name))
                return name;
        }

        // Fallback: append numeric suffix for guaranteed uniqueness
        var fallback = $"{FirstNames[rng.Next(FirstNames.Length)]}{usedNames.Count}";
        usedNames.Add(fallback);
        return fallback;
    }
}
