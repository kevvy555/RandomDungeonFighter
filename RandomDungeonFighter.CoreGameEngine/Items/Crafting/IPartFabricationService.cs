using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public interface IPartFabricationService
    {
        CraftPartResult Craft(CraftPartRequest request, IDefinitionStore defs);

        /// <summary>
        /// Crafts a part while consuming mass from the specified resource chunks.
        /// <paramref name="chunkResolver"/> resolves <see cref="EntityId"/> to <see cref="ResourceChunkEntity"/>
        /// from the crafter's inventory. Chunks are shrunk/deactivated as mass is consumed.
        /// </summary>
        CraftPartResult Craft(CraftPartRequest request, IDefinitionStore defs,
            Func<EntityId, ResourceChunkEntity?> chunkResolver);
    }
}
