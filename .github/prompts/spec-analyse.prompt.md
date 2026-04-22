---
description: "Analyse existing code to generate or populate specs. Accepts one or more spec paths — processes each sequentially."
agent: "spec"
---

Run the **Code Analysis** workflow from the Spec Agent.

## Instructions

This command accepts **one or more** spec file paths. Provide them as a space- or newline-separated list.

**Examples:**
- Single: `/spec-analyse docs/spec/Actor/Character/Character.md`
- Multiple: `/spec-analyse docs/spec/Actor/Character/Character.md docs/spec/Actor/Agent/AgentAI/AgentAI.md docs/spec/Actor/Combat/CoreCombat/CoreCombat.md`

### Processing

1. **Parse the input** to extract all spec file paths. If none were provided, ask the user which spec(s) to analyse.
2. **For each spec path**, perform the full analysis cycle:
   a. **Announce** which spec is being analysed (e.g., `--- Analysing: docs/spec/Actor/Character/Character.md ---`).
   b. **Read the current spec** to understand what's already documented.
   c. **Search the codebase** for relevant classes, services, models, and logic.
   d. **Archive** the previous version (copy current to `archive/{FeatureName}-vN.md`).
   e. **Populate** the spec with discovered information (Overview, Core Concepts, Behaviour, Data Model, Rules & Constraints, Cross-References).
   f. **Print a short per-spec summary**: what was discovered, populated, and what remains unclear.
3. After **all** specs are processed, print a **batch summary table**:
   ```
   | # | Spec Path | Outcome | Notes |
   |---|-----------|---------|-------|
   | 1 | docs/spec/Actor/Character/Character.md | Populated | 12 requirements found |
   | 2 | docs/spec/Actor/Agent/AgentAI/AgentAI.md | Populated | 3 open questions |
   ```

**Important:** Document what the code **actually does**, not what it should do. Flag discrepancies as open questions.
