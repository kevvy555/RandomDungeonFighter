# Material Processing

Material processing is the bridge between raw ore dug out of the world and the refined stock a crafter needs to fabricate parts. Every processed batch runs through one of five process types, each with its own control (a force dial, a heat dial, or nothing at all), its own success window, and its own failure modes. On top of the deterministic layer sits an optional magic infusion that trades essence and risk for higher output quality. This document covers all five process types, every formula, the complete 77-recipe catalogue, the 56-material catalogue, and every way a batch can go wrong.

Conventions: purity is a 0.0-1.0 fraction. Material properties are authored on a 0.0-1.0 scale except Stability (0-100) and Inherent Essence (an absolute per-kilogram figure). When a material is loaded into the processing bench, the 0-1 properties are multiplied by 100 for display and for all in-process maths, so an authored structural strength of 0.7 becomes 70 at the bench.

## 1. The processing loop

| Step | What the player does | What the game does |
| --- | --- | --- |
| 1 | Opens a processing station | The inventory is consolidated into stacks and listed |
| 2 | Picks a material stack | Only stacks matching a recipe's input material and state can be used |
| 3 | Queues an amount | Whole stacks are moved first; the last stack is split by mass, with volume split proportionally |
| 4 | Picks a recipe | The recipe's heat window, force threshold, required state and minimum tier are displayed |
| 5 | Sets heat or force | The dial defaults to the recipe's optimal heat |
| 6 | Optionally sets magic infusion | Destabilisation risk, catastrophic risk and expected modifier count update live |
| 7 | Presses Begin | Every queued item is processed; results appear as new stacks |
| 8 | Essence is charged | Magic infusion cost is deducted after a successful run |

### 1.1 Queue and stacking rules

Two material instances only merge into one stack when all seven of these match: material id, physical state, purity (within 0.0001), processed tier, tag set, warped severity (within 0.0001, or both absent), and yield (within 0.0001).

| Rule | Value |
| --- | --- |
| Stack comparison tolerance | 0.0001 |
| Purity when creating a bench material from a definition | 0.85 |
| Volume when creating a bench material | mass / density |
| Partial split volume | instance volume * (taken mass / instance mass) |
| Requested amount | Clamped to total available mass |

### 1.2 Combine mode

Combine mode processes every queued item and merges the results by output role.

| Rule | Behaviour |
| --- | --- |
| Mixed material ids in the queue with combine on | Blocked with "Error: Can only combine like materials." |
| Combine off | Only the first queued item is processed |
| Merged mass | Sum of all outputs of that role |
| Merged volume | Sum of all output volumes of that role |
| Merged purity | Mass-weighted average, clamped 0-1, rounded to 2 decimals |
| Merged everything else | Copied from the first output in the group |
| Overall outcome | Success if a merged primary output exists, otherwise the outcome of the last item processed |

### 1.3 Blocking conditions

| Condition | Message |
| --- | --- |
| Empty queue | "Cannot process: Processing queue is empty" |
| No recipe selected | "Cannot process: No recipe selected" |
| Mixed materials while combining | "Error: Can only combine like materials." |
| Not enough essence for the magic infusion | "Not Enough Essence" |

### 1.4 Timing

| Activity | Duration |
| --- | --- |
| Any of the five processes at a station | Instantaneous; the result appears the moment Begin is pressed |
| Reprocessing world scrap into its base material | 5.0 game seconds |

## 2. Controls and their ranges

| Control | Range | Step | Default | Applies to |
| --- | --- | --- | --- | --- |
| Heat / force dial | 0 to 1500 | 10 | The recipe's optimal heat | Thermal, purification (heat, in degrees C); mechanical (force, in newtons) |
| Magic infusion | 0 to 100 | 1 | 0 | Mechanical, thermal, purification, stabilisation |

Magic infusion costs essence one for one with the slider value. The cost is checked before the run and deducted from the character's essence pool after a successful run.

Displayed magic risk tier:

| Magic setting | Displayed risk tier |
| --- | --- |
| 0 to 20 | Low |
| Above 20 up to 50 | Moderate |
| Above 50 | High |

## 3. Shared validation

Every batch is checked before any process runs. A failure here preserves the input entirely.

| Check | Failure message |
| --- | --- |
| Purity outside 0-1 | "Invalid input purity (must be 0..1)" |
| Warped severity outside 0-1 | "Invalid warped severity (must be 0..1 if present)" |
| Mass of 0 or less | "Input mass must be positive" |
| Recipe id not found | "Recipe X not found" |
| Recipe misconfigured | "Recipe configuration is invalid" |
| Input material does not match the recipe | "Recipe requires X, but input is Y" |
| Input state does not match the recipe | "Recipe requires X state, but input is Y" |
| Input tier below the recipe minimum | "Recipe requires ProcessedTier >= N, but input is Tier M" |
| Mechanical recipe with no force set | "Mechanical processing requires ForceSetting" |
| Thermal or purification recipe with no heat set | "X requires HeatSetting" |
| Extraction recipe with magic above 0 | Warning only: "Magic augmentation is not supported for Extraction (will be ignored)" |

A recipe is only well-formed if it has a positive quantity multiplier on every output and supplies the parameter its process type requires (a force threshold for mechanical, a heat window for thermal and purification, a stability increase for stabilisation, an extraction efficiency for extraction).

## 4. Process type 1: Mechanical

Mechanical processing crushes or grinds a solid into a granular product. There is no quality gradient: either the press delivers enough force or it does not.

### 4.1 Mechanics

```
magic benefit       = magic^0.5                        (default curve)
effective threshold = recipe threshold * (1 - magic benefit * 0.3)
```

| Condition | Result |
| --- | --- |
| Force is below the effective threshold | Failure, input preserved, message "Insufficient force: X < Y" |
| Force meets or exceeds the effective threshold | Success at quality factor 1.0 and yield factor 1.0 |
| Magic above 0 and the destabilisation roll succeeds | Warped output (section 8.3) |

