# Material Reference

## Weight Formula

```
PartMass = Material.Density × (ScaleX × ScaleY)
```

Capped at `defs.Limits.MaxItemMass` after summing all parts.

### Material Quality (MQ) Density Reduction

Total item mass is further reduced by MQ:

```
TotalMass × (1.0 − MaxDensityReductionFromMQ × √mqNorm)
```

Where `mqNorm` is Material Quality normalised to [0, 1].

> **Only `Density` drives weight.** StructuralStrength, Durability, Flexibility, MagicalAffinity, MagicalConductivity, Stability, and InherentEssence have zero effect on mass.

---

## Material Properties Key

| Property | Description |
|---|---|
| **Density** | Drives item weight (kg per unit area) |
| **StrStr** | Structural Strength — resistance to deformation/breaking |
| **Dur** | Durability — wear resistance over repeated use |
| **Flex** | Flexibility — elasticity/bend tolerance |
| **MAff** | Magical Affinity — base receptiveness to magic |
| **MCond** | Magical Conductivity — how well magic flows through the material |
| **Stab** | Stability — resistance to magical/physical instability |
| **Ess** | Inherent Essence — latent essence released when processed |

---

## Raw / Mineable Materials

| Material | Density | StrStr | Dur | Flex | MAff | MCond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Iron Ore     | 5.0 | 0.4 | 0.5 | 0.1 | 0.0 | 0.0 | 0.8 | 0.05 |
| Ogre Bone    | 2.5 | 0.6 | 0.7 | 0.3 | 0.1 | 0.0 | 0.9 | 0.2 |
| Sand         | 1.6 | 0.1 | 0.1 | 0.0 | 0.0 | 0.0 | 0.5 | 0.0 |
| Copper Ore   | 4.5 | 0.3 | 0.4 | 0.2 | 0.1 | 0.2 | 0.7 | 0.03 |
| Gold Ore     | 9.0 | 0.3 | 0.4 | 0.3 | 0.3 | 0.4 | 0.6 | 0.1 |
| Coal         | 1.4 | 0.2 | 0.2 | 0.1 | 0.0 | 0.1 | 0.4 | 0.02 |
| Obsidian Ore | 3.5 | 0.7 | 0.8 | 0.0 | 0.2 | 0.1 | 0.95 | 0.08 |

---

## Rock / World Block Materials

| Material | Density | StrStr | Dur | Flex | MAff | MCond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Granite   | 2.7 | 0.6 | 0.7 | 0.05 | 0.0 | 0.0 | 0.9 | 0.0 |
| Sandstone | 2.2 | 0.3 | 0.4 | 0.1 | 0.0 | 0.0 | 0.6 | 0.0 |
| Limestone | 2.3 | 0.4 | 0.5 | 0.1 | 0.0 | 0.0 | 0.7 | 0.01 |
| Basalt    | 3.0 | 0.65 | 0.75 | 0.05 | 0.05 | 0.0 | 0.85 | 0.0 |
| Obsidian  | 2.6 | 0.9 | 0.85 | 0.0 | 0.3 | 0.15 | 0.98 | 0.1 |
| Dirt      | 1.2 | 0.1 | 0.1 | 0.3 | 0.0 | 0.0 | 0.3 | 0.01 |
| Clay      | 1.8 | 0.2 | 0.3 | 0.5 | 0.0 | 0.0 | 0.5 | 0.02 |
| Gravel    | 1.7 | 0.15 | 0.2 | 0.05 | 0.0 | 0.0 | 0.4 | 0.0 |

---

## Refined Metals

