using System;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Entities
{
    /// <summary>
    /// An item that has been dropped into the world and can be attacked / destroyed
    /// by any entity. Implements <see cref="IDamageable"/> with full per-part durability
    /// semantics (design decision D5).
    /// </summary>
    public sealed class DroppedItemEntity : WorldEntity, IDamageable
    {
        /// <summary>
        /// Optional full item instance (parts, connections, lifecycle state, etc.).
        /// Some runtime/save flows only provide <see cref="ItemId"/> and attach the full item later.
        /// </summary>
        public ItemInstance? Item { get; private set; }

        /// <summary>Item identity used by rendering, pickup, and save/load flows.</summary>
        public EntityId ItemId { get; set; }

        /// <summary>Species/source marker used by existing drop flows.</summary>
        public string SourceSpeciesId { get; set; } = "";

        /// <summary>Dungeon depth level index (legacy-compatible alias over Z).</summary>
        public int DepthLevel
        {
            get => (int)Z;
            set => Z = value;
        }

        /// <summary>Optional game-time timestamp for cleanup systems.</summary>
        public double? GameSecondsDropped { get; set; }

        /// <summary>
        /// Cached overall condition (0..1) updated after each damage application.
        /// </summary>
        public double OverallCondition { get; private set; } = 1.0;

        public DroppedItemEntity()
        {
        }

        public DroppedItemEntity(ItemInstance item, float x, float y)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            ItemId = item.ItemId;
            Name = item.Name;
            ObjectType = "DroppedItem";
            X = x;
            Y = y;
            IsDestructible = true;

            // Initialize health from overall condition
            OverallCondition = DurabilityService.ComputeOverallCondition(item);
            MaxHealth = 1.0f;
            Health = (float)OverallCondition;
        }

        // IDamageable implementation

        public EntityId DamageableId => Id;

        /// <summary>
        /// Surface hardness for dropped items: average of root part structural strength proxy.
        /// In practice, per-part durability wear is handled by DurabilityService; this value
        /// is used by the attacker's weapon wear calculation.
        /// </summary>
        public double SurfaceHardness { get; set; } = 30.0;

        double IDamageable.CurrentHealth => OverallCondition;

        double IDamageable.MaxHealth => 1.0;

        public bool IsTargetable =>
            IsActive &&
            (Item is null || Item.LifecycleState != ItemLifecycleState.Broken);

        public DamageableKind Kind => DamageableKind.DroppedItem;

        /// <summary>
        /// Applies damage as a direct overall-condition reduction.
        /// For full per-part damage, callers should use <see cref="IDurabilityService.ApplyWear"/>
        /// on the <see cref="Item"/> and then call <see cref="RefreshCondition"/> to sync.
        /// This simplified path exists for non-weapon environmental damage.
        /// </summary>
        public double ApplyDamage(double amount)
        {
            if (!IsTargetable || amount <= 0.0) return 0.0;

            var before = OverallCondition;
            var dealt = Math.Min(amount, before);
            OverallCondition = Math.Max(0.0, before - dealt);
            Health = (float)OverallCondition;

            if (OverallCondition <= 0.0)
            {
                if (Item is not null)
                    Item.LifecycleState = ItemLifecycleState.Broken;
                IsActive = false;
            }

            return dealt;
        }

        /// <summary>
        /// Re-syncs <see cref="OverallCondition"/> and <see cref="GameEntity.Health"/>
        /// from the underlying <see cref="Item"/> after external durability modifications
        /// (e.g., via <see cref="IDurabilityService"/>).
        /// </summary>
        public void RefreshCondition()
        {
            if (Item is null)
                return;

            OverallCondition = DurabilityService.ComputeOverallCondition(Item);
            Health = (float)OverallCondition;

            if (OverallCondition <= 0.0 || Item.LifecycleState == ItemLifecycleState.Broken)
            {
                IsActive = false;
            }
        }

        /// <summary>
        /// Binds a full item instance to this drop and syncs identity/condition fields.
        /// </summary>
        public void AttachItem(ItemInstance item)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            ItemId = item.ItemId;
            Name = item.Name;
            OverallCondition = DurabilityService.ComputeOverallCondition(item);
            Health = (float)OverallCondition;
        }
    }
}
