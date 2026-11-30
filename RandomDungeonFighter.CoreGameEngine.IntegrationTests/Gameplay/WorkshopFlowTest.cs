using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay;

public sealed class WorkshopFlowTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void EveryWorkshopRouteReturnsToOriginalContext(bool dungeon)
    {
        var flow=new GameFlowController(new CharacterService(new MemoryStore(),new ItemStorageService()));
        var id=EntityId.New();
        if(dungeon)flow.ResumeDungeon(id);
        var origin=flow.State;
        flow.GoToCraftingHub();
        Assert.That(flow.IsCraftingFromDungeon,Is.EqualTo(dungeon));
        flow.GoToPartLibrary();flow.GoToPartAuthoring();flow.BackFromPartAuthoring();
        Assert.That(flow.State.Screen,Is.EqualTo(GameFlowScreen.PartLibrary));
        flow.GoToAssemblyCanvas();flow.BackFromAssembly();
        Assert.That(flow.State.Screen,Is.EqualTo(GameFlowScreen.PartLibrary));
        flow.ReturnToCraftingHub();flow.GoToTemplateBrowser();flow.GoToAssemblyCanvas();flow.BackFromAssembly();
        Assert.That(flow.State.Screen,Is.EqualTo(GameFlowScreen.TemplateBrowser));
        flow.ReturnToCraftingHub();flow.GoToProcessing();
        Assert.That(flow.State.Screen,Is.EqualTo(GameFlowScreen.Processing));
        Assert.That(flow.State.CharacterId,Is.EqualTo(dungeon?(EntityId?)id:null));
        flow.ReturnToCraftingHub();flow.GoToForge();flow.BackFromForge();
        flow.BackFromCrafting();
        Assert.That(flow.State,Is.EqualTo(origin));
    }
    private sealed class MemoryStore:ICharacterStore
    {
        private CharactersDocument _doc=new();
        public Task<CharactersDocument> GetAsync(CancellationToken token=default)=>Task.FromResult(_doc);
        public Task SaveAsync(CharactersDocument doc,CancellationToken token=default){_doc=doc;return Task.CompletedTask;}
    }
}
