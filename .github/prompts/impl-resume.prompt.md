---
description: "Resume an in-progress implementation after a break. Re-reads all context documents before continuing."
agent: "impl"
---

Resume the active implementation after a break or new chat session.

**This command must be used instead of bare "continue".** Before doing any work, the agent will:

1. Find the active implementation folder under `docs/implementation/active/`.
2. Re-read **all** context documents:
   - `clarified-spec.md` — the source of truth for what to implement.
   - `implementation-plan.md` — the full ordered plan.
   - `progress.md` — what has been completed, what's in progress, open issues.
   - `gap-analysis.md` — latest gap analysis results (if it exists).
   - `questions.md` — any unresolved questions (if they exist).
3. Re-read `.github/copilot-instructions.md` for scope restrictions.
4. Determine the current phase and next action based on progress state.
5. Report a brief status summary, then continue from where it left off.
