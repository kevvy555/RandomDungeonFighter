using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Species;

/// <summary>
/// Provides pre-built <see cref="SpeciesDefinition"/>, <see cref="SpeciesCombatProfile"/>,
/// and <see cref="SpeciesSpawnProfile"/> for the four initial playable / monster species.
/// Call <see cref="SeedAll"/> to register everything into a <see cref="SpeciesDefinitionStore"/>.
/// </summary>
public static class InitialSpeciesData
{
    // ── Material IDs ─────────────────────────────────────────────────────
    private static readonly DefinitionId Flesh = new("mat_flesh");

    // ── Tissue helpers ───────────────────────────────────────────────────
    private static readonly IReadOnlyList<BodyPartTissue> SkinFlesh
        = new[] { BodyPartTissue.Skin, BodyPartTissue.Flesh };

    private static readonly IReadOnlyList<BodyPartTissue> SkinFleshBone
        = new[] { BodyPartTissue.Skin, BodyPartTissue.Flesh, BodyPartTissue.Bone };

    private static readonly IReadOnlyList<BodyPartTissue> FleshOnly
        = new[] { BodyPartTissue.Flesh };

    // ── Public API ───────────────────────────────────────────────────────

    /// <summary>Registers all initial species into the provided store.</summary>
    public static void SeedAll(SpeciesDefinitionStore store)
    {
        store.Register(Human.Definition);
        store.Register(Human.CombatProfile);
        store.Register(Human.SpawnProfile);

        store.Register(Elf.Definition);
        store.Register(Elf.CombatProfile);
        store.Register(Elf.SpawnProfile);

        store.Register(Dwarf.Definition);
        store.Register(Dwarf.CombatProfile);
        store.Register(Dwarf.SpawnProfile);

        store.Register(Orc.Definition);
        store.Register(Orc.CombatProfile);
        store.Register(Orc.SpawnProfile);

        store.Register(OrcBoss.Definition);
        store.Register(OrcBoss.CombatProfile);
        store.Register(OrcBoss.SpawnProfile);

        store.Register(OrcSpider.Definition);
        store.Register(OrcSpider.CombatProfile);
        store.Register(OrcSpider.SpawnProfile);
    }

    // ── Human ────────────────────────────────────────────────────────────

    public static class Human
    {
        public const string Id = "human";