| Material | Density | StrStr | Dur | Flex | MAff | MCond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Iron | 7.87 | 0.7 | 0.75 | 0.2 | 0.0 | 0.0 | 0.9 | 0.1 |
| Iron Ingot | 7.87 | 0.75 | 0.8 | 0.2 | 0.0 | 0.0 | 0.9 | 0.1 |
| Refined Iron Ingot | 7.87 | 0.85 | 0.88 | 0.2 | 0.05 | 0.05 | 0.95 | 0.12 |
| Pure Iron | 7.87 | 0.95 | 0.95 | 0.2 | 0.1 | 0.1 | 0.98 | 0.15 |
| Steel | 7.9 | 0.9 | 0.9 | 0.25 | 0.05 | 0.05 | 0.95 | 0.1 |
| Molten Iron | 7.0 | 0.1 | 0.1 | 1.0 | 0.0 | 0.0 | 0.2 | 0.05 |
| Copper Ingot | 8.9 | 0.5 | 0.6 | 0.4 | 0.2 | 0.5 | 0.8 | 0.08 |
| Molten Copper | 8.0 | 0.1 | 0.1 | 1.0 | 0.1 | 0.3 | 0.2 | 0.04 |
| Gold Ingot | 19.3 | 0.4 | 0.5 | 0.5 | 0.5 | 0.7 | 0.7 | 0.2 |
| Molten Gold | 17.0 | 0.1 | 0.1 | 1.0 | 0.4 | 0.6 | 0.2 | 0.1 |
| Mithril | 3.5 | 1.0 | 1.0 | 0.5 | 0.8 | 0.9 | 1.0 | 0.5 |

---

## Organic / Exotic Materials

| Material | Density | StrStr | Dur | Flex | MAff | MCond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Oak Wood | 0.7 | 0.4 | 0.5 | 0.4 | 0.05 | 0.0 | 0.6 | 0.05 |
| Ash Wood | 0.65 | 0.45 | 0.55 | 0.45 | 0.1 | 0.05 | 0.65 | 0.07 |
| Leather | 0.86 | 0.3 | 0.5 | 0.8 | 0.05 | 0.0 | 0.5 | 0.05 |
| Dragon Bone | 3.0 | 0.95 | 0.98 | 0.1 | 0.9 | 0.8 | 0.95 | 1.0 |
| Crystal | 2.5 | 0.5 | 0.4 | 0.0 | 1.0 | 1.0 | 0.6 | 0.8 |
| Ground Bone | 1.8 | 0.2 | 0.25 | 0.1 | 0.15 | 0.05 | 0.7 | 0.3 |

---

## Intermediate / Waste Materials

| Material | Density | StrStr | Dur | Flex | MAff | MCond | Stab | Ess |
|---|---|---|---|---|---|---|---|---|
| Crushed Iron Ore | 4.0 | 0.3 | 0.4 | 0.1 | 0.0 | 0.0 | 0.6 | 0.04 |
| Iron Ore Powder | 3.5 | 0.2 | 0.3 | 0.05 | 0.0 | 0.0 | 0.5 | 0.04 |
| Iron Impurities | 3.0 | 0.1 | 0.1 | 0.1 | 0.0 | 0.0 | 0.3 | 0.01 |
| Slag | 2.5 | 0.15 | 0.2 | 0.05 | 0.0 | 0.0 | 0.4 | 0.0 |
| Coke | 1.0 | 0.2 | 0.2 | 0.1 | 0.0 | 0.1 | 0.3 | 0.02 |
| Crushed Copper Ore | 3.8 | 0.2 | 0.3 | 0.1 | 0.05 | 0.1 | 0.5 | 0.02 |
| Crushed Gold Ore | 7.5 | 0.2 | 0.3 | 0.2 | 0.2 | 0.3 | 0.4 | 0.07 |
| Crushed Granite | 2.3 | 0.4 | 0.5 | 0.05 | 0.0 | 0.0 | 0.7 | 0.0 |
| Crushed Sandstone | 1.9 | 0.2 | 0.3 | 0.05 | 0.0 | 0.0 | 0.5 | 0.0 |
| Crushed Limestone | 2.0 | 0.25 | 0.35 | 0.05 | 0.0 | 0.0 | 0.55 | 0.01 |
| Crushed Basalt | 2.6 | 0.45 | 0.55 | 0.05 | 0.03 | 0.0 | 0.65 | 0.0 |
| Crushed Obsidian Ore | 3.0 | 0.5 | 0.6 | 0.0 | 0.15 | 0.08 | 0.75 | 0.06 |

---

## Key Observations

