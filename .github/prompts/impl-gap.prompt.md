---
description: "Run a gap analysis comparing the current code against the clarified spec. Can be run at any time during or after implementation."
agent: "impl"
---

Run a gap analysis for the active implementation.

1. Find the active implementation folder under `docs/implementation/active/`.
2. Read `clarified-spec.md` to get the full list of requirements.
3. Read `progress.md` to understand what has been completed.
4. Search the codebase to verify each requirement against actual code.
5. Categorise every requirement as:
   - **Fully Implemented** — code matches the clarified spec.
   - **Partially Implemented** — some aspects are done, others are missing.
   - **Missing** — no implementation found.
   - **Deviates from Spec** — implemented differently than specified.
6. Calculate an overall completion percentage.
7. Write or update `gap-analysis.md` with results.
8. Report the summary in chat with specific items that need attention.
