# Agents User Guide

This guide covers both AI agents used in the Random Dungeon Fighter project: the **Spec Agent** for designing specifications and the **Implementation Agent** for turning specs into working code.

---

## Table of Contents

1. [Overview](#overview)
2. [Spec Agent](#spec-agent)
   - [What It Does](#what-it-does)
   - [Commands](#spec-agent-commands)
   - [Typical Workflow](#spec-agent-typical-workflow)
   - [Examples](#spec-agent-examples)
3. [Implementation Agent](#implementation-agent)
   - [What It Does](#what-it-does-1)
   - [Commands](#implementation-agent-commands)
   - [The /impl Flow](#the-impl-flow)
   - [Pause Points](#pause-points)
   - [Working Directory & Artifacts](#working-directory--artifacts)
   - [Examples](#implementation-agent-examples)
4. [How the Two Agents Work Together](#how-the-two-agents-work-together)
5. [Document Formats Reference](#document-formats-reference)
6. [Rules & Conventions](#rules--conventions)

---

## Overview

| | Spec Agent | Implementation Agent |
|---|---|---|
| **Purpose** | Design, refine, and maintain specs | Implement a spec into working code |
| **Input** | Requirements, or codebase (for analysis) | A spec document |
| **Output** | Versioned spec documents in `docs/spec/` | Working code + updated master specs |
| **Entry point** | `@spec` + slash commands | `@impl` + `/impl` command |
| **Pauses for input** | When answers are needed for Q&A | When questions, approval, or decisions are needed |

Both agents share the same spec document format and archive workflow, ensuring consistency across all documentation.

---

## Spec Agent

### What It Does

The Spec Agent creates, refines, and maintains game specifications in the `docs/spec/` hierarchy. It works in two modes:

- **Requirements-driven** — you provide requirements, it builds a spec with Q&A refinement.
- **Code-analysis** — it reads existing code and populates specs from what it finds.

### Spec Agent Commands

| Command | What It Does |
|---|---|
| `/spec-analyse` | Reads existing code to generate or populate specs. Accepts one or more spec paths. |
| `/spec-process` | Processes your answers to open questions in a spec. Refines and re-asks if needed. |
| `/spec-add` | Adds new requirements to an existing spec and analyses them for gaps. |
| `/spec-query` | Shows the current state of a spec: progress, questions, completeness. |

### Spec Agent Typical Workflow

#### Creating a new spec from requirements

1. **Start a conversation with the Spec Agent:**
   ```
   @spec I want to design a crafting system. Here are my requirements:
   - Players can combine materials to create items
   - Recipes have skill level requirements
   - Crafting can fail based on skill vs difficulty
   ```

2. The agent will:
   - Create the spec file at the appropriate path (e.g., `docs/spec/Process/Crafting/Crafting.md`).
   - Create a decision log at `docs/spec/Process/Crafting/decision-log.md`.
   - Identify gaps and add questions with `**Q:**` / `**A:**` markers.
   - Tell you what was created and what needs clarification.

3. **Answer the questions** by editing the spec file — fill in the `**A:**` fields.

4. **Process your answers:**
   ```
   /spec-process
   ```

5. The agent incorporates your answers, may ask follow-up questions, and repeats until the spec is complete.

6. When no questions remain, the agent declares the spec **Complete** and produces a clean document.

#### Populating specs from existing code

```
/spec-analyse docs/spec/Actor/Character/Character.md
```

Or multiple at once:

```
/spec-analyse docs/spec/Actor/Character/Character.md docs/spec/Actor/Combat/CoreCombat/CoreCombat.md
```

The agent reads the codebase, discovers implementations, and populates each spec with what it finds.

### Spec Agent Examples

**Create a spec from scratch:**
```
@spec Design a magic system for the game. Requirements:
- Magic is powered by Lifeforce
- Spells have elemental types
- Casting consumes Lifeforce proportional to spell power
```

**Add requirements to an existing spec:**
```
/spec-add docs/spec/Magic/MagicSystem/MagicSystem.md

New requirements:
- Spells can be combined for combo effects
- Combo multiplier is based on elemental compatibility
```

**Check spec progress:**
```
/spec-query docs/spec/Magic/MagicSystem/MagicSystem.md
```

**Generate specs from code:**
```
/spec-analyse docs/spec/ServiceLayer/CharactersService/CharactersService.md
```

---

## Implementation Agent

### What It Does

The Implementation Agent takes a specification and turns it into working code through a structured, tracked process. It handles:

- Reading and analysing the spec against existing code.
- Asking clarifying questions when anything is ambiguous.
- Creating a clarified spec as the implementation source of truth.
- Building a concrete, code-focused implementation plan.
- Implementing each item with build and test validation.
- Tracking progress, issues, and deviations.
- Running gap analysis to verify completeness.
- Updating master specs when implementation is verified.
- Archiving all artifacts as a full implementation trail.

### Implementation Agent Commands

| Command | What It Does |
|---|---|
| `/impl` | **Primary command.** Runs the entire implementation lifecycle. Only pauses when it needs your input. |
| `/impl-status` | Shows current progress: completed items, issues, next step, build/test results. |
| `/impl-resume` | Resumes after a break. Re-reads all context documents before continuing. **Use this instead of "continue".** |
| `/impl-gap` | Runs a gap analysis at any time comparing code against the clarified spec. |

### The /impl Flow

The `/impl` command drives a 9-phase lifecycle. You start it once and the agent handles everything, only pausing when it genuinely needs your input.

```
/impl docs/spec/Process/Crafting/Crafting.md
```

#### Phase 1 — Intake & Analysis *(automatic)*
The agent reads the target spec, related master specs, and searches the codebase. It determines which files are in scope and which are off-limits. No input needed.

#### Phase 2 — Clarification Q&A *(pauses if questions exist)*
If the agent finds ambiguities, it creates a `questions.md` file and presents numbered questions in chat.

**What you do:** Answer the questions in chat. The agent processes your answers and either moves on or asks follow-ups.

**Example interaction:**
```
Agent: I have 3 questions before we can proceed:

1. Should failed crafting attempts consume the input materials, or are they returned?
2. The spec mentions "skill level" but doesn't define the scale — is it 1-100, 1-10, or tier-based?
3. Should recipes be data-driven (loaded from JSON) or hardcoded?

You: 
1. Materials are consumed on failure
2. 1-100 integer scale
3. Data-driven, loaded from JSON using the existing repository pattern
```

#### Phase 3 — Clarified Spec *(automatic)*
Creates `clarified-spec.md` incorporating all original requirements and resolved answers. This becomes the sole source of truth for coding. No input needed.

#### Phase 4 — Plan & Approval *(pauses for your "yes")*
Creates the numbered implementation plan and presents it alongside a summary of the clarified spec.

**What you do:** Review the plan and say **"yes"** to approve. You can also request changes before approving.

**Example interaction:**
```
Agent: Here is the implementation plan (8 items):

1. Create CraftingRecipe model class
2. Create CraftingResult model class
3. Create ICraftingService interface
4. Implement CraftingService with skill-based success calculation
5. Create CraftingRecipeRepository for JSON data loading
6. Add crafting recipes JSON data file
7. Wire up CraftingService in dependency injection
8. Add unit tests for CraftingService

Approve with "yes" to begin implementation.

You: yes
```

#### Phase 5 — Implementation *(automatic, pauses only on blockers)*
The agent implements one plan item at a time, builds, runs tests, and updates `progress.md` after each item. It runs interim gap analyses at sensible checkpoints (~30% and ~70%).

**You are only prompted if** a blocker arises that needs your decision (a design conflict, ambiguous behaviour, failing test that suggests a spec problem).

#### Phase 6 — Final Gap Analysis *(automatic)*
Runs a comprehensive check — every requirement verified against the code. If not 100%, the agent fixes the gaps and re-checks.

#### Phase 7 — Deviations Review *(pauses only if deviations exist)*
If anything was intentionally implemented differently from the clarified spec, the agent presents the deviations for your confirmation.

#### Phase 8 — Master Spec Update *(automatic)*
Archives the current master spec versions and updates them with the newly implemented functionality, following the standard archive workflow.

#### Phase 9 — Archive & Close *(automatic)*
Moves all implementation artifacts from `active/` to `completed/` and prints a final summary.

### Pause Points

| When | Why | What You Do |
|---|---|---|
| Phase 2 — Questions | Ambiguities need answers | Answer numbered questions |
| Phase 4 — Approval | Plan needs sign-off | Say "yes" (or request changes) |
| Phase 5 — Blocker (rare) | Design decision needed | Answer the specific question |
| Phase 7 — Deviations (if any) | Confirm intentional differences | Acknowledge or request corrections |

**Everything else runs without interruption.**

### Working Directory & Artifacts

Each implementation effort creates a folder under `docs/implementation/active/`:

```
docs/implementation/active/crafting-system/
├── questions.md              — All design questions and answers
├── clarified-spec.md         — The implementation source of truth
├── implementation-plan.md    — Numbered, code-focused plan
├── progress.md               — Live tracker (the agent updates this after every item)
└── gap-analysis.md           — Interim and final analysis results
```

When complete, the folder moves to `docs/implementation/completed/crafting-system/` — preserving the full implementation trail.

### Implementation Agent Examples

**Start a full implementation:**
```
/impl docs/spec/Process/Crafting/Crafting.md
```

**Check progress mid-implementation:**
```
/impl-status
```

**Resume after closing the chat:**
```
/impl-resume
```

**Run a manual gap analysis:**
```
/impl-gap
```

---

## How the Two Agents Work Together

The agents have a clean handoff at the spec boundary:

```
Requirements ──▶ Spec Agent ──▶ Spec Document ──▶ Implementation Agent ──▶ Working Code
                                     │                                          │
                                     ▼                                          ▼
                               docs/spec/                              Updated docs/spec/
```

### Typical End-to-End Flow

1. **Design phase** — Use the Spec Agent to create and refine a spec:
   ```
   @spec Design a crafting system with these requirements: ...
   /spec-process   (iterate until complete)
   ```

2. **Implementation phase** — Hand the completed spec to the Implementation Agent:
   ```
   /impl docs/spec/Process/Crafting/Crafting.md
   ```

3. The Implementation Agent will:
   - Clarify any remaining implementation-level details.
   - Plan, code, validate, and track everything.
   - Update the master spec at the end when verified.

4. **Future maintenance** — If the spec needs updating later:
   ```
   /spec-add docs/spec/Process/Crafting/Crafting.md
   (add new requirements)
   ```
   Then run `/impl` again for the new requirements.

### Key Boundaries

- The **Spec Agent** never writes code. It only produces spec documents.
- The **Implementation Agent** never invents requirements. It only implements what's in the spec (and asks when unclear).
- The Implementation Agent uses the **same document format and archive workflow** as the Spec Agent when updating master specs, so all specs stay consistent regardless of which agent touched them.
- The Spec Agent's `/spec-analyse` command can be used **after** implementation to verify that specs match the actual code.

---

## Document Formats Reference

### Spec Document (used by both agents)

```markdown
# {Feature Name}

**Status:** Draft | In Review | Complete
**Last Updated:** {date}

## Overview
## Core Concepts
## Behaviour
## Data Model
## Rules & Constraints
## Cross-References
```

### Clarified Spec (Implementation Agent only)

Same as above, plus a **Source of Truth Declaration** section listing master specs in scope, code scope (projects/files to create or modify), and out-of-scope boundaries.

### Implementation Plan

```markdown
# Implementation Plan: {Feature Name}

### 1. {Title}
**Action:** Create | Modify
**Files:** `path/to/File.cs`
**Behaviour:** {what this adds}
**Depends on:** None | Item {N}
```

### Progress Document

Tracks: summary counts, completed items (with files changed, behaviour added, validation results), in-progress items, open issues, deviations, and next step.

### Gap Analysis

Categorises every requirement as: Fully Implemented, Partially Implemented, Missing, or Deviates from Spec. Includes an overall completion percentage.

---

## Rules & Conventions

### Shared Rules (both agents)

- **Always archive before updating** — never overwrite a spec without archiving the current version to `archive/{FeatureName}-vN.md`.
- **Never delete history** — archive files and implementation artifacts are permanent records.
- **Never assume** — if something is ambiguous, ask. Both agents list ambiguities rather than guessing.
- **Follow the spec format** — all spec documents use the same structure for consistency.
- **Cross-reference** — use relative markdown links between related specs.

### Spec Agent Rules

- Always log changes in the decision log.
- Never put version numbers in the main spec filename.
- Complete specs have all Q&A scaffolding removed, leaving clean requirement statements.

### Implementation Agent Rules

- The **clarified spec** is the source of truth for coding (not the original spec).
- The **progress document** is the source of truth for what's been completed.
- **Never bare-continue** — always re-read clarified spec, plan, progress, and gap analysis before resuming.
- **One plan item at a time** unless trivial (single method/field change).
- **Always build** after each item. Run related tests when they exist.
- **Never modify out-of-scope files** — scope is declared in the clarified spec and confirmed by the user.
- **Never update master specs** until the clarified spec is 100% implemented and verified.

### Project-Specific Rules

- Do NOT modify files in the **Nez-master** project.
- Do NOT modify the old **RandomDungeonFighter.Desktop** project unless it causes a build error.
- Prefer changes in **RandomDungeonFighter.GraphicsEngine** for presentation-layer work.
- Ensure **separation of concerns** — only graphics rendering stays in the Desktop/GraphicsEngine project.
