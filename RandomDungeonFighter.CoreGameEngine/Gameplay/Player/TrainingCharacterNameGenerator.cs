using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Player;

/// <summary>
/// Generates ASCII random names for training / quick-create characters, biased by species id.
/// </summary>
public static class TrainingCharacterNameGenerator
{
    private static readonly string[] HumanoidSyllables =
    [
        "Al", "Ben", "Cor", "Dan", "Ed", "Fel", "Gar", "Hal", "Ian", "Jan",
        "Kel", "Len", "Mar", "Nor", "Oth", "Per", "Quin", "Rob", "Sam", "Tor",
        "Val", "Wen", "Yor", "Zed", "Ara", "Bri", "Ced", "Dara", "Ewan", "Fara"
    ];

    private static readonly string[] HumanoidEndings =
    [
        "ric", "ton", "win", "den", "ley", "ford", "wick", "stone", "brook", "hart",
        "iel", "ara", "wen", "rik", "olf", "ina", "eth", "orn", "ald", "ise"
    ];

    /// <summary>
    /// Produces a random name that avoids names already in <paramref name="existingNames"/>.
    /// </summary>
    public static string GenerateUnique(string speciesId, Random rng, IReadOnlyCollection<string> existingNames)
    {
        var used = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        if (speciesId.StartsWith("orc", StringComparison.OrdinalIgnoreCase))
        {
            for (var attempt = 0; attempt < 400; attempt++)
            {
                var name = OrcNameGenerator.GenerateMonsterName(rng, used);
                if (!used.Contains(name))
                    return name;
            }

            return $"Orc{rng.Next(10000, 99999)}";
        }

        for (var attempt = 0; attempt < 400; attempt++)
        {
            var a = HumanoidSyllables[rng.Next(HumanoidSyllables.Length)];
            var b = HumanoidEndings[rng.Next(HumanoidEndings.Length)];
            var name = string.Concat(a, b);
            if (used.Add(name))
                return name;
        }

        return $"Fighter{rng.Next(10000, 99999)}";
    }
}
