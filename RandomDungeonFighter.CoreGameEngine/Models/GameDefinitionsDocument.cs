using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class GameDefinitionsDocument
{
    public List<MaterialDef> Materials { get; set; } = [];
    public List<ProcessingRecipeDef> Recipes { get; set; } = [];
    public List<ProcessingStationDef> Stations { get; set; } = [];
    public HardLimitsDef? HardLimits { get; set; }
}
