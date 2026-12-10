# Development Plan: Church Presentation App

Version: 0.2
Date: 2026-11-23
Inputs: `docs/FRD.md` (FRD v0.3), `docs/ARCHITECTURE.md` (ARCH v0.2)
Changes in 0.2: document review decisions. New chunks C1.3c (model and storage changes from the review) and C2.6 (settings screens); the M2 fix-up chunk is now C2.7. One combined spike program. Requirement lists updated for FRD v0.3.
Audience: the product owner (review and gates) and Claude Code (execution)

This plan breaks the build into **work chunks** sized to fit one focused Claude Code session, orders them so risk is retired early and every milestone is usable, and defines the **plan → execute → verify** routine each chunk follows. Chunk IDs (`C3.2`) are stable. Reference them in commits and in `docs/STATUS.md`.

---

## 1. How we work

### 1.1 Principles

1. **Contracts first, then implementations.** The interfaces in ARCH §3 (`ILibrary`, `IAudioPlayer`, `IClock`, `IOutputSurface`, `ICommandApi`, …) are written in the first chunks and treated as stable. Later chunks code against them, so a session never needs to understand the whole system.
2. **Headless before visual.** Domain, Storage, and Engine have no WPF dependency, so they are built test-first and verified entirely by `dotnet test`. WPF work comes after the logic it displays is proven.
3. **Retire risk early.** The spike (rich text, crossfade, audio accuracy, memory) runs before features, and rich-text editing and rendering are built before things that depend on them.
4. **Every milestone is usable on the church machine.** No long stretches of unrunnable code.
5. **The tests are the memory.** Between sessions, Claude has no recollection. What persists is code, tests, `CLAUDE.md`, `docs/STATUS.md`, and per-chunk plan files. Anything a future session must know goes into one of those.
6. **One chunk, one commit series, one clean state.** A chunk ends with a green build, passing tests, updated docs, and a commit. Never leave a chunk half-integrated.

### 1.2 Repository layout (created in C0.1)

```
/                       solution root
  CLAUDE.md             conventions, build/test commands, "read these first" (kept short)
  src/
    ChurchSlides.Domain/ .Storage/ .Scripture/ .Engine/ .Audio/ .Rendering/ .Remote/ .App/
  tests/
    ChurchSlides.Domain.Tests/ ... (one per assembly), ChurchSlides.Acceptance.Tests/
  spike/                throwaway spike app (deleted in C2.7)
  docs/
    FRD.md              the requirements (v0.2 after C0.1)
    ARCHITECTURE.md
    DEVELOPMENT-PLAN.md this file
    STATUS.md           chunk checklist, current milestone, known issues (updated every chunk)
    TRACEABILITY.md     FRD ID → code/tests, updated every chunk
    plans/Cx.y.md       one plan file per chunk (written in the planning step)
    decisions/          short ADRs when we deviate from ARCH
    frd-slices/         optional: FRD split by area so a session loads only what it needs
    checklists/         manual test checklists per chunk
```

### 1.3 `CLAUDE.md` (kept under ~100 lines)

Contains: what the app is in three sentences, the dependency rule between assemblies, build/test/run commands, naming rules (glossary names only, FRD §0.7), "never reverse FRD §2 decisions", the chunk routine (§1.4), and pointers to the docs above. It does **not** duplicate the FRD or ARCH.

### 1.4 The routine for every chunk

Each chunk is two or three short sessions rather than one long one. Starting each phase in a fresh context keeps quality high.

**Step A: Plan (fresh session, plan mode).**
- Read `CLAUDE.md`, `docs/STATUS.md`, the chunk's entry in this plan, the listed FRD slices, and the ARCH sections it names.
- Inspect the existing code it will touch.
- Write `docs/plans/Cx.y.md`: files to create or change, public interfaces and signatures, the test list (named cases, mapped to FRD IDs), edge cases, and what is explicitly **out** of this chunk.
- Product owner reviews the plan (a quick skim for most chunks, a real review for the ones marked **Review gate**). Questions go back to the owner, not guessed (FRD §0.6).

**Step B: Execute (fresh session).**
- Read `CLAUDE.md` and the plan file only, plus the code the plan names.
- Headless chunks: test-first. Write failing tests from the plan's list, then implement.
- WPF chunks: build the view-models headless-testable first, then the views.
- Stay inside the plan. Anything discovered but out of scope goes in `docs/STATUS.md` under "Follow-ups", not into the diff.

**Step C: Verify and close (same session, or a short fresh one).**
- `dotnet build -warnaserror` and `dotnet test` green.
- Run `/dotnet-verify` and `/dotnet-simplify` before committing, and `/review` on the larger chunks.
- Update `TRACEABILITY.md` and `STATUS.md`.
- Commit with the chunk ID and FRD IDs in the message.
- For UI chunks, produce a manual checklist in `docs/checklists/` and note which items the owner should try.

### 1.5 Sizing rules (context-window friendly)

- A chunk touches **at most about 10-15 files and about 1,500 lines** of new code including tests. If the plan step says it's bigger, split it.
- A chunk depends on **at most one or two** other areas of the codebase. If it needs more, introduce a narrower interface.
- A chunk's plan fits in **under 2 pages**.
- Large source files (the FRD is about 770 lines) are not re-read every time. `frd-slices/` or the traceability table points to just the relevant requirement IDs.

### 1.6 How Claude verifies UI work

Claude can build and run tests but can't casually "look at" a WPF window. Three tools bridge this:

1. **Headless render harness (built in C2.1).** A test helper renders a `RenderModel` to a PNG through the real renderer in an STA test, so Claude can open the PNG and check layout, fonts, and colors. Selected renders are kept as golden images.
2. **View-model tests.** All behavior (commands, enable/disable rules, state transitions) lives in view-models and is unit tested.
3. **Owner checklists.** Per-chunk checklists for the things only a person can judge (feel, readability, workflow). These are the human gates below.

---

## 2. Milestones and human gates