The magic reduction is capped at 30 percent of the threshold only in intent; the multiplier is not clamped, so it keeps scaling with the benefit curve.

| Magic setting | Magic benefit | Threshold multiplier |
| --- | --- | --- |
| 0 | 0.000 | 1.000 |
| 1 | 1.000 | 0.700 |
| 4 | 2.000 | 0.400 |
| 9 | 3.000 | 0.100 |
| 11.11 | 3.333 | 0.000 |
| 25 | 5.000 | -0.500 |
| 100 | 10.000 | -2.000 |

### 4.2 Output

Mechanical success creates the recipe's primary output with quantity multiplier applied, tier raised by 1, and the full input volume transferred to the single output.

## 5. Process type 2: Thermal

Thermal processing melts, casts, cokes, alloys or forges. Every thermal recipe has a three-point heat window: a minimum, an optimum and a maximum.

### 5.1 The heat window

| Heat relative to window | Result |
| --- | --- |
| Below the minimum | Failure, input preserved, message "Underheat: X < Y (input preserved)" |
| Between minimum and maximum inclusive | Success, with a quality factor from the curve below |
| Above the maximum | Failure, input ruined. If the recipe has a waste output, the whole input becomes waste at quality factor 0. Message "Overheat: X > Y (input ruined)" |

### 5.2 Quality factor curve

```
distance     = |heat - optimum|
span         = (heat < optimum) ? (optimum - minimum) : (maximum - optimum)
normalised   = distance / span
effective    = clamp(normalised * (1 - (stability / 100) * 0.5), 0, 1)
qualityFactor = 1 - effective^2
```

Quality is 1.0 exactly at the optimum and falls quadratically to 0.0 at either edge of the window. Stability widens the effective window by shrinking the normalised distance by up to half.

Worked example on the iron smelt window (600 / 800 / 1200) with an input of stability 35:

| Heat | Normalised distance | Effective distance | Quality factor |
| --- | --- | --- | --- |
| 600 | 1.000 | 0.825 | 0.319 |
| 700 | 0.500 | 0.413 | 0.830 |
| 800 | 0.000 | 0.000 | 1.000 |
| 1000 | 0.500 | 0.413 | 0.830 |
| 1200 | 1.000 | 0.825 | 0.319 |

The same window with a stability 80 input:

| Heat | Effective distance | Quality factor |
| --- | --- | --- |
| 600 | 0.600 | 0.640 |
| 700 | 0.300 | 0.910 |
| 800 | 0.000 | 1.000 |
| 1000 | 0.300 | 0.910 |
| 1200 | 0.600 | 0.640 |

### 5.3 The yield split

Thermal recipes handle quantity two different ways depending on the input.

| Input condition | Split rule |
| --- | --- |
| Tier 0 and yield below 1.0 | Primary output gets a fraction equal to the input's yield; waste output gets the remaining fraction. The primary output's yield is reset to 1.0, marking the ore's yield as consumed |
| Everything else | Primary and waste both use their recipe quantity multipliers, and the primary keeps the input's yield |

Example: 100 kg of tier 0 iron ore at yield 0.6 smelted in window produces 60 kg of molten iron and 40 kg of slag. The same 100 kg at yield 1.0 produces 100 kg of molten iron and 100 kg of slag, because the iron smelt recipe authors both outputs at multiplier 1.0.

## 6. Process type 3: Purification

Purification uses exactly the same heat window logic, quality curve, underheat and overheat behaviour, and yield split as thermal processing. The only difference is in the recipe data: purification recipes carry a primary output tagged Purified with a quantity multiplier below 1.0, and a waste output carrying the removed impurities.

## 7. Process types 4 and 5: Stabilisation and Extraction

### 7.1 Stabilisation

Stabilisation is fully deterministic and cannot fail. It has no dial.

| Rule | Value |
| --- | --- |
| Stability change | + the recipe's stability increase, capped at 100 |
| Mass change | None |
| Volume change | None |
| Purity change | None |
| Tier change | +1 |
| Tag added | Stabilized |
| Quality factor reported | 1.0 |
| Yield factor reported | 1.0 |

