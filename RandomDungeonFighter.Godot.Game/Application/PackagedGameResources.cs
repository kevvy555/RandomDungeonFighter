using RandomDungeonFighter.CoreGameEngine.Sound;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Canonical deployment paths for the existing offline game content.
/// Source data stays in DAL and original sound assets; no old engine is loaded.</summary>
public static class PackagedGameResources
{
    public static IReadOnlyList<string> DefinitionFiles {get;}=Array.AsReadOnly(new[]
    {
        "species/human.json","species/orc.json",
        "InjuryEffects/generic.json","InjuryEffects/human.json","InjuryEffects/orc.json"
    });

    private static readonly IReadOnlyDictionary<GameSoundId,IReadOnlyList<string>> SoundFiles =
        new Dictionary<GameSoundId,IReadOnlyList<string>>
        {
            [GameSoundId.DoorOpen]=Variants("05_door_open",2),
            [GameSoundId.DoorClose]=Variants("06_door_close",2),
            [GameSoundId.PlayerSwing]=Variants("07_human_atk_sword",3),
            [GameSoundId.PlayerDamage]=Variants("11_human_damage",3),
            [GameSoundId.PlayerFootstep]=Variants("16_human_walk_stone",3),
            [GameSoundId.MonsterSwing]=Variants("17_orc_atk_sword",3),
            [GameSoundId.MonsterDamage]=Variants("21_orc_damage",3),
            [GameSoundId.MonsterFootstep]=Variants("25_orc_walk_stone",3),
            [GameSoundId.WeaponHit]=Variants("26_sword_hit",3),
            [GameSoundId.WeaponMiss]=Variants("27_sword_miss",3)
        };

    private static IReadOnlyList<string> Variants(string name,int count)
        =>Array.AsReadOnly(Enumerable.Range(1,count).Select(i=>$"{name}_{i}.wav").ToArray());

    public static IReadOnlyList<string> ForSound(GameSoundId sound)
        =>SoundFiles.TryGetValue(sound,out var files)?files:throw new ArgumentOutOfRangeException(nameof(sound));

    public static IEnumerable<string> AllSoundFiles=>Enum.GetValues<GameSoundId>().SelectMany(ForSound);

    public static void RequireDefinitions(string dataPath)
    {
        if(!Directory.Exists(dataPath))
            throw new DirectoryNotFoundException($"Required definition directory missing: {dataPath}");
        foreach(var relative in DefinitionFiles)RequireFile(Path.Combine(dataPath,relative));
    }

    public static void RequireSounds(string soundPath)
    {
        foreach(var file in AllSoundFiles)RequireFile(Path.Combine(soundPath,file));
    }

    private static void RequireFile(string path)
    {
        if(!File.Exists(path))throw new FileNotFoundException($"Required packaged resource missing: {path}",path);
        if(new FileInfo(path).Length==0)throw new InvalidDataException($"Empty packaged resource: {path}");
    }
}
