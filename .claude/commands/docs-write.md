# Write a user guide batch

Write one batch of the user guide (`docs/user/`), as USER-DOCS-PLAN 9.4 sets out. Argument: the batch, for example `W4a` (the batches and their topics are in `docs/user-work/PROGRESS.md`).

Batch: $ARGUMENTS

## Context
```bash
git status --short
git log --oneline -3
```

## Instructions

Run from the repository root. Work only on the topics of batch `$ARGUMENTS`. If the working tree has changes you didn't make, stop and report.

1. **Check the batch is due.** In `docs/user-work/PROGRESS.md`: the batch exists, its topics are `skeleton` (or some are, if an earlier session stopped part-way: carry on from the first `skeleton` topic), and **Questions for the owner** has no open question. If the batch is W2, W9a or W10, stop: those need the owner (PROGRESS, Batches). Otherwise stop and report what's wrong.

2. **Read only this**, and nothing else of the guide:
   - `CLAUDE.md`, `docs/user-work/WRITING-GUIDE.md`, `docs/user-work/PROGRESS.md`, `docs/user-work/GUIDE-MAP.md`.
   - The model topic for each type in the batch (WRITING-GUIDE section 7), unless the batch is W2.
   - The batch's topic files.
   - The FRD rows named in their `covers` (find each with `grep -n "| ID " docs/FRD.md`), and FRD section 3 if a glossary word is in doubt.
   - The `UI-LABELS.md` sections for the screens involved.
   - The view-models, XAML or tests needed to confirm a behavior (`src/ChurchSlides.App`, `tests/ChurchSlides.App.Tests`). Read the parts you need, not whole projects.
   - For topics in USER-DOCS-PLAN section 4 with notes in their row, that row: it says what the topic must cover.

3. **Write** the topics in PROGRESS order, one at a time. For each:
   - Replace "This page is being written." with the body, in the layout for its type (WRITING-GUIDE section 4). Screen pages keep their existing headings.
   - Fill in `index` and `see-also`; correct `covers` if needed. Keep the `summary` unless it no longer fits the page (then keep it one sentence under 25 words).
   - Link freely to any topic in `GUIDE-MAP.md`: every file exists, written or not.
   - Bold labels only as copied from `UI-LABELS.md`. If a label you need is missing (made in code), write it in plain text and add a note for the next session.
   - A behavior you can't confirm from code or a test: write it as the code suggests, and add the step to **Steps to try in the app**.
   - Something only the owner can decide (an FRD question, a behavior that looks wrong, a rule in conflict): add it to **Questions for the owner**, finish the topic you're on if you can, and go to step 6.

4. **Check** after each topic or two, and at the end:
   - `dotnet run --project tools/ChurchSlides.HelpBuild -- docs/user --kit` — no errors, and no warnings in the batch's topics (fix them: long sentences, too many steps, no see-also).
   - `dotnet test tests/ChurchSlides.HelpBuild.Tests --nologo`
   - `dotnet test tests/ChurchSlides.App.Tests --nologo --filter "FullyQualifiedName~HelpTopicsTests"`
   A writing batch changes no code, so the rest of `dotnet test` can't change (W1 decision 12). If a check fails and you can't fix it in the batch's topics, stop at step 6 and say so.

5. **Self-review** each topic against WRITING-GUIDE section 9. Fix what fails.

6. **Hand over.**
   - In `PROGRESS.md`: mark each finished topic `drafted`; add open points to its row; add notes for the next session; leave unfinished topics `skeleton` and add a note saying where you stopped.
   - Add to the phrasebook (WRITING-GUIDE section 10) any wording you settled that later batches should repeat.
   - Run the checks of step 4 once more. `GUIDE-MAP.md` changes if a summary or title changed: commit it with the batch.
   - Commit only the batch's topics, `PROGRESS.md`, `WRITING-GUIDE.md` and the kit files, with the message `Docs: <batch> <part> (HLP-001)`, for example `Docs: W6a Shows, part 1 (HLP-001)`; add ", unfinished" if you stopped early. End the message with the attribution lines the session's instructions give. Don't push.

7. **Report** in at most 8 lines: topics drafted, topics left, checks passed or failed, questions added for the owner, the number of steps added for the owner to try.

If the session runs short, stop at a topic boundary and do step 6. Nothing carries over in the conversation: the next session reads `PROGRESS.md`.