| Milestone | Contents | Usable result | Owner gate |
|---|---|---|---|
| **M0 Foundations** | Repo, spike, FRD v0.2 | Spike numbers from the church machine | **G0:** run the spike, send figures. Go/no-go on crossfade, text approach, audio approach |
| **M1 Present** | Domain, Storage, Engine nav, Output, operator UI | Open a hand-built Service and present it with keyboard control | **G1:** UX review of the Service view (items vs slides) and Output on the church projector |
| **M2 Author** | Rich text editor, Shows, Catalog, search, Service editor | Build and run a real Sunday from scratch | **G2:** build a real Service at home, present at church via Drive |
| **M3 Reuse** | Templates, Variables, Service Templates, Placeholders | Weekly service from a template | **G3:** template workflow review |
| **M4 Audio** | Audio, cues, cue editor | Songs with audio-synced slides | **G4:** cue accuracy at church |
| **M5 Automation** | Timers, Actions | Pre-service countdown loop (AS-04) | **G5:** run AS-04 on the projector |
| **M6 Compliance** | Mode, CCLI, pre-service check | Logs and CSV export | **G6:** CSV format check against CCLI's template (Q-005) |
| **M7 Scripture** | Zefania import, generation | Scripture items | |
| **M8 Remote** | Phone remote | Control from a phone | **G8:** try it on church Wi-Fi |
| **M9 Release** | Hardening, recovery, performance, packaging | Release candidate | **G9:** acceptance scenarios AS-01..AS-09 |

Gates are the only points where progress waits for the owner. Between gates Claude can work through the chunks in order.

---

## 3. Work chunks

Size: **S** = small (under about 600 lines), **M** = medium, **L** = large (consider splitting at plan time).
**Review gate** marks chunks where the owner should read the plan before execution, because the choice is hard to undo.

### Phase 0: Foundations (M0)

#### C0.1: Repository and documentation setup. Size S
- **Goal:** a buildable, empty solution with conventions in place; FRD updated to v0.2 with the decisions since v0.1.
- **Do:** `git init`; solution and eight `src` projects plus test projects with the dependency rule enforced (an architecture test that fails if, for example, `Engine` references WPF); `Directory.Build.props` (nullable, warnings as errors, analyzers); `global.json`; `CLAUDE.md`; move docs into `docs/`; create `STATUS.md` and `TRACEABILITY.md`; add a build/test script.
- **FRD v0.2 amendments:** Actions on Service Items and "within this Show" targets (Q-A1, ACT-002/022/023); `NextItem`/`PreviousItem` commands; audio stops on operator-initiated item change (Q-A7, replaces Q-003); timer tokens standalone (Q-A3); §0 point 6 reference fix.
- **Done when:** `dotnet build` and `dotnet test` pass on an empty solution; dependency-rule test passes.

C0.2 to C0.4 are separate chunks so each fits one session, but they build **one spike program** in `spike/`, with a tab per area and an on-screen checklist that writes the figures to a file. The owner then needs only one visit to the church for G0 (ARCH §A.1). Start them now: they are on the critical path, and only C1.3c to C1.5 remain of the headless work.

#### C0.2: Spike A, output and crossfade. Size M (throwaway, in `spike/`)
- Covers S1, S2, S6, S7, S8 from ARCH §A.1: borderless output on a chosen monitor at exact pixels; two-bitmap crossfade; memory and CPU readouts shown on screen; .NET 10 on the church Windows 10 build; ReadyToRun size and startup time.

#### C0.3: Spike B, rich text. Size M
- S3: `RichTextBox` with mixed formatting and a `RichText ⇄ FlowDocument` round trip, and a `FormattedText` renderer drawing the same content. Side-by-side comparison screen. Includes pasting from Word, and a token "chip".
- **Outcome:** a written verdict on D-3/D-4 (own model plus own renderer), and a list of control quirks to design around.

#### C0.4: Spike C, audio and timer. Size M
- S4, S5: compare `Mp3FileReader` vs `MediaFoundationReader` and WaveOut vs WASAPI for trim, seek, and position accuracy, with a click-to-measure latency test. Cue latency while slides pre-render on the UI thread. Behaviour when the default audio device changes mid-song (projector HDMI plugged in or out). Fixed-cell timer digits running 10+ minutes next to the wall clock.

**G0 (owner):** run the spike program on the church machine, send the numbers and impressions. I write `docs/SPIKE-RESULTS.md` and update ARCH where reality disagrees. Do not start C1.x UI-dependent work until this is done. (C1.1 to C1.3 are headless and may start in parallel.)

---

### Phase 1: Headless core (toward M1)

These chunks need no UI and no hardware, so they run fully test-first and are the safest place to build momentum.

#### C1.1: Domain model and serialization. Size M
- **FRD:** §3, §4, SLD-001, SLD-005, SLD-009, LIB-004.
- **Do:** records and enums; `ServiceItem` sealed hierarchy with discriminator; `RichText` model (paragraphs, runs, token runs); relative geometry; `System.Text.Json` source-generated contexts; `SchemaVersion` envelope.
- **Tests:** round-trip every entity; unknown future fields tolerated; newer-schema file flagged read-only.

#### C1.2: Resolution logic. Size M. **Review gate**
- **FRD:** TPL-010..027, VAR-001..005, CCLI-003/004/005, SVC-020..025 rules.
- **Do:** template resolver; box binding/detaching/mismatch rule; copyright box injection; token parser and resolver; `RenderModel` (immutable output of resolution); `IdRemapper`; fork (Reference → Copy, preserving Slide IDs); duplicate (new IDs, remapped).
- **Tests:** a table-driven suite from FRD scenarios, including AS-05 (template change, detached boxes, inline red text).
- Review gate: this defines the core semantics of the product. Owner reads the test names and edge cases.

