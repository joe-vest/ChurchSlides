# Development Plan: how work is done

Version: 1.0 (2026-12-10, after release 1.1.0)
Audience: the product owner (decisions, plan reviews, manual checks) and Claude Code (execution)

ChurchSlides is released, so from here the app evolves through fixes and enhancements. This document says how a piece of work goes from an idea to a commit. The original build plan (milestones M0 to M9, chunks C0.1 to C10.9) is in `docs/archive/DEVELOPMENT-PLAN-1.1.0.md`.

---

## 1. Principles

1. **Headless before visual.** Domain, Storage, Scripture and Engine have no WPF dependency, so their logic is built test-first and verified by `dotnet test`. WPF views stay thin; behavior goes in view-models, which are unit tested.
2. **The tests and the docs are the memory.** Between sessions, Claude remembers nothing. What persists is code, tests, `CLAUDE.md`, `docs/STATUS.md` and plan files. Anything a future session must know goes into one of those.
3. **One piece of work, one clean state.** Work ends with a green build, passing tests, updated docs and a commit. Never leave it half-integrated.
4. **Stay inside the scope.** Anything found but outside the current work goes in `docs/STATUS.md` under Follow-ups, not into the diff.
5. **Ask, don't guess.** An ambiguity, an open question, or a change to an FRD section 2 decision goes to the owner first.

## 2. Chunks: work that needs a plan

A **chunk** is anything that adds a feature, changes a file shape (a schema step), changes a requirement, or touches more than a couple of areas. Chunks are numbered from **C11.1**; a chunk split at plan time gets letters (C11.1a, C11.1b). Reference the chunk ID in commits and in STATUS.

**Sizing.** A chunk touches at most about 10-15 files and about 1,500 lines including tests, depends on at most one or two other areas, and its plan fits in under two pages. If the plan says it's bigger, split it.

**Step A: Plan (fresh session).**
- Read `CLAUDE.md`, `docs/STATUS.md`, the FRD requirement IDs involved (TRACEABILITY gives their status), and only the ARCHITECTURE sections the work touches.
- Inspect the code it will change.
- If the work changes requirements, propose the FRD wording (new IDs, or reworded ones) as part of the plan.
- Write `docs/plans/Cx.y.md`: the goal, decisions (numbered, so code comments can cite "C11.1 decision 3"), files to create or change, public signatures, the test list mapped to requirement IDs, edge cases, what is explicitly out, and questions for the owner.
- The owner reviews the plan and answers the questions. Mark it agreed in STATUS ("In progress").

**Step B: Execute (fresh session).**
- Read `CLAUDE.md`, the plan, and the code the plan names.
- Headless parts test-first: failing tests from the plan's list, then the implementation.
- UI parts: view-models first, tested headless, then the views.
- Record deviations from the plan at the end of the plan file ("As built").

**Step C: Verify and close.**
- `./scripts/check.ps1` green (build with warnings as errors, all tests). Run `/dotnet-verify` and `/dotnet-simplify` before committing, and a code review on larger chunks.
- Update in the same commit: `docs/TRACEABILITY.md` (status and notes of the requirements touched), `docs/STATUS.md` (remove the In progress row; add follow-ups), `docs/FRD.md` if requirements changed (and its version line), `docs/ARCHITECTURE.md` if the design changed.
- For UI changes, add lines to `docs/checklists/RELEASE.md` part 2 for what only a person can judge, and list them for the owner to try.
- If users would see the change (a label, a step, a rule), update the user guide topics in `docs/user/` whose `covers` names the requirement IDs touched (search for the ID), and retake screenshots of changed screens (`docs/USER-DOCS-PLAN.md` section 8).
- Commit with the chunk ID and requirement IDs in the message.

When a chunk is done its plan stays in `docs/plans/` until the next release, then moves to `docs/archive/plans/` (section 4).

## 3. Small fixes: work without a plan

A **small fix** corrects behavior that doesn't match the FRD or ARCHITECTURE, or makes a small change within one area, with no new requirement and no schema step. For example: a wrong label, a crash, a layout glitch, a missed edge case, a flaky test.

1. Write a failing test that shows the problem (named with the requirement ID), then fix it. For a purely visual fix, say how it was checked.
2. `./scripts/check.ps1`, `/dotnet-verify`, `/dotnet-simplify`.
3. Commit with the requirement ID in the message (`Fix: … (LIVE-040)`). Update TRACEABILITY only if a status or note changes.
   If users would see the change, update the user guide topics that cover the requirement ID in the same commit.
4. If it came from STATUS Follow-ups or Known issues, remove that line.

If a fix turns out to need a design choice, a new requirement or more than one area, stop and make it a chunk.

## 4. Releases

1. Bump `<Version>` in `Directory.Build.props` (patch for fixes only, minor for features).
2. Run `docs/checklists/RELEASE.md` parts 1 and 2; part 3 too when rendering, audio, startup or packaging changed.
3. `./scripts/publish.ps1` makes the zip and the setup file in `publish/`. Update `docs/install/Read me first.txt` if installing or updating changed.
4. In STATUS, set the released version. Move the finished chunk plans from `docs/plans/` to `docs/archive/plans/`.
5. Tag the commit (`v1.2.0`).

## 5. How Claude verifies UI work

Claude can build and run tests but can't casually look at a WPF window. Three tools bridge this:

1. **Headless render harness.** `RenderHarness` renders a `RenderModel` to a PNG through the real renderer, so Claude can open the PNG and check layout, fonts and colors. Selected renders are golden images (ARCHITECTURE 13).
2. **View-model tests.** All behavior (commands, enable rules, state changes) lives in view-models and is unit tested; windows get smoke tests.
3. **The owner's checks.** What only a person can judge (feel, readability, workflow, the projector, sound) goes in `docs/checklists/RELEASE.md`.

## 6. Documents

| Document | Holds | Updated |
|---|---|---|
| `CLAUDE.md` | Rules, commands, where to start | When a rule or command changes |
| `docs/FRD.md` | Requirements: what the app must do, decisions not to reverse, glossary, out of scope | When a requirement changes (with the owner) |
| `docs/ARCHITECTURE.md` | How the app is built and where new code goes | When the design changes |
| `docs/STATUS.md` | Released version, work in progress, owner checks, decisions since the release, follow-ups, known issues | Every piece of work |
| `docs/TRACEABILITY.md` | Each requirement's status | When a status changes |
| `docs/DEVELOPMENT-PLAN.md` | This routine | When the routine changes |
| `docs/plans/Cx.y.md` | Plans for chunks since the last release | Per chunk |
| `docs/checklists/RELEASE.md` | Manual checks before a release and at church | When a UI change adds something to check |
| `docs/USER-DOCS-PLAN.md` | What the user guide is, how it is written and kept current | When the guide's structure or writing routine changes |
| `docs/user/` | The user guide (Markdown; built into HTML and shipped with the app) | With every change users would see |
| `docs/install/Read me first.txt` | Install and update steps, shipped in the zip | When installing changes |
| `docs/archive/` | History to 1.1.0; read only when a code comment or question points there | Not edited |
