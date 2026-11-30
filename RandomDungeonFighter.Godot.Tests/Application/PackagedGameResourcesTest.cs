using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.Godot.Game.Application;

namespace RandomDungeonFighter.Godot.Tests.Application;

public sealed class PackagedGameResourcesTest
{
    private string _root=null!;
    [SetUp] public void SetUp(){_root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));Directory.CreateDirectory(_root);}
    [TearDown] public void TearDown()=>Directory.Delete(_root,true);

    [Test]
    public void EveryCanonicalSoundIdHasUniqueOriginalVariants()
    {
        var names=PackagedGameResources.AllSoundFiles.ToArray();
        Assert.That(names.Length,Is.EqualTo(28));
        Assert.That(names.Distinct().Count(),Is.EqualTo(names.Length));
        foreach(var id in Enum.GetValues<GameSoundId>())
            Assert.That(PackagedGameResources.ForSound(id),Is.Not.Empty);
    }

    [Test]
    public void ExactDefinitionInventoryIsRequiredNotJustOneFilePerDirectory()
    {
        foreach(var path in PackagedGameResources.DefinitionFiles)Write(path,"{}");
        PackagedGameResources.RequireDefinitions(_root);
        File.Delete(Path.Combine(_root,"species/orc.json"));
        Assert.Throws<FileNotFoundException>(()=>PackagedGameResources.RequireDefinitions(_root));
    }

    [Test]
    public void MissingOrEmptySoundFailsBeforePlayback()
    {
        foreach(var file in PackagedGameResources.AllSoundFiles)Write(file,"RIFF");
        PackagedGameResources.RequireSounds(_root);
        var first=PackagedGameResources.AllSoundFiles.First();
        File.WriteAllText(Path.Combine(_root,first),"");
        Assert.Throws<InvalidDataException>(()=>PackagedGameResources.RequireSounds(_root));
        File.Delete(Path.Combine(_root,first));
        Assert.Throws<FileNotFoundException>(()=>PackagedGameResources.RequireSounds(_root));
    }

    [TestCase("{}")]
    [TestCase("null")]
    [TestCase("{\"materials\":[],\"recipes\":null,\"stations\":[]}")]
    public void ExistingMalformedDefinitionDocumentIsRejectedWithoutWriting(string json)
    {
        Write("definitions.json",json);
        var path=Path.Combine(_root,"definitions.json");
        Assert.Throws<InvalidDataException>(()=>new GameDefinitionsStorage(path).Load(requireValidDocument:true));
        Assert.That(File.ReadAllText(path),Is.EqualTo(json));
    }

    private void Write(string relative,string content)
    {
        var path=Path.Combine(_root,relative);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path,content);
    }
}