#### C1.3: Storage foundation. Size M
- **FRD:** LIB-001..005, LIB-008, SAFE-001/002 (draft store).
- **Do:** `ILibrary` and repositories for Shows, Services, Templates, Service Templates, Categories, Library settings; atomic `.saving` writer with retry; content-hash and last-write tracking; schema migration framework; local-data paths in `%LOCALAPPDATA%`; draft store.
- **Tests:** against a temp folder: atomic save survives a simulated crash mid-write, `.saving` files ignored, overwrite conflict detected, migration chain.

#### C1.3c: Model and storage changes from the document review. Size M (split at plan time into storage and domain parts if it exceeds the sizing rule)
- **FRD:** LIB-013, CAT-010, SCR-013, ACT-013/014 (Service Item), ACT-026..028, ACT-033, MODE-001, TMR-001, TMR-006, TMR-009, SVC-025, CCLI-004.
- **Do:** Service state file (`service-state/{id}.json`: Mode, check dismissals, CCLI-016 answer) with read, write, and missing-file defaults, and `service-state/` added to `LibraryLayout` and to the C1.3 "Library holds only the layout" test; move `Mode` out of the Service file; built-in Scripture Category with a fixed ID, added to `categories.json` on load if missing, delete refused; remove `LibrarySettings.DefaultScriptureTemplateId`; `Normal` command; trigger validity rules (which triggers are valid on which level); Timer name rule shared with Variables. **Effective skip list:** one function (for example `SkipRules.InForce(item, show)`) that returns an empty list for cued Shows, used by `SlidePosition` now and by navigation in C1.5. New resolution problem **`TimerTokenNotAlone`** (TMR-009). Document that a null `WarningColorHex` means no color change (TMR-006).
- **Schema:** amend version 1 in place (owner decision, 2026-11-23: no real Library exists yet). No migration step.
- **Tests:** state file round trip and defaults; state files never appear in `Services.LoadAll`; Scripture Category always present and not deletable; Service files no longer contain `Mode`; a cued Show with a stale skip list puts the copyright on its real first/last slide; a Timer token beside other text reports `TimerTokenNotAlone`.

#### C1.4: Library watching and search. Size M
- **FRD:** LIB-006/007/009/010/011, CAT-003..006.
- **Do:** debounced `FileSystemWatcher` pipeline (also watching `service-state/`, whose files are last-write-wins); self-write suppression; conflict-copy and duplicate-ID detection (top-level file IDs only: Show Copies and Scripture slides inside Services legitimately share IDs after a Service is duplicated); in-memory search index with incremental updates; Library-unavailable handling.
- **Tests:** simulated bursts of file events, Drive-style temp files, duplicate IDs; search ranking, accent insensitivity, filter by Kind/Category. Includes AS-08 (edit conflict) at the storage level.

#### C1.5: Navigation engine. Size M. **Review gate**
- **FRD:** LIVE-004 (click rules), LIVE-005..009, LIVE-010..014, LIVE-016..018, LIVE-040/041, SVC-021, SVC-025 (skip list ignored for cued Shows), SVC-026/027, ACT-005/006 (event order), DEC-021, MODE-005, ARCH §5.2 and §6.1-6.3.
- **Do:** `ServiceSequence` with every slide and a displayable flag; `PresentationSession` with immutable `PresentationState`; selection while not presenting and `StartPresenting(service, mode)`; `ICommandApi` including `NextItem`/`PreviousItem`, `Origin`, `ToggleScreen` and `SetScreen`; re-anchoring when the Service changes mid-presentation, including a removed current slide or item; item/slide position info; the fixed event sequence of ACT-005 as engine events (the Action processor in C5.2 and audio in C4.1 subscribe to it).
- **Tests:** AS-02 (continuous flow with skips, placeholders, missing shows, end stop, no wraparound); item-level navigation; items with no displayable slide; Next/Previous from a clicked skipped slide; going to the current slide fires nothing; screen state persisting through navigation (LIVE-014); event order on item change, with operator vs automation origin.
- Review gate: this is the operator's mental model, so the owner confirms behaviors before UI is built on top.

---

### Phase 2: Rendering and operator UI (M1, then M2)

#### C2.1: Slide renderer and image pipeline. Size L (split at plan time into 2.1a renderer, 2.1b image cache)
- **FRD:** SLD-002/003/006/007/008, LIB-011, PLT-006, FUT-003, ARCH §7.
- **Do:** layered `SlideRenderer` (background, text, live text, screen state) from a `RenderModel`; `FormattedText` run layout; background fit modes; letterboxing; downscaled image cache on disk plus byte-bounded LRU; bitmap prerender window (current, next, previous); thumbnails; the **headless PNG render harness** (§1.6); missing-media fallback.
- **Tests:** golden-image renders for text styling, fit modes, letterbox; memory-bounded cache behavior; missing media doesn't throw. Golden images are rendered with software rendering and a fixed font set, and compared with a small tolerance, so they don't break across machines.

#### C2.2: Output window and operator shell. Size L. **Review gate (G1)**
- **FRD:** LIVE-001..004, LIVE-010..013, LIVE-020..022, LIVE-030..033, PLT-006.
- **Do:** composition root and DI; monitor enumeration and `OutputWindow` (fallback to primary, black when not presenting); Cut and crossfade; main operator window: **Service view with items as headers and slides beneath**, current-slide highlight, click to select or jump; **Go Live** and **Rehearse** buttons; current and next Preview; Black/Clear/Logo controls with active state; always-visible audio indicator slot; hotkeys on both windows; exception guards (SAFE-006); a small debug readout of working set and CPU, kept for every later gate. Output display and logo come from the settings files (screens arrive in C2.6). Services come from a **sample-data builder** (a small tool or test helper that writes a realistic Library), not hand-edited JSON. The acceptance tests reuse it.
- **Done when:** a hand-built Service can be presented end to end with keyboard and clicker keys.
- **G1 (owner):** run on the church projector. Review the Service view layout against the item/slide mental model before the editors are built.

