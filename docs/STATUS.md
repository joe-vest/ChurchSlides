# Status

Product: ChurchSlides. Released: **1.3.0** (2026-12-30, on GitHub): every chunk to C11.5 is done, shipped as a per-user installer and a zip. Before it: 1.2.0 (2026-12-29, C11.1 to C11.4) and 1.1.0 (2026-12-10, C0.1 to C10.9). The history of the build is in `docs/archive/` (`STATUS-1.1.0.md` has the full chunk table, decisions log and follow-up history).

Last updated: 2026-12-30 (1.3.0 released; small fixes: the Home toolbar's buttons are slimmer, so none is cut off beside **Projectors** (PRJ-002), and a text editor just opened no longer reports a typing pause with nothing typed (SAFE-003); the guide tells what to do when a projector is blank or off; C11.5 done: the connection to the projectors and Settings ▸ Projectors, the Projectors button and panel on Home, and Black blanks the projectors too; not yet tried on a real port; C11.4 done: a program with the App password can read and move the slides and get their pictures, so Sermon Prompter can be started from `docs/APP-API.md`; F27 done: the Show Editor leak test allows four closed editors, held by a UI Automation client and not a leak; F26 done: the Audio tab's empty waveform area says "Audio file missing"; F25 done: the Audio tab picture retaken; W10 done by hand, waiting for the volunteer and find-it tests; F24, F23, F22 and F20 done; C11.3 done, F21 with it)

## In progress

New work is a chunk numbered from **C11.6**, or a small fix (DEVELOPMENT-PLAN section 3). Add a row here when one starts and remove it when it's committed.

| Work | Plan | Status |
|---|---|---|
| C11.6: a realistic sample Library | `docs/plans/C11.6.md` | C11.6a done 2026-12-30: **Create sample Library** writes `StarterLibrary` (15 public domain songs, a Sunday and a Christmas Service, six backgrounds); the old sample is test data in `tests/ChurchSlides.TestSample`. C11.6b done 2026-12-30: the lessons and every page follow it, and StarterLibraryTests walks through Lessons 1 and 2. Next: C11.6c (the guide's pictures, which still show the old sample) |
| User documentation (C11.1 Help button and docs build, then writing steps W1-W10) | `docs/USER-DOCS-PLAN.md`, `docs/archive/plans/C11.1.md` | C11.1 done 2026-12-10 (a: docs build, Help, F1, shipped in `help/`; b: search box, `docs/user-work/GUIDE-MAP.md` and `UI-LABELS.md`, writing checks, `--report`); W1 done 2026-12-10 (every topic as a skeleton with `covers`, Help home, glossary, `WRITING-GUIDE.md`, `PROGRESS.md`, `/docs-*` commands); W2 done 2026-12-11 (the five model topics, agreed by the owner; rules settled in `WRITING-GUIDE.md`); W3 to W8 written and reviewed 2026-12-11; W9b written and reviewed 2026-12-11; W9a written 2026-12-13 and owner-checked 2026-12-14; W10 done by hand 2026-12-14 (index, cross-references, phrasebook, Help home and glossary; a fix to the index's quoted entries); next: the owner's volunteer and find-it tests (USER-DOCS-PLAN 10) |

## Owner checks

- **1.2.0 and 1.3.0:** `docs/checklists/RELEASE.md` parts 1 and 2 were not done before either release (owner, 2026-12-29 and 2026-12-30). What they find becomes fixes.
- **Projectors (C11.5):** not yet tried on a real port or projector. The owner has no Bluetooth adapter at home, so it is first tried at church (2026-12-30): `RELEASE.md` part 2, Projectors, and part 3, on a day without a service.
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
- 2026-12-29: another program on the church network can move the slides and show them, with an App password that has no rules. REM-012 to REM-014 added, PLT-009 and LIB-008 reworded (FRD 0.10, C11.4).
- 2026-12-29: 1.2.0 is released on GitHub before the hand checks (`RELEASE.md` parts 1 and 2) and before the guide's volunteer and find-it tests (F18). This replaces the 1.1.1 planned on 2026-12-11; the number is a minor step because there are new features (DEVELOPMENT-PLAN section 4).
- 2026-12-29: projector controls are no longer deferred: power, state and blank for two InFocus projectors over serial ports. Black blanks the projectors as well as the Output. PRJ-001 to PRJ-005 come into the FRD (0.11) with C11.5a.

## Follow-ups

Found during earlier work, out of scope there, still open. Each says what would trigger doing it.

**To do** (owner, 2026-12-11: all of these). F1 to F17 (F8 was dropped) were done in C11.2 (`docs/archive/plans/C11.2.md`), F21 in C11.3 (`docs/archive/plans/C11.3.md`). Remove a line when it's done.

| # | What | Requirement | Part |
|---|---|---|---|
| F18 | Finish the user guide: the volunteer test and the find-it test (W10's writing is done) | HLP-001 | `docs/USER-DOCS-PLAN.md`, after C11.2 |
| F19 | The owner's checks: `RELEASE.md` part 3 at church, and "Steps to try in the app" in `docs/user-work/PROGRESS.md` | | by the owner |
| F24 | Line spacing other than 1.0 is measured from a box's first run, so in a Scripture Text Box (which starts with a small verse number) the lines run together. Measure it from the largest run, in `TextLayout` and `FlowConverter` alike (found in C11.6a) | SLD-023, SCR-010 | small fix |

**If the church check shows a problem**
- **Startup methods:** if the church PC's Startup line shows thousands of methods compiled, ReadyToRun for x86-64-v1 isn't being used on that CPU (`publish.ps1 -Check` imitates the old CPU only partly). Then compare a plain build (`docs/archive/plans/C9.3.md`).
- **First pass slow after a start:** image content hashes are kept per run only (about 10 ms per 5 MB JPEG). Persist them if the first slides or thumbnails are slow after a restart.
- **Copy editor typing lag:** each change in a Show Copy editor rebuilds that item's thumbnails in the Service Editor. Keep unchanged slides' thumbnails if it lags on the church PC.
- **Memory growing while editing:** WPF's binding engine keeps the collection views of a closed window's lists until a cleanup that may not come, so a list whose rows call back into the view-model kept every closed editor. Fixed for the Show Editor's Cue rows (F23) and the Service Editor's Variable rows (2026-12-14): each is one `ObservableCollection`, emptied when the editor closes. If memory still climbs at church, look for other lists of rows with callbacks. A UI Automation client in another process (a screen reader, for example) can also hold one closed window through a tab's automation peer until it lets go (F24, 2026-12-14); that is one window, not a climb. Since C11.3a the same path holds the last four closed Show Editors on the development PC (F27, 2026-12-29): four after 5, 10, 20 and 30 editors, about 6 MB of .NET memory in all, let go once a Catalog window had opened and closed. The leak test allows four there; if it fails with more, check whether the number grows with the editors opened before calling it a leak.
- **Search at startup:** the search index is filled on the UI thread during startup. Move it to a background task only if the Startup line shows the Library phase is slow.
- **Audio device change:** whether sound follows a new default device mid-song is unchecked on hardware (RELEASE part 3).

**If it happens**
- The Home toolbar fits at 1,536 px (a 1920 px screen at 125 % scaling) with the **Projectors** and **📱 Remote** buttons, and at 1,920 px with a song playing too. In a narrower window, or at 1,536 px while a song with a long title plays or an Action waits, the last buttons on the left (**Help**, **Remote**, **Settings**) are cut off until it ends. The toolbar must not wrap: the slides would move under the mouse. Do more if the church's operator screen is narrower: move the lesser buttons into a menu.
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
