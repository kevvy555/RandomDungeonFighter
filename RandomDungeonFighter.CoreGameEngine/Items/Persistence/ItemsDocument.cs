using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence;

/// <summary>
/// Top-level document representing the collection of all items in the game. This is the root object for item persistence and serialization.
/// </summary>
public sealed class ItemsDocument
{
    public List<ItemDto> Items { get; set; } = [];
}