| Observation | Detail |
|---|---|
| **Heaviest material** | Gold Ingot (Density 19.3) — significantly heavier than all others |
| **Best strength-to-weight** | Mithril (Density 3.5, StrStr 1.0, Dur 1.0) — strongest at a moderate weight |
| **Best magic conductor** | Crystal (MAff 1.0, MCond 1.0) — unmatched magical throughput |
| **Highest inherent essence** | Dragon Bone (Ess 1.0) — yields the most essence when processed |
| **Lightest structural** | Oak/Ash Wood (Density ~0.7) — viable for light weapon hafts |
| **Molten forms** | Reduced density vs solid form but Flexibility = 1.0; used in casting workflows |
| **Waste materials** | Crushed/powder forms have reduced StrStr and Dur; useful as processing feedstock only |
| **MQ benefit** | Higher MQ reduces final item mass — particularly impactful on dense materials like Gold |

---

## Part Type → Allowed Material Categories

Each part slot in the Assembly Canvas filters the material picker to only show compatible categories.

| Part Type | Allowed Categories | Example Parts |
|---|---|---|
| **Structural** | RefinedMetal, Organic | Short Pole, Long Pole, Handle |
| **Finishing** | RefinedMetal, Crystal, Exotic | Blade, Guard, Pommel |
| **Augment** | Crystal, Exotic, RefinedMetal | Gem Socket, Rune Plate, Focus Stone |

> Materials in the **Raw**, **Intermediate**, **Waste**, and **Rock** categories are **never usable** in any part slot — they are sourced or processed but cannot be directly applied to an item.

---

### Structural Parts — Usable Materials

| Material | Category | ID |
|---|---|---|
| Iron Ingot | RefinedMetal | `mat_iron_ingot` |
| Refined Iron Ingot | RefinedMetal | `mat_refined_iron_ingot` |
| Pure Iron | RefinedMetal | `mat_pure_iron` |
| Steel | RefinedMetal | `mat_steel` |
| Copper Ingot | RefinedMetal | `mat_copper_ingot` |
| Gold Ingot | RefinedMetal | `mat_gold_ingot` |
| Mithril | RefinedMetal | `mat_mithril` |
| Oak Wood | Organic | `mat_wood_oak` |
| Ash Wood | Organic | `mat_wood_ash` |
| Leather | Organic | `mat_leather` |
| Dragon Bone | Organic | `mat_dragon_bone` |
| Ground Bone | Organic | `mat_ground_bone` |
| Ogre Bone | Organic | `mat_ogre_bone` |

---

### Finishing Parts — Usable Materials

| Material | Category | ID |
|---|---|---|
| Iron Ingot | RefinedMetal | `mat_iron_ingot` |
| Refined Iron Ingot | RefinedMetal | `mat_refined_iron_ingot` |
| Pure Iron | RefinedMetal | `mat_pure_iron` |
| Steel | RefinedMetal | `mat_steel` |
| Copper Ingot | RefinedMetal | `mat_copper_ingot` |
| Gold Ingot | RefinedMetal | `mat_gold_ingot` |
| Mithril | RefinedMetal | `mat_mithril` |
| Crystal | Crystal | `mat_crystal` |
| Dragon Bone | Exotic | `mat_dragon_bone` |

---

### Augment Parts — Usable Materials

| Material | Category | ID |
|---|---|---|
| Crystal | Crystal | `mat_crystal` |
| Dragon Bone | Exotic | `mat_dragon_bone` |
| Iron Ingot | RefinedMetal | `mat_iron_ingot` |
| Refined Iron Ingot | RefinedMetal | `mat_refined_iron_ingot` |
| Pure Iron | RefinedMetal | `mat_pure_iron` |
| Steel | RefinedMetal | `mat_steel` |
| Copper Ingot | RefinedMetal | `mat_copper_ingot` |
| Gold Ingot | RefinedMetal | `mat_gold_ingot` |
| Mithril | RefinedMetal | `mat_mithril` |

---

### Never Usable in Any Part Slot

| Category | Example Materials |
|---|---|
| **Raw** | Iron Ore, Copper Ore, Gold Ore, Obsidian Ore, Coal, Sand |
| **Intermediate** | Crushed Iron Ore, Iron Ore Powder, Coke, Crushed Granite |
| **Waste** | Iron Impurities, Slag |
| **Rock** | Granite, Sandstone, Limestone, Basalt, Obsidian, Dirt, Clay, Gravel |

