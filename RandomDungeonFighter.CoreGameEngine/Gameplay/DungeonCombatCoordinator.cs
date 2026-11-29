using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Shared attack and resource-drop orchestration, independent of renderer or input system.</summary>
public static class DungeonCombatCoordinator
{
    public static double ResolveIncomingHit(MonsterService monsters, CombatService? combat,
        MiningDamageService? damageService, Character player, MonsterInstance attacker,
        Func<MonsterInstance, double> surfaceHardness, CelestialBodyState? body)
    {
        var weapon = monsters.BuildCreatureAttack(attacker);
        if (combat is null)
        {
            var fallback = monsters.ComputeAttackDamage(attacker, damageService);
            player.ApplyDamage(fallback);
            return fallback;
        }

        var attack = weapon?.Attack;
        if (attack is null)
        {
            var damage = monsters.ComputeAttackDamage(attacker, damageService);
            attack = new AttackDefinition
            {
                RawDamage = damage,
                StrikeIntensity = damage,
                WeaponSurfaceHardness = surfaceHardness(attacker),
                WeaponType = WeaponType.Blunt
            };
        }

        var target = new CombatTarget { Target = player, Attack = attack };
        var source = CombatSource.FromCreature(attacker.Id, attacker.Name);
        var report = combat.ResolveCombat(target, source,
            attackerWeaponId: weapon is not null ? (EntityId?)weapon.WeaponId : null,
            contactPartId: weapon is not null ? (EntityId?)weapon.ContactPartId : null);

        if (report?.CreatedPlacedObject is not null)
            body?.PlacedObjects.Add(report.CreatedPlacedObject);

        return attack.RawDamage;
    }

    public static MonsterService.AttackMonsterResult? TryPlayerAttackMonster(MonsterService monsters,
        Character? player, float absX, float absY, long absZ, int depthLevel, double damage,
        VoxelGeometryState? geometry, DoorManager? doors)
    {
        if (player is null || !player.IsActive)
            return null;

        var weapon = monsters.BuildCreatureAttack(player);
        var effectiveDamage = weapon?.Attack.RawDamage ?? damage;
        if (effectiveDamage <= 0 && weapon is null)
            return null;

        return monsters.TryPlayerAttackMonster(absX, absY, absZ, depthLevel, effectiveDamage,
            player.Strength, player.Dexterity, player.BloodStrengthMultiplier,
            weapon?.DerivedStats.HandlingDemand ?? 0.0, weapon, geometry, doors);
    }

    /// <summary>Preserves the planar collision semantics until the 3D movement stories replace them.</summary>
    public static void ApplyLegacyKnockback(SegmentWorld world, float absX, float absY, MonsterInstance attacker)
    {
        var dx = absX - attacker.X;
        var dy = absY - attacker.Y;
        var distance = MathF.Sqrt(dx * dx + dy * dy);
        if (distance <= 0.01f)
            return;

        var x = world.Player.X + dx / distance * MonsterAI.KnockbackDistance;
        var y = world.Player.Y + dy / distance * MonsterAI.KnockbackDistance;
        if (world.IsWalkable(x, y))
        {
            world.Player.X = x;
            world.Player.Y = y;
        }
    }

    public static int ScatterCorpseResources(MonsterService.AttackCorpseResult hit,
        long absZ, CelestialBodyState body, Random random)
    {
        if (!hit.WasDestroyed)
            return 0;
        var count = hit.Corpse.ResourceChunks.Count;
        foreach (var chunk in hit.Corpse.ResourceChunks.Values)
        {
            var angle = random.NextDouble() * Math.PI * 2.0;
            var distance = 0.3 + random.NextDouble() * 1.2;
            chunk.X = hit.WorldX + (float)(Math.Cos(angle) * distance);
            chunk.Y = hit.WorldY + (float)(Math.Sin(angle) * distance);
            chunk.Z = absZ;
            chunk.IsActive = true;
            body.ResourceChunks.Add(chunk);
        }
        hit.Corpse.ClearResourceChunks();
        return count;
    }
}
