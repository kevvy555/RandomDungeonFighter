using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Combat;

file sealed class MeleeTestInjuryDefs : IInjuryEffectDefinitionService
{
    public InjuryEffectDefinition? GetDefinition(string speciesId) => null;
}

file sealed class MeleeTestSpeciesDefs : ISpeciesDefinitionService
{
    private readonly SpeciesDefinitionStore _store;

    public MeleeTestSpeciesDefs(SpeciesDefinitionStore store) => _store = store;

    public SpeciesDefinition? GetDefinition(string speciesId) =>
        _store.HasSpecies(speciesId) ? _store.GetSpecies(speciesId) : null;

    public IReadOnlyList<SpeciesDefinition> GetAll() => _store.AllSpecies.ToList();

    public bool Exists(string speciesId) => _store.HasSpecies(speciesId);
}

[TestFixture]
public sealed class CreatureMeleeCombatServiceTest
{
    [Test]
    public void ScaleWeaponAttackForInjury_null_attack_returns_null()
    {
        var scaled = CreatureMeleeCombatService.ScaleWeaponAttackForInjury(null, 0.5);
        Assert.That(scaled, Is.Null);
    }

    [Test]
    public void ScaleWeaponAttackForInjury_unity_multiplier_returns_same_attack()
    {
        var car = MakeCombatAttackResult(rawDamage: 12, strikeIntensity: 8);

        var scaled = CreatureMeleeCombatService.ScaleWeaponAttackForInjury(car, 1.0);

        Assert.That(scaled, Is.SameAs(car));
    }

    [Test]
    public void ScaleWeaponAttackForInjury_half_multiplier_scales_damage_and_intensity()
    {
        var car = MakeCombatAttackResult(rawDamage: 20, strikeIntensity: 10);

        var scaled = CreatureMeleeCombatService.ScaleWeaponAttackForInjury(car, 0.5);

        Assert.That(scaled!.Attack.RawDamage, Is.EqualTo(10.0));
        Assert.That(scaled.Attack.StrikeIntensity, Is.EqualTo(5.0));
        Assert.That(scaled.Attack.WeaponSurfaceHardness, Is.EqualTo(car.Attack.WeaponSurfaceHardness));
    }

    [Test]
    public void ScaleWeaponAttackForInjury_preserves_weapon_type_and_mass()
    {
        var attack = new AttackDefinition
        {
            RawDamage = 8,
            StrikeIntensity = 4,
            WeaponSurfaceHardness = 2.5,
            WeaponType = WeaponType.Piercing,
            WeaponMass = 3.2,
            WeaponContactVolume = 0.02
        };
        var derived = MinimalDerivedStats();
        var car = new CombatAttackResult(attack, EntityId.New(), derived, EntityId.New());

        var scaled = CreatureMeleeCombatService.ScaleWeaponAttackForInjury(car, 0.25);

        Assert.That(scaled!.Attack.WeaponType, Is.EqualTo(WeaponType.Piercing));
        Assert.That(scaled.Attack.WeaponMass, Is.EqualTo(3.2));
        Assert.That(scaled.Attack.RawDamage, Is.EqualTo(2.0));
    }

    [Test]
    public void ScaleWeaponAttackForInjury_zero_multiplier_zeros_damage()
    {
        var car = MakeCombatAttackResult(rawDamage: 16, strikeIntensity: 8);
        var scaled = CreatureMeleeCombatService.ScaleWeaponAttackForInjury(car, 0.0);
        Assert.That(scaled!.Attack.RawDamage, Is.EqualTo(0.0));
        Assert.That(scaled.Attack.StrikeIntensity, Is.EqualTo(0.0));
    }

    [Test]
    public void WeaponMeleeUsability_null_item_is_not_usable()
    {
        Assert.That(WeaponMeleeUsability.IsWeaponUsableForMelee(null), Is.False);
    }

    [Test]
    public void ResolvePlayerVsNearestMonster_no_monsters_returns_NoTargetInRange()
    {
        var melee = CreateMinimalMeleeService();
        var result = melee.ResolvePlayerVsNearestMonster(new PlayerMeleeAttackRequest
        {
            Attacker = CreateMinimalHumanCharacter(),
            PlayerAbsX = 0f,
            PlayerAbsY = 0f,
            DepthLevel = 0,
            PlayerDungeonIndex = 0,
        });
        Assert.That(result.Kind, Is.EqualTo(MeleeStrikeOutcomeKind.NoTargetInRange));
    }

    private static CreatureMeleeCombatService CreateMinimalMeleeService()
    {
        var (melee, _, _, _) = CreateMinimalMeleeStack();
        return melee;
    }

    private static (CreatureMeleeCombatService Melee, CombatService Combat, MonsterService Monsters, ItemStorageService Storage)
        CreateMinimalMeleeStack()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var defs = StubDefinitions.CreateStore();
        var storage = new ItemStorageService();
        var equip = new EquipService();
        var critical = new CriticalInjuryService(new DeathTimerService());
        var severance = new SeveranceService(equip);
        var outcomeProcessor = new CombatOutcomeProcessor(severance, equip, critical, storage);
        var pipeline = new DamagePipelineService(
            new HitLocationService(),
            new WoundService(),
            new InjuryEffectService(),
            new MeleeTestInjuryDefs(),
            critical,
            new MeleeTestSpeciesDefs(speciesStore),
            new DamageReportPool(),
            storage);
        var combat = new CombatService(pipeline, outcomeProcessor, defs: defs, itemStorage: storage);
        var monsterService = new MonsterService(speciesStore, defs, seed: 1, storage, equip);
        var melee = new CreatureMeleeCombatService(combat, monsterService, speciesStore, new Random(99));
        return (melee, combat, monsterService, storage);
    }

    private static Character CreateMinimalHumanCharacter()
    {
        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            width: 1.0,
            height: 1.0,
            depth: 1.0,
            _ => 50.0);
        var character = new Character
        {
            SpeciesId = InitialSpeciesData.Human.Id,
            MaxHealth = 100f,
            Health = 100f,
            Strength = 10,
            Dexterity = 10,
        };
        character.SetBodyParts([torso]);
        return character;
    }

    private static CombatAttackResult MakeCombatAttackResult(double rawDamage, double strikeIntensity)
    {
        var attack = new AttackDefinition
        {
            RawDamage = rawDamage,
            StrikeIntensity = strikeIntensity,
            WeaponSurfaceHardness = 1,
            WeaponType = WeaponType.Slashing,
            WeaponMass = 1,
            WeaponContactVolume = 0.01
        };
        return new CombatAttackResult(attack, EntityId.New(), MinimalDerivedStats(), EntityId.New());
    }

    private static ItemDerivedStats MinimalDerivedStats() =>
        new(
            TotalMass: 1,
            CenterOfMassX: 0,
            CenterOfMassY: 0,
            RotationalInertia: 1,
            ComplexityScore: 1,
            HandlingDemand: 0,
            IsMagicDependent: false,
            DamagePotential: 1,
            AttackSpeedFactor: 1,
            EstimatedLifeforceDrainPerHit: 0,
            EstimatedPassiveDrainPerMinute: 0,
            InstabilityRiskIndicator: 0,
            OverallCondition01: 1,
            ConditionLabel: "ok",
            WeaponReachTiles: 1);
}