Only one stabilisation recipe exists: Stabilize Dragonbone, which adds 25 stability (dragon bone's authored stability of 75 becomes 100).

### 7.2 Extraction

Extraction pulls the inherent essence out of a material as pure energy. It is deterministic and has no dial.

```
essence produced = inherent essence * extraction efficiency * input mass (kg)
```

| Output | Rule |
| --- | --- |
| Primary (energy) | Mass equal to the essence produced, purity 1.0, tier 0, all properties zero except inherent essence which equals the essence amount |
| Byproduct (drained), if the recipe has one | The original material with its inherent essence reduced to (1 - efficiency) of its former value, tier +1, tagged Drained. Mass and purity unchanged |
| Volume | Split between the energy output and the drained output in proportion to their masses |

Energy outputs are shown as an essence overlay and are never added to the material inventory; they go straight to the character's essence pool. Recipes with no byproduct destroy the input outright.

Worked example: 10 kg of crystal (inherent essence 100) through Extract Crystal Essence at 0.8 efficiency yields 800 essence, plus 10 kg of drained crystal whose inherent essence has dropped from 100 to 20.

## 8. Magic augmentation

Magic infusion applies to mechanical, thermal, purification and stabilisation. It is checked and rolled in a fixed order.

### 8.1 Order of operations

1. If magic is above 0, roll catastrophic failure first. On a hit, the entire input is destroyed and nothing is produced.
2. Run the process-specific logic and compute the base quality factor.
3. Compute magic benefit, pick how many modifiers are affected, roll variance, and apply the boost.
4. Roll destabilisation. On a hit, the result is discarded and replaced with a warped output.
5. Otherwise produce the normal outputs.

### 8.2 The magic formulas

| Quantity | Default formula | Default constants |
| --- | --- | --- |
| Magic benefit | magic ^ exponent | exponent 0.5 |
| Destabilisation risk | clamp(magic ^ 1.8 * multiplier, 0, 1) | multiplier 0.00008, exponent 1.8 |
| Catastrophic risk | clamp(magic ^ 2.0 * multiplier, 0.0001, 0.10) | multiplier 0.00001, exponent 2.0 |
| Expected modifiers affected | min(base * ln(1 + magic), 5) | base 2.0 |
| Actual modifiers affected | floor(expected), plus 1 with probability equal to the fractional part | |
| Variance range | variance multiplier * magic | multiplier 0.15 |
| Variance roll | uniform in -range to +range | |
| Modifier share | magic benefit / modifiers affected | |
| Quality boost | share * (1 + variance roll), added to base quality, clamped 0 to 1.5 | |
| Yield boost | share * (1 + variance roll), added to base yield, clamped 0 to 1.0 | |
| Destabilisation mitigation | input stability / 200, giving a 0 to 0.5 reduction | |
| Effective destabilisation risk | max(0, risk - mitigation) | |

Reference table using the default parameters:

| Magic | Benefit | Destabilisation risk | Catastrophic risk | Expected modifiers | Variance range |
| --- | --- | --- | --- | --- | --- |
| 0 | 0.000 | 0.000% | 0.000% | 0.00 | 0.00 |
| 1 | 1.000 | 0.008% | 0.010% | 1.39 | 0.15 |
| 5 | 2.236 | 0.145% | 0.025% | 3.58 | 0.75 |
| 10 | 3.162 | 0.505% | 0.100% | 4.80 | 1.50 |
| 20 | 4.472 | 1.758% | 0.400% | 5.00 | 3.00 |
| 25 | 5.000 | 2.626% | 0.625% | 5.00 | 3.75 |
| 50 | 7.071 | 9.165% | 2.500% | 5.00 | 7.50 |
| 75 | 8.660 | 18.989% | 5.625% | 5.00 | 11.25 |
| 100 | 10.000 | 31.849% | 10.000% | 5.00 | 15.00 |

Because the mitigation subtracts up to 0.5, an input at stability 100 is immune to destabilisation up to a raw risk of 50 percent, which corresponds to magic around 118 under the default curve. An input at stability 0 has no protection at all.

### 8.3 Destabilised (warped) output

A destabilisation hit replaces the entire result with a warped version of the input.

```
severity = clamp(magic / 10, 0.1, 1.0)
each property = max(0, property * (1 + uniform(-1, 1) * severity * 2))
mass          = max(0.1, input mass * (1 + uniform(-1, 1) * severity * 0.5))
purity        = clamp(input purity + uniform(-1, 1) * severity * 0.3, 0.1, 1.0)
```

| Severity source | Value |
| --- | --- |
| Magic 1 or below | 0.10 |
| Magic 5 | 0.50 |
| Magic 10 or above | 1.00 |

| Severity | Property range | Mass range | Purity swing |
| --- | --- | --- | --- |
| 0.10 | 80% to 120% of original | 95% to 105% | plus or minus 0.03 |
| 0.50 | 0% to 200% | 75% to 125% | plus or minus 0.15 |
| 1.00 | 0% to 300% | 50% to 150% | plus or minus 0.30 |

Warped output keeps the original material id and state, gains the Warped tag, raises tier by 1, records its severity, and receives the full input volume. Outcome is reported as DESTABILISED.

### 8.4 Catastrophic failure

There is no output at all. The full input is destroyed and the outcome reads "CATASTROPHIC FAILURE! Material destroyed. Risk was X". The minimum catastrophic risk floor of 0.0001 means any non-zero magic setting carries at least a 1 in 10,000 chance of total loss.

## 9. Output construction, purity and quality

These rules apply to every mechanical, thermal and purification output.

| Output field | Rule |
| --- | --- |
| Purity scale | max(0.1, input purity) |
| Structural strength | input strength * (1 + quality factor * 0.2 * purity scale) |
| Durability | input durability * (1 + quality factor * 0.2 * purity scale) |
| Density, flexibility, magical affinity, magical conductivity, stability, inherent essence | Copied unchanged from the input |
| Quantity | min(input mass * effective multiplier * yield factor, input mass) |
| Purity of a normal output | min(1.0, input purity * 1.1) |
| Purity of a waste output | 0.1 flat |
| Tier of a normal output | input tier + 1 |
| Tier of a waste output | input tier, unchanged |
| Tags | Input tags plus the output's added tags |
| Yield of a waste output | 1.0 |
| Yield of a normal output | Input yield, or 1.0 if the yield split consumed it |

The maximum property gain from a single perfect pass is therefore 20 percent (quality factor 1.0 at purity 1.0), and purity rises by at most 10 percent per pass. Repeated passes converge on purity 1.0.

### 9.1 Volume conservation

Volume is always conserved across a batch and is redistributed by output mass.

| Case | Rule |
| --- | --- |
| One mass-bearing output | It receives the entire input volume |
| Primary plus waste | Each receives input volume * (its mass / combined mass) |
| Extraction | Energy and drained outputs split input volume by mass |
| Output with zero mass | Volume 0 |

### 9.2 Quality score and grade

A processed material's displayed quality is a weighted sum of its normalised properties (each divided by 100 and clamped to 0-1).

| Property | Weight |
| --- | --- |
| Structural strength | 0.20 |
| Durability | 0.20 |
| Flexibility | 0.15 |
| Magical affinity | 0.15 |
| Magical conductivity | 0.15 |
| Stability | 0.15 |

| Score | Grade |
| --- | --- |
| 0.95 and above | Legendary |
| 0.85 to 0.9499 | Epic |
| 0.75 to 0.8499 | Superior |
| 0.60 to 0.7499 | Fine |
| 0.40 to 0.5999 | Common |
| 0.20 to 0.3999 | Poor |
| Below 0.20 | Trash |

A numeric quality tier is also derived as floor(score * 10), giving 0 through 10.

### 9.3 Yield grade shown on a stack

| Yield | Grade | Colour |
| --- | --- | --- |
| 0.67 and above | High | Green |
| 0.34 to 0.6699 | Medium | Amber |
| Below 0.34 | Low | Red |

## 10. Outcomes

| Outcome | Meaning | Input fate | Output |
| --- | --- | --- | --- |
| SUCCESS | Everything worked | Consumed | Primary, plus waste or byproduct if the recipe has one |
| DESTABILISED | Magic destabilisation roll hit | Consumed | A single warped stack |
| CATASTROPHIC FAILURE | Magic catastrophic roll hit | Destroyed | None |
| FAILED (Input Preserved) | Validation failed, underheat, or insufficient force | Returned untouched | None |
| FAILED (Input Ruined) | Overheat | Consumed | Waste only, if the recipe defines one |

## 11. Recipe catalogue

77 recipes exist across the five process types: 9 mechanical, 11 thermal, 4 purification, 1 stabilisation and 52 extraction.

### 11.1 Mechanical recipes

| Recipe | Input | Input state | Min tier | Output | Output state | Quantity multiplier | Force threshold (N) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Crush Iron Ore | Iron Ore | Solid | 0 | Iron Ore Powder | Granular | 1.00 | 100 |
| Crush Copper Ore | Copper Ore | Solid | 0 | Crushed Copper Ore | Granular | 1.00 | 80 |
| Crush Gold Ore | Gold Ore | Solid | 0 | Crushed Gold Ore | Granular | 1.00 | 90 |
| Grind Ogre Bone | Ogre Bone | Solid | 0 | Ground Bone | Granular | 1.00 | 60 |
| Crush Granite | Granite | Solid | 0 | Crushed Granite | Granular | 1.00 | 120 |
| Crush Sandstone | Sandstone | Solid | 0 | Crushed Sandstone | Granular | 1.00 | 60 |
| Crush Limestone | Limestone | Solid | 0 | Crushed Limestone | Granular | 1.00 | 70 |
| Crush Basalt | Basalt | Solid | 0 | Crushed Basalt | Granular | 1.00 | 110 |
| Crush Obsidian Ore | Obsidian Ore | Solid | 0 | Crushed Obsidian Ore | Granular | 1.00 | 130 |

### 11.2 Thermal recipes

| Recipe | Input | Input state | Min tier | Primary output | Primary state | Primary multiplier | Waste output | Waste multiplier | Heat min | Heat opt | Heat max |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Smelt Iron Ore | Iron Ore | Granular | 0 | Molten Iron | Liquid | 1.00 | Slag | 1.00 | 600 | 800 | 1200 |
| Smelt Iron Ore Powder | Iron Ore Powder | Granular | 0 | Molten Iron | Liquid | 1.00 | Slag | 1.00 | 600 | 800 | 1200 |
| Cast Iron Ingot | Molten Iron | Liquid | 1 | Iron Ingot | Solid | 1.00 | Slag | 0.05 | 200 | 400 | 700 |
| Smelt Copper Ore | Crushed Copper Ore | Granular | 0 | Molten Copper | Liquid | 1.00 | Slag | 1.00 | 500 | 700 | 1100 |
| Cast Copper Ingot | Molten Copper | Liquid | 1 | Copper Ingot | Solid | 1.00 | Slag | 0.05 | 100 | 300 | 600 |
| Smelt Gold Ore | Crushed Gold Ore | Granular | 0 | Molten Gold | Liquid | 1.00 | Slag | 1.00 | 700 | 900 | 1300 |
| Cast Gold Ingot | Molten Gold | Liquid | 1 | Gold Ingot | Solid | 1.00 | Slag | 0.03 | 50 | 200 | 500 |
| Coke Coal | Coal | Solid | 0 | Coke | Solid | 0.75 | none | - | 600 | 900 | 1200 |
| Alloy Bronze | Copper Ingot | Solid | 1 | Bronze | Solid | 0.90 | Slag | 0.10 | 700 | 950 | 1200 |
| Forge Blacksteel | Steel | Solid | 2 | Blacksteel | Solid | 0.85 | Slag | 0.15 | 1400 | 1800 | 2200 |
| Forge Starsteel (Advanced Magic) | Mithril | Solid | 2 | Forged Starsteel | Solid | 0.95 | none | - | 2000 | 2500 | 3000 |

Forge Starsteel overrides the default magic parameters:

| Magic parameter | Default | Starsteel override |
| --- | --- | --- |
| Diminishing returns exponent | 0.50 | 0.60 |
| Variance multiplier | 0.15 | 0.20 |
| Destabilisation risk multiplier | 0.00008 | 0.15 |
| Destabilisation risk exponent | 1.8 | 1.8 |
| Catastrophic risk multiplier | 0.00001 | 0.02 |
| Catastrophic risk exponent | 2.0 | 2.5 |
| Max modifiers base | 2.0 | 3.0 |

Under those overrides the risks are drastically higher:

| Magic | Starsteel destabilisation risk | Starsteel catastrophic risk |
| --- | --- | --- |
| 1 | 15.00% | 2.00% |
| 2 | 52.28% | 10.00% (cap) |
| 3 | 109.6% clamped to 100% | 10.00% (cap) |
| 5 and above | 100% | 10.00% (cap) |

### 11.3 Purification recipes

| Recipe | Input | Input state | Min tier | Primary output | Primary multiplier | Tag | Waste output | Waste state | Waste multiplier | Heat min | Heat opt | Heat max |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Purify Iron Ingot | Iron Ingot | Solid | 1 | Refined Iron Ingot | 0.90 | Purified | Iron Impurities | Granular | 0.10 | 600 | 900 | 1100 |
| Purify Molten Iron | Molten Iron | Liquid | 1 | Molten Iron | 0.90 | Purified | Slag | Granular | 0.10 | 1000 | 1200 | 1400 |
| Purify Refined Iron Ingot | Refined Iron Ingot | Solid | 2 | Pure Iron | 0.92 | Purified | Iron Impurities | Granular | 0.08 | 800 | 1100 | 1350 |
| Purify Mithril | Mithril | Solid | 1 | Pure Mithril | 0.90 | Purified | Impurities | Granular | 0.10 | 1000 | 1400 | 1800 |

### 11.4 Stabilisation recipes

| Recipe | Input | Input state | Min tier | Output | Tag | Stability increase |
| --- | --- | --- | --- | --- | --- | --- |
| Stabilize Dragonbone | Dragon Bone | Solid | 0 | Stabilized Dragonbone | Stabilized | 25.0 |

### 11.5 Extraction recipes

Every extraction recipe produces essence energy at multiplier 1.00 and, unless noted, returns the input material tagged Drained.

| Recipe | Input | Input state | Efficiency | Drained byproduct |
| --- | --- | --- | --- | --- |
| Extract Crystal Essence | Crystal | Solid | 0.80 | Drained Crystal |
| Extract Dragon Bone Essence | Dragon Bone | Solid | 0.75 | Yes |
| Extract Mithril Essence | Mithril | Solid | 0.70 | Yes |
| Extract Orichalcum Essence | Orichalcum | Solid | 0.70 | Yes |
| Extract Obsidian Essence | Obsidian | Solid | 0.65 | Yes |
| Extract Obsidian Ore Essence | Obsidian Ore | Solid | 0.60 | Yes |
| Extract Crushed Obsidian Ore Essence | Crushed Obsidian Ore | Granular | 0.60 | Yes |
| Extract Gold Ore Essence | Gold Ore | Solid | 0.60 | Yes |
| Extract Crushed Gold Ore Essence | Crushed Gold Ore | Granular | 0.60 | Yes |
| Extract Ogre Bone Essence | Ogre Bone | Solid | 0.60 | Yes |
| Extract Ground Bone Essence | Ground Bone | Granular | 0.60 | Yes |
| Extract Platinum Essence | Platinum | Solid | 0.60 | Yes |
| Extract Ebony Wood Essence | Ebony Wood | Solid | 0.60 | Yes |
| Extract Ash Wood Essence | Ash Wood | Solid | 0.55 | Yes |
| Extract Yew Wood Essence | Yew Wood | Solid | 0.55 | Yes |
| Extract Silver Essence | Silver | Solid | 0.55 | Yes |
| Extract Molten Gold Essence | Molten Gold | Liquid | 0.55 | Yes |
| Extract Gold Ingot Essence | Gold Ingot | Solid | 0.55 | Yes |
| Extract Iron Ore Essence | Iron Ore | Solid | 0.50 | Yes |
| Extract Crushed Iron Ore Essence | Crushed Iron Ore | Granular | 0.50 | Yes |
| Extract Iron Ore Powder Essence | Iron Ore Powder | Granular | 0.50 | Yes |
| Extract Copper Ore Essence | Copper Ore | Solid | 0.50 | Yes |
| Extract Crushed Copper Ore Essence | Crushed Copper Ore | Granular | 0.50 | Yes |
| Extract Oak Wood Essence | Oak Wood | Solid | 0.50 | Yes |
| Extract Molten Iron Essence | Molten Iron | Liquid | 0.45 | Yes |
| Extract Molten Copper Essence | Molten Copper | Liquid | 0.45 | Yes |
| Extract Iron Essence | Iron | Solid | 0.40 | Yes |
| Extract Iron Ingot Essence | Iron Ingot | Solid | 0.40 | Yes |
| Extract Copper Ingot Essence | Copper Ingot | Solid | 0.40 | Yes |
| Extract Blacksteel Essence | Blacksteel | Solid | 0.40 | Yes |
| Extract Steel Essence | Steel | Solid | 0.35 | Yes |
| Extract Refined Iron Ingot Essence | Refined Iron Ingot | Solid | 0.35 | Yes |
| Extract Bronze Essence | Bronze | Solid | 0.35 | Yes |
| Extract Sand Essence | Sand | Granular | 0.30 | Yes |
| Extract Leather Essence | Leather | Solid | 0.30 | Yes |
| Extract Pure Iron Essence | Pure Iron | Solid | 0.30 | Yes |
| Extract Limestone Essence | Limestone | Solid | 0.30 | Yes |
| Extract Crushed Limestone Essence | Crushed Limestone | Granular | 0.30 | Yes |
| Extract Tin Essence | Tin | Solid | 0.30 | Yes |
| Extract Granite Essence | Granite | Solid | 0.25 | Yes |
| Extract Crushed Granite Essence | Crushed Granite | Granular | 0.25 | Yes |
| Extract Basalt Essence | Basalt | Solid | 0.25 | Yes |
| Extract Crushed Basalt Essence | Crushed Basalt | Granular | 0.25 | Yes |
| Extract Sandstone Essence | Sandstone | Solid | 0.20 | Yes |
| Extract Crushed Sandstone Essence | Crushed Sandstone | Granular | 0.20 | Yes |
| Extract Coal Essence | Coal | Solid | 0.20 | Yes |
| Extract Clay Essence | Clay | Solid | 0.20 | Yes |
| Extract Slag Essence | Slag | Solid | 0.20 | None, input destroyed |
| Extract Coke Essence | Coke | Solid | 0.15 | None, input destroyed |
| Extract Dirt Essence | Dirt | Solid | 0.15 | None, input destroyed |
| Extract Iron Impurities Essence | Iron Impurities | Granular | 0.10 | None, input destroyed |
| Extract Gravel Essence | Gravel | Solid | 0.10 | None, input destroyed |

### 11.6 Essence yield per kilogram

Essence per kilogram is inherent essence multiplied by efficiency. The best sources by a wide margin are crystal and dragon bone.

| Material | Inherent essence | Best efficiency | Essence per kg |
| --- | --- | --- | --- |
| Crystal | 100.0 | 0.80 | 80.0 |
| Dragon Bone | 50.0 | 0.75 | 37.5 |
| Orichalcum | 40.0 | 0.70 | 28.0 |
| Mithril | 25.0 | 0.70 | 17.5 |
| Platinum | 30.0 | 0.60 | 18.0 |
| Ogre Bone | 28.0 | 0.60 | 16.8 |
| Ground Bone | 24.0 | 0.60 | 14.4 |
| Gold Ore | 20.0 | 0.60 | 12.0 |
| Crushed Gold Ore | 20.0 | 0.60 | 12.0 |
| Gold Ingot | 22.0 | 0.55 | 12.1 |
| Molten Gold | 18.0 | 0.55 | 9.9 |
| Obsidian | 15.0 | 0.65 | 9.75 |
| Obsidian Ore | 15.0 | 0.60 | 9.0 |
| Crushed Obsidian Ore | 15.0 | 0.60 | 9.0 |
| Ebony Wood | 18.0 | 0.60 | 10.8 |
| Silver | 15.0 | 0.55 | 8.25 |
| Yew Wood | 12.0 | 0.55 | 6.6 |
| Iron Ore | 12.0 | 0.50 | 6.0 |
| Crushed Iron Ore | 12.0 | 0.50 | 6.0 |
| Iron Ore Powder | 12.0 | 0.50 | 6.0 |
| Ash Wood | 10.0 | 0.55 | 5.5 |
| Copper Ore | 8.0 | 0.50 | 4.0 |
| Crushed Copper Ore | 8.0 | 0.50 | 4.0 |
| Oak Wood | 8.0 | 0.50 | 4.0 |
| Blacksteel | 8.0 | 0.40 | 3.2 |
| Molten Iron | 6.0 | 0.45 | 2.7 |
| Molten Copper | 6.0 | 0.45 | 2.7 |
| Copper Ingot | 5.0 | 0.40 | 2.0 |
| Iron | 5.0 | 0.40 | 2.0 |
| Iron Ingot | 4.0 | 0.40 | 1.6 |
| Bronze | 4.0 | 0.35 | 1.4 |
| Refined Iron Ingot | 3.5 | 0.35 | 1.225 |
| Steel | 3.0 | 0.35 | 1.05 |
| Tin | 3.0 | 0.30 | 0.9 |
| Limestone | 3.0 | 0.30 | 0.9 |
| Crushed Limestone | 3.0 | 0.30 | 0.9 |
| Pure Iron | 3.0 | 0.30 | 0.9 |
| Basalt | 2.5 | 0.25 | 0.625 |
| Crushed Basalt | 2.5 | 0.25 | 0.625 |
| Leather | 2.0 | 0.30 | 0.6 |
| Granite | 2.0 | 0.25 | 0.5 |
| Crushed Granite | 2.0 | 0.25 | 0.5 |
| Sandstone | 1.5 | 0.20 | 0.3 |
| Crushed Sandstone | 1.5 | 0.20 | 0.3 |
| Sand | 1.0 | 0.30 | 0.3 |
| Coal | 1.0 | 0.20 | 0.2 |
| Clay | 1.0 | 0.20 | 0.2 |
| Slag | 0.5 | 0.20 | 0.1 |
| Coke | 0.5 | 0.15 | 0.075 |
| Dirt | 0.5 | 0.15 | 0.075 |
| Gravel | 0.3 | 0.10 | 0.03 |
| Iron Impurities | 0.2 | 0.10 | 0.02 |

## 12. Material catalogue

56 materials are defined. Density is in kilograms per cubic metre. Structural strength, durability, flexibility, magical affinity and magical conductivity are 0-1 as authored. Stability is 0-100. Inherent essence is per kilogram.

| Material | Category | Density | Strength | Durability | Flexibility | Affinity | Conductivity | Stability | Essence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Iron Ore | Raw | 5200 | 0.30 | 0.40 | 0.10 | 0.10 | 0.20 | 35 | 12.0 |
| Ogre Bone | Organic | 2200 | 0.60 | 0.70 | 0.30 | 0.40 | 0.30 | 55 | 28.0 |
| Sand | Raw | 1600 | 0.10 | 0.10 | 0.00 | 0.05 | 0.05 | 20 | 1.0 |
| Iron | Refined Metal | 7800 | 0.70 | 0.80 | 0.30 | 0.20 | 0.40 | 60 | 5.0 |
| Steel | Refined Metal | 7900 | 0.90 | 0.90 | 0.40 | 0.10 | 0.30 | 70 | 3.0 |
| Mithril | Exotic | 3500 | 1.00 | 1.00 | 0.60 | 0.80 | 0.90 | 80 | 25.0 |
| Oak Wood | Organic | 700 | 0.40 | 0.50 | 0.50 | 0.30 | 0.20 | 40 | 8.0 |
| Ash Wood | Organic | 650 | 0.50 | 0.60 | 0.70 | 0.40 | 0.30 | 45 | 10.0 |
| Leather | Organic | 950 | 0.30 | 0.60 | 0.80 | 0.10 | 0.10 | 35 | 2.0 |
| Dragon Bone | Exotic | 2500 | 0.80 | 0.90 | 0.40 | 0.70 | 0.60 | 75 | 50.0 |
| Crystal | Crystal | 2600 | 0.50 | 0.40 | 0.10 | 1.00 | 1.00 | 30 | 100.0 |
| Crushed Iron Ore | Intermediate | 5100 | 0.25 | 0.35 | 0.08 | 0.10 | 0.20 | 34 | 12.0 |
| Iron Ore Powder | Intermediate | 5000 | 0.20 | 0.30 | 0.05 | 0.10 | 0.20 | 33 | 12.0 |
| Iron Ingot | Refined Metal | 7800 | 0.75 | 0.85 | 0.35 | 0.20 | 0.40 | 62 | 4.0 |
| Refined Iron Ingot | Refined Metal | 7850 | 0.82 | 0.90 | 0.38 | 0.22 | 0.42 | 68 | 3.5 |
| Slag | Waste | 3000 | 0.30 | 0.20 | 0.00 | 0.00 | 0.00 | 50 | 0.5 |
| Molten Iron | Intermediate | 7000 | 0.80 | 0.50 | 0.90 | 0.15 | 0.50 | 40 | 6.0 |
| Pure Iron | Refined Metal | 7900 | 0.90 | 0.95 | 0.40 | 0.15 | 0.45 | 75 | 3.0 |
| Iron Impurities | Waste | 4500 | 0.20 | 0.15 | 0.05 | 0.05 | 0.10 | 30 | 0.2 |
| Granite | Raw | 2700 | 0.80 | 0.85 | 0.05 | 0.05 | 0.05 | 70 | 2.0 |
| Sandstone | Raw | 2300 | 0.40 | 0.45 | 0.10 | 0.05 | 0.05 | 45 | 1.5 |
| Limestone | Raw | 2500 | 0.50 | 0.50 | 0.08 | 0.10 | 0.08 | 50 | 3.0 |
| Obsidian Ore | Raw | 2400 | 0.55 | 0.65 | 0.02 | 0.35 | 0.30 | 50 | 15.0 |
| Obsidian | Exotic | 2400 | 0.60 | 0.70 | 0.02 | 0.40 | 0.35 | 55 | 15.0 |
| Basalt | Raw | 3000 | 0.70 | 0.75 | 0.05 | 0.08 | 0.06 | 65 | 2.5 |
| Coal | Raw | 1300 | 0.20 | 0.25 | 0.05 | 0.02 | 0.01 | 25 | 1.0 |
| Copper Ore | Raw | 4200 | 0.35 | 0.40 | 0.15 | 0.15 | 0.25 | 38 | 8.0 |
| Gold Ore | Raw | 5800 | 0.25 | 0.30 | 0.20 | 0.30 | 0.40 | 42 | 20.0 |
| Dirt | Raw | 1500 | 0.10 | 0.10 | 0.15 | 0.02 | 0.02 | 15 | 0.5 |
| Clay | Raw | 1800 | 0.15 | 0.20 | 0.30 | 0.08 | 0.05 | 22 | 1.0 |
| Gravel | Raw | 1800 | 0.12 | 0.15 | 0.02 | 0.03 | 0.02 | 18 | 0.3 |
| Crushed Copper Ore | Intermediate | 4100 | 0.30 | 0.35 | 0.12 | 0.15 | 0.25 | 37 | 8.0 |
| Molten Copper | Intermediate | 8000 | 0.40 | 0.30 | 0.95 | 0.18 | 0.60 | 38 | 6.0 |
| Copper Ingot | Refined Metal | 8900 | 0.50 | 0.60 | 0.50 | 0.20 | 0.70 | 55 | 5.0 |
| Copper | Refined Metal | 8900 | 0.50 | 0.60 | 0.50 | 0.20 | 0.70 | 55 | 5.0 |
| Crushed Gold Ore | Intermediate | 5800 | 0.20 | 0.25 | 0.18 | 0.30 | 0.40 | 40 | 20.0 |
| Molten Gold | Intermediate | 17300 | 0.30 | 0.20 | 0.98 | 0.35 | 0.50 | 40 | 18.0 |
| Gold Ingot | Refined Metal | 19300 | 0.25 | 0.30 | 0.60 | 0.40 | 0.55 | 60 | 22.0 |
| Coke | Intermediate | 1100 | 0.25 | 0.30 | 0.03 | 0.03 | 0.02 | 30 | 0.5 |
| Ground Bone | Intermediate | 1500 | 0.35 | 0.40 | 0.10 | 0.45 | 0.35 | 48 | 24.0 |
| Bronze | Refined Metal | 8700 | 0.65 | 0.70 | 0.30 | 0.15 | 0.35 | 58 | 4.0 |
| Silver | Refined Metal | 10500 | 0.45 | 0.50 | 0.55 | 0.60 | 0.80 | 52 | 15.0 |
| Platinum | Refined Metal | 21450 | 0.55 | 0.65 | 0.45 | 0.50 | 0.60 | 72 | 30.0 |
| Orichalcum | Exotic | 6500 | 0.95 | 0.95 | 0.50 | 0.85 | 0.85 | 85 | 40.0 |
| Blacksteel | Refined Metal | 8200 | 0.92 | 0.93 | 0.30 | 0.30 | 0.25 | 78 | 8.0 |
| Tin | Refined Metal | 7300 | 0.35 | 0.40 | 0.50 | 0.10 | 0.20 | 40 | 3.0 |
| Yew Wood | Organic | 670 | 0.55 | 0.60 | 0.75 | 0.35 | 0.25 | 48 | 12.0 |
| Ebony Wood | Organic | 1100 | 0.70 | 0.75 | 0.30 | 0.50 | 0.40 | 60 | 18.0 |
| Crushed Granite | Raw | 2600 | 0.70 | 0.75 | 0.04 | 0.05 | 0.05 | 68 | 2.0 |
| Crushed Sandstone | Raw | 2200 | 0.35 | 0.40 | 0.08 | 0.05 | 0.05 | 43 | 1.5 |
| Crushed Limestone | Raw | 2400 | 0.45 | 0.45 | 0.06 | 0.10 | 0.08 | 48 | 3.0 |
| Crushed Basalt | Raw | 2900 | 0.60 | 0.65 | 0.04 | 0.08 | 0.06 | 63 | 2.5 |
| Crushed Obsidian Ore | Raw | 2300 | 0.50 | 0.60 | 0.02 | 0.35 | 0.30 | 48 | 15.0 |
| Cloth | Organic | 300 | 0.05 | 0.30 | 0.95 | 0.05 | 0.05 | 20 | 1.0 |
| Flesh | Organic | 1050 | 0.10 | 0.30 | 0.80 | 0.05 | 0.05 | 20 | 2.0 |
| Meat | Organic | 800 | 0.05 | 0.10 | 0.90 | 0.02 | 0.02 | 10 | 1.0 |

## 13. Processing stations

Four station types are defined, each supporting a subset of process types.

| Station | Supported processes | Base efficiency multiplier | Max heat capacity | Magic parameters |
| --- | --- | --- | --- | --- |
| Basic Forge | Thermal, Purification | 1.0 | 1500 | Global defaults |
| Arcane Forge | Thermal, Purification, Stabilisation | 1.2 | 3000 | Exponent 0.55, variance 0.10, destabilisation 0.08, catastrophic 0.008, max modifiers base 2.5 |
| Essence Extractor | Extraction | 1.5 | 0 | Global defaults |
| Mechanical Press | Mechanical | 1.0 | 0 | Exponent 0.40, destabilisation 0.05, other values default |

## 14. Reprocessing world scrap

Broken items and debris left in the world can be fed back into the material economy.

| Rule | Value |
| --- | --- |
| Yield factor | 0.90 of the scrap's mass |
| Duration | 5.0 game seconds |
| Output material | The scrap's own material |
| Eligibility | The object must be flagged as scrap, be active, have a valid material id, and have mass above 0 |
| Preview text | "Yields X of Y" |

## Gaps and inconsistencies

- **The Smelt Iron Ore recipe can never be run.** It requires iron ore in the granular state, but iron ore is only ever mined as a solid and the crushing recipe converts it to a different material (iron ore powder), not to granular iron ore. Smelt Iron Ore Powder is the only reachable path from ore to molten iron.
- **Crushed Iron Ore has no producing recipe.** The material is defined and has its own extraction recipe, but no mechanical recipe outputs it; crushing iron ore produces iron ore powder instead.
- **Six output materials referenced by recipes are not defined.** Pure Mithril, Impurities, Stabilized Dragonbone, Essence Energy, Drained Crystal and Forged Starsteel are all named as recipe outputs but have no material definitions, which means Purify Mithril, Stabilize Dragonbone, Forge Starsteel, and every one of the 52 extraction recipes produce a material the game cannot describe.
- **The heat dial cannot reach half of the recipes.** The dial tops out at 1500 degrees, but Purify Mithril needs up to 1800, Forge Blacksteel needs 1400 to 2200 (optimum 1800), and Forge Starsteel needs 2000 to 3000. Blacksteel is only reachable at the very bottom of its window, and Starsteel and the upper half of the mithril window are unreachable entirely.
- **Mechanical recipes have no default force.** The dial default is taken from the recipe's optimal heat, and mechanical recipes have no heat window, so selecting a crushing recipe leaves the force at whatever the dial was last on. If it is at 0 the batch is refused for insufficient force.
- **Station parameters are never applied.** Every station defines a base efficiency multiplier, a maximum heat capacity and its own magic parameters, but none of these are read during processing. The Arcane Forge's safer magic curve, the Essence Extractor's 1.5x efficiency and the 3000-degree heat capacity all have no effect; only recipe overrides and the global defaults are used.
- **The mechanical magic discount is unbounded.** The threshold multiplier is described as reducing force requirements by up to 30 percent, but nothing clamps it. At magic 11.12 or higher the effective threshold goes negative, so any force setting including 0 succeeds.
- **Quality boosts can far exceed their intended ceiling.** Magic benefit is divided by the number of modifiers affected and then multiplied by a variance term that scales with magic itself. At magic 50 the variance range is plus or minus 7.5, so the boost term routinely exceeds the 1.5 quality clamp in both directions, making the whole magic layer behave as a coin flip between "clamped to maximum" and "clamped to zero" rather than a gradual improvement.
- **Yield boosts do nothing on the upside.** Base yield is always 1.0 and the yield factor is clamped to a maximum of 1.0, so magic can only ever reduce output quantity, never increase it.
- **Extraction still rolls for catastrophic failure.** Magic is documented as unsupported for extraction and only produces a warning, but the catastrophic roll happens before the process type is dispatched. An extraction batch run with magic set can therefore be destroyed outright by a mechanic that is supposed to be disabled for it.
- **The extraction warning does not stop anything.** Setting magic on an extraction recipe returns a warning-level validation result which is treated as valid, and the magic value is then silently ignored by the extraction logic. There is no feedback that the essence was spent for nothing.
- **Extraction charges essence for nothing.** Because essence is deducted after any successful run based purely on the slider value, a player who leaves the magic slider up while extracting pays the essence cost and receives no benefit.
- **Starsteel is effectively unforgeable with magic.** Its destabilisation multiplier of 0.15 is nearly 1900 times the default. At magic 1 the risk is 15 percent and at magic 3 it exceeds 100 percent before mitigation. Mithril's stability of 80 only removes 40 percentage points, so magic 3 or more guarantees a warped result.
- **Waste outputs can double the mass of a batch.** The iron, copper and gold smelt recipes all author both the primary output and the slag waste at quantity multiplier 1.00. When the input is not a tier 0 ore with yield below 1.0, both outputs are produced at full input mass, so 100 kg in produces 100 kg of metal plus 100 kg of slag.
- **Purify Molten Iron produces the same material it consumes.** Its primary output is molten iron with the Purified tag, so the only lasting changes are the 10 percent mass loss, the tier increase and the purity bump. The material shown in the inventory is indistinguishable by name.
- **Overheat with no waste output silently destroys everything.** Coke Coal and Forge Starsteel have no waste output, so overheating them returns a "failed, input ruined" outcome with no output stack at all.
- **Purity is capped at 1.0 but rises 10 percent per pass regardless of process.** Even mechanical crushing, which has no purification effect, raises purity by 10 percent, so repeatedly crushing and re-crushing would drive purity to 1.0 if a reverse recipe existed.
- **Quality grade weights ignore density.** Density carries no weight in the quality score, so gold ingots (density 19300, strength 0.25) grade the same as a much lighter material with identical other properties.
- **The stabilisation recipe cannot be repeated meaningfully.** Stabilize Dragonbone requires dragon bone as input but outputs a different material, so the 25-point stability increase can only ever be applied once, and dragon bone's stability of 75 plus 25 lands exactly on the cap of 100.
- **Warped severity saturates almost immediately.** Severity is magic divided by 10 clamped to 1.0, so every destabilisation at magic 10 or above produces maximum severity. Since the dial goes to 100, 91 percent of the dial's range produces identical warping.
