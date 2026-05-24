# Issue 21 — Controllers Folder Rename (Contollers → Controllers)

**Severity:** Low  
**Refactor stage:** 1  
**Depends on:** None  
**Related:** All Graphics controller docs referencing path

---

## 1. Deep dive — current architecture

### Typo

Folder: `RandomDungeonFighter.GraphicsEngine/Services/Contollers/`

Contains dungeon gameplay controllers:

- `DungeonHudController`, `DungeonInputController`, `DungeonInteractionController`
- `DungeonMeleeCombatController`, `DungeonInventoryController`, `DungeonMonsterController`
- etc.

Namespaces may use `...Scenes` or `...Services` — verify per file before rename.

### References

- Specification docs (persistence audit, architecture review) link to `Contollers` path
- Test usings and `InternalsVisibleTo` if any path-based

---

## 2. Problem analysis

**Why it matters**

- Discoverability and tooling search noise.
- New contributors copy misspelling.

**Future failure modes**

- Split folder names if partial rename

---

## 3. Target design

Single mechanical rename:

- `Services/Contollers/` → `Services/Controllers/`
- Update namespaces to `RandomDungeonFighter.GraphicsEngine.Services.Controllers` if not already inconsistent

---

## 4. Implementation plan

1. `git mv` folder (when executing — user or agent in agent mode).
2. Global replace `Contollers` → `Controllers` in solution (cs, csproj, md specs).
3. Build Graphics + Graphics.Tests.
4. Run Graphics test subset.
5. Update specification links in batch (this folder’s README, persistence audit, architecture review).

### Exclude from replace

- Git history URLs external to repo
- User quotes in chat logs

### Verification

```powershell
rg -i "Contollers" --glob "*.*"
# expect zero in code; update any remaining spec links intentionally
```

---

## 5. Acceptance criteria

- [ ] No `Contollers` in `.cs` or `.csproj` files.
- [ ] Solution builds; Graphics tests pass.
- [ ] Specification links updated under `RandomDungeonFighter.Specification/`.

---

## 6. Risks

**Change size:** Small | **Risk:** Low — merge conflicts if parallel branches touch same files

**Recommendation:** Dedicated PR, no functional changes in same commit.
