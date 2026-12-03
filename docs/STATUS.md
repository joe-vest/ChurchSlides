# Status

Product: ChurchSlides. Current milestone: **M2 Author** done, **M3 Reuse** next.
Last updated: 2026-12-03 (C5.2b done)

## Chunks

| Chunk | Title | Status |
|---|---|---|
| C0.1 | Repository and documentation setup | done |
| C0.2 | Spike A: output and crossfade (one combined spike program) | done: C0.2a shell (System S8, Output S1, Startup S7), C0.2b slides (Slides S2, Memory S6). Ready for G0 once C0.4 has added its tabs |
| C0.3 | Spike B: rich text | done: C0.3a converter, renderer and automatic run, C0.3b chips, paste and undo (Rich text S3 tab). Development-PC figures and quirks below |
| C0.4 | Spike C: audio and timer | done: C0.4a audio measurements (Audio S4 tab, `--auto-s4`), C0.4b Cues, Sync and Tap ear checks, Timer S5 tab (`--auto-s5`). Development-PC figures below |
| G0 | Owner runs the spike program on the church machine | done 2026-11-29: go. Results in docs/SPIKE-RESULTS.md, ARCH v0.3 |
| C1.1 | Domain model and serialization | done (64 tests; see deviations in docs/plans/C1.1.md) |
| C1.2 | Resolution logic (review gate), split C1.2a slide resolution / C1.2b copy rules | done: C1.2a slide resolution, C1.2b copy and skip rules (263 domain tests, see docs/plans/C1.2.md) |
| C1.3 | Storage foundation | done: C1.3a Library files, C1.3b local data and drafts (61 storage tests, see docs/plans/C1.3.md) |
| C1.3c | Model and storage changes from the document review | done: C1.3c-1 domain, C1.3c-2 storage (313 domain, 86 storage tests, see docs/plans/C1.3c.md) |
| C1.4 | Library watching and search | done: C1.4a watching, C1.4b search (131 storage tests, see docs/plans/C1.4.md) |
| C1.5 | Navigation engine (review gate) | done: C1.5a sequence (324 domain tests), C1.5b session (35 engine tests, see docs/plans/C1.5.md) |
| C2.1 | Slide renderer and image pipeline | done: C2.1a renderer and PNG harness (10 golden PNGs; text layer 3.6 ms avg at 1440×900 on the development PC), C2.1b image cache, render thread, pre-render window, thumbnails, logo (66 rendering tests; see deviations in docs/plans/C2.1.md) |
| C2.2 | Output window and operator shell (G1) | done: C2.2a headless wiring and sample Library (67 engine, 137 storage tests), C2.2b Output window, C2.2c operator window (83 rendering, 64 app tests). Development PC, Output 3840×2160: about 200 MB working set before Go Live, about 430 MB after presenting the sample Service, CPU 0% idle, 0 of 17 frames dropped per fade. See docs/plans/C2.2.md |
| G1 | Owner runs C2.2 on the church projector with docs/checklists/C2.2.md | split (decision 2026-11-30): G1a layout review on the development PC, before C2.3: done 2026-11-30, layout approved with one change: Go Live and Rehearse moved to the right edge, the pressed button lights up as the Mode indicator in place of the badge, and pressing it again stops (no Stop button). G1b projector checks at the church on the next visit (fades and `--no-resident-next`, memory figures, Fit/Fill/Stretch, clicker, thumbnail size); its findings feed C9.2 or a later fix-up |
| C2.3 | Rich-text slide editor | done (docs/plans/C2.3.md): C2.3a text model and converters, C2.3b editor control (the line-width allowance is 0 px once the control's side padding is removed), C2.3c Show editor window, drafts and Save (366 domain, 82 engine, 140 app tests). Owner runs docs/checklists/C2.3.md, typing feel on the church PC at the next visit (S3-4) |
| C2.4 | Shows, Catalog, categories, search UI | done (docs/plans/C2.4.md): C2.4a catalog operations (397 domain, 98 engine tests), C2.4b Catalog window, C2.4c Show editor shell (196 app tests). Owner runs docs/checklists/C2.4.md (search speed on the church PC at the next visit) |
| C2.5 | Service editor | done (docs/plans/C2.5.md): C2.5a operations and edit session (418 domain, 111 engine tests), C2.5b Services window and Service editor, C2.5c editing slides from a Service (238 app tests). Owner runs docs/checklists/C2.5.md |
| C2.6 | Settings screens (G2 follows) | done (docs/plans/C2.6.md): C2.6a settings operations (147 storage, 117 engine tests), C2.6b Settings window (266 app tests). Owner ran docs/checklists/C2.6.md 2026-12-01: all good. G2 next |
| G2 | Owner builds and presents a real Service (M2) | done 2026-12-01: looks good, no new fixes reported |
| C2.7 | Fix-ups from G2 | done (docs/plans/C2.7.md): no Skip in a copy editor, copy editor Save asks over its own window, FRD v0.4 "Slide title", `spike/` deleted (270 app tests). docs/checklists/C2.7.md set aside by the owner (2026-12-01); run it with a later checklist |
| C3.1 | Template editor and Library defaults | done (docs/plans/C3.1.md): C3.1a Template operations (first acceptance test AS-05), C3.1b Templates window and Template editor, C3.1c Category default Template, slide background override and shadow (449 domain, 155 storage, 135 engine, 86 rendering, 320 app tests). Owner checklist on this PC looks good so far (2026-12-01); the shadow look and pre-render time on the church projector are deferred (owner, 2026-12-01) |
| C3.1L | Lists and underline | done (docs/plans/C3.1L.md): C3.1La model, resolver and renderer (every existing golden image and the editor agreement check unchanged; new goldens outline.png, underline.png; sample Show "Sermon outline"), C3.1Lb editor: lists, indent and underline in the converter, toolbar, keys and paste (481 domain, 156 storage, 98 rendering, 343 app tests). Owner checklist docs/checklists/C3.1L.md passed (2026-12-01) |
| C3.1M | Picture Boxes | done (docs/plans/C3.1M.md): C3.1Ma model, resolver and renderer done (every existing golden unchanged; new golden picture.png; sample logo on the "Sermon outline" title slide; 505 domain, 164 storage, 112 rendering, 343 app tests). C3.1Mb editors done (Show editor: Add picture…, select, move, resize, Fit, Delete box; Template editor: picture rows, Position, Fit, Remove; 359 app tests). Owner checklist docs/checklists/C3.1M.md passed (2026-12-01) |
| C3.2 | Variables UI | done, owner checklist docs/checklists/C3.2.md passed 2026-12-01 (docs/plans/C3.2.md, agreed 2026-12-01): C3.2a done: Library Variable list in library.json (VariableDefinition, VariableListEditing, save checks), ServiceVariables (form rows, set, remove, Insert names), line breaks as newlines in text runs and values, new golden linebreak.png, sample Show "Catechism" with the Library list and values (532 domain, 170 storage, 116 rendering, 359 app tests). C3.2b done: Settings ▸ Variables tab (Add, Remove, Kind, Choices), the Service editor's Variables tab (one row per Variable used, drop-downs, tall Long text boxes, Tab between values, not-filled count in the tab header, "too long for its box" mark, Long text thumbnail, Remove on unused rows, each value one undo step), Insert ▸ Variable submenu, Shift+Enter line breaks in the slide editor (379 app tests) |
| C3.3 | Service Templates and Placeholders | done, owner checklist passed 2026-12-02 (fix-ups in d199c93): plan agreed 2026-12-01 (docs/plans/C3.3.md). C3.3a done: ServiceCopying.ToTemplate, ShowItems.ClearToPlaceholder, ServiceItems.NewPlaceholder/EditPlaceholder, LoadedLibrary Service Templates, ServiceTemplateOperations, ServiceOperations.CreateFromTemplate, sample "Sunday Morning" + Communion liturgy, acceptance AS-01 (547 domain, 171 storage, 145 engine, 379 app tests). C3.3b done: Services window New with Start from and a Service Templates tab (Rename, Delete), Service editor Add and Edit Placeholder, fill mode on the search (per-filter locks, restored on leaving), Clear to Placeholder, "for ..." note, Save as Service Template (547 domain, 171 storage, 145 engine, 400 app tests). Owner runs docs/checklists/C3.3.md. No Service Template editor (Save as Service Template replaces by name); Variable values cleared on Save as |
| C3.4 | Operator right-click and font size steps | done, owner checklist docs/checklists/C3.4.md passed 2026-12-02. Plan agreed 2026-12-02 (docs/plans/C3.4.md). C3.4a done: font size steps (FontSizeSteps, A▲ A▼ in the Show and Template editors, Ctrl+] / Ctrl+[; SLD-021c). C3.4b done: operator slide right-click ▸ Edit… (Service editor at the item, then the slide editor; LIVE-042) and Skip / Include (saves at once, through the open Service editor or a short-lived edit session; LIVE-043), 431 app tests. |
| C4.1 | Audio engine and cue controller | plan agreed 2026-12-02 (docs/plans/C4.1.md). C4.1a done (the audio rules on a fake player: `IAudioPlayer`, `AudioController`, `AudioStatus`, `StartAudio` / `StopAudio` / `RestartAudio` on the session, AudioEnded event; 180 engine tests). C4.1b done: `NAudioPlayer` (Mp3FileReader primed after the seek, Trim End in samples, WasapiPlayer shared 50 ms following the default device), `CuePoller` (10 ms thread, posts only when a Cue is due or each second), the toolbar indicator with Play / Restart and Stop, ♪ on the playing item, audio notices; `scripts/add-test-audio.ps1`; 18 audio tests, 438 app tests. Deviations in the plan. Owner checklist docs/checklists/C4.1.md passed 2026-12-02, except the device change (deferred, see Follow-ups). Owner, after trying it: Restart only while a track plays (AUD-001..007, AUD-013..021, DEC-020) |
| C4.2 | Audio and cue editor UI | plan agreed 2026-12-02 (docs/plans/C4.2.md): C4.2a headless (cue editing rules, Audio tab view-model), C4.2b view (timeline, tab, editor player, checklist). Tap is Space while playing, editor has its own player blocked while the service plays, first Cue clears Skipped marks, no waveform (AUD-008..012, ACT-042, SVC-025). C4.2a done: `AudioEditing` and `CueTime` (Domain), `CueCrossing` (Engine, now used by `AudioController`), `AudioTabViewModel` with `IEditorAudio` / `EditorAudioTools`, `IEditorPrompts.ChooseAudio`; 583 domain, 182 engine, 457 app tests. Deviations in the plan. C4.2b done: `CueTimeline` (one drawn element, play head as a moved child visual), the Audio tab, `EditorAudio` (one second `NAudioPlayer` shared by every editor through per-editor handles, blocked while the service's audio plays), `AudioFiles.LengthOf`, `Composition.ImportAudio` / `AudioTools`; `scripts/add-test-audio.ps1` deleted; 20 audio, 468 app tests. Owner runs docs/checklists/C4.2.md (then G4 at the church) |
| C5.1 | Timers | plan agreed 2026-12-02 (docs/plans/C5.1.md): C5.1a headless (TimerFormat, ServiceTimers, TimerService in the session, StartTimer/StopTimer, TimerExpired event, IOutputSurface.ShowTimers), C5.1b view (live slots as small bitmaps with shadow, right-aligned digit cells sized to the Timer, SecondTicker, Timers tab, checklist). No operator Timer controls; names fixed after Add (TMR-001..017). C5.1a done: `TimerFormat`, `ServiceTimers` (Domain), `TimerService`, `TimerValues`, `SecondAlignment`, `StartTimer` / `StopTimer` / `TickTimers` on the session, TimerExpired event, `ShowTimers` through `OutputDriver`; 656 domain, 232 engine tests. C5.1b done: Timer slots reserve widest-digit cells (`TextLayout`), `TimerSlot` draws each value right-aligned into a small bitmap with the warning color and the box's shadow, `OutputStage` live layer per slide group (only changed slots redrawn; Clear hides it; fades carry it; redraws over 10 ms logged), `SecondTicker`, the Service editor's Timers tab (`ServiceTimersViewModel`, `ServiceTimerRow`); 131 rendering, 480 app tests. Deviations in the plan. Owner tried it 2026-12-02: looks good; Timers to be Library-wide instead of per Service (C5.1c, plan docs/plans/C5.1c.md agreed 2026-12-02). C5.1ca done: `LibrarySettings.Timers`, `TimerListEditing` (from `ServiceTimers`), the first schema step (Service, Service Template and library.json to version 2; `LibraryMigrations` drops Service Timers and the App logs names the Library lacks), the resolver and session read the Library's Timers, the Service editor's Timers tab removed, sample "Service countdown" with `ServiceStart` and `FiveMinutes`; 659 domain, 179 storage, 232 engine, 470 app tests. Deviations in the plan. C5.1cb done: Settings ▸ Timers (`SettingsTimersViewModel`, `SettingsTimerRow`, moved from the Service editor) with Used in by Show, Remove asking first when Shows use the Timer, saved with the Library settings; Show editor Insert ▸ Timer submenu (the Library's Timers A–Z, then Other name…); checklist docs/checklists/C5.1.md rewritten for Settings ▸ Timers and the sample "Service countdown"; 483 app tests. Owner ran the revised checklist 2026-12-03: looks good. C5.1 done. G5 waits for C5.2 |
| C5.2 | Action processor | plan agreed 2026-12-03 (docs/plans/C5.2.md): C5.2a engine (ActionProcessor in the session, zero-delay commands in step, moves deferred, delays on IClock with RunDueActions, cancellation, loop guard pausing the current item, pending info, ServiceStarted after the first state), C5.2b editing headless (ActionRules.TriggersFor/CommandsFor, ActionEditing, editor view-models), C5.2c view (Actions tabs in both editors, Auto-advance… shortcut and slide marks, pending line and paused notice, ActionWaker, AS-04 in the sample Library, checklist) (ACT-001..044). C5.2a done: `ActionProcessor` (internal, in the session), `LoopGuard`, `PendingAction`, `ActionText` (Domain); `PendingActions` / `PendingActionsChanged` / `NextActionDue` / `RunDueActions()` and `ActionsPausedItemId` on the session; `ServiceStarted` now after the first state; ARCH 6.3 updated; 662 domain, 270 engine tests. C5.2b done: `ActionRules.TriggersFor` / `CommandsFor` (Go to item only on a Service and its items), `ActionEditing` (list, command and auto-advance edits, `ParseDelay` in seconds up to a day), `ActionListViewModel` / `ActionRowViewModel` / `CommandRowViewModel` with `ActionTargets`, the owner lists (Show then slides; Service then items, following moves) and Actions in both editor view-models (each change one undo step), `AutoAdvance` / `RemoveAutoAdvance` with `IEditorPrompts.AskAutoAdvance`, slide marks "⏵ 8 s" and "⚡"; 705 domain, 506 app tests |
| C6.1 - C9.5 | See DEVELOPMENT-PLAN.md | todo |

## Decisions log (since FRD v0.1)

- Product name: ChurchSlides (Q-010).
- Architecture decisions D-1 to D-9 accepted as recommended in ARCHITECTURE.md section 14.
- Q-A1 to Q-A7 resolved (ARCHITECTURE.md section 15). FRD amended to v0.2 (FRD section 26).
- Audio stops on operator-initiated change of Service Item, not on Actions or Cues (DEC-020).
- Code names for four colliding glossary terms: `TriggeredAction`, `CountdownTimer`, `ActionTrigger`, `SlideTextBox` (UI/FRD wording unchanged). Decided in the C1.1 plan.
- Schema policy: any saved-shape change bumps the schema version. Older app opens newer files read-only. Decided in the C1.1 plan.
- Document review, 2026-11-23 (FRD v0.3, ARCH v0.2, plan v0.2; details in FRD section 26):
  - Presenting starts only with Go Live or Rehearse, which set the Mode (DEC-021, MODE-005). Clicking a slide when not presenting only selects it. Output is black when not presenting.
  - Q-004: screen state is kept through navigation. Clear hides all text. Logo with no logo set shows black.
  - Fixed event order on item changes (ACT-005/006). Action screen commands set rather than toggle, plus `Normal` (ACT-033). Re-clicking the current slide fires nothing.
  - `StartAudio` only at a Show's first displayable slide (AUD-021). Restart from another item goes back to the song.
  - Loop guard pauses Actions for the current item, resuming on the next item (ACT-040).
  - Timers: names follow the Variable rules, starting an Expired Timer restarts it, Timer state isn't saved.
  - Service state file for Mode, check dismissals and the CCLI-016 answer (LIB-013, D-10).
  - Built-in Scripture Category replaces the default Scripture Template setting (CAT-010, D-11).
  - CCLI: Cancel doesn't stop a close or exit. Crash safety net on startup (CCLI-018).
  - The review's file-shape changes amend schema version 1 in place, with no migration, because no real Library exists yet. An exception to the schema policy above, for C1.3c only.
- Owner, 2026-11-23: trim (AUD-003) is a nice-to-have. If spike S4 shows Trim Start can't seek accurately on the church's MP3s (all VBR), drop Trim Start at G0, and drop Trim End too if it turns out hard. The FRD stays unchanged until G0 decides. Seek accuracy still matters for the cue editor's click-to-seek (C4.2), where it is less critical because it isn't live.
- Owner, 2026-11-24: Timer display drops leading zero parts: `h:mm:ss` while there are hours, then `mm:ss`, `m:ss` below 10 minutes, `:ss` below a minute, with the minus in front when negative (`-:05`). Digits keep their places (right-aligned in the fixed cells). Replaces TMR-009's `h:mm:ss` default. The spike shows it. FRD amended (TMR-009, TMR-005 example, TMR-015; section 26).
- G0, 2026-11-29 (docs/SPIKE-RESULTS.md, ARCH v0.3): go. Pre-render on the render thread (required). Audio uses `Mp3FileReader` and the output's position minus a per-PC latency offset (+87 ms at the church, +1 ms here). Crossfade stays on the owner's eye check, although it drops about 6 of 18 frames per fade. Editor token chips are tagged runs. Trim (AUD-003) stays: Trim Start seeks exactly and Trim End stops within 10 ms, so the owner's 2026-11-23 condition for dropping it wasn't met.
- C2.2 plan, 2026-11-29: no DI container; the app is wired by hand in one `Composition` class with a smoke test (replaces `Microsoft.Extensions.DependencyInjection` in ARCH 2, updated with C2.2). The Engine's `OutputDriver` decides what the Output and Previews show through `IOutputSurface`.
- Owner, 2026-11-29: paste into the slide editor keeps **bold and italic only** (S3-1). Font, size and color come from the Template like typed text (TPL-024). `{{...}}` markup still becomes tokens. For C2.3.
- Owner, 2026-11-30: G1 is split. G1a (the Service view layout against the item/slide mental model, status labels, highlights, hotkeys, Library changes) runs on the development PC and gates C2.3. G1b (projector checks) runs at the church on the next visit, alongside C2.3 work. Its findings feed C9.2 (or a later fix-up; C2.7 went ahead without them), so they don't block the editors. Any layout change G1a asks for lands in C2.5 unless it's small.

- Owner, 2026-11-30 (C2.3 plan review, after FreeShow screenshots): C2.3 plan agreed, formatting toolbar across the top. Wanted later, none in C2.3:
  - **Lists** over ranges of paragraphs (bullets, numbering, indent levels): very nice-to-have. FreeShow's lists were too poor to use, so outlines are typed as text today. Raise SLD-024 from COULD to SHOULD when its chunk is planned.
  - **Underline:** nice-to-have, low priority. Could share the lists chunk, since both change `RichText` and the renderer.
  - **Picture boxes** on slides (placed like a Text Box, occasional use such as the logo on the sermon title slide): very nice-to-have. FRD section 22 currently lists "arbitrary images on slides" as out of scope, so this needs an FRD amendment (new requirement, section 22 trimmed) when it's planned.
  - Owner, 2026-12-01: lists and underline are chunk **C3.1L**, right after C3.1, so their look (indent, bullet color, spacing) follows the Template box styling C3.1 settles. Picture boxes: proposed after C3.1 (Templates own the image pipeline questions), slot not yet confirmed.
  - Owner, 2026-12-01: Picture Boxes are chunk **C3.1M**, after C3.1L and before C3.2. FRD amended (section 7.4, SLD-030 to SLD-033; section 22 trimmed). Picture Boxes are always below Text Boxes (no z-order); Templates can have them too.
- Owner, 2026-12-01 (C3.2 plan): Variable names, kinds (Text or Long text) and choices are kept once in the Library list (VAR-009); values stay per Service (DEC-009 note, VAR-008 reworded). Long text values have line breaks (VAR-010), and Shift+Enter makes a line break within a paragraph (SLD-021b), stored as `
` in the text. Tab moves between values. The church's catechism question and answer are two Long text Variables, not Shows.

- Owner, 2026-12-01 (after C3.2b): wanted, added to the FRD as SHOULD, planned as chunk **C3.4** after C3.3:
  - **LIVE-042:** right-click a slide in the operator window's Service list ▸ **Edit…** opens that item in the slide editor at that slide, skipping the Service editor (SVC-022 rules: Presentations fork, Songs ask). Plan note: today the copy editor hangs off an open `ServiceEditorViewModel` (`ServiceShowCopyTarget`), so this needs a way to edit a Service item's Show without that window, and a rule for when the Service is already open in an editor.
  - **LIVE-043:** right-click a slide in the operator window ▸ **Skip** / **Include** for this Service (SVC-021, SVC-025). Plan note: decide whether it saves the Service at once and what happens when the Service is open in an editor with unsaved changes.
  - **SLD-021c:** small larger / smaller buttons beside the font size box (Show editor; the Template editor's size box too, for the box default). Plan note: step through the size list as common editors do; WPF's own IncreaseFontSize / DecreaseFontSize (Ctrl+] / Ctrl+[) are blocked in `SlideTextEditor` today and could become the shortcuts.

- Owner, 2026-12-02 (after the C3.3 checklist, commit d199c93, whose message cites LIVE-020 by mistake: the item buttons are LIVE-016): New Service defaults to the very next Sunday; **Add blank slide** in the Service editor (SVC-002); Clear to Placeholder message reworded; the operator's item buttons are ◀◀ and ▶▶. "Everything else looks good": the C3.3 checklist passed.

- Owner, 2026-12-02 (C4.1 plan): until C5.2 runs Actions, audio starts from the operator's **Play** button only. **No latency offset**: Cues use the output's reported position (about 87 ms before the heard sound at the church, under the ~125 ms people notice and fine for lyrics); AUD-018 gets a note in C4.1b; listen for it at G4. Stop presenting stops audio. Replaces the G0 note that C4.1 must choose a measured or by-ear offset.

## Open FRD questions

| Question | Needed by |
|---|---|
| Q-005 CCLI reporting spreadsheet template | C6.3 |
| Q-006 Scripture reference line scope (default: per-slide range) | C7.2 |
| Q-011 Slide text on the phone remote (default: resolved values, Timers as names) | C8.1 |
| Q-001, Q-002, Q-007 | Defaults in FRD are fine until their chunks |

## Follow-ups (found, out of scope of the chunk that found them)

- From C5.1a: one full `dotnet test` run (right after `dotnet format`) exited 1 and reported only 74 passed, 0 failed, for App.Tests (normally 468), as if the test host stopped early. The reason was not captured. Not reproduced in the next 10 runs. If it happens again, keep the whole output (`--blame` names the running test).

- From C4.1 (owner, 2026-12-02): changing the Windows default output device mid-song is not yet checked. Check it before or at G4: does the sound follow the new device (stream routing), or stop with "Audio stopped: output device changed"?
- From G0 (details in docs/SPIKE-RESULTS.md, "Open items"):
  - Owner: is a 15-25 s cold start acceptable (S7-1), and accept a Windows 10 PC with no updates, especially for the remote (S8, by C8.1).
  - Owner at G1: Fit, Fill and Stretch by eye on the 4:3 background (S2-5 inconclusive, probably a 16:10 image selected). At the first church run with C2.3: typing feel (S3-4).
  - C2.1: draw the decoded background directly (no second full-size bitmap), unit-test background placement, watch PLT-005 (304 MB peak in S6). Planned in docs/plans/C2.1.md.
  - C2.2: try keeping the next slide's layers resident (opacity 0) to cut dropped frames per fade.
  - C4.1: latency offset per PC (measured with loopback, or a local setting calibrated by ear); WaveOut 100 ms or `WasapiPlayer` 50 ms; prime `Mp3FileReader` after a seek; test a device change on the development PC (the church PC has one output).
  - C9.3: ReadyToRun for x86-64-v1, composite with the framework (the church CPU rejects most of the default code). Check the startup method count, imitating the old CPU on the development PC first.

- From C2.1a:
  - An unreadable color in a resolved model falls back (text white, solid background black) rather than throwing. The pre-service check (C6.2) could report bad colors, if the editors can ever produce them.
- From C2.1b:
  - Nothing removes old copies from `cache\images\` (one per image and size, so they pile up when the output resolution changes or images are replaced). Add a size cap or an age sweep at startup, perhaps in C9.2.
  - Content hashes are kept per run only, so each image is hashed once per start (about 10 ms for a 5 MB JPEG). Persist them if startup or the first pre-render feels slow at G1.
  - C2.2: make a new `PreRenderWindow` and `Thumbnails` when the output size or canvas aspect changes, and pass the `ImageCache` the canvas size, not the screen size (the window does this).
- From C2.2b:
  - The single-instance check only says "already running"; bringing the running copy to the front could come with C9.1.
  - Every Output swap writes one log line (render-to-swap time, PLT-006). Fine for G1; drop it or keep only slow swaps once C9.2 has its figures.
- From C2.2c:
  - PLT-005: working set reached about 430 MB after presenting the sample Service with a 4K Output on the development PC (S6 peaked at 304 MB). Check the church PC's figure at G1 (its Output is smaller); if it is high there too, look at the pre-render window and caches in C9.2.
  - The operator list doesn't show a missing Show's title (the Service only holds its Id). The pre-service check (C6.2) or C2.5 could remember it.
- From the owner's FreeShow screenshots (2026-11-30, local only in `temp/`):
  - Done in C3.1c: SLD-025 shadow per Template Box (the outline stays in the backlog as SLD-025a). The countdown digits draw the shadow too (C5.1b).
  - C3.2: today the church retypes Library-wide FreeShow Variables every week, and the owner dislikes that way of editing. Our per-Service form (VAR-007) is the replacement; make it quick to fill. Planned in docs/plans/C3.2.md.
  - Done in C3.1M: the sermon title slide's logo is a Picture Box.
- From C2.3a: `CompositionTests.LIVE_002_a_second_display_appearing_moves_the_output_full_screen_at_its_size` failed once while every test project ran at once, then passed alone and in two full runs. It looks timing-sensitive under load; make it wait on the event instead of a fixed time if it fails again.
- C2.5: deleting a Service must also call `ServiceStates.Delete` (a state file with no Service is harmless but untidy). Done in C2.5a (`ServiceOperations.Delete`).
- C5.2: the Action editor must only offer triggers allowed at the level (`ActionRules.IsAllowed`); storage already refuses the rest. Done in C5.2b (`ActionRules.TriggersFor`).
- C4.2 (cue editor): adding the first Cue to a Show with Skipped marks. Planned in docs/plans/C4.2.md (decision 10: the marks are cleared and the editor says so).
- C2.3 onward: editor saves must update `LoadedLibrary` and call `Refresh` themselves (the watcher doesn't report our own saves). Done for Shows in C2.3c (`Composition.ApplySavedShow`), Services in C2.5a, library.json in C2.6a (`SettingsOperations`); the Template editor needs the same.
- From C2.3c:
  - `check.ps1` once reported 115 of 140 app tests with exit code 1 and no failure named (a test host abort?). It didn't happen again in 8 full runs. If it comes back, run with `--blame` to see which test was running.
  - The editor window was checked by its smoke test and an off-screen render only; nobody has typed in it on screen yet. The checklist covers that.
  - Owner, 2026-11-30 (C2.3 checklist): clicking a box's outline selects all its text, so the toolbar formats the whole box. The formatting goes on the runs, as for any selection; no box-level font, size or color overrides. Done in C2.3c.
  - Choosing Templates: the Show default Template and the slide Template override are done in C2.4c; Category and Library defaults stay with C3.1 and C2.6.
  - A Variables list in the Insert menu is still C3.2, planned in docs/plans/C3.2.md (opening a Show from a Service item was done in C2.5c).
- From C2.4c:
  - Clicking a slide in the Show editor's list moves the keyboard focus to the text editor (since C2.3c), so Up/Down in the list go one step only. Ctrl+Up/Down give the focus back to the list after a move. Owner, 2026-12-01: leave as is.
  - Owner, 2026-12-01: the Show editor calls a slide's label **Slide title** (FRD SHOW-002 says "label"). C2.5 follows it in the Service editor; the operator window shows titles without naming them. Done in C2.7: FRD v0.4 says "Slide title" (code and files keep `Label`).
  - Nobody has dragged slides on screen yet; the drop logic is tested through the view-model, the window by its smoke test. The checklist covers it.
- From C2.5b:
  - The Service editor window and Services window were checked by tests and smoke tests only, not yet by eye; docs/checklists/C2.5.md covers them.
  - The Show editor's slide-list drag and drop now goes through the shared `ListReorder` (also used by the Service editor's item list); recheck it by eye with the C2.5 checklist.
- From C2.5c:
  - Each change in a copy editor rebuilds the Service editor's slide thumbnails for that item (render-thread work on every typing pause). Fine on the development PC; watch it on the church PC with the checklist, and keep unchanged slides' thumbnails if it lags.
  - Done in C2.7: a copy editor hides Skip and the Skipped marks, and its Save asks over its own window.
  - Double-click and **Edit slides…** opening the windows (`ServiceEditors`) are checked by the owner checklist only; the view-models, the copy editor window and the Composition path have tests.
- From C2.6b:
  - The Settings window passed the owner checklist (2026-12-01). The restart (closing the main window, then starting a new copy in `OnExit`) still has no automated test.
  - The **Settings** button sits after **Edit Service** (the plan says after Services; Edit Service was added next to Services in C2.5).
  - The Output display list is built when the window opens; a display plugged in while it's open shows after reopening it.
  - A logo copied at Save stays in `media/images/` when that Save then hits ChangedElsewhere (it's reused on the next Save; LIB-012 clean-up comes later).
- From C3.1b:
  - The Template editor window was checked by its smoke test and an off-screen render only; nobody has dragged a box on screen yet. The checklist covers it.
  - A draft restored after a crash loses a chosen background image that wasn't saved yet (the draft holds the Template, not the outside file); the preview then shows the missing-image grey until an image is chosen again.
  - A background image copied at Save stays in `media/images/` when that Save then hits ChangedElsewhere and the operator picks Reload (as for the logo; LIB-012 clean-up comes later).
- From C3.1Lb:
  - Enter in a list paragraph with text is left to the control (decision 9). Until the next reload (any toolbar command, or reopening the slide), a later list at the same level that was split from this one by deeper items keeps its old start number in the editor; the Output and thumbnails are right.
- From C3.1Ma:
  - `ListEditorTests.SLD_024_enter_in_a_list_paragraph_with_text_is_left_to_the_control_which_carries_the_list_on` failed once in a full `dotnet test` run and passed on every rerun. C3.2b saw it again (the Enter command needs keyboard focus, which windows in parallel tests take) and changed the list key tests to insert the break through the caret position instead of the command.
- From C3.4b:
  - The context menu, Edit… and the Service editor's "Save all" question are covered by tests and a menu smoke test; `ServiceEditors` (windows) has no automated test, so the checklist covers Edit… with the Service editor already open.
  - Skip with no editor open, and a crash draft of that Service: the skip saves the file and the draft is put back (it then reads as changed elsewhere when the Service editor offers it).
  - Skip and Include on the operator list show no confirmation or notice; the row greys at once (LIVE-040). A refused or failed save shows its error over the operator window.
- From C3.3b:
  - The dialogs (New with Start from, Add Placeholder, Save as Service Template) are plain code-built windows (`Dialog` in `ServicePrompts.cs`); view-models are tested with fake prompts, nobody has used the dialogs on screen yet. The checklist covers them.
  - Clicking a Placeholder moves the focus to the search box (arrow keys in the list keep it there); Ctrl+Up/Down and Delete work as before when the list has the focus.
  - Save as Service Template shows a note in the Service editor's status bar until the next change.

- From C3.2b:
  - The Variables tab and the Insert ▸ Variable submenu are covered by view-model tests, window smoke tests and the checklist; nobody has used them on screen yet.
  - A Variable value is committed when its box loses focus; the Service editor's Save, Undo, Redo, close and losing the window focus commit the box first. A value typed in Settings ▸ Variables ▸ Choices is taken on leaving the box or on closing the window.
  - The Show editor's canvas still shows `{{name}}` for Variables (VAR-003); a Long text value's fit is checked on the Service editor's Variables tab ("too long for its box", thumbnail).
- From C3.1Mb:
  - A picture copied into `media/images/` by Add picture… stays there after Undo, Discard or Remove (LIB-012 clean-up later), as slide backgrounds do.
  - The Show editor's Delete button is now **Delete box** (the selected picture, else the selected Text Box).
- From C3.2a:
  - `LibrarySettings` now holds a list, so two loads of the same library.json no longer compare equal as records (lists compare by reference, as in Show and Service). Nothing in `src/` compares them; one Settings test now compares the saved text.
  - `dotnet format` (the analyzers pass) crashes inside Roslyn with an access violation on this PC; `dotnet format whitespace` and `style` run clean. Retry after the next SDK update.
- From C3.1c:
  - A slide background image is copied into `media/images/` when chosen, so Discard (or Undo) leaves it unused until the LIB-012 clean-up.
  - Deferred by the owner (2026-12-01): check the shadow's look and pre-render time ("with shadow" log lines) on the church projector at the next visit. Remove the tick if shadowed slides lag. Timer slots draw the box's shadow too (C5.1b).
  - The Show editor's new slide background row is covered by view-model tests, the existing window smoke test and the checklist; nobody has clicked it on screen yet.
- Id<T> uses `Activator`/`MakeGenericType` in its converter factory. Fine now, revisit if trimming or AOT is ever wanted.
- Reading a file held open exclusively by a sync tool returns Unreadable (listed as a problem until the next event). Measure at G2 before adding read retries.
- C1.4a: the app (C2.2) must call `Monitor.Scan()` at startup, then start `FolderWatcher` and post `Updated` to the UI thread. `SystemClock` is the one allowed `DateTimeOffset.Now` in Domain.
- Optional: add an `AssemblyInfo`/version stamp when packaging (C9.3).
- Markdown lint warnings in docs (cosmetic).
- For the G0 analysis and C4.1/C4.2 (C0.4a, development PC, NAudio 3.3.0; test MP3s made with ffmpeg, one LAME VBR with a Xing header and one CBR, 3 min, not church files). Owner, 2026-11-23: NAudio 3.3 rather than 2.x, and `WasapiPlayer` in place of the obsolete `WasapiOut` (see docs/plans/C0.4.md).
  - Seeks: `Mp3FileReader` lands exactly (0.0 ms) on both files. `MediaFoundationReader` is exact on CBR but 4-427 ms off on the VBR file (mean 228 ms), in both directions. Seek-and-play with it then starts at the wrong place and its position runs 240-340 ms ahead of the sound. Unless the church files disagree, the product uses `Mp3FileReader` (S4-a).
  - `Mp3FileReader` 3.3 quirk: after some seeks (1-2 in 12) a read made straight away returns zeros without moving, for about 50 ms of wall time, then the right audio. In playback this showed once as the output position running 23 ms ahead of the sound after a seek-and-play. C4.1 must guard against it (for example, prime the reader after a seek before handing it to the output) and the test should cover it.
  - The two readers place the same sound 12-14 ms apart (opposite signs on the two files): Cues saved with one reader move by that much under the other (AUD-005). Pick one reader for good.
  - Position: the output's `GetPosition` minus a fixed +1.1 ms (`Mp3FileReader`) or +6.4 ms (`MediaFoundationReader`) is within 0.1-0.3 ms at p95 and 1.8 ms at most, for WaveOut and both WasapiPlayer buffers (S4-b passes widely). The reader's `CurrentTime` runs 65-120 ms ahead (the buffers) and jitters up to 34 ms with WaveOut, so Cues must use the output position.
  - Trim Start and Trim End within 0.2 ms (`Mp3FileReader`) and 5 ms (`MediaFoundationReader`) with every output. Seek-and-play 17-29 ms on average, 52 ms at most. Playing adds under 7 MB working set and under 0.5% CPU.
  - WaveOut doesn't reset its played-sample count when the stream ends by itself (only `Stop` does). C4.1 must stop before replaying or count from the position at Play.
  - NAudio 3.3 changes for C4.1: `WaveOutEvent` is now `WaveOut`, `WasapiOut` and `WasapiLoopbackCapture` are obsolete (`WasapiPlayer`, `WasapiRecorder`), `IMMNotificationClient` is internal (`MMDeviceEnumerator.CreateNotificationClient`), and `Mp3FileReader` opens without scanning the file (open about 0-14 ms).
  - Device change (S4-d, S4-4) not yet tried: it needs a second output device. The Audio tab logs it at G0.
- For the G0 analysis and C4.1/C2.1 (C0.4b Cues, development PC, Output 3840×2160, `Mp3FileReader` + WasapiPlayer 100 ms, offset +1.1 ms). Each run: 20 Cues 2 s apart, a slide pre-rendered every 500 ms from a fresh factory (about 170 ms each at 4K: background decode and placing, the costly case).
  - Cue heard to slide shown (upper bound), p95: UI-thread pre-render 168 ms (default timer) and 175 ms (1 ms timer), FAIL. Render-thread pre-render 38 ms (default) and 36 ms (1 ms), pass (S4-c). On the UI thread a Cue that lands during a render waits for it (poller to UI thread up to 180 ms). An earlier run with `MediaFoundationReader` had UI thread + 1 ms pass by luck (no Cue hit a render). If the church agrees, ARCH 4.1's render thread is required.
  - The poller's 10 ms sleep takes 15.6 ms at the default timer resolution, 10.6 ms with `timeBeginPeriod(1)`; heard-to-poller p95 14-16 ms against 10 ms. Both pass with the render thread; the 1 ms setting buys about 5 ms.
  - UI thread to the frame after the change: 20-27 ms on average. Cue posting at Normal priority costs under 2 ms when the UI thread is free.
  - The Cue run's "best combination" is picked only among readers that passed S4-a (otherwise `MediaFoundationReader` can tie on position and win).
- For the G0 analysis and C5.1/C2.1 (C0.4b Timer, same PC, Segoe UI 346 px, 12 min, crossfades every 15 s in the second half): no second skipped or doubled, whole second to frame p95 15 ms without fades, 33 ms with (S5-a pass). Slot redraw avg 0.7 ms, p95 1.1 ms, max 3.7 ms (one outlier; S5-b asks under 2). CPU 0.2%. A plain 1 s `DispatcherTimer` fell 50 ms behind in 12 minutes.
  - C5.1: `DispatcherTimer` woke 2-8 ms *before* its due time on 48 of 721 ticks. A tick loop that takes the value from the time it wakes shows a value twice (66 doubles in the first run). `TimerService` must wait out an early wake, or compute from the due second.
  - Crossfades drop more frames the longer since the last fade, with or without the timer slot: fades 0.6 s apart (S2) 0.32 per fade, 1 s apart 0.27, 4 s apart 1.85, 15 s apart 4.3-9. S2's figure is optimistic for real services, where fades come seconds apart. Cause not found (GPU clocking down between fades, or the 4K bitmaps re-uploaded each fade). For G0: compare the church PC's S2 and S5 fade figures. For C2.1: try keeping the next slide's layers resident (shown at opacity 0) before deciding on Cut-only.
  - Digit advance spread at 346 px: Segoe UI 60 px, Georgia 73 px, other common fonts 0 (tabular). The fixed cells matter for Segoe UI, the likely default.
  - Found while running: device notifications came on a thread-pool thread because the Audio tab is built before `Application.Run`, which crashed the C0.4a device log. Fixed in the spike. C4.1 must marshal them to the UI thread explicitly.
- Spike: done 2026-11-24, SDK updated to 10.0.404 (bundles runtime 10.0.15), `check.ps1` passes on it, and the G0 zips in `spike/out` are published on 10.0.15 (r2r zip smoke-tested with `--auto-s3`). The spike's "GPU driver" line reads the first display-adapter registry key only; fine on the church PC's single GPU.
- For the G0 analysis (C0.2b, development PC at 3840×2160): placing a decoded background into an output-size bitmap costs far more than decoding it (about 120 ms against 7-28 ms), and UI-thread pre-render dropped about 2 frames per 300 ms crossfade against 0.6 on the render thread. If the church figures agree, C2.1 could draw the decoded background directly instead of rasterizing it, and pre-render on the render thread. The spike ignores EXIF orientation.
- For the G0 analysis and C2.1/C2.3 (C0.3, development PC; `--auto-s3`). S3-a: all samples and 500 random documents round-trip unchanged with both chip designs; all scripted edits give the expected model. S3-e: unset properties stay unset. S3-b: every sample breaks lines the same except the long one, where the editor wraps one word early. The editor lays out about 5 px narrower than its box (probably the caret). Hymn lines with random word formatting: 12 of 100 break differently at the box width, 2 of 100 with the editor 5 px wider. Ink-pixel differences of 0.5-6.5% are edge smoothing only (the overlays match). S3-d: renderer 2.3 ms per slide on average, keystroke to next frame 27 ms on average (max 50-80 ms). A geometry outline (SLD-025) costs about 19 ms on average and up to 60 ms per slide.
- C2.3 quirk list from C0.3 (WPF `RichTextBox`):
  - Line width: decide at G0 between widening the editor by the measured allowance (check whether it is constant or grows with font size) and drawing the editor's `FlowDocument` (D-4). Leftover differences are on lines that mix font sizes, runs of spaces or lone punctuation.
  - `FormattedText` trims with an ellipsis by default (`Trimming = WordEllipsis`). The renderer must set `None`.
  - The control can't align text vertically. Top padding on the document does it, and `ExtentHeight` only gives the text height with `VerticalScrollBarVisibility` Hidden, not Disabled.
  - The control queues typed text and inserts it at Background priority. A raised `TextInput` event is ignored. Tests type with `TextCompositionManager.StartComposition` and then let the dispatcher run.
  - The control merges neighbouring runs whose formatting values are equal (brushes compare by value). Two tagged-run tokens side by side become one run, and `ClearAllProperties` (which also clears the chip shading) merges a token into the text beside it. Fix in the spike: the converter reads `{{...}}` markup in any run as tokens, a repair step runs after each change, and Clear formatting clears only the five properties.
  - Range formatting (`ApplyPropertyValue`) skips `InlineUIContainer`, so container chips must be formatted directly.
  - The control's own copy (XAML) loses the token tag. Tagged-run tokens survive only as markup, container chips vanish, and a pasted copy gets explicit formatting. The spike copies its own model fragment to the clipboard and pastes by editing the model (slice and splice by offset) and reloading the editor. A paste handler can't replace the document straight away (the control is in a change block), so it runs on the dispatcher.
  - Container chips make lines taller (148 against 119 px on the token sample), so the editor stops matching the Output. A long token can't wrap, and text typed after one doesn't carry on its formatting. Tagged-run chips match the renderer but need the guards (caret, typing beside, repair). Pick at G0 (S3-2, S3-3).
  - A Word-like paste with "keep five" puts Calibri at 11 pt (0.042 of canvas height) on every run, so Template defaults stop applying (TPL-024). Decided 2026-11-29: bold and italic only.
  - Undo by snapshot on typing pauses (D-2) restores both the model and the caret offset.
  - Domain needs a `RichText` normalise step (merge neighbouring runs with equal formatting, a lone empty paragraph is Empty, token markup in a text run becomes a token). The spike has it as `FlowConverter.Normalize` and `Merge`.

## Known issues

None.
