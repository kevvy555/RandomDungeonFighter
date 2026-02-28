using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class ItemsDocument
{
    public List<ItemDto> Items { get; set; } = [];
}
