---
description: "Implement a feature from a spec. Runs the full lifecycle: analysis, clarification, planning, coding, validation, gap analysis, and spec update. Only pauses when user input is needed."
agent: "impl"
argument-hint: "Path to the spec to implement, e.g. docs/spec/Process/Crafting/Crafting.md"
---

Run the **full implementation workflow** from the Implementation Agent.

## Instructions

Provide the path to the spec document to implement. The agent will drive through every phase automatically and only pause when it needs your input.

**Example:** `/impl docs/spec/Process/Crafting/Crafting.md`

### Flow

1. **Intake & Analysis** — Reads the spec, analyses the codebase, defines scope. *(automatic)*
2. **Clarification Q&A** — Asks numbered questions if anything is unclear. *(pauses for your answers)*
3. **Clarified Spec** — Creates the implementation source of truth. *(automatic)*
4. **Plan & Approval** — Presents the plan for your "yes". *(pauses for approval)*
5. **Implementation** — Codes each plan item, validates, tracks progress. *(automatic, pauses only on blockers)*
6. **Final Gap Analysis** — Verifies 100% implementation. *(automatic)*
7. **Deviations Review** — Confirms any intentional deviations. *(pauses only if deviations exist)*
8. **Master Spec Update** — Archives and updates `docs/spec/` files. *(automatic)*
9. **Archive & Close** — Moves artifacts to `completed/`, reports summary. *(automatic)*

### Pause Points

You will only be prompted when:
- Questions need your answers (Phase 2)
- The clarified spec and plan need your approval — say "yes" (Phase 4)
- A blocker needs your decision during coding (Phase 5, rare)
- Intentional deviations need your confirmation (Phase 7, if any)

Everything else runs without interruption.
