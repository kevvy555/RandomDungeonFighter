using System;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects
{
    /// <summary>
    /// An item that has been dropped into the world and can be attacked / destroyed
    /// by any entity. Implements <see cref="IDamageable"/> with full per-part durability
    /// semantics (design decision D5).
    /// </summary>
    public sealed class DroppedItemEntity : WorldObjectBase, IDamageable
    {
        /// <summary>
        /// The full item instance (parts, connections, lifecycle state, etc.).
        /// Durability wear is applied through the <see cref="IDurabilityService"/>.
        /// </summary>
        public ItemInstance Item { get; }

        /// <summary>
        /// Cached overall condition (0..1) updated after each damage application.
        /// </summary>
        public double OverallCondition { get; private set; } = 1.0;

        public DroppedItemEntity(ItemInstance item, float x, float y)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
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

        public bool IsTargetable => IsActive && Item.LifecycleState != ItemLifecycleState.Broken;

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
            OverallCondition = DurabilityService.ComputeOverallCondition(Item);
            Health = (float)OverallCondition;

            if (OverallCondition <= 0.0 || Item.LifecycleState == ItemLifecycleState.Broken)
            {
                IsActive = false;
            }
        }
    }
}