#### C2.3: Rich-text slide editor. Size L. **Review gate**
- **FRD:** SLD-020..028, TPL-020..026 (binding UI), SAFE-001..003.
- **Do:** WYSIWYG slide editor canvas; `RichTextBox` overlay with converters; formatting toolbar (font, size, color, bold, italic, alignment); token chips (a Timer token is only inserted on its own, TMR-009); overflow indicator; detach/reattach/clear formatting; draft handling; app-level snapshot undo/redo with `RichTextBox` undo disabled (D-2).
- **Tests:** converter round trips and view-model behavior headless. Golden images for editor/renderer agreement.
- Highest UI risk. Plan this using the spike's findings, and split off the converters as their own sub-chunk if needed.

#### C2.4: Shows, Catalog, categories, search UI. Size M
- **FRD:** CAT-001..007, CAT-010, SHOW-001..008.
- **Do:** Catalog window (list, filters, instant search); create/duplicate/rename/recategorize/delete (with "used in these Services" warning); Show editor shell (slide list: add, duplicate, delete, reorder, label, Skipped mark); metadata form; categories management (the Scripture Category can be renamed, not deleted); audio and actions slots left as empty tabs.

#### C2.5: Service editor. Size L (split at plan time)
- **FRD:** SVC-001..004, SVC-020..028, VAR-007 (shell only).
- **Do:** Service list (newest first); create blank/duplicate/rename/delete; add items from Catalog via search; reorder/remove; per-slide skip toggles (disabled with an explanation for cued Shows); "Reset to catalog defaults"; "edit slide" flow with the Presentation auto-fork and the Song prompt (SVC-022); "Modified for this Service" marker and Revert to catalog; "Missing show" display. Use the existing domain operations (`EditPolicy`, `ShowCopying`, `ShowItems`, `SkipRules`).
- **Tests:** AS-06 (per-Service edit) at view-model level.

#### C2.6: Settings screens. Size M
- **FRD:** LIB-001, LIB-010 (choose another folder), SLD-001, SLD-004 (after Q-012), LIVE-001 (output display), LIVE-012 (logo), LIVE-030/031 (transition), CCLI-001, CCLI-004 (copyright format), TPL-010 (the Library default Template level; TPL-012 Category defaults stay with C3.1).
- **Do:** Library settings screen (synced: canvas aspect, logo, transition, CCLI licence, copyright format, Library default Template) and machine settings screen (local: Library folder, output display, remote on/off placeholder). Changes apply without restart where the FRD expects it.

**M2 / G2 (owner):** build a real Sunday service at home, sync via Drive, present at church. Collect UX fixes into a short fix-up chunk **C2.7** before moving on.

---

### Phase 3: Reuse (M3)

#### C3.1: Template editor and Library defaults. Size M
- **FRD:** TPL-001..013, SLD-006, CCLI-004 (copyright format setting).
- **Do:** Template list/editor (background, named boxes, defaults, copyright box); Category default Templates; Library default; delete-with-usage warning; **live propagation** check (TPL-003/013) including AS-05 end to end.

#### C3.1L: Lists and underline. Size M (owner, 2026-12-01)
- **FRD:** SLD-024 (raise from COULD to SHOULD when planned), plus an FRD line for underline.
- **Do:** bullets, numbering and indent levels over ranges of paragraphs, and underline, through `RichText`, the converters, the editor toolbar and the renderer. List look follows the Template box styling from C3.1. Additive to the Show file (no schema bump expected).

#### C3.1M: Picture Boxes. Size M (owner, 2026-12-01)
- **FRD:** SLD-030..033 (new in FRD 0.4), with SLD-007, SLD-008, SLD-026, CHK-001, SAFE-003.
- **Do:** a Picture Box on a Slide (an Image placed like a Text Box, Fit/Fill/Stretch), through the model, Show file, resolver, renderer and image cache, and the Show editor (add, move, resize, remove, undo). Additive to the Show file (no schema bump expected). Owner, 2026-12-01: Picture Boxes are always below Text Boxes (no z-order), and Templates get them too (SLD-033, in the Template editor).

#### C3.2: Variables UI. Size M (owner, 2026-12-01: grown from S)
- **FRD:** VAR-001..010, SLD-021b.
- **Do:** Library Variable list (names, Text or Long text, choices) in Settings; Service Variables form (VAR-007) with drop-downs, Long text boxes, Tab between values, not-filled and overflow marks; Insert menu list of names; line breaks in the text model (Shift+Enter, Long text values). Split C3.2a headless, C3.2b editors.

#### C3.3: Service Templates and Placeholders. Size M
- **FRD:** SVC-005, SVC-030..035.
- **Do:** Save as Service Template; create from template (using `IdRemapper`); Placeholder add/fill/clear with Category/Kind-restricted search; unfilled Placeholders skipped in presentation. No Service Template editor: Save as Service Template replaces a template by name (owner, 2026-12-01). Split C3.3a (headless) / C3.3b (UI), see docs/plans/C3.3.md.
- **Tests:** AS-01 up to the Service build step.

#### C3.4: Operator right-click and font size steps. Size S (owner, 2026-12-01)
- **FRD:** LIVE-042, LIVE-043, SLD-021c, with SVC-021, SVC-022, SVC-025, LIVE-040.
- **Do:** right-click a slide in the operator window's Service list: **Edit…** (the item's slides in the slide editor at that slide, SVC-022 rules, no Service editor in between) and **Skip** / **Include**; larger and smaller buttons beside the font size box in the text editors. Plan questions: editing an item's Show without an open Service editor (today `ServiceShowCopyTarget` needs one), whether Skip saves the Service at once, and what happens when that Service is open in an editor with unsaved changes.

---

### Phase 4: Audio (M4)

#### C4.1: Audio engine and cue controller. Size M. **Review gate**
- **FRD:** AUD-001..007, 013..021, DEC-013, DEC-020, ARCH §6.5.
- **Do:** `IAudioPlayer`/`IPlaybackClock`; NAudio implementation using the spike's chosen reader and output; trim; `CueController` against a fake clock; item-change audio policy (DEC-020) via command `Origin`, hooked into the ACT-005 event order from C1.5; `StartAudio` only at the first displayable slide (AUD-021); Restart from another item; audio indicator with Stop and Restart; default-device change handling.
- **Tests (headless, fake clock/player):** AS-03; stop on operator item change, not on Cue/Action; song A → song B by the operator plays B; entering a song at its last slide doesn't start audio; start while the same Show plays is a no-op; cues driving slides only while the owning item is current.

