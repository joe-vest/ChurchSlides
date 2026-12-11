# Run user guide batches automatically

Drive a run of writing batches, each written and then reviewed by its own agent, as USER-DOCS-PLAN 9.8 sets out. Arguments: the first and last batch, for example `W4a W4c` or `W5 W8`. A batch name without a letter (`W4`) means all its letters (W4a to W4c).

Arguments: $ARGUMENTS

## Context
```bash
git status --short
git log --oneline -3
```

## Instructions

You are the **driver**. You write nothing yourself and read nothing of the guide: only `docs/user-work/PROGRESS.md` and the agents' reports. That keeps your own context small enough for a whole run.

1. **Before starting**, read `PROGRESS.md` (Batches, Topics, **Questions for the owner**). Stop and report if the working tree has uncommitted changes, a question for the owner is open, or a batch in the range needs the owner before it (Owner column: W2, W9a, W10) — name it, and offer to run up to the batch before it.

2. **For each batch** from the first to the last, in the order of the Batches table:
   1. Skip writing if its topics are all `drafted` or later; skip both steps if all are `reviewed` or later.
   2. **Writer.** Start an agent with the Agent tool, `subagent_type: general-purpose`, in the foreground, with this prompt (fill in the batch): "You are writing batch <batch> of the ChurchSlides user guide in D:\church_slides. Read `.claude/commands/docs-write.md` and follow its instructions exactly for batch <batch>, including the commit. Your final message is the report of its last step, at most 8 lines."
   3. Read `PROGRESS.md` again. **Stop** if the writer's report says a check failed, the batch has a `skeleton` topic left, or a question for the owner was added.
   4. **Reviewer.** Start a second, separate agent the same way with the prompt: "You are reviewing batch <batch> of the ChurchSlides user guide in D:\church_slides. You didn't write it. Read `.claude/commands/docs-review.md` and follow its instructions exactly for batch <batch>, including the commit. Your final message is the report of its last step, at most 8 lines."
   5. Read `PROGRESS.md` again. **Stop** if the reviewer's report says a check failed, a topic wasn't passed, or a question for the owner was added.
   6. Keep a line for the batch: drafted, reviewed, commits, steps added for the owner to try.
   7. **Stop after W3** in any case: the first-time volunteer test comes next (PROGRESS, Batches).

3. **When stopping**, for any reason, or at the last batch: report one line per batch done, why the run stopped (quote any question for the owner), and how many lines are in **Steps to try in the app**. Don't push. Don't try to fix an agent's failure yourself: the owner decides.

Running unattended costs about the same as running by hand; it saves the owner's time, not tokens.
