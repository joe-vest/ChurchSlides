# Status

Product: ChurchSlides. Released: **1.1.0** (2026-12-10): every chunk from C0.1 to C10.9 is done, shipped as a per-user installer and a zip. The history of the build is in `docs/archive/` (`STATUS-1.1.0.md` has the full chunk table, decisions log and follow-up history).

Last updated: 2026-12-11 (C11.2a done: drafts and Home)

## In progress

New work is a chunk numbered from **C11.1**, or a small fix (DEVELOPMENT-PLAN section 3). Add a row here when one starts and remove it when it's committed.

| Work | Plan | Status |
|---|---|---|
| User documentation (C11.1 Help button and docs build, then writing steps W1-W10) | `docs/USER-DOCS-PLAN.md`, `docs/plans/C11.1.md` | C11.1 done 2026-12-10 (a: docs build, Help, F1, shipped in `help/`; b: search box, `docs/user-work/GUIDE-MAP.md` and `UI-LABELS.md`, writing checks, `--report`); W1 done 2026-12-10 (every topic as a skeleton with `covers`, Help home, glossary, `WRITING-GUIDE.md`, `PROGRESS.md`, `/docs-*` commands); W2 done 2026-12-11 (the five model topics, agreed by the owner; rules settled in `WRITING-GUIDE.md`); W3 to W8 written and reviewed 2026-12-11; next: W9a and W9b after C11.2, then the volunteer test and W10 |
| C11.2 Fixes and cleanup after 1.1.0 (parts a to e) | `docs/plans/C11.2.md` | agreed 2026-12-11; C11.2a done 2026-12-11 (Esc keeps the draft, **Skip** gray on a Scripture reading, the folder notice goes by itself, **Revert**'s reason); next: C11.2b |

## Owner checks

- **First use at church:** `docs/checklists/RELEASE.md` part 3, on the church PC with the projector. It replaces the open church checklists (C9.2, G9) and the projector lines of the chunk checklists. The owner chose to release first and treat what it finds as fixes (2026-12-10).
- The per-chunk owner checklists that were still open at release (C4.2 to C10.9) are folded into `RELEASE.md` part 2; the detailed originals are in `docs/archive/checklists/`.

## Decisions since 1.1.0

Owner decisions that change the FRD or ARCHITECTURE, newest last, with the date. (Earlier decisions: `docs/archive/STATUS-1.1.0.md`, "Decisions log", and FRD section 2.)

- 2026-12-10: documentation simplified. Live docs are FRD, ARCHITECTURE, DEVELOPMENT-PLAN (the routine), STATUS, TRACEABILITY and `checklists/RELEASE.md`; the rest is in `docs/archive/`.
- 2026-12-10: HLP-001..003 added in FRD 15.7 (FRD 0.6): the user guide is built from `docs/user` by `tools/ChurchSlides.HelpBuild` into `help/` beside the exe, opened by **Help** and F1 (C11.1a).
- 2026-12-10: skeleton topics (body only "This page is being written.") skip the writing checks' required headings and warnings until written (C11.1b, USER-DOCS-PLAN 9.6).
- 2026-12-10: user documentation planned (`docs/USER-DOCS-PLAN.md`): Markdown in `docs/user/`, built to HTML and shipped with the app, opened by **Help** and F1 (C11.1), offline search box, US Letter, US spelling. DEVELOPMENT-PLAN steps now include updating the user guide.
- 2026-12-11: a file from a newer version stays as the app does it now: it can be presented, and opening it in an editor shows a message. LIB-004 is reworded in C11.2d.
- 2026-12-11: projector controls are deferred; everything else waiting is to be done (Follow-ups, To do).
- 2026-12-11: nobody uses the app yet; the work is toward its first real release. 1.1.1 is released after C11.2 and the finished user guide (F18).
- 2026-12-11: Ctrl+↑ and Ctrl+↓ in the Show Editor's slide list stay as they are (confirms 2026-12-01): one click on a slide puts the cursor in its words.

## Follow-ups

Found during earlier work, out of scope there, still open. Each says what would trigger doing it.

**To do** (owner, 2026-12-11: all of these). F1 to F17 (F8 was dropped) are planned in `docs/plans/C11.2.md`, which has the cause and the fix of each. Remove a line when it's done.

| # | What | Requirement | Part |
|---|---|---|---|
| F3 | **Check** misses a Scripture reference it can't read; the old slides stay | CHK-001 | C11.2b |
| F4 | **Check** keeps warning after a Template is deleted, and the lists hide the old choice | TPL-014 | C11.2b |
| F5 | Selecting **Copyright box** for a box in use moves the slides' words without asking | CCLI-004 | C11.2b |
| F6 | "Audio file missing" stays after the file arrives, until the Show Editor is opened again | SAFE-006 | C11.2c |
| F10 | **Timers** tab: "Nothing else starts a Timer yet…" is wrong, and "-:05" should be "-0:05" | TMR-005, TMR-012 | C11.2c |
| F11 | **Add picture…** opens a window titled "Choose the background image" | SLD-031 | C11.2c |
| F12 | Files from a newer version: the requirement and the texts follow the app (a message, not read only) | LIB-004 | C11.2d |
| F13 | US spelling in the app ("license", "Select all", "Select none") | | C11.2d |
| F14 | Em dash check in the guide build | HLP-001 | C11.2d |
| F15 | Remove the unused `LocalDataPaths.SearchIndexFile` | | C11.2d |
| F16 | Remove the unused `LibrarySettings.CcliReportingPeriodStart` / `End` | CCLI-022 | C11.2d |
| F17 | The four flaky tests under Known issues | | C11.2e |
| F18 | Finish the user guide: W9a (10 screen pages, with the owner), W9b (8 reference pages), the volunteer test, W10 | HLP-001 | `docs/USER-DOCS-PLAN.md`, after C11.2 |
| F19 | The owner's checks: `RELEASE.md` part 3 at church, and "Steps to try in the app" in `docs/user-work/PROGRESS.md` | | by the owner |

**Deferred**
- **Projector controls** (owner, 2026-12-10; deferred 2026-12-11): control the projector itself from the app. What it covers (power on and off, input, picture mute) and how (for example PJLink over the network) is to be decided with the owner; it needs new FRD requirements, so it's a chunk. Not in FRD section 22.

**If the church check shows a problem**
- **Startup methods:** if the church PC's Startup line shows thousands of methods compiled, ReadyToRun for x86-64-v1 isn't being used on that CPU (`publish.ps1 -Check` imitates the old CPU only partly). Then compare a plain build (`docs/archive/plans/C9.3.md`).
- **First pass slow after a start:** image content hashes are kept per run only (about 10 ms per 5 MB JPEG). Persist them if the first slides or thumbnails are slow after a restart.
- **Copy editor typing lag:** each change in a Show Copy editor rebuilds that item's thumbnails in the Service Editor. Keep unchanged slides' thumbnails if it lags on the church PC.
- **Memory growing while editing:** WPF's binding engine holds a recently closed editor through plain lists bound in it (the Show Editor's Cue rows, the Service Editor's Variable rows), bounded at about the last three windows. If memory climbs at church, expose those rows as one long-lived `ObservableCollection`.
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

- `SlideTextEditorTests.SLD_027_copy_a_chip_and_paste_it_at_the_end` uses the Windows clipboard ("Strings differ" when another program holds it): give the clipboard tests a retry or a private clipboard.
- `ListEditorTests.SLD_024_a_tab_key_press_reaches_the_editor_and_inserts_nothing` (keyboard focus taken by parallel test windows): change it as the other list key tests were changed, inserting through the caret position.
- `CompositionTests.LIVE_002_a_second_display_appearing_moves_the_output_full_screen_at_its_size` (timing under load): wait on the event instead of a fixed time.
- `CueTimelineTests.AUD_009_a_marker_dragged_with_the_mouse_captured_keeps_its_new_place` failed on every run on 2026-12-10 during C11.1b, also on the commit before it (`IsMouseCaptured` false after `ButtonDown`: mouse capture depends on the desktop's state). Rerun after a restart; if it still fails, have the test skip the capture assertion when the window can't take capture.
- `LeakTests.PLT_005_each_window_is_released_after_closing_Show_Editor` fails now and then in a full App.Tests run (found 2026-12-11 in C11.2a; 2 of 6 runs on the commit before it, so it's older): "4 of 14" and "12 of 14 Show Editors still reachable". 12 is more than the three windows or so that WPF is known to hold (Follow-ups, "Memory growing while editing"), so find out what holds them before loosening the test. Not one of the four tests of C11.2e.
- A full `dotnet test` once stopped App.Tests early with exit code 1 and no failure named (twice in the build). Run with `--blame` to see which test was running.