#### C4.2: Audio and cue editor UI. Size L
- **FRD:** AUD-008..012, SVC-025.
- **Do:** attach audio to a Show; timeline with draggable cue and trim markers; tap-to-cue mode; click-to-seek with slide follow; nudge and typed positions; `ShowStarted → StartAudio` default offer (ACT-042); skipping disabled for cued Shows with an explanation.

**G4 (owner):** check cue accuracy on the church machine and speakers.

---

### Phase 5: Timers and Actions (M5)

#### C5.1: Timers. Size M
- **FRD:** TMR-001..017.
- **Do:** `TimerService` on `IClock` with whole-second alignment; states and expiry-once logic; clock-time and duration types; live text slots in the renderer with fixed-cell digits; warning color (none set means no change, new Timers default to red); auto-start on display; Timer definitions UI on the Service (Service Templates get them through Save as Service Template, C3.3).
- **Tests:** deterministic fake-clock tests for every TMR rule, including late start. Visual check for flicker at G5.

#### C5.2: Action processor. Size L (split: engine, then UI)
- **FRD:** ACT-001..044, Q-A1 amendment.
- **Do:** triggers and commands (including `Normal`, and `SlideDisplayed`/`SlideEnded` on a Service Item); run order across levels (ACT-006) on the event sequence from C1.5; delays and cancellation, including all pending Actions on Stop presenting; loop guard that pauses Actions for the current item only; pending-action info; Actions on Slide, Show, **Service Item**, Service, Service Template; "within this Show" targets; `IdRemapper` coverage for Action targets; Action editor UI with the one-click auto-advance shortcut.
- **Tests:** AS-04 end to end on fake clock (loop, countdown, red at 60 s, jump at expiry); loop guard trips only on rapid cycles and resumes on the next item; cancellation on slide change and on stop; run order across levels.

**G5 (owner):** run AS-04 on the projector.

---

### Phase 6: Compliance (M6)

#### C6.1: Mode and CCLI logging. Size S (owner, 2026-12-06: best effort, was M)
- **FRD:** MODE-001..005, DEC-011, CCLI-001, CCLI-002, CCLI-010..015, CCLI-020, CCLI-024. (CCLI-016..018 withdrawn.)
- **Do:** Rehearse → Live switch while presenting; per-Service log files written while Live, with replace semantics and no dialogs; CSV export by date range in Settings.
- **Tests:** AS-07 end to end, including idempotent logging and distinct-Service counting.

#### C6.2: Pre-service check. Size M (split C6.2a headless, C6.2b Home panel; plan agreed 2026-12-06)
- **FRD:** CHK-001..004, ACT-041, LIB-011, TPL-027, SLD-028.
- **Do:** `ICheckRule` per CHK-001 item (including the zero-delay Action cycle rule); panel with click-through; per-Service dismissals in the Service state file; auto-run when presenting starts.

#### C6.3: CCLI reporting polish. Size XS, docs only
- **FRD:** CCLI-021 withdrawn, Q-005 resolved. (CCLI-022/023 withdrawn by the owner, 2026-12-06.)
- **Do:** nothing to build: the owner kept the CCLI-020 columns (2026-12-06).

**G6 (owner):** ~~supply CCLI's current spreadsheet template (Q-005).~~ Done 2026-12-06: no template, CCLI-020 columns kept.

---

### Phase 7: Scripture (M7)

#### C7.1: Bible import and reference parser. Size M (headless; split C7.1a Scripture, C7.1b Library; plan agreed 2026-12-06)
- **FRD:** SCR-001..006.
- **Do:** Zefania importer (`System.Xml.Linq`, tolerant of extra markup); per-Bible index cache; book alias table; reference parser for all FRD forms with clear errors.
- **Tests:** table-driven reference cases; a fixture Bible file; malformed XML.

#### C7.2: Scripture items. Size L (split at plan time, likely headless generation / UI)
- **FRD:** SCR-007..013, SCR-016..021, SVC-002, SVC-030, CHK-001 (Scripture checks).
- **Do:** slide generation split to fit (whole verses per slide measured with the renderer passed in as a function; long verses split at sentence, clause or word; balanced slides; a new slide per semicolon segment), inline verse numbers, per-slide reference line; Service-local result in the Scripture Category (CAT-010); Regenerate with warning, also on changing the reference, Bible, Template or settings; Scripture Item label, shown as a Placeholder while the reference is empty (schema step: `ScriptureSpec.Label` added, `VersesPerSlide` dropped); a "Scripture reading" slot in the sample "Sunday Morning" template for AS-01; pre-service check rules for a missing Bible or empty reference; import UI (display name, abbreviation).
- **Tests:** fit splitting with a fake measurer (boundaries, a verse longer than a slide, balancing, segments); AS-01's Rom 8:28-39 case; migration of the saved shape.

#### C7.3: Scripture in a Show. Size S (owner, 2026-12-06, after C7.2b)
- **FRD:** SCR-022 (and SCR-011, SCR-017..020 as they apply to inserted slides).
- **Do:** an Engine entry point that makes Scripture slides for a given Show with the C7.2 generator, each slide's Template override set to the default Scripture Template (SCR-013) and fit measured against it (none set when the Scripture Category has no default Template); Show Editor **Insert Scripture** (Bible, reference with its error, Verse numbers, Reference line), inserting after the selected slide as one undo step, in catalog Shows and Service copies; first Bible offered is the last chosen on this computer, else the first by name. No link to the reference, no Regenerate, no schema change.
- **Tests:** generated slides carry the override and are measured against the Scripture Template; insertion position (after the selection, first in an empty Show) and one undo step; no override when the Category has no default Template; default Bible choice; the reference error blocks Insert.

