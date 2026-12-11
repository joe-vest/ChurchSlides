# Review a user guide batch

Review one drafted batch of the user guide with fresh eyes, as USER-DOCS-PLAN 9.5 sets out. Argument: the batch, for example `W4a`.

Batch: $ARGUMENTS

## Context
```bash
git status --short
git log --oneline -3
```

## Instructions

Run from the repository root. You didn't write this batch: read it as a reader and as a checker would. If the working tree has changes you didn't make, stop and report.

1. **Check the batch is due.** In `docs/user-work/PROGRESS.md`, the topics of batch `$ARGUMENTS` are `drafted`. If some are still `skeleton` (an unfinished batch), or the batch is W2 (the owner reviews the models), stop and report.

2. **Read only this:** `CLAUDE.md`, `docs/user-work/WRITING-GUIDE.md`, the model topics (WRITING-GUIDE section 7), `docs/user-work/GUIDE-MAP.md`, the batch's topic files, the FRD rows in their `covers`, the `UI-LABELS.md` sections for their screens, and the code or tests needed to confirm a behavior. From `PROGRESS.md` read only the Batches and Topics tables and **Questions for the owner**: don't read **Notes for the next session** or **Steps to try in the app** until step 5, so the writer's view doesn't steer yours.

3. **Check each topic:**
   - Against the FRD rows and the code: is every statement and step true? Is anything in `covers` missing from the page?
   - Against WRITING-GUIDE: the layout for its type, the writing rules, the self-review checklist, the phrasebook.
   - As a reader landing from search: does the title say it's the right page? Can you do the task from this page alone? Is each step one action, starting with where? Are consequences named before the button?
   - Against `GUIDE-MAP.md`: does it repeat or contradict another topic? Are the links the right ones?
   - Against the model topic: the same shape, tone and level of detail.

4. **Fix** what's wrong in place. Keep the writer's wording where it's right: change what breaks a rule, is untrue, or is unclear. Something only the owner can decide goes in **Questions for the owner**, not into the text as a guess.

5. **Check and hand over.**
   - Run the checks: `dotnet run --project tools/ChurchSlides.HelpBuild -- docs/user --kit` (no errors, no warnings in the batch), `dotnet test tests/ChurchSlides.HelpBuild.Tests --nologo`, `dotnet test tests/ChurchSlides.App.Tests --nologo --filter "FullyQualifiedName~HelpTopicsTests"`.
   - Now read the writer's notes and **Steps to try in the app**: act on any that concern this batch; remove a step you confirmed from the code.
   - In `PROGRESS.md`, mark each topic you passed `reviewed`, and add open points for anything left. A topic you couldn't pass stays `drafted` with the reason in its open points.
   - Add to the phrasebook any wording you settled.
   - Commit the batch's topics, `PROGRESS.md`, `WRITING-GUIDE.md` and the kit files with the message `Docs: review <batch> (HLP-001)`. End it with the attribution lines the session's instructions give. Don't push.

6. **Report** in at most 8 lines: topics reviewed, what you changed (in kinds, not every edit), topics not passed, checks passed or failed, questions added for the owner.
