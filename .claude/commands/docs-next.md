# Do the next user guide step

Do the next thing due in the user guide's writing (USER-DOCS-PLAN 9.8, by hand): review the first batch that is drafted but not reviewed, or else write the first batch not yet drafted. Run it in a fresh session (`/clear` first). No argument. With the argument `dry`, say what it would do and stop.

Argument: $ARGUMENTS

## Context
```bash
git status --short
git log --oneline -3
```

## Instructions

1. Read `docs/user-work/PROGRESS.md` only (the Batches and Topics tables and **Questions for the owner**).

2. **Stop and report** instead of going on if:
   - **Questions for the owner** has an open question (quote it);
   - the working tree has uncommitted changes in `docs/user` or `docs/user-work`.

3. **Pick the step**, going through the batches in the order of the Batches table (Help home and the glossary, batch W1, are checked in W10, not here):
   - The first batch whose topics are all `drafted` (none `reviewed` or later) and isn't W2: **review** it.
   - Else the first batch with any `skeleton` topic: **write** it (carrying on part-way if some are `drafted`).
   - If none: say the writing batches are done and W10 (by hand) is next, and stop.

4. **Stop before a batch that needs the owner** (the Owner column says "before": W2, W9a, W10). Say which batch is next and why it needs the owner. For W2: the five model topics are written by hand with the owner, who reviews them in place of a review session. Also stop before writing the batch after W3 while W3 isn't `owner-checked` (the first-time volunteer test comes first), unless its Owner column says the test is deferred.

5. If the argument is `dry`, say which step and batch it would run, and stop.

6. Otherwise read `.claude/commands/docs-write.md` or `.claude/commands/docs-review.md` and follow it for that batch, with the batch as its argument.