#### C7.4: New Show for this Service from a Placeholder. Size S (owner, 2026-12-06, after C7.2b; independent of C7.3)
- **FRD:** SVC-036, SVC-002 (button label) (and SVC-005, SVC-031, SVC-033 as they apply to it).
- **Do:** a Domain operation that fills a Placeholder with a new Service-only Show (a Show Copy with no origin and `FilledFrom` set): one blank slide, title from the label, Category from the Category filter, Kind Song only when the Kind filter is Song; the Service Editor's fill choice offers **New Show for this Service** beside the search; Clear to Placeholder asks first for such a Show. The Service Editor's "Add blank slide" button is relabelled "New Show for this Service" (owner, 2026-12-06; SVC-002). No schema change.
- **Tests:** title, Category, Kind and `FilledFrom` of the new Show; Save as Service Template gives back the Placeholder (not a left-out item); Clear to Placeholder asks only when the Show has no catalog origin; AS-01-style round trip: template → Service → fill new → save as template.

---

### Phase 8: Phone remote (M8)

#### C8.1: Remote host. Size L, split C8.1a (host, security, settings, QR window, Controls screen) and C8.1b (Slides screen). Plan: docs/plans/C8.1.md
- **FRD:** REM-001..011, FUT-004. Q-011 resolved at plan time (resolved values, Timers by name).
- **Do:** lazy-loaded Kestrel host; embedded single page; token and cookie; private-IP filter; command endpoints into `ICommandApi` (with `Origin = Operator`); SSE state stream; QR code and URL in operator UI; firewall note.
- **Tests:** endpoint tests with an in-process test server (auth, IP filter, commands, SSE shape). Measure the RAM impact with the remote on and off (PLT-005).

**G8 (owner):** try on church Wi-Fi with a real phone.

---

### Phase 9: Hardening and release (M9)

#### C9.1: Recovery and safety. Size M
- **FRD:** SAFE-004..006, LIB-009, LIB-010.
- **Do:** crash-restore of drafts; reopen last Service at last slide; Library problems panel; exception audit across editors, remote, and Actions with fault-injection tests proving the Output stays up.

#### C9.2: Performance pass. Size M
- **FRD:** PLT-002/005/006/007, LIVE-031.
- **Do:** profile on the church machine against AS-09; tune cache sizes and prerender window; decide crossfade vs Cut-only from data; startup time; fix leaks.
- **Split (owner, 2026-12-07; docs/plans/C9.2.md):** **C9.2a** on the development PC (presenting summary and startup lines in the log, disk cache sweep, leak tests and fixes, a 1440×900 baseline, the church checklist). **C9.2b, deferred until a church visit:** reconsider from the church figures: resident next slide, crossfade or Cut only (LIVE-031), pre-render window and cache sizes if over 300 MB (PLT-005), the shadow and outline ticks (SLD-025, SLD-025a), PLT-002/005/006/007 marked with figures. Run before the final release.

#### C9.3: Packaging. Size S
- **Do:** self-contained x64 ReadyToRun publish; installer or zip with a first-run guide; app icon; version stamp; update procedure.
- **Split (owner, 2026-12-07):** **C9.3a packaging prep**: a publish script, self-contained x64, ReadyToRun for x86-64-v1 (composite with the framework, startup method count checked by imitating the old CPU), app icon, version stamp. **C9.3b release**: installer or zip, first-run guide, update procedure; waits until the owner's feature changes before release are settled.

#### C9.4: Acceptance run. Size M
- **Do:** automate AS-01..AS-09 as far as possible (`Acceptance.Tests`); owner checklist for the rest.

#### C9.5: Optional imports. Replaced (owner, 2026-12-07): IMP-003 is C10.7 and IMP-001/002 are C10.8.

#### C9.6: Installer. Size S (owner, 2026-12-10)
- **FRD:** PLT-001, PLT-009. ARCH 2 (Packaging), D-6.
- **Why:** C9.3b ships a zip unpacked by hand. An installer makes updating one double-click, with no "delete the old folder, unzip, move it" step to get wrong, and gives a Start menu entry and an uninstall entry. Settings (`%LOCALAPPDATA%\ChurchSlides`) and the Library are outside the program folder either way, so they are not its concern.
- **Do:** an installer built by `scripts/publish.ps1` from the same published folder. Per-user (no admin rights), into `%LOCALAPPDATA%\Programs\ChurchSlides`. Start menu shortcut, optional desktop shortcut. An entry in Windows' installed apps to uninstall. An update installs over the previous version in place. While ChurchSlides is running it asks the user to close it first (matched to the single-instance mutex, C9.1). Uninstall leaves `%LOCALAPPDATA%\ChurchSlides` and the Library alone. `Read me first.txt` rewritten for the installer (install, update, remove, where things are).
- **Plan decides:** the tool (suggested: Inno Setup, a build-time tool on the development PC only, nothing added to the app; ask the owner, since it is a new tool); keep the zip beside the installer or drop it; the shortcut's name ("ChurchSlides") and whether the exe is renamed from `ChurchSlides.App.exe`; what happens to a hand-unpacked `C:\ChurchSlides` from the 1.0.0 zip (leave it and say so in the guide, or offer to remove it); the installer's version and the app's kept in step from `Directory.Build.props`; SmartScreen on an unsigned installer (no certificate; same as the zip).
- **Tests:** no unit tests (a script and a build tool). Owner checklist: a fresh install on a PC with no .NET; an update over the previous version, with ChurchSlides closed and while it is running; settings and Library unchanged after an update and after uninstall; the Start menu and desktop shortcuts; uninstall from Windows' installed apps.

**G9 (owner):** full acceptance run at church.

---

### Phase 10: Pre-release additions (owner, 2026-12-07)

The owner's review of everything deferred or out of scope (FRD v0.5) added these. They are the "feature changes" that C9.2b and C9.3b wait for. C10.5 comes before the church visit so the outline is measured there; C10.8 comes last so the import can fill in Tags and Slide title colors.

