# Status

Product: ChurchSlides. Released: **1.1.0** (2026-12-10): every chunk from C0.1 to C10.9 is done, shipped as a per-user installer and a zip. The history of the build is in `docs/archive/` (`STATUS-1.1.0.md` has the full chunk table, decisions log and follow-up history).

Last updated: 2026-12-15 (W10 done by hand, waiting for the volunteer and find-it tests; F24, F23, F22 and F20 done; F21's list agreed, C11.3a to C11.3c done)

## In progress

New work is a chunk numbered from **C11.1**, or a small fix (DEVELOPMENT-PLAN section 3). Add a row here when one starts and remove it when it's committed.

| Work | Plan | Status |
|---|---|---|
| User documentation (C11.1 Help button and docs build, then writing steps W1-W10) | `docs/USER-DOCS-PLAN.md`, `docs/plans/C11.1.md` | C11.1 done 2026-12-10 (a: docs build, Help, F1, shipped in `help/`; b: search box, `docs/user-work/GUIDE-MAP.md` and `UI-LABELS.md`, writing checks, `--report`); W1 done 2026-12-10 (every topic as a skeleton with `covers`, Help home, glossary, `WRITING-GUIDE.md`, `PROGRESS.md`, `/docs-*` commands); W2 done 2026-12-11 (the five model topics, agreed by the owner; rules settled in `WRITING-GUIDE.md`); W3 to W8 written and reviewed 2026-12-11; W9b written and reviewed 2026-12-11; W9a written 2026-12-13 and owner-checked 2026-12-14; W10 done by hand 2026-12-14 (index, cross-references, phrasebook, Help home and glossary; a fix to the index's quoted entries); next: the owner's volunteer and find-it tests (USER-DOCS-PLAN 10) |
| C11.3 Editor controls (F21), parts a to d | `docs/plans/C11.3.md` | agreed 2026-12-14; C11.3a done 2026-12-14 (slide list buttons, Insert ▾ greyed, header rows and notices); C11.3b done 2026-12-14 (symbol buttons and drop-downs, the Slide pane); C11.3c done 2026-12-15 (box commands as symbols and right-click menus, Delete, move and resize by frame and eight handles, the Detach question); next: C11.3d (the guide pages and screenshots) |

## Owner checks

- **First use at church:** `docs/checklists/RELEASE.md` part 3, on the church PC with the projector. It replaces the open church checklists (C9.2, G9) and the projector lines of the chunk checklists. The owner chose to release first and treat what it finds as fixes (2026-12-10).
- The per-chunk owner checklists that were still open at release (C4.2 to C10.9) are folded into `RELEASE.md` part 2; the detailed originals are in `docs/archive/checklists/`.

## Decisions since 1.1.0

Owner decisions that change the FRD or ARCHITECTURE, newest last, with the date. (Earlier decisions: `docs/archive/STATUS-1.1.0.md`, "Decisions log", and FRD section 2.)

- 2026-12-10: documentation simplified. Live docs are FRD, ARCHITECTURE, DEVELOPMENT-PLAN (the routine), STATUS, TRACEABILITY and `checklists/RELEASE.md`; the rest is in `docs/archive/`.
- 2026-12-10: HLP-001..003 added in FRD 15.7 (FRD 0.6): the user guide is built from `docs/user` by `tools/ChurchSlides.HelpBuild` into `help/` beside the exe, opened by **Help** and F1 (C11.1a).
- 2026-12-10: skeleton topics (body only "This page is being written.") skip the writing checks' required headings and warnings until written (C11.1b, USER-DOCS-PLAN 9.6).
- 2026-12-10: user documentation planned (`docs/USER-DOCS-PLAN.md`): Markdown in `docs/user/`, built to HTML and shipped with the app, opened by **Help** and F1 (C11.1), offline search box, US Letter, US spelling. DEVELOPMENT-PLAN steps now include updating the user guide.
- 2026-12-11: a file from a newer version stays as the app does it now: it can be presented, and opening it in an editor shows a message. LIB-004 reworded in C11.2d (FRD 0.7).
- 2026-12-11: projector controls are deferred; everything else waiting is to be done (Follow-ups, To do).
- 2026-12-11: nobody uses the app yet; the work is toward its first real release. 1.1.1 is released after C11.2 and the finished user guide (F18).
- 2026-12-11: Ctrl+↑ and Ctrl+↓ in the Show Editor's slide list stay as they are (confirms 2026-12-01): one click on a slide puts the cursor in its words.
- 2026-12-14: the Output opens only while presenting (Rehearse or Live), not from startup; the projector shows the desktop otherwise. The no-second-display notice shows on Home from startup. LIVE-001, LIVE-002 and LIVE-018 reworded (FRD 0.8, F20).
- 2026-12-14: a box that follows the Template can be moved or resized; on drop it asks "Detach this box from the Template?" (Detach or Cancel). TPL-023 reworded (FRD 0.9, C11.3 decision 16).

## Follow-ups

Found during earlier work, out of scope there, still open. Each says what would trigger doing it.

**To do** (owner, 2026-12-11: all of these). F1 to F17 (F8 was dropped) were done in C11.2 (`docs/plans/C11.2.md`). Remove a line when it's done.

| # | What | Requirement | Part |
|---|---|---|---|
| F18 | Finish the user guide: the volunteer test and the find-it test (W10's writing is done) | HLP-001 | `docs/USER-DOCS-PLAN.md`, after C11.2 |
| F19 | The owner's checks: `RELEASE.md` part 3 at church, and "Steps to try in the app" in `docs/user-work/PROGRESS.md` | | by the owner |
| F21 | Changes to the controls in the Show Editor, Template Editor and Service Editor (owner, 2026-12-14). Agreed list below; then update `screens/show-editor`, `screens/template-editor`, `screens/service-editor` and the pages that name the controls | SHOW-001 | chunk C11.3, `docs/plans/C11.3.md` |

**F21 agreed list** (owner, 2026-12-14). Each change applies to the editors named.

1. **Slide list buttons** (Show Editor): two even rows, + ⧉ 📖 🗑 on top and ▲ ▼ below, in place of one row with ▼ wrapping alone. Then narrow the list so the gap left of the thumbnail matches the gap to its right.
2. **Symbol buttons as in Microsoft Word** for Bullets, Numbering, Clear formatting, Align, Vertical and Spacing (Show Editor toolbar), and for Align, Vertical and Line spacing (Template Editor, the selected box's panel). Align, Vertical and Spacing become narrow buttons that drop down. Each keeps its "Template" choice; the button shows the value in effect, the Template's own value when it is on Template, and the dropdown names it, such as "Template (Center)". Each has a tooltip with its name.
3. **Slide pane** (Show Editor): Slide title, Template and Background move to a pane docked on the right, opened and closed by a **Slide** button. It pushes the slide narrower rather than covering it, and remembers whether it was open.
4. **Insert ▾** (Show Editor) stays clickable; with no cursor in a Text Box every entry in its list is greyed out. No tooltip.
5. **Box commands:** Add Text Box and Add picture… become symbol buttons on the toolbar (Show Editor); Add box and Add picture… become symbol buttons (Template Editor). Delete box and whichever of Detach or Reattach applies move to the box's right-click menu (Show Editor); Rename…, Remove and Copyright box move to the box's right-click menu only, out of the panel (Template Editor). <kbd>Delete</kbd> deletes a selected box.
6. **Standard move and resize** (Show Editor and Template Editor, the shared `BoxHandles`): drag the frame to move a box, the inside stays for typing; eight handles resize it; the box follows the mouse live; <kbd>Shift</kbd> keeps a picture's shape while resizing. In the Show Editor an attached box can be dragged or resized too: on drop a dialog asks "Detach this box from the Template?" with **Detach** (move and detach, one undo step) or **Cancel** (put it back). No "Don't ask again".
7. **Header row:** Show Editor: Undo, Redo and Save move to the tab row, right-aligned, and the header row goes; the notice line (draft brought back, changed elsewhere) shows under the tabs only when needed. Service Editor: Undo, Redo and Save move to the tab row; Name, Date and Save as Service Template… keep their row; there is no title text to remove (owner, 2026-12-14). Template Editor (no tabs): the row stays for Background, Fit, Undo, Redo and Save; the duplicate title text goes.

**Deferred**
- **Projector controls** (owner, 2026-12-10; deferred 2026-12-11): control the projector itself from the app. What it covers (power on and off, input, picture mute) and how (for example PJLink over the network) is to be decided with the owner; it needs new FRD requirements, so it's a chunk. Not in FRD section 22.

**If the church check shows a problem**
- **Startup methods:** if the church PC's Startup line shows thousands of methods compiled, ReadyToRun for x86-64-v1 isn't being used on that CPU (`publish.ps1 -Check` imitates the old CPU only partly). Then compare a plain build (`docs/archive/plans/C9.3.md`).
- **First pass slow after a start:** image content hashes are kept per run only (about 10 ms per 5 MB JPEG). Persist them if the first slides or thumbnails are slow after a restart.
- **Copy editor typing lag:** each change in a Show Copy editor rebuilds that item's thumbnails in the Service Editor. Keep unchanged slides' thumbnails if it lags on the church PC.
- **Memory growing while editing:** WPF's binding engine keeps the collection views of a closed window's lists until a cleanup that may not come, so a list whose rows call back into the view-model kept every closed editor. Fixed for the Show Editor's Cue rows (F23) and the Service Editor's Variable rows (2026-12-14): each is one `ObservableCollection`, emptied when the editor closes. If memory still climbs at church, look for other lists of rows with callbacks. A UI Automation client in another process (a screen reader, for example) can also hold one closed window through a tab's automation peer until it lets go (F24, 2026-12-14); that is one window, not a climb.
- **Search at startup:** the search index is filled on the UI thread during startup. Move it to a background task only if the Startup line shows the Library phase is slow.
- **Audio device change:** whether sound follows a new default device mid-song is unchecked on hardware (RELEASE part 3).

**If it happens**
- A draft saved by an older schema version can't be read without migrating, so it counts as unreadable: it stops the unused-media list and is left out of the drafts notice until its editor restores or discards it. If this shows up after an update, run drafts through the migrations as Library files are.
- A file held open exclusively by a sync tool reads as Unreadable (listed as a Library problem until its next change event). Add read retries if it happens in real use.
- A draft restored after a crash loses a background image chosen but not yet saved in the Template Editor (the preview shows the missing-image grey until it's chosen again).
- In the editor, after Enter in a list paragraph with text, a later list at the same level split off by deeper items keeps its old start number until the next reload. The Output and thumbnails are right.
- Skip on the operator list with no editor open, while a crash draft of that Service exists: the skip saves the file and the draft then reads as changed elsewhere when offered.
- Crossgen2 crashed once with an access violation during an r2r publish (NETSDK1096), and `dotnet format` (the analyzers pass) crashes inside Roslyn on the development PC; `dotnet format whitespace` and `style` run clean. Rerun the publish; retry `dotnet format` after an SDK update; if crashes keep happening, run Windows Memory Diagnostic.
- `Id<T>` uses `Activator`/`MakeGenericType` in its converter factory: revisit only if trimming or AOT is ever wanted.

## Known issues

Tests that failed once or twice and passed on rerun. Each looked like a race with other test windows or programs, not a code fault. If one fails again, apply the fix named.

- `CompositionTests.LIVE_002_a_second_display_appearing_moves_the_output_full_screen_at_its_size` (timing under load, once). Its code has no wait and runs synchronously, and it passed 50 runs of `CompositionTests` with every core kept busy (C11.2e), so the cause is unknown. If it fails again, keep the message and the stack.
- `CompositionTests.PLT_006_stopping_writes_the_presenting_summary_with_its_figures` timed out once at its 5 s wait for the first slide, in 50 runs with every core kept busy on purpose (C11.2e); never in a normal run. If it fails without such load, give the wait more time.
- A full `dotnet test` once stopped App.Tests early with exit code 1 and no failure named (twice in the build). Run with `--blame` to see which test was running.
