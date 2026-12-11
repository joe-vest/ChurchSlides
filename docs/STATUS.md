# Status

Product: ChurchSlides. Released: **1.1.0** (2026-12-10): every chunk from C0.1 to C10.9 is done, shipped as a per-user installer and a zip. The history of the build is in `docs/archive/` (`STATUS-1.1.0.md` has the full chunk table, decisions log and follow-up history).

Last updated: 2026-12-11 (W2: the five model topics)

## In progress

None. New work is a chunk numbered from **C11.1**, or a small fix (DEVELOPMENT-PLAN section 3). Add a row here when one starts and remove it when it's committed.

| Work | Plan | Status |
|---|---|---|
| User documentation (C11.1 Help button and docs build, then writing steps W1-W10) | `docs/USER-DOCS-PLAN.md`, `docs/plans/C11.1.md` | C11.1 done 2026-12-10 (a: docs build, Help, F1, shipped in `help/`; b: search box, `docs/user-work/GUIDE-MAP.md` and `UI-LABELS.md`, writing checks, `--report`); W1 done 2026-12-10 (every topic as a skeleton with `covers`, Help home, glossary, `WRITING-GUIDE.md`, `PROGRESS.md`, `/docs-*` commands); W2 done 2026-12-11 (the five model topics, agreed by the owner; rules settled in `WRITING-GUIDE.md`); next: W3 (Quick start, three lessons, Sunday card), then the first-time volunteer test |

## Owner checks

- **First use at church:** `docs/checklists/RELEASE.md` part 3, on the church PC with the projector. It replaces the open church checklists (C9.2, G9) and the projector lines of the chunk checklists. The owner chose to release first and treat what it finds as fixes (2026-12-10).
- The per-chunk owner checklists that were still open at release (C4.2 to C10.9) are folded into `RELEASE.md` part 2; the detailed originals are in `docs/archive/checklists/`.

## Decisions since 1.1.0

Owner decisions that change the FRD or ARCHITECTURE, newest last, with the date. (Earlier decisions: `docs/archive/STATUS-1.1.0.md`, "Decisions log", and FRD section 2.)

- 2026-12-10: documentation simplified. Live docs are FRD, ARCHITECTURE, DEVELOPMENT-PLAN (the routine), STATUS, TRACEABILITY and `checklists/RELEASE.md`; the rest is in `docs/archive/`.
- 2026-12-10: HLP-001..003 added in FRD 15.7 (FRD 0.6): the user guide is built from `docs/user` by `tools/ChurchSlides.HelpBuild` into `help/` beside the exe, opened by **Help** and F1 (C11.1a).
- 2026-12-10: skeleton topics (body only "This page is being written.") skip the writing checks' required headings and warnings until written (C11.1b, USER-DOCS-PLAN 9.6).
- 2026-12-10: user documentation planned (`docs/USER-DOCS-PLAN.md`): Markdown in `docs/user/`, built to HTML and shipped with the app, opened by **Help** and F1 (C11.1), offline search box, US Letter, US spelling. DEVELOPMENT-PLAN steps now include updating the user guide.

## Follow-ups

Found during earlier work, out of scope there, still open. Each says what would trigger doing it.