#### C10.1: Small fixes before release. Size S
- **FRD:** TMR-009, SVC-026, LIVE-001, LIB-013.
- **Do:** Timer format `0:ss` below a minute and `-0:05` when negative (`TimerFormat`; golden images and checklists that show `:ss` updated); Service Items keep the referenced Show's title (`ShowTitle`, set on add, fill and every save; Service and Service Template schema step), and the operator list, Service Editor and pre-service check say "Missing show: *title*"; the Settings Output display list rebuilds when displays change while it is open; `ServiceState.LogPromptDeclined` dropped (Service state file schema step, the migration drops the field).
- **Tests:** format table including negatives and the hour boundary; the title kept through save, duplicate and Save as Service Template; an old Service with no title still says "Missing show"; an entry becomes the Show again when its file arrives; old state files load; the display list follows a fake display change.

#### C10.2: Show additions: Tags and Slide title colors. Size L, split at plan time (suggested: C10.2a one Show schema step and headless rules, C10.2b Tags UI, C10.2c title colors UI)
- **FRD:** CAT-008, SHOW-009, REM-011 (card outline), AUD-023 (the field only; its UI is C10.3).
- **Do:** one Show schema step adding `Tags`, `Slide.LabelColor` and `AudioTrack.Volume`, with migration; the title color rule (first word, ignoring case) and the fixed palette in Domain; tags on the Details tab with suggestions from tags in use; a tag filter in the shared Show search (Catalog and Service Editor), picked from a list; colored Slide title chips in the Show Editor, the Service Editor and the operator list; right-click ▸ Title color (palette and Automatic) applied to every slide in the Show with the same title, one undo step; card outlines on the remote's Slides screen. Plan decides: two picked tags mean any or all; whether tags can be renamed or removed across Shows; whether the search text matches tags.
- **Tests:** the rule table; same-title apply and Automatic; migration of old Shows; tag suggestions and the filter; a color is saved only when chosen.

