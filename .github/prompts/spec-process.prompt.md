---
description: "Process answered questions in the current specification document, create a new version, and continue refinement."
agent: "spec"
tools: [read, edit, search]
---

Process the answers in the current specification document.

1. Find the latest version of the spec document in `docs/specs/` (the file with the highest `-vN` number).
2. Read it and identify all answered questions.
3. Analyse the answers for completeness and consistency.
4. Create a new version incorporating answers as confirmed requirements.
5. Add new questions if gaps are discovered.
6. Update the decision log.
7. If no questions remain, generate the final clean specification.