**To do when convenient**
- **US spelling in the app** (owner, 2026-12-10): standardize the app's own text on US spelling and wording (for example "Church CCLI licence" and "CCLI licence" become "license"; "Tick all" / "Tick none" in Unused media become "Select all" / "Select none"). Do it as a small fix with a sweep of every XAML label and message; the user guide's bold labels follow automatically through `UI-LABELS.md` (USER-DOCS-PLAN 9.6).
- **Projector controls** (owner, 2026-12-10): control the projector itself from the app. What it covers (power on and off, input, picture mute) and how (for example PJLink over the network) is to be decided with the owner; it needs new FRD requirements, so it's a chunk. Not in FRD section 22.
- **User guide** (owner, 2026-12-04; now planned in `docs/USER-DOCS-PLAN.md`, see In progress): an operator and editor guide, now that coding is complete. Use the screen names exactly as the window titles and buttons show them (FRD section 3) and the UI wording rule (the UI says Show or Placeholder, never "item"). Say that Google Drive keeps each Library file's version history (right-click a file ▸ Manage versions; deleted files stay in Drive's trash for 30 days), since the app keeps none (SAFE-007). `RELEASE.md` and the archived checklists are its sources.
- `LocalDataPaths.SearchIndexFile` (`cache\search.idx`) is defined but never used (there is no search snapshot). Remove it in the next code change that touches Storage.
- `LibrarySettings.CcliReportingPeriodStart` / `End` are still in the `library.json` shape though CCLI-022 was withdrawn, and nothing reads them. Dropping them is a schema step: bundle it with the next `library.json` change.
- **Em dash check in the guide build** (owner, 2026-12-11: no em dashes anywhere): `WRITING-GUIDE.md` rule 13 has it as a checklist search only. Add it to `WritingChecks` in the next code change that touches `tools/ChurchSlides.HelpBuild`.
- **Skip on Scripture slides** (SVC-021, LIVE-043; owner, 2026-12-11): on Home, right-click ▸ **Skip** on a Scripture reading's slides does nothing and shows no message, because `ServiceSkipping.SetSkipped` and `ServiceEditorViewModel.SkipAndSave` accept only a `ShowItem`. Make it gray there with a reason. Found by reading the code, so confirm it in the app first. Then update the user guide topic `present/fix-slide-during-service`.

**App faults found while writing the user guide** (W4c to W8, 2026-12-11). Found by reading the code, so confirm each in the app first. The guide describes the app as it is now: when one is fixed, update the topic named (`docs/user/`; its Open points in `docs/user-work/PROGRESS.md` say what to change).
- **Esc discards a draft (can lose work, so first):** pressing Esc on the "Restore draft" / "Discard draft" question counts as "Discard draft", because `PromptDialog` makes the last button the cancel button. `AskRestoreDraft` means closing to keep the draft. Topic `troubleshooting/drafts-notice`.
- **Newer file doesn't open read only** (LIB-004): the editor only shows a message and doesn't open the file, though the Show still presents. LIB-004 and `docs/install/Read me first.txt` say it opens read only. Owner to decide: change the app, or the requirement and the text. Topics `troubleshooting/opens-read-only`, `start/install`.
- **Check misses an unreadable Scripture reference:** the old slides stay, and `ScriptureRule` looks only for a reading with no slides. Topic `prepare/add-scripture-reading`.
- **Check keeps warning after a Template is deleted:** the list shows the default, but the Show's or slide's old choice stays in the file. Topic `templates/manage-templates`.
- **Copyright box doesn't ask first:** selecting it for a box that slides use moves their words to the first box without a question, unlike **Rename…** and **Remove**. Topic `templates/copyright-box`.
- **"Audio file missing" stays** after the file arrives, until the Show Editor is opened again: the **Audio** tab looks only on opening or when a file with another name is chosen. Topic `audio/add-audio`.
- **"The Library folder can't be reached…" stays on Home** after the folder is back, until something in the Library changes: `FolderWatcher.Updated` isn't raised for an empty update. Topic `library/change-library-folder`.
- **Ctrl+↑ and Ctrl+↓ in the Show Editor's slide list need a second click:** the first click moves the keyboard to the words. Topics `shows/arrange-slides`, `reference/keyboard`.
- **Wrong texts:** the gray **Revert to catalog version** says "The catalog Show was deleted" for a Show made for one Service only (`RevertToolTip`; topic `prepare/edit-show-in-service`). On the **Timers** tab, "Nothing else starts a Timer yet, so this one won't run." is wrong since Actions have "Start Timer", and **Count on below zero (-:05)** shows as -0:05 on the slide (topic `automation/timers`). **Add picture…** opens a window titled "Choose the background image" (`WindowPrompts.ChooseImage`; topic `shows/slide-pictures`).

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
- A full `dotnet test` once stopped App.Tests early with exit code 1 and no failure named (twice in the build). Run with `--blame` to see which test was running.