#### C10.3: Audio fade-out and per-song volume. Size S
- **FRD:** AUD-022, AUD-023, AUD-002 (amended), AUD-015.
- **Do:** a gain stage in the player for the 1.5 s fade on Stop, an operator Show change, `StopAudio` and stopping presenting, and the 0.5 s fade before Trim End; the track counts as stopped when the fade begins (no Cues); a new start cuts a fade; the **Volume** slider (0-100%) on the Audio tab, used live and by the editor's preview player. ARCH 6 "hard stop, no fade" updated.
- **Tests:** rules on the fake player (stopped at fade start, no Cue during a fade, a new start cuts it, no fade at the file's own end); sample-level tests of the ramp and the volume; by ear on the owner checklist.

#### C10.4: Usage statistics. Size M
- **FRD:** CAT-009, CCLI-011, CCLI-014, CCLI-020, DEC-011 (note).
- **Do:** the usage log's schema step to 2: every Show in the Service with a `Reportable` flag (version 1 logs read as all reportable); the CSV exports reportable entries only; usage figures from all logs (last used by Service date, times used in the 12 months before today on `IClock`); **Last used** and **Times used** Catalog columns, sortable, with never-used Shows below every used one in either direction; the figures follow new logs (the watcher ignores `logs/` today: plan decides).
- **Tests:** AS-07's report unchanged; figures from mixed version 1 and 2 logs; a deleted Service's log still counts; one count per Service; the sort rule in both directions and on both columns.

#### C10.5: Text outline. Size M
- **FRD:** SLD-025a, PLT-002.
- **Do:** Template Box **Outline** (tick, color, width scaled to the canvas) drawn as geometry at pre-render alongside the shadow (Template schema step); the Template Editor row; pre-render time logged with ", with outline"; a church checklist line (docs/checklists/C9.2.md).
- **Tests:** a golden image; schema and migration; the editor view-model; the editor and the renderer agree on line breaks with an outline.

#### C10.6: Clean up unused media. Size S
- **FRD:** LIB-012, LIB-003.
- **Do:** an Engine scan of every media reference (Shows, Show Copies and generated slides in Services and Service Templates, Templates, library.json's logo) against the files in `media/`; a window from Settings ▸ Library listing unused files (name, size, type) with tick boxes; ticked files moved to the Recycle Bin.
- **Tests:** each kind of reference counts as used; references compared ignoring case and separators; only ticked files go; a failed move is reported and the rest carry on.

#### C10.7: New Show from text. Size S
- **FRD:** IMP-003, DEC-008, TPL-026.
- **Do:** a Domain parser (slides at blank lines, bracketed titles, optional first-line titles); **New Show from text…** in the Catalog: paste box, preview of the slides, title, Kind, Category, Create; slides made like any new slide (bound boxes from the Template).
- **Tests:** blank-line runs, CRLF, bracketed and unbracketed titles, text with no titles, a SongSelect-style sample (made up, not a real song).

#### C10.8: FreeShow import. Size L, split at plan time
- **FRD:** IMP-001, IMP-002, SHOW-009, DEC-003.
- **Do:** inspect the `.show` files first: the church's current data is `C:\calvary615\Freeshow\Shows` (765 shows on 2026-12-07; `Documents\FreeShow` is outdated, don't use it). A reader without WPF; an import window (choose the folder, a list with tick boxes, Kind and Category for the batch, titles already in the Catalog flagged); arrangements expanded into duplicated slides; group names as Slide titles; group colors as Slide title colors where they differ from the automatic ones; formatting stripped, with an option to keep bold and italic.
- **Tests:** the reader on small made-up `.show` files (no church lyrics in the repository); arrangement expansion; metadata; duplicates flagged; a dry run over the real folder with its counts recorded in the plan.

#### C10.9: Fonts: standard fonts and the missing-font warning. Size S-M (owner, 2026-12-10)
- **FRD:** new requirements, written into the FRD by the plan step for the owner to review (standard fonts in the Library; the picker; the check rule); SLD-021, SLD-028, SCR-017, CHK-001, LIB-004.
- **Why:** fonts are named in the Library but installed per PC; a font missing on one PC falls back silently, so text can look different or overflow there (STATUS Follow-ups, 2026-12-10). A shared list of the church's standard fonts makes them quick to pick and tells each PC which fonts it is expected to have, without per-PC font lists in the Library.
- **Do:** a **Standard fonts** list (ordered font family names) in `library.json`, one optional field (schema step and migration: older files read as an empty list). Settings ▸ Library: add from the installed fonts, remove, move up and down; a standard font not installed on this PC is marked "not installed on this computer". The font dropdowns in the Template Editor and the Show Editor's text toolbar list the standard fonts first, a divider, then every installed font as now; a standard font missing here is marked there too. A pre-service check rule: a font used by the Service's displayable slides (Template Boxes and inline runs) that isn't installed on this PC, once per font, naming the first slide that uses it. The installed-font list comes into the check from the App as a plain value (C6.2 decision 1), so the rule stays in Engine.
- **Not:** themes (colors, sizes) beyond fonts, since Templates do that; restricting the picker to the standard fonts; recently used fonts; per-PC font lists in the Library; fonts carried in the Library (reconsider only if missing fonts keep happening).
- **Plan decides:** the Settings tab and wording; whether the Template Editor also flags a missing font on the box itself; font name matching (ignoring case); how the check reads fonts inside rich text runs and Timer slots.
- **Tests:** schema and migration; the list editing view-model; picker order and the not-installed mark (view-model, with a fake installed-font list); the check rule (a missing Template font, a missing inline font, one warning per font, Skipped slides ignored, nothing when all are installed).

---

## 4. Order and dependencies

```
C0.1 ──► C1.1 ──► C1.2 ──► C1.3 ──► C1.3c ──► C1.4
  │        │                                     │
  │        └──────────► C1.5 ◄───────────────────┘   (headless, can start before G0)
  │
  ├──► C0.2 ─┐
  ├──► C0.3 ─┼──► G0 ──► C2.1 ──► C2.2 ──► G1 ──► C2.3 ──► C2.4 ──► C2.5 ──► C2.6 ──► G2 (M2) ──► C2.7
  └──► C0.4 ─┘                                                                                     │
                                              ┌────────────────────────────────────────────────────┘
                                              ▼
                          C3.1 ► C3.2 ► C3.3 ► C3.4 ► C4.1 ► C4.2 ► C5.1 ► C5.2 ► C6.1 ► C6.2 ► C6.3
                                                                                          │
                                         C7.1 ► C7.2 ► C7.3 ► C7.4 ► C8.1 ► C9.1 ► C9.2a ► C9.3a ► C10.1 ► … ► C10.8 ► C9.2b ► C9.3b ► C9.4 ► C9.6 ► C10.9 ◄──┘
```

Notes on ordering:
- **C1.x before C2.x:** the UI is built on proven logic, so UI sessions don't also debug semantics.
- **C2.3 (editor) after C2.2 (presenting):** a hand-edited Service still lets us validate the Output and the operator mental model early.
- **Audio (C4) before Timers/Actions (C5):** Actions like `StartAudio` and `AudioEnded` need audio to exist, and the cue controller's use of `GoToSlide` establishes the automation path that C5.2 reuses.
- **CCLI after Actions:** Service Templates and Show copies must be final before logging semantics are locked in.
- **Scripture and Remote are independent** of most of the above and can swap order, or be pulled earlier if the church needs them sooner. Scripture needs C3.1 (Templates). Remote needs only C1.5/C2.2.

---

## 5. Controlling risk and scope

| Risk | Handling in the plan |
|---|---|
| Rich-text editor trouble | Spike B (C0.3) first. C2.3 planned from its results, converters possibly split into their own sub-chunk. |
| Context overload on big chunks | Sizing rules (§1.5). Chunks marked L are explicitly split at plan time. |
| Drift from the FRD/ARCH between sessions | Per-chunk plan files, traceability table, `CLAUDE.md` rules, ADRs for any deviation. |
| Forgotten requirements | `TRACEABILITY.md` lists every FRD ID. C9.4 checks none are unmapped. |
| Scope creep (FreeShow-style features) | `CLAUDE.md` restates FRD §2 and §22. Plans must list "explicitly out of scope". |
| Regressions as features land | Full `dotnet test` on every chunk. Acceptance tests grow over time rather than waiting until the end. |
| Visual bugs invisible to Claude | PNG render harness and golden images; owner gates for feel and projector reality. |
| Church-machine-only issues | Spike on the real machine, a gate after every milestone, performance pass using AS-09. |

---

## 6. What I need from you, and when

| When | What |
|---|---|
| Now | Approve this plan, or change chunk order or scope. Note whether Scripture or the phone remote should come earlier. |
| Before C0.2 | Access to the church machine (or its specs, Windows build, and RAM) to run the spike. |
| G0 | Spike figures and impressions. |
| Before C2.3 | A few sample slides you like (screenshots from FreeShow are fine) to use as visual targets for Templates and text. |
| G1, G2 | Hands-on review at the projector. |
| ~~Before C6.3~~ | ~~CCLI's current manual-reporting spreadsheet (Q-005).~~ Resolved 2026-12-06: CCLI-020 columns kept. |
| Before C2.6 | Q-012 (what changing the canvas aspect ratio should do). |
| Before C8.1 | Q-011 (slide text on the phone remote). Resolved 2026-12-06. |
| ~~Anytime~~ | ~~Confirm or change the defaults of Q-001, Q-002 and Q-007.~~ All resolved (Q-001 and Q-007 on 2026-12-07). |

---

## 7. Proposed first moves

1. ~~C0.1, C1.1, C1.2, C1.3.~~ Done.
2. Build the combined spike program (**C0.2-C0.4**) next and hand it to you for **G0**. It's the critical path.
3. While G0 is being scheduled, run **C1.3c**, **C1.4** and **C1.5**, which are headless.