        public static readonly SpeciesDefinition Definition = new(
            SpeciesId:            Id,
            DisplayName:          "Human",
            BodyPartSlots:        BuildHumanSlots(),
            DefaultBodyMaterialId: Flesh,
            MinTotalHeight:       1.6,
            MaxTotalHeight:       1.9)
        {
            WearCapabilities = BuildHumanoidWearCapabilities(),
            DetachedLimbGroups = BuildHumanoidDetachedLimbGroups(),
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Brain, Count = 1, ContainedIn = BodyPartType.Head, IsVital = true, DeathTimerSeconds = null, FailureOrganHealthMax = 0.35f },
                new() { OrganType = BodyPartType.Heart, Count = 1, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 300.0 },
                new() { OrganType = BodyPartType.Lung,  Count = 2, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 600.0 },
            }
        };

        public static readonly SpeciesCombatProfile CombatProfile = new(
            SpeciesId:        Id,
            BaseDamage:       8.0,
            AttackCooldown:   1.1f,
            AttackRange:      1.5f,
            VisionRange:      40f,
            VisionArcDegrees: 120f,
            LootMaterialId:   "mat_meat",
            LootCount:        1);

        public static readonly SpeciesSpawnProfile SpawnProfile = new(
            SpeciesId:             Id,
            MinDepthLevel:         0,
            MaxPerLevel:           20,
            SpawnChance:           0.0f,   // no content assets yet
            BaseStatMin:           10000,
            BaseStatMax:           10200,
            StatScalePerLevel:     0.5f,
            BaseStamina:           100.0,
            StaminaRegenPerSecond: 10.0,
            BaseHealth:            80.0,
            HealthRegenPerSecond:  0.5f,
            SpeedTilesPerSecond:   3.0f,
            SpritePrefix:          "Images/Monsters/Human/Human",
            DeadSpritePath:        "Images/Monsters/Human/DeadHuman",
            CollisionRadius:       0.4f);
    }

    // ── Elf ──────────────────────────────────────────────────────────────

    public static class Elf
    {
        public const string Id = "elf";

        public static readonly SpeciesDefinition Definition = new(
            SpeciesId:             Id,
            DisplayName:           "Elf",
            BodyPartSlots:         BuildElfSlots(),
            DefaultBodyMaterialId: Flesh,
            MinTotalHeight:        1.7,
            MaxTotalHeight:        2.1)
        {
            WearCapabilities = BuildHumanoidWearCapabilities(),
            DetachedLimbGroups = BuildHumanoidDetachedLimbGroups(),
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Brain, Count = 1, ContainedIn = BodyPartType.Head, IsVital = true, DeathTimerSeconds = null, FailureOrganHealthMax = 0.35f },
                new() { OrganType = BodyPartType.Heart, Count = 1, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 300.0 },
                new() { OrganType = BodyPartType.Lung,  Count = 2, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 600.0 },
            }
        };

        public static readonly SpeciesCombatProfile CombatProfile = new(
            SpeciesId:        Id,
            BaseDamage:       7.0,
            AttackCooldown:   0.9f,
            AttackRange:      1.5f,
            VisionRange:      45f,
            VisionArcDegrees: 140f,
            LootMaterialId:   "mat_meat",
            LootCount:        1);

        public static readonly SpeciesSpawnProfile SpawnProfile = new(
            SpeciesId:             Id,
            MinDepthLevel:         0,
            MaxPerLevel:           15,
            SpawnChance:           0.0f,   // no content assets yet
            BaseStatMin:           100,
            BaseStatMax:           120,
            StatScalePerLevel:     0.6f,
            BaseStamina:           90.0,
            StaminaRegenPerSecond: 6.0,
            BaseHealth:            70.0,
            HealthRegenPerSecond:  0.3f,
            SpeedTilesPerSecond:   3.5f,
            SpritePrefix:          "Images/Monsters/Elf/Elf",
            DeadSpritePath:        "Images/Monsters/Elf/DeadElf",
            CollisionRadius:       0.35f);
    }

    // ── Dwarf ────────────────────────────────────────────────────────────

    public static class Dwarf
    {
        public const string Id = "dwarf";

        public static readonly SpeciesDefinition Definition = new(
            SpeciesId:             Id,
            DisplayName:           "Dwarf",
            BodyPartSlots:         BuildDwarfSlots(),
            DefaultBodyMaterialId: Flesh,
            MinTotalHeight:        0.9,
            MaxTotalHeight:        1.3)
        {
            WearCapabilities = BuildHumanoidWearCapabilities(),
            DetachedLimbGroups = BuildHumanoidDetachedLimbGroups(),
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Brain, Count = 1, ContainedIn = BodyPartType.Head, IsVital = true, DeathTimerSeconds = null, FailureOrganHealthMax = 0.35f },
                new() { OrganType = BodyPartType.Heart, Count = 1, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 300.0 },
                new() { OrganType = BodyPartType.Lung,  Count = 2, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 600.0 },
            }
        };

        public static readonly SpeciesCombatProfile CombatProfile = new(
            SpeciesId:        Id,
            BaseDamage:       10.0,
            AttackCooldown:   1.3f,
            AttackRange:      1.2f,
            VisionRange:      30f,
            VisionArcDegrees: 110f,
            LootMaterialId:   "mat_meat",
            LootCount:        1);

        public static readonly SpeciesSpawnProfile SpawnProfile = new(
            SpeciesId:             Id,
            MinDepthLevel:         0,
            MaxPerLevel:           20,
            SpawnChance:           0.0f,   // no content assets yet
            BaseStatMin:           2,
            BaseStatMax:           6,
            StatScalePerLevel:     0.4f,
            BaseStamina:           120.0,
            StaminaRegenPerSecond: 4.0,
            BaseHealth:            100.0,
            HealthRegenPerSecond:  0.8f,
            SpeedTilesPerSecond:   2.0f,
            SpritePrefix:          "Images/Monsters/Dwarf/Dwarf",
            DeadSpritePath:        "Images/Monsters/Dwarf/DeadDwarf",
            CollisionRadius:       0.45f);
    }

    // ── Orc ──────────────────────────────────────────────────────────────

    public static class Orc
    {
        public const string Id = "orc";

        public static readonly SpeciesDefinition Definition = new(
            SpeciesId:             Id,
            DisplayName:           "Orc",
            BodyPartSlots:         BuildOrcSlots(),
            DefaultBodyMaterialId: Flesh,
            MinTotalHeight:        1.7,
            MaxTotalHeight:        2.2)
        {
            WearCapabilities = BuildHumanoidWearCapabilities(),
            DetachedLimbGroups = BuildHumanoidDetachedLimbGroups(),
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Brain, Count = 1, ContainedIn = BodyPartType.Head, IsVital = true, DeathTimerSeconds = null, FailureOrganHealthMax = 0.35f },
                new() { OrganType = BodyPartType.Heart, Count = 1, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 240.0 },
                new() { OrganType = BodyPartType.Lung,  Count = 2, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 480.0 },
            }
        };

        public static readonly SpeciesCombatProfile CombatProfile = new(
            SpeciesId:        Id,
            BaseDamage:       15.0,
            AttackCooldown:   1.2f,
            AttackRange:      1.8f,
            VisionRange:      40f,
            VisionArcDegrees: 120f,
            LootMaterialId:   "mat_meat",
            LootCount:        2);

        public static readonly SpeciesSpawnProfile SpawnProfile = new(
            SpeciesId:             Id,
            MinDepthLevel:         0,
            MaxPerLevel:           15,
            SpawnChance:           0.9f,
            BaseStatMin:           2,
            BaseStatMax:           7,
            StatScalePerLevel:     0.7f,
            BaseStamina:           150.0,
            StaminaRegenPerSecond: 3.0,
            BaseHealth:            80.0,
            HealthRegenPerSecond:  0.5f,
            SpeedTilesPerSecond:   2.5f,
            SpritePrefix:          "Images/Creatures/Orc/Limbs/Orc",
            DeadSpritePath:        "Images/Creatures/Orc/Limbs/DeadOrc",
            CollisionRadius:       0.4f);
    }

    // ── Orc Boss ─────────────────────────────────────────────────────────

    public static class OrcBoss
    {
        public const string Id = "orc_boss";

        public static readonly SpeciesDefinition Definition = new(
            SpeciesId:             Id,
            DisplayName:           "Orc Boss",
            BodyPartSlots:         BuildOrcBossSlots(),
            DefaultBodyMaterialId: Flesh,
            MinTotalHeight:        4.125,   // 1.7 × 1.25
            MaxTotalHeight:        4.75)    // 2.2 × 1.25
        {
            WearCapabilities = BuildHumanoidWearCapabilities(),
            DetachedLimbGroups = BuildHumanoidDetachedLimbGroups(),
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Brain, Count = 1, ContainedIn = BodyPartType.Head, IsVital = true, DeathTimerSeconds = null, FailureOrganHealthMax = 0.35f },
                new() { OrganType = BodyPartType.Heart, Count = 1, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 360.0 },
                new() { OrganType = BodyPartType.Lung,  Count = 2, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 720.0 },
            }
        };

        public static readonly SpeciesCombatProfile CombatProfile = new(
            SpeciesId:        Id,
            BaseDamage:       30.0,
            AttackCooldown:   1.0f,
            AttackRange:      2.25f,
            VisionRange:      50f,
            VisionArcDegrees: 140f,
            LootMaterialId:   "mat_meat",
            LootCount:        4);

        public static readonly SpeciesSpawnProfile SpawnProfile = new(
            SpeciesId:             Id,
            MinDepthLevel:         0,
            MaxPerLevel:           1,
            SpawnChance:           0.0f,   // never spawned by normal spawner
            BaseStatMin:           4,
            BaseStatMax:           14,     // 7 × 2
            StatScalePerLevel:     0.7f,
            BaseStamina:           250.0,
            StaminaRegenPerSecond: 4.0,
            BaseHealth:            240.0,  // 80 × 3
            HealthRegenPerSecond:  1.0f,
            SpeedTilesPerSecond:   2.0f,
            SpritePrefix:          "Images/Creatures/Orc/Limbs/Orc",
            DeadSpritePath:        "Images/Creatures/Orc/Limbs/DeadOrc",
            CollisionRadius:       0.5f);  // fallback; overridden by body-derived radius
    }

    // ── Orc Spider ────────────────────────────────────────────────────────

    public static class OrcSpider
    {
        public const string Id = "orc_spider";

        public static readonly SpeciesDefinition Definition = new(
            SpeciesId:             Id,
            DisplayName:           "Orc Spider",
            BodyPartSlots:         BuildOrcSpiderSlots(),
            DefaultBodyMaterialId: Flesh,
            MinTotalHeight:        1.7,
            MaxTotalHeight:        2.2)
        {
            WearCapabilities = BuildHumanoidWearCapabilities(),
            DetachedLimbGroups = BuildHumanoidDetachedLimbGroups(),
            Organs = new List<OrganDefinition>
            {
                new() { OrganType = BodyPartType.Brain, Count = 2, ContainedIn = BodyPartType.Head, IsVital = true, DeathTimerSeconds = null, FailureOrganHealthMax = 0.35f },
                new() { OrganType = BodyPartType.Heart, Count = 2, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 240.0 },
                new() { OrganType = BodyPartType.Lung,  Count = 4, ContainedIn = BodyPartType.Torso, IsVital = true, DeathTimerSeconds = 480.0 },
            }
        };

        public static readonly SpeciesCombatProfile CombatProfile = new(
            SpeciesId:        Id,
            BaseDamage:       18.0,
            AttackCooldown:   1.0f,
            AttackRange:      2.0f,
            VisionRange:      50f,
            VisionArcDegrees: 180f,
            LootMaterialId:   "mat_meat",
            LootCount:        3);

        public static readonly SpeciesSpawnProfile SpawnProfile = new(
            SpeciesId:             Id,
            MinDepthLevel:         0,
            MaxPerLevel:           5,
            SpawnChance:           0.0f,
            BaseStatMin:           3,
            BaseStatMax:           9,
            StatScalePerLevel:     0.8f,
            BaseStamina:           200.0,
            StaminaRegenPerSecond: 4.0,
            BaseHealth:            140.0,
            HealthRegenPerSecond:  0.8f,
            SpeedTilesPerSecond:   3.0f,
            SpritePrefix:          "Images/Creatures/Orc_Spider/Limbs/Orc",
            DeadSpritePath:        "Images/Creatures/Orc_Spider/Limbs/DeadOrc",
            CollisionRadius:       0.5f);
    }

    // ── Species-specific body-part slot builders ──────────────────────────
    // Each species has distinct proportions based on classic fantasy archetypes.
    // Min/Max ranges provide random variation between individuals of the same species.
    // The generator's height-based proportional scaling ensures overall body consistency.

    /// <summary>
    /// Human: balanced, average proportions. Athletic build with moderate variation.
    /// </summary>
    private static IReadOnlyList<BodyPartSlotTemplate> BuildHumanSlots()
    {
        return new List<BodyPartSlotTemplate>
        {
            new(BodyPartType.Head,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.17, MaxWidth: 0.22,
                MinHeight: 0.21, MaxHeight: 0.26,
                MinDepth: 0.17, MaxDepth: 0.21,
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone,
                SpritePathTemplate: null,
                SubParts: BuildSubFaceSlots(earMinH: 0.05, earMaxH: 0.07)),

            new(BodyPartType.Torso,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.35, MaxWidth: 0.50,
                MinHeight: 0.50, MaxHeight: 0.65,
                MinDepth: 0.20, MaxDepth: 0.28,
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone),

            new(BodyPartType.Shoulder,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.1, MaxWidth: 0.115,
                MinHeight: 0.035, MaxHeight: 0.058,
                MinDepth: 0.1, MaxDepth: 0.115,
                MaterialOverride: null, BleedRateMultiplier: 0.8, Tissues: SkinFleshBone),

            new(BodyPartType.UpperArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.12, MaxWidth: 0.12,
                MinHeight: 0.25, MaxHeight: 0.25,
                MinDepth: 0.12, MaxDepth: 0.12,
                MaterialOverride: null, BleedRateMultiplier: 1.2, Tissues: SkinFleshBone),

            new(BodyPartType.LowerArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.08, MaxWidth: 0.08,
                MinHeight: 0.24, MaxHeight: 0.24,
                MinDepth: 0.08, MaxDepth: 0.08,
                MaterialOverride: null, BleedRateMultiplier: 1.0, Tissues: SkinFleshBone),

            new(BodyPartType.Hand,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.08, MaxWidth: 0.08,
                MinHeight: 0.10, MaxHeight: 0.10,
                MinDepth: 0.02, MaxDepth: 0.04,
                MaterialOverride: null, BleedRateMultiplier: 0.5, Tissues: SkinFleshBone,
                SubParts: BuildFingerSubSlots(5, 5, 0.01, 0.01, 0.08, 0.08, 0.01, 0.01, 0.1, SkinFleshBone)),

            new(BodyPartType.UpperLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.14, MaxWidth: 0.14,
                MinHeight: 0.60, MaxHeight: 0.60,
                MinDepth: 0.09, MaxDepth: 0.14,
                MaterialOverride: null, BleedRateMultiplier: 2.0, Tissues: SkinFleshBone),

            new(BodyPartType.LowerLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.10, MaxWidth: 0.10,
                MinHeight: 0.60, MaxHeight: 0.60,
                MinDepth: 0.07, MaxDepth: 0.11,
                MaterialOverride: null, BleedRateMultiplier: 1.8, Tissues: SkinFleshBone),

            new(BodyPartType.Foot,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.10, MaxWidth: 0.10,
                MinHeight: 0.04, MaxHeight: 0.04,
                MinDepth: 0.20, MaxDepth: 0.20,
                MaterialOverride: null, BleedRateMultiplier: 0.5, Tissues: SkinFleshBone,
                SubParts: BuildToeSubSlots(5, 5, 0.01, 0.02, 0.03, 0.05, 0.02, 0.04, 0.05, SkinFleshBone)),
        };
    }

    /// <summary>
    /// Elf: tall and slender. Narrow torso, long thin limbs, small delicate hands/feet,
    /// tall pointed ears. Graceful build with less bulk variation.
    /// </summary>
    private static IReadOnlyList<BodyPartSlotTemplate> BuildElfSlots()
    {
        return new List<BodyPartSlotTemplate>
        {
            // Narrower head, slightly taller
            new(BodyPartType.Head,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.14, MaxWidth: 0.18,
                MinHeight: 0.22, MaxHeight: 0.28,
                MinDepth: 0.14, MaxDepth: 0.17,
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone,
                SpritePathTemplate: null,
                SubParts: BuildSubFaceSlots(earMinH: 0.08, earMaxH: 0.12)), // tall pointed ears

            // Narrow, elongated torso
            new(BodyPartType.Torso,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.28, MaxWidth: 0.40,
                MinHeight: 0.55, MaxHeight: 0.72,
                MinDepth: 0.16, MaxDepth: 0.22,
                MaterialOverride: null, BleedRateMultiplier: 1.3, Tissues: SkinFleshBone),

            // Narrow shoulder caps
            new(BodyPartType.Shoulder,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.05, MaxWidth: 0.08,
                MinHeight: 0.03, MaxHeight: 0.045,
                MinDepth: 0.05, MaxDepth: 0.08,
                MaterialOverride: null, BleedRateMultiplier: 0.7, Tissues: SkinFleshBone),

            // Long, thin upper arms
            new(BodyPartType.UpperArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.04, MaxWidth: 0.07,
                MinHeight: 0.30, MaxHeight: 0.40,
                MinDepth: 0.04, MaxDepth: 0.07,
                MaterialOverride: null, BleedRateMultiplier: 1.0, Tissues: SkinFleshBone),

            // Long, thin forearms
            new(BodyPartType.LowerArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.035, MaxWidth: 0.06,
                MinHeight: 0.28, MaxHeight: 0.36,
                MinDepth: 0.035, MaxDepth: 0.06,
                MaterialOverride: null, BleedRateMultiplier: 0.8, Tissues: SkinFleshBone),

            // Small, delicate hands
            new(BodyPartType.Hand,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.05, MaxWidth: 0.08,
                MinHeight: 0.09, MaxHeight: 0.12,
                MinDepth: 0.015, MaxDepth: 0.03,
                MaterialOverride: null, BleedRateMultiplier: 0.4, Tissues: SkinFleshBone,
                SubParts: BuildFingerSubSlots(5, 5, 0.008, 0.015, 0.07, 0.10, 0.008, 0.015, 0.08, SkinFleshBone)),

            // Long, lean thighs
            new(BodyPartType.UpperLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.07, MaxWidth: 0.11,
                MinHeight: 0.42, MaxHeight: 0.55,
                MinDepth: 0.07, MaxDepth: 0.11,
                MaterialOverride: null, BleedRateMultiplier: 1.8, Tissues: SkinFleshBone),

            // Long, lean calves
            new(BodyPartType.LowerLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.05, MaxWidth: 0.09,
                MinHeight: 0.40, MaxHeight: 0.50,
                MinDepth: 0.05, MaxDepth: 0.09,
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone),

            // Narrow, light feet
            new(BodyPartType.Foot,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.06, MaxWidth: 0.09,
                MinHeight: 0.04, MaxHeight: 0.06,
                MinDepth: 0.20, MaxDepth: 0.26,
                MaterialOverride: null, BleedRateMultiplier: 0.4, Tissues: SkinFleshBone,
                SubParts: BuildToeSubSlots(5, 5, 0.008, 0.015, 0.025, 0.04, 0.015, 0.03, 0.04, SkinFleshBone)),
        };
    }

    /// <summary>
    /// Dwarf: short and stocky. Very wide barrel torso, thick short limbs,
    /// oversized hands and feet, broad head. Built like a fireplug.
    /// </summary>
    private static IReadOnlyList<BodyPartSlotTemplate> BuildDwarfSlots()
    {
        return new List<BodyPartSlotTemplate>
        {
            // Broad, squat head
            new(BodyPartType.Head,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.20, MaxWidth: 0.28,
                MinHeight: 0.19, MaxHeight: 0.24,
                MinDepth: 0.20, MaxDepth: 0.26,
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone,
                SpritePathTemplate: null,
                SubParts: BuildSubFaceSlots(earMinH: 0.04, earMaxH: 0.06)), // small rounded ears

            // Wide barrel chest — significantly wider and deeper than other species
            new(BodyPartType.Torso,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.45, MaxWidth: 0.65,
                MinHeight: 0.40, MaxHeight: 0.52,
                MinDepth: 0.28, MaxDepth: 0.38,
                MaterialOverride: null, BleedRateMultiplier: 1.8, Tissues: SkinFleshBone),

            // Broad, thick shoulder caps
            new(BodyPartType.Shoulder,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.04, MaxHeight: 0.065,
                MinDepth: 0.09, MaxDepth: 0.14,
                MaterialOverride: null, BleedRateMultiplier: 0.9, Tissues: SkinFleshBone),

            // Short, thick upper arms
            new(BodyPartType.UpperArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.08, MaxWidth: 0.13,
                MinHeight: 0.18, MaxHeight: 0.25,
                MinDepth: 0.08, MaxDepth: 0.13,
                MaterialOverride: null, BleedRateMultiplier: 1.4, Tissues: SkinFleshBone),

            // Short, thick forearms
            new(BodyPartType.LowerArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.07, MaxWidth: 0.11,
                MinHeight: 0.16, MaxHeight: 0.22,
                MinDepth: 0.07, MaxDepth: 0.11,
                MaterialOverride: null, BleedRateMultiplier: 1.2, Tissues: SkinFleshBone),

            // Large, meaty hands — built for hammers and picks
            new(BodyPartType.Hand,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.09, MaxWidth: 0.13,
                MinHeight: 0.10, MaxHeight: 0.15,
                MinDepth: 0.03, MaxDepth: 0.05,
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildFingerSubSlots(5, 5, 0.012, 0.025, 0.04, 0.07, 0.012, 0.025, 0.12, SkinFleshBone)),

            // Short, very thick thighs — tree trunks
            new(BodyPartType.UpperLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.12, MaxWidth: 0.18,
                MinHeight: 0.25, MaxHeight: 0.34,
                MinDepth: 0.12, MaxDepth: 0.18,
                MaterialOverride: null, BleedRateMultiplier: 2.2, Tissues: SkinFleshBone),

            // Short, thick calves
            new(BodyPartType.LowerLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.10, MaxWidth: 0.15,
                MinHeight: 0.22, MaxHeight: 0.30,
                MinDepth: 0.10, MaxDepth: 0.15,
                MaterialOverride: null, BleedRateMultiplier: 2.0, Tissues: SkinFleshBone),

            // Wide, flat feet — stable base
            new(BodyPartType.Foot,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.10, MaxWidth: 0.14,
                MinHeight: 0.05, MaxHeight: 0.08,
                MinDepth: 0.20, MaxDepth: 0.26,
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildToeSubSlots(5, 5, 0.012, 0.022, 0.03, 0.05, 0.02, 0.04, 0.06, SkinFleshBone)),
        };
    }

    /// <summary>
    /// Orc: massive and brutish. Very wide, deep torso, thick powerful arms,
    /// oversized hands, wide-stance legs. Heavy and intimidating.
    /// </summary>
    private static IReadOnlyList<BodyPartSlotTemplate> BuildOrcSlots()
    {
        return new List<BodyPartSlotTemplate>
        {
            // Heavy brow, wide jaw, thick skull
            new(BodyPartType.Head,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.20, MaxWidth: 0.27,
                MinHeight: 0.22, MaxHeight: 0.28,
                MinDepth: 0.20, MaxDepth: 0.26,
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone,
                SpritePathTemplate: null,
                SubParts: BuildSubFaceSlots(earMinH: 0.05, earMaxH: 0.08)), // slightly pointed ears

            // Massive barrel torso — broadest of all species
            new(BodyPartType.Torso,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.48, MaxWidth: 0.68,
                MinHeight: 0.52, MaxHeight: 0.70,
                MinDepth: 0.26, MaxDepth: 0.36,
                MaterialOverride: null, BleedRateMultiplier: 1.8, Tissues: SkinFleshBone),

            // Heavy shoulder caps
            new(BodyPartType.Shoulder,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.10, MaxWidth: 0.15,
                MinHeight: 0.04, MaxHeight: 0.07,
                MinDepth: 0.10, MaxDepth: 0.15,
                MaterialOverride: null, BleedRateMultiplier: 0.9, Tissues: SkinFleshBone),

            // Thick, powerful upper arms
            new(BodyPartType.UpperArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.28, MaxHeight: 0.38,
                MinDepth: 0.09, MaxDepth: 0.14,
                MaterialOverride: null, BleedRateMultiplier: 1.4, Tissues: SkinFleshBone),

            // Thick forearms
            new(BodyPartType.LowerArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.07, MaxWidth: 0.11,
                MinHeight: 0.26, MaxHeight: 0.34,
                MinDepth: 0.07, MaxDepth: 0.11,
                MaterialOverride: null, BleedRateMultiplier: 1.2, Tissues: SkinFleshBone),

            // Large, brutish hands
            new(BodyPartType.Hand,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.11, MaxHeight: 0.16,
                MinDepth: 0.03, MaxDepth: 0.05,
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildFingerSubSlots(5, 5, 0.012, 0.025, 0.05, 0.08, 0.012, 0.025, 0.12, SkinFleshBone)),

            // Powerful thighs — wide stance
            new(BodyPartType.UpperLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.11, MaxWidth: 0.17,
                MinHeight: 0.36, MaxHeight: 0.48,
                MinDepth: 0.11, MaxDepth: 0.17,
                MaterialOverride: null, BleedRateMultiplier: 2.2, Tissues: SkinFleshBone),

            // Thick calves
            new(BodyPartType.LowerLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.34, MaxHeight: 0.44,
                MinDepth: 0.09, MaxDepth: 0.14,
                MaterialOverride: null, BleedRateMultiplier: 2.0, Tissues: SkinFleshBone),

            // Wide, heavy feet
            new(BodyPartType.Foot,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.05, MaxHeight: 0.09,
                MinDepth: 0.24, MaxDepth: 0.32,
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildToeSubSlots(5, 5, 0.012, 0.022, 0.03, 0.06, 0.022, 0.045, 0.06, SkinFleshBone)),
        };
    }

    /// <summary>
    /// Orc Boss: same structure as Orc but all dimensions scaled by 1.25×+.
    /// Produces genuinely larger body parts for a physically imposing boss.
    /// </summary>
    private static IReadOnlyList<BodyPartSlotTemplate> BuildOrcBossSlots()
    {
        return new List<BodyPartSlotTemplate>
        {
            // Massive skull with heavy brow
            new(BodyPartType.Head,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.25, MaxWidth: 0.34,     // 0.20/0.27 × 1.25
                MinHeight: 0.28, MaxHeight: 0.35,   // 0.22/0.28 × 1.25
                MinDepth: 0.25, MaxDepth: 0.33,     // 0.20/0.26 × 1.25
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone,
                SpritePathTemplate: null,
                SubParts: BuildSubFaceSlots(earMinH: 0.06, earMaxH: 0.10)),

            // Enormous barrel torso
            new(BodyPartType.Torso,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.60, MaxWidth: 0.85,     // 0.48/0.68 × 1.25
                MinHeight: 0.65, MaxHeight: 0.88,   // 0.52/0.70 × 1.25
                MinDepth: 0.33, MaxDepth: 0.45,     // 0.26/0.36 × 1.25
                MaterialOverride: null, BleedRateMultiplier: 1.8, Tissues: SkinFleshBone),

            // Enormous shoulder caps
            new(BodyPartType.Shoulder,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.13, MaxWidth: 0.19,     // 0.10/0.15 × 1.25
                MinHeight: 0.05, MaxHeight: 0.09,   // 0.04/0.07 × 1.25
                MinDepth: 0.13, MaxDepth: 0.19,
                MaterialOverride: null, BleedRateMultiplier: 0.9, Tissues: SkinFleshBone),

            // Massive upper arms
            new(BodyPartType.UpperArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.11, MaxWidth: 0.18,     // 0.09/0.14 × 1.25
                MinHeight: 0.35, MaxHeight: 0.48,   // 0.28/0.38 × 1.25
                MinDepth: 0.11, MaxDepth: 0.18,
                MaterialOverride: null, BleedRateMultiplier: 1.4, Tissues: SkinFleshBone),

            // Thick forearms
            new(BodyPartType.LowerArm,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.09, MaxWidth: 0.14,     // 0.07/0.11 × 1.25
                MinHeight: 0.33, MaxHeight: 0.43,   // 0.26/0.34 × 1.25
                MinDepth: 0.09, MaxDepth: 0.14,
                MaterialOverride: null, BleedRateMultiplier: 1.2, Tissues: SkinFleshBone),

            // Huge brutish hands
            new(BodyPartType.Hand,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.11, MaxWidth: 0.18,     // 0.09/0.14 × 1.25
                MinHeight: 0.14, MaxHeight: 0.20,   // 0.11/0.16 × 1.25
                MinDepth: 0.04, MaxDepth: 0.06,
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildFingerSubSlots(5, 5, 0.015, 0.031, 0.06, 0.10, 0.015, 0.031, 0.12, SkinFleshBone)),

            // Tree-trunk thighs
            new(BodyPartType.UpperLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.14, MaxWidth: 0.21,     // 0.11/0.17 × 1.25
                MinHeight: 0.45, MaxHeight: 0.60,   // 0.36/0.48 × 1.25
                MinDepth: 0.14, MaxDepth: 0.21,
                MaterialOverride: null, BleedRateMultiplier: 2.2, Tissues: SkinFleshBone),

            // Thick calves
            new(BodyPartType.LowerLeg,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.11, MaxWidth: 0.18,     // 0.09/0.14 × 1.25
                MinHeight: 0.43, MaxHeight: 0.55,   // 0.34/0.44 × 1.25
                MinDepth: 0.11, MaxDepth: 0.18,
                MaterialOverride: null, BleedRateMultiplier: 2.0, Tissues: SkinFleshBone),

            // Wide, heavy feet
            new(BodyPartType.Foot,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.11, MaxWidth: 0.18,     // 0.09/0.14 × 1.25
                MinHeight: 0.06, MaxHeight: 0.11,   // 0.05/0.09 × 1.25
                MinDepth: 0.30, MaxDepth: 0.40,     // 0.24/0.32 × 1.25
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildToeSubSlots(5, 5, 0.015, 0.028, 0.04, 0.08, 0.028, 0.056, 0.06, SkinFleshBone)),
        };
    }

    /// <summary>
    /// Orc Spider: four legs, four arms, two heads, 16 fingers, four ears.
    /// Uses the same proportions as the standard Orc — just more of everything.
    /// </summary>
    private static IReadOnlyList<BodyPartSlotTemplate> BuildOrcSpiderSlots()
    {
        return new List<BodyPartSlotTemplate>
        {
            // Two heavy orc heads, each with face sub-parts (2 ears each = 4 total)
            new(BodyPartType.Head,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.20, MaxWidth: 0.27,
                MinHeight: 0.22, MaxHeight: 0.28,
                MinDepth: 0.20, MaxDepth: 0.26,
                MaterialOverride: null, BleedRateMultiplier: 1.5, Tissues: SkinFleshBone,
                SpritePathTemplate: null,
                SubParts: BuildSubFaceSlots(earMinH: 0.05, earMaxH: 0.08)),

            // Massive barrel torso — supports four arms and four legs
            new(BodyPartType.Torso,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.55, MaxWidth: 0.78,
                MinHeight: 0.60, MaxHeight: 0.80,
                MinDepth: 0.30, MaxDepth: 0.42,
                MaterialOverride: null, BleedRateMultiplier: 1.8, Tissues: SkinFleshBone),

            // Four shoulder caps
            new(BodyPartType.Shoulder,
                MinCount: 4, MaxCount: 4,
                MinWidth: 0.10, MaxWidth: 0.15,
                MinHeight: 0.04, MaxHeight: 0.07,
                MinDepth: 0.10, MaxDepth: 0.15,
                MaterialOverride: null, BleedRateMultiplier: 0.9, Tissues: SkinFleshBone),

            // Four upper arms
            new(BodyPartType.UpperArm,
                MinCount: 4, MaxCount: 4,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.28, MaxHeight: 0.38,
                MinDepth: 0.09, MaxDepth: 0.14,
                MaterialOverride: null, BleedRateMultiplier: 1.4, Tissues: SkinFleshBone),

            // Four forearms
            new(BodyPartType.LowerArm,
                MinCount: 4, MaxCount: 4,
                MinWidth: 0.07, MaxWidth: 0.11,
                MinHeight: 0.26, MaxHeight: 0.34,
                MinDepth: 0.07, MaxDepth: 0.11,
                MaterialOverride: null, BleedRateMultiplier: 1.2, Tissues: SkinFleshBone),

            // Four hands
            new(BodyPartType.Hand,
                MinCount: 4, MaxCount: 4,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.11, MaxHeight: 0.16,
                MinDepth: 0.03, MaxDepth: 0.05,
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildFingerSubSlots(4, 4, 0.012, 0.025, 0.05, 0.08, 0.012, 0.025, 0.12, SkinFleshBone)),

            // Four upper legs
            new(BodyPartType.UpperLeg,
                MinCount: 4, MaxCount: 4,
                MinWidth: 0.11, MaxWidth: 0.17,
                MinHeight: 0.36, MaxHeight: 0.48,
                MinDepth: 0.11, MaxDepth: 0.17,
                MaterialOverride: null, BleedRateMultiplier: 2.2, Tissues: SkinFleshBone),

            // Four lower legs
            new(BodyPartType.LowerLeg,
                MinCount: 4, MaxCount: 4,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.34, MaxHeight: 0.44,
                MinDepth: 0.09, MaxDepth: 0.14,
                MaterialOverride: null, BleedRateMultiplier: 2.0, Tissues: SkinFleshBone),

            // Four feet
            new(BodyPartType.Foot,
                MinCount: 4, MaxCount: 4,
                MinWidth: 0.09, MaxWidth: 0.14,
                MinHeight: 0.05, MaxHeight: 0.09,
                MinDepth: 0.24, MaxDepth: 0.32,
                MaterialOverride: null, BleedRateMultiplier: 0.6, Tissues: SkinFleshBone,
                SubParts: BuildToeSubSlots(5, 5, 0.012, 0.022, 0.03, 0.06, 0.022, 0.045, 0.06, SkinFleshBone)),
        };
    }

    private static IReadOnlyList<BodyPartSlotTemplate> BuildFingerSubSlots(
        int minCount,
        int maxCount,
        double minWidth,
        double maxWidth,
        double minHeight,
        double maxHeight,
        double minDepth,
        double maxDepth,
        double bleedRateMultiplier,
        IReadOnlyList<BodyPartTissue> tissues) =>
        new List<BodyPartSlotTemplate>
        {
            new(BodyPartType.Finger,
                MinCount: minCount, MaxCount: maxCount,
                MinWidth: minWidth, MaxWidth: maxWidth,
                MinHeight: minHeight, MaxHeight: maxHeight,
                MinDepth: minDepth, MaxDepth: maxDepth,
                MaterialOverride: null,
                BleedRateMultiplier: bleedRateMultiplier,
                Tissues: tissues),
        };

    private static IReadOnlyList<BodyPartSlotTemplate> BuildToeSubSlots(
        int minCount,
        int maxCount,
        double minWidth,
        double maxWidth,
        double minHeight,
        double maxHeight,
        double minDepth,
        double maxDepth,
        double bleedRateMultiplier,
        IReadOnlyList<BodyPartTissue> tissues) =>
        new List<BodyPartSlotTemplate>
        {
            new(BodyPartType.Toe,
                MinCount: minCount, MaxCount: maxCount,
                MinWidth: minWidth, MaxWidth: maxWidth,
                MinHeight: minHeight, MaxHeight: maxHeight,
                MinDepth: minDepth, MaxDepth: maxDepth,
                MaterialOverride: null,
                BleedRateMultiplier: bleedRateMultiplier,
                Tissues: tissues),
        };

    private static Dictionary<BodyPartType, BodyPartWearCapability> BuildHumanoidWearCapabilities()
    {
        return new Dictionary<BodyPartType, BodyPartWearCapability>
        {
            [BodyPartType.Head] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 3, MaxRings = 0 },
            [BodyPartType.Torso] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 6, MaxRings = 0 },
            [BodyPartType.UpperArm] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 2, MaxRings = 0 },
            [BodyPartType.LowerArm] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 2, MaxRings = 0 },
            [BodyPartType.Hand] = new BodyPartWearCapability { CanWear = true, CanHold = true, MaxWearSlots = 2, MaxRings = 0 },
            [BodyPartType.Finger] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 1, MaxRings = 1 },
            [BodyPartType.UpperLeg] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 3, MaxRings = 0 },
            [BodyPartType.LowerLeg] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 3, MaxRings = 0 },
            [BodyPartType.Foot] = new BodyPartWearCapability { CanWear = true, CanHold = false, MaxWearSlots = 2, MaxRings = 0 },
        };
    }

    private static IReadOnlyList<DetachedLimbGroupDefinition> BuildHumanoidDetachedLimbGroups()
    {
        return new List<DetachedLimbGroupDefinition>
        {
            new(
                GroupId: "full_arm",
                DisplayName: "Full Arm",
                RootPartType: BodyPartType.UpperArm,
                IncludedPartTypes: new[] { BodyPartType.UpperArm, BodyPartType.LowerArm, BodyPartType.Hand, BodyPartType.Finger }),
            new(
                GroupId: "partial_arm",
                DisplayName: "Part Arm",
                RootPartType: BodyPartType.LowerArm,
                IncludedPartTypes: new[] { BodyPartType.LowerArm, BodyPartType.Hand, BodyPartType.Finger }),
            new(
                GroupId: "hand",
                DisplayName: "Hand",
                RootPartType: BodyPartType.Hand,
                IncludedPartTypes: new[] { BodyPartType.Hand, BodyPartType.Finger }),
            new(
                GroupId: "full_leg",
                DisplayName: "Full Leg",
                RootPartType: BodyPartType.UpperLeg,
                IncludedPartTypes: new[] { BodyPartType.UpperLeg, BodyPartType.LowerLeg, BodyPartType.Foot, BodyPartType.Toe }),
            new(
                GroupId: "partial_leg",
                DisplayName: "Part Leg",
                RootPartType: BodyPartType.LowerLeg,
                IncludedPartTypes: new[] { BodyPartType.LowerLeg, BodyPartType.Foot, BodyPartType.Toe }),
            new(
                GroupId: "foot",
                DisplayName: "Foot",
                RootPartType: BodyPartType.Foot,
                IncludedPartTypes: new[] { BodyPartType.Foot, BodyPartType.Toe }),
        };
    }

    /// <summary>
    /// Builds the shared sub-face parts (eyes, ears, nose) with species-variable ear size.
    /// </summary>
    private static IReadOnlyList<BodyPartSlotTemplate> BuildSubFaceSlots(
        double earMinH, double earMaxH)
    {
        return new List<BodyPartSlotTemplate>
        {
            new(BodyPartType.Eye,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.02, MaxWidth: 0.03,
                MinHeight: 0.02, MaxHeight: 0.03,
                MinDepth: 0.02, MaxDepth: 0.025,
                MaterialOverride: null, BleedRateMultiplier: 0.2, Tissues: FleshOnly),
            new(BodyPartType.Ear,
                MinCount: 2, MaxCount: 2,
                MinWidth: 0.02, MaxWidth: 0.04,
                MinHeight: earMinH, MaxHeight: earMaxH,
                MinDepth: 0.01, MaxDepth: 0.02,
                MaterialOverride: null, BleedRateMultiplier: 0.3, Tissues: SkinFlesh),
            new(BodyPartType.Nose,
                MinCount: 1, MaxCount: 1,
                MinWidth: 0.02, MaxWidth: 0.04,
                MinHeight: 0.03, MaxHeight: 0.05,
                MinDepth: 0.02, MaxDepth: 0.04,
                MaterialOverride: null, BleedRateMultiplier: 0.4, Tissues: SkinFlesh),
        };
    }
}
