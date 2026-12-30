# Architecture: ChurchSlides

Version: 0.4
Date: 2026-12-10
Input: `docs/FRD.md` (FRD v0.5)
Status: Decisions in §14 and §15 confirmed by the product owner on 2026-11-23. v0.2 adds the decisions from the document review of the same day (D-10 to D-13, and changes in §4.1, §5, §6, §7, §12 and §16). v0.3 applies the spike results from the church PC (G0, `docs/archive/SPIKE-RESULTS.md`): §2, §4.1, §6.4, §6.5, §7.2, §7.4, §8.4, §12, §16, §17. v0.4 brings the document in line with the code as built through C9.6 and C10.9 (release 1.1.0): names, schema versions, local files, startup, and decisions taken in the chunk plans; it adds the as-built areas the earlier versions didn't cover (§12) and a testing section (§13), and moves the spike plan, build order and question discussion to `docs/archive/ARCHITECTURE-history.md`.

Requirement IDs (for example `AUD-017`) refer to the FRD. `ChurchSlides` is the product name (Q-010, resolved). Chunk IDs (for example C10.4) name a chunk plan: up to C11.5 in `docs/archive/plans/`, later ones in `docs/plans/` (`docs/DEVELOPMENT-PLAN.md`). The plans hold the detail this document leaves out.

**Wording.** This document describes code, so it says *item* for a `ServiceItem` (FRD glossary: Service Item). The UI never says "item": it says Show (or Placeholder), and the item-level buttons are ◀◀ and ▶▶ (FRD section 3, "UI wording"; C5.2d).

---

## 1. Goals and design drivers

Ranked by how much they shape the design:

1. **Low memory and CPU on integrated graphics** (PLT-002, 004, 005). This rules out browser engines, large UI frameworks, and any design that keeps full-resolution images or many rendered slides in RAM.
2. **The Output must never fail in front of the congregation** (SAFE-006, LIB-011, DEC-012). Nothing in the editor, the remote, the sync watcher, or Actions may blank or crash the projector.
3. **One rendering path.** The editor, previews, thumbnails, and Output all use the same renderer (SLD-026), so what you edit is what is shown.
4. **Plain files in a synced folder** (LIB, DEC-014). The app behaves like a good citizen next to Google Drive: atomic writes, conflict detection, tolerance for files appearing and changing under it.
5. **Simplicity** (FRD §0.9). Few moving parts, few dependencies, one UI thread, one command API.

---

## 2. Technology choices

| Concern | Choice | Why / notes |
|---|---|---|
| Runtime | **.NET 10 (LTS)**, x64 | .NET 8 reaches end of support in Nov 2026, so 10 is the current LTS. G0: .NET 10.0.15 runs on the church's Windows 10 22H2 (19045) with WPF hardware rendering (tier 2). |
| UI + Output | **WPF** | Retained-mode, GPU-composited (falls back to software on weak hardware), mature `RichTextBox`/`FlowDocument` for editing (SLD-022), native multi-monitor control. No browser engine (PLT-004). |
| MVVM | `CommunityToolkit.Mvvm` | Small source-generated library. No Prism, no Material/UI-kit packages (they cost RAM and startup time). |
| DI / logging | No container: the app is wired by hand in one `Composition` class, with a smoke test (C2.2). A small rolling file logger (`FileLog`) | About 20 objects made once at startup; a container adds a package and indirection for nothing. |
| Persistence | JSON files via `System.Text.Json` with **source generators** | Fast, low allocation, no reflection at startup. Plain files per LIB-002. |
| Audio | **NAudio** | Suggested by the FRD. Behind an interface (AUD-020). |
| Phone remote | ASP.NET Core **Kestrel** minimal API + Server-Sent Events | Only started if enabled (REM-002). Isolated in its own assembly so it costs nothing when off. |
| QR code | `QRCoder` | Small, pure managed. |
| Tests | xUnit | Core/Engine are UI-free so they test without WPF. |
| Packaging | Self-contained, x64, **ReadyToRun composite for x86-64-v1** (not trimmed, since WPF doesn't support trimming) | Avoids installing a runtime on the church PC. Faster startup on slow CPUs. G0 found the church CPU (x86-64-v1) rejects most default ReadyToRun code, so C9.3a compiles composite with the framework for `--instruction-set:x86-64`. Shipped as a per-user installer and a zip (§12.10). |

Runtime settings (App project, as built): workstation (non-server) GC, `System.GC.ConserveMemory` = 5, `TieredPGO` off, `TieredCompilation` on. Per-monitor DPI awareness (v2) in `app.manifest`.

**What we deliberately don't use:** Electron/CEF/WebView2 (PLT-004), Entity Framework or any database (LIB-002), Lucene or other search engines (a Library of a few thousand Shows fits a simple in-memory index), WinForms (we'll P/Invoke `EnumDisplayMonitors` instead of pulling in `Screen`), Newtonsoft.Json.

---

## 3. Solution structure

A modular monolith. One process, a handful of assemblies with strict dependency direction, enforced by `tests/ChurchSlides.Architecture.Tests`. `Domain`, `Storage`, `Scripture` and `Engine` target plain `net10.0` and are free of WPF, Windows-only APIs and ASP.NET. Of the rest, `Projectors` alone references `System.IO.Ports`, `Rendering` and `App` use WPF, `Audio` targets `net10.0-windows` for NAudio, and `Remote` alone references the ASP.NET Core framework.

```
                ┌──────────────────────────┐
                │      ChurchSlides.App         │  WPF shell: windows, views, view-models,
                │  (composition root)      │  hotkeys, settings UI, DI wiring
                └──┬────────┬─────────┬────┘
                   │        │         │
        ┌──────────▼──┐  ┌──▼──────┐  ▼───────────────┐
        │ .Rendering  │  │ .Remote │  │ .Audio        │
        │ (WPF)       │  │(Kestrel)│  │ (NAudio)      │
        └──────┬──────┘  └────┬────┘  └──────┬────────┘
               │              │              │  implement interfaces
        ┌──────▼──────────────▼──────────────▼───────┐
        │              ChurchSlides.Engine                │  presentation session, command API,
        │  (no UI, no file I/O, no audio library)    │  actions, timers, cues, CCLI, checks
        └──────────────────────┬─────────────────────┘
        ┌──────────────────────▼─────────────────────┐
        │  ChurchSlides.Storage        ChurchSlides.Scripture  │  files, migration, watcher, index  /
        │  (Library I/O)          (Zefania + parser) │  Bible import and reference parsing
        └──────────────────────┬─────────────────────┘
        ┌──────────────────────▼─────────────────────┐
        │              ChurchSlides.Domain                │  records, enums, tokens, template
        │        (pure, no dependencies)             │  resolution, flatten/navigation rules
        └────────────────────────────────────────────┘
```

| Assembly | Contains | FRD areas |
|---|---|---|
| `Domain` | Entities (Show, Slide, `SlideTextBox`, Template, Service, `ServiceItem`, …), rich-text model, token parser, resolver (`Resolution/`), `ServiceSequence` (`Navigation/`), editing rules (`Editing/`: copying, skips, Variables, Timers, tags, title colors, `IdRemapper`, `ShowText`), CCLI log rules and usage figures (`Ccli/`), FreeShow conversion (`Import/`), `MediaReferences`, serialization with schema versions | §3, §4, SHOW, SLD, TPL, VAR, SVC, CCLI, IMP |
| `Storage` | `ILibrary` / `FolderLibrary` and repositories, atomic writer, content-hash conflict detection, schema migration, `FolderWatcher` / `LibraryMonitor`, `CatalogSearch`, local data (`settings.json`, drafts, `last-session.json`, cache sweep), usage-log files, Bible files, media listing, FreeShow folder reader, sample Library | LIB, CAT, SAFE, CCLI-013, IMP |
| `Scripture` | Zefania reader, per-Bible index and cache, book names, reference parser, slide text clean-up | SCR |
| `Engine` | `PresentationSession` (implements `ICommandApi`; holds `ActionProcessor`, `TimerService`, `AudioController`), `OutputDriver` / `IOutputSurface`, `ProjectorDriver` / `IProjector`, `SlideModels`, edit sessions (`EditSession<T>`), Catalog / Service / Service Template / Template / Settings operations, `ServiceCheck`, `UsageLogRecorder`, `ServiceStateRecorder`, `LastSessionRecorder`, `RemoteView`, Scripture generation and import, `UnusedMedia` | LIVE, ACT, TMR, AUD (logic), MODE/CCLI, CHK, SVC, SCR, REM (view) |
| `Audio` | `NAudioPlayer : IAudioPlayer`, `CuePoller`, gain and trim providers, audio file length, waveform peaks and cache | AUD |
| `Rendering` | `SlideRenderer`, `TextLayout`, `ImageCache`, `RenderThread`, `PreRenderWindow`, `Thumbnails`, `SlidePictures`, `OutputStage` (slide groups, transitions, live Timer slots, screen overlay), golden-image harness | SLD, PLT-006/007, LIVE-030..033 |
| `Remote` | `RemoteHost` (Kestrel), embedded page, SSE mailbox, token and private-address filter, `AppApi`, `IRemoteCommands`, `IRemotePictures` | REM |
| `Projectors` | `ProjectorLink : IProjector` (one thread per projector), `InFocusProtocol` (commands, answers, times), `ISerialLine` / `SerialLine` (the COM port) | PRJ |
| `App` | `Composition` (root), views and view-models for every screen, `OutputWindow` and placement, hotkeys (`KeyRouter`), `ErrorGuard`, `FileLog`, single instance, remote wiring (`RemoteControl`), the projectors (`ProjectorControl`), Help and F1 (`HelpTopics`, `HelpOpener`) | UI, SAFE-006, HLP |
| `tools/HelpBuild` | Build-time only, ships nothing: turns the user guide (`docs/user`) into the `help/` HTML (`HelpBuilder`, Markdig) and checks it. Not in `src/`, so outside the dependency rule; App references it for build order only (`ReferenceOutputAssembly="false"`) | HLP-001 |

`ILibrary` lives in `Storage` (the dependency rule has Engine reference Storage), so Engine tests fake it from there. `Engine` talks to the rest of the outside world only through interfaces it owns: `IAudioPlayer` / `IPlaybackClock`, `IOutputSurface`, `IProjector`, and `IClock` (defined in `Domain`, shared with `Storage`). WPF- or OS-bound facts (text measurement, installed fonts, file existence, display placement) come in as plain functions or values from App (`CheckInput`, the Scripture generator's fit function). `Remote` doesn't reach into Engine's session: it calls its own `IRemoteCommands`, which App implements over `ICommandApi` (`RemoteControl`). That makes the Engine testable with fakes (fake clock for Timers, fake audio for Cues) and keeps the FRD's FUT-004 "single command API" honest.

---

## 4. Runtime architecture

### 4.1 Threads

- **One WPF UI thread** runs all view-models, the Engine, and the Output. Reasons: simplicity, no cross-thread marshalling bugs, and the Engine's state is single-writer.
- **Smooth crossfades don't depend on the UI thread being idle.** A crossfade animates the opacity of two pre-rendered bitmap layers. WPF runs that on its independent composition thread, so an autosave or index update on the UI thread won't stutter it.
- **Background work** runs on the thread pool and posts results back: image decoding and downscaling, search index rebuild, Bible index build, file hashing, autosave.
- **Rendering to bitmaps is not thread-pool work.** WPF can only build visuals and run `RenderTargetBitmap` on a thread with a dispatcher (STA). Pre-rendering a 1440×900 slide can take tens of milliseconds, and on the UI thread that delays hotkeys and Cue posts (AUD-018 allows 50 ms). A single **render thread** (STA, own dispatcher) builds frozen bitmaps from `RenderModel`s and hands them to the UI thread. **Required (G0):** on the church PC a slide takes 45 ms on average to pre-render and up to 200 ms, and with pre-render on the UI thread Cues were 185-202 ms late at p95. With the render thread, 53 ms (an upper bound).
- **High-priority audio poller:** one dedicated thread polls audio position every ~10 ms for cue accuracy (AUD-018), then posts the cue to the UI thread at Normal priority. The default Windows timer resolution is enough: `timeBeginPeriod(1)` made no difference to Cue lateness on the church PC.
- **Kestrel** uses its own threads. It never touches Engine state directly. Each command is posted to the UI thread with `Dispatcher.BeginInvoke` (`RemoteControl`), where it calls `ICommandApi` like any operator input (§6, §10); what the phone sees is built on the UI thread from immutable snapshots and handed to Kestrel as finished JSON.
- **One thread per projector** (`ProjectorLink`, §10a), below normal priority: opening a Bluetooth port can block for many seconds. The UI thread only sets what is wanted, and a changed state is posted back to it.
- **Other background threads:** the Library watcher's debounce timer (posts `Updated` to the UI thread), the startup cache sweep, the Catalog's usage-log read (C10.4), waveform reads (below normal priority, never while presenting, C5.2g), the unused-media scan (C10.6) and the FreeShow import's saves (C10.8). Each posts its result back; none touches the session.

### 4.2 Fault isolation (SAFE-006)

- `DispatcherUnhandledException` and `TaskScheduler.UnobservedTaskException` log and mark the exception handled. They never shut down the app. Each editor view-model and the Action processor wrap their entry points in a guard that logs and shows a non-blocking notice.
- The Output window renders only from immutable, pre-resolved `RenderModel`s (§7). It holds no references to editable objects, so a half-edited Show can't break it.
- If the Output's own render throws, it falls back to its last good frame or a black frame and logs it.
- The Output window is **not** a child of any editor window. Closing or crashing an editor doesn't close it.
- **Decision D-1 (§14):** I recommend the Output stay on the main UI thread. A separate UI thread (or process) for Output gives more isolation but adds real complexity. The `IOutputSurface` interface keeps that option open.

### 4.3 Startup and shutdown

As built (`App.OnStartup`, `Composition`):

1. Single-instance mutex. A second start signals the running copy, which comes to the front, and exits silently (`SingleInstance`, C9.1a). Exception handlers and `FileLog` are set up, and the version is logged.
2. Load local settings from `%LOCALAPPDATA%\ChurchSlides\settings.json` (LIB-008). With no usable Library folder, `LibraryPrompt` offers **Choose folder** or **Create sample Library** (LIB-010: never a crash). Cancelling exits.
3. Start the disk cache sweep on a background task (`CacheSweep`: images 300 MB, waveforms 50 MB; C9.2a).
4. Build `Composition`: load and migrate the whole Library into `LoadedLibrary` (Shows, Services, Templates, categories, `library.json`, Bibles), fill `CatalogSearch` from the loaded Shows (synchronously; a linear index over a few thousand Shows), take the watcher's starting picture (`Monitor.Scan()`), then start `FolderWatcher`. Check `last-session.json`: if its `running` flag is still set, the last Service is reopened with its last slide **selected, not presenting** (SAFE-005, C9.1a); then the flag is set for this run.
5. Show the Home window (`MainWindow`), then create the Output window, shown only while presenting (LIVE-001, LIVE-018): `Composition.OutputShownChanged` shows and hides it. Attach hotkeys to both (§11). Home shows a notice when drafts are left that differ from their Library object (SAFE-004) and a **Library problems (N)** button when files couldn't be loaded (LIB-009).
6. Connect to the projectors, if any are set up on this computer (PRJ-001), and start the phone remote if it's on for this computer (REM-002). The `StartupTimes` line records the time to each phase and the methods compiled at startup (PLT-002).

On a clean exit the editors ask to save, Live asks first (MODE-007), and `Composition.Dispose` clears the `running` flag. There is no CCLI close flow: the log is written while Live (CCLI-010, C6.1).

---

## 5. Domain model

The FRD's §4 sketch is the starting point, with these structural choices:

- **Immutable `record`s** for persisted entities. Editing happens on a draft copy (§8.1). A `ServiceItem` is an abstract record with sealed subtypes (`ShowReferenceItem` and `ShowCopyItem` under `ShowItem`, `PlaceholderItem`, `ScriptureItem`) and a JSON type discriminator, rather than one record with many nullable fields. Exhaustive `switch`es then catch missing cases.
- **`RichText`** is our own small model: paragraphs of inlines, where a text run is text plus optional `font / size / color / bold / italic / underline`, or a token (`VariableToken`, `TimerToken`, `ShowMetadataToken`, `ChurchLicenseToken`). Text may hold `\n` line breaks within a paragraph (Shift+Enter, Long text Variables; SLD-021b, VAR-010), and a paragraph may carry a list kind and indent level (SLD-024, C3.1L; numbering by `ListNumbering`). It is serialised to JSON directly. We **do not** store WPF XAML. The WPF `FlowDocument` is only the editing surface, with converters to and from `RichText` (§8.4). This protects files from framework changes and lets the Output renderer skip `FlowDocument` entirely.
- **Slides hold two kinds of box:** Text Boxes (`SlideTextBox`) and Picture Boxes (SLD-030..033, C3.1M). Picture Boxes are always drawn below every Text Box (no z-order). Templates may hold both.
- **Sizes are fractions** of canvas height, geometry is fractions of the canvas (SLD-001, SLD-005).
- **Stable IDs everywhere** (GUIDs). Two rules fall out of this:
  - *Forking a Show Reference into a Show Copy preserves all Slide IDs*, so skips, Actions, and Cues keep working.
  - *Duplicating a Show in the Catalog (DEC-005) and instantiating a Service Template both mint new IDs and remap every internal reference* (Cues, Actions, GoTo targets). This is a single `IdRemapper` utility used in both places.

### 5.1 Resolution pipeline

Everything displayed goes through one pure function in `Domain`:

```
Slide + Show + Template chain + Service context  ──►  RenderModel (immutable)
```

1. **Resolve Template**: Slide override → Show default → Category default → Library default (TPL-010).
2. **Bind boxes**: bound boxes take geometry and defaults from the Template Box, detached keep their own, mismatches go to the first non-copyright box and are flagged (TPL-021..027).
3. **Fill the copyright box**: the Template's copyright box (a Template Box marked as such) is never filled from slide content. On the first or last *displayed* slide of the item, per the Show's Copyright Placement, the resolver adds it with the Library's copyright format (token markup) as its text, at the box's geometry and defaults. It is left out when the placement is None, the Show is public domain, the format is empty, or the Template has no copyright box (CCLI-004/005, Q-001).
4. **Resolve tokens**: Variables from the current Service, Show metadata, church licence. Timer tokens become `RenderTimerRun`s (§7.4), not static text.
5. Output a `RenderModel`: background spec, positioned text boxes with fully resolved run formatting (inline formatting wins over Template defaults, TPL-024), and live-text slots.

Resolution never fails (TPL-014). Anything wrong is worked around and listed in `RenderModel.Problems` (missing Template, unknown Template Box, empty or undefined Variable, undefined Timer, ...), which the pre-service check reads. If no Template resolves, a built-in plain Template is used. Timer tokens resolve to `RenderTimerRun`s that carry the Timer's warning settings, and the renderer fills in the live value. The resolver lives in `ChurchSlides.Domain.Resolution`: `TemplateResolver`, `SlideResolver`, `TokenMarkup`, `TextBoxBinding`.

Resolved models are cached. The key must hold everything the result depends on, or stale output reaches the projector:

| Key part | Why |
|---|---|
| `serviceId`, `itemId`, `slideId` | Variables belong to a Service. The same slide in two items can differ, because the copyright box depends on the item's skip list (CCLI-004 "first/last displayed"). |
| Show version | Slide content and metadata tokens (`{{show.title}}`). |
| Template version (all Templates in the chain) | TPL-003. |
| Category version | A Category's default Template can change (TPL-013). |
| Library settings version | Copyright format, CCLI licence number, Library default Template. |
| Service version | Variables and skip lists. |
| Canvas size | Output vs Preview vs thumbnail. |

**As built (C2.2 decision 11): the simpler option.** `SlideModels` (Engine) caches resolved models by `(serviceId, SlideRef)` and clears the whole cache on any Library change, our own saves included (`Composition.ApplyChanges`), since resolution is cheap and bitmaps are the expensive part. Canvas size isn't in the key because a `RenderModel` is size-independent (fractions); the size is chosen when it is rendered. The table above is why a finer cache would need version counters for every part; it stays as the rule to follow if the cache is ever made finer. Either way TPL-003/013 hold: changing a Template affects the next display without touching slide files.

### 5.2 Service navigation (items and slides are two levels, always)

**The hierarchy is never flattened in the model, the state, or the UI.** The operator thinks in two levels, so the app does too: the Service view shows items as headers (title, kind, audio badge, "modified for this Service") with their slides beneath, and the current position is always `(ItemId, SlideId)`. The sequence below is only an *index* used to compute "what comes after this slide", so Next can cross item boundaries (LIVE-005).

Navigation exists at both levels:

| Level | Operations |
|---|---|
| Slide | Next / Previous (cross item boundaries), click a slide |
| Item | **Next item / Previous item**, click an item header (goes to its first displayable slide) |

Item-level moves are first-class commands (§6.1), not a side effect of slide moves. They are what the operator uses to abandon a song, and they are the natural hook for item-level behaviour such as audio (§6.5, Q-A7).

`ServiceSequence` (Domain, `Navigation/`) is built by a pure function, `ServiceSequence.Build(service, findShow)`, and is immutable. It keeps the two levels: `Items[i]` is a `SequenceItem` (item ID, status `Show` / `MissingShow` / `UnfilledPlaceholder` / `NotGenerated`, the Show, `HasDisplayable`) and `Items[i].Slides[j]` a `SequenceSlide` (slide ID, `IsSkipped`, `IsDisplayable`). Positions are `SlideRef(ItemId, SlideId)`. The flat order exists only inside its searches (`NextDisplayable`, `PreviousDisplayable`, `FirstDisplayable`, `FirstDisplayableOf`, `Next/PreviousItemWithDisplayable`) and as `All` for LIVE-041. It holds **every** slide, with a flag. Skipped slides, slides of unfilled Placeholders and missing Shows, and items with no displayable slide are listed but not displayable (LIVE-006). The skip list is ignored for a Show whose Audio Track has Cues (SVC-025). One domain function returns the skip list in force for an item, and both this sequence and the copyright position (CCLI-004, `SlidePosition`) use it, so the projector and the copyright line always agree. Every slide is in the list because the operator can click a skipped slide (LIVE-017). Next and Previous then move to the nearest displayable entry in either direction. This gives LIVE-005 (crosses item boundaries) and LIVE-007 (stops at the ends) for free.

The list is rebuilt whenever the Service or a referenced Show changes, and the cursor is re-anchored by `(ItemId, SlideId)` so edits during a presentation don't lose position (LIVE-040). If the current slide or item was removed (LIVE-041), the cursor remembers its old neighbours: the Output keeps the last frame, Next goes to the slide that followed it, and Previous to the one before it.

**Not presenting.** Before Go Live or Rehearse, the session has a *selected* slide but no current slide. The Output window is hidden and its stage holds black (LIVE-018). Starting presentation displays the selected slide, or the first displayable one (LIVE-009).

---

## 6. Engine: presentation, commands, and actions

### 6.1 Single command API (FUT-004)

```
ICommandApi (Engine, Commands.cs)              // every call also takes a CommandOrigin: Operator or Automation
  Next() Previous()                            // slide level, crosses items (LIVE-005)
  NextItem() PreviousItem()                    // item level (LIVE-016); UI: ◀◀ ▶▶, "Next Show"
  GoToSlide(SlideTarget) GoToItem(itemId)      // target with no item = within the current Show (ACT-022)
  ToggleScreen(Black|Clear|Logo)               // operator controls: toggles, mutually exclusive (LIVE-013)
  SetScreen(Normal|Black|Clear|Logo)           // Action commands and the remote: set, not toggle (ACT-026..028, ACT-033)
  StartAudio() StopAudio() RestartAudio()      // AUD-013..021
  StartTimer(name) StopTimer(name)             // TMR
  Select(itemId, slideId?)                     // not presenting: selection only (DEC-021); no slide = item header
  StartPresenting(mode) StopPresenting()       // Go Live / Rehearse (MODE-005)
```

`PresentationSession` has a few members outside `ICommandApi`, called only by the App: `SetMode` (Rehearse → Live while presenting, MODE-002), `Refresh(service)` (the Service or a Show changed, LIVE-040), `TickTimers()` (from the App's second ticker), `RunDueActions()` with `NextActionDue` (§6.3), and `ReportAudioPosition()` / `ReportAudioEnded(reason)` (§6.5). Actions can't reach them.

There is one `PresentationSession` per open Service. Opening another Service means a new session. The session raises `StateChanged(PresentationState)` and `EventRaised(PresentationEvent)` synchronously on the caller's thread, queues commands issued from inside a listener, and sends listener exceptions to `onListenerError` (SAFE-006).

Operator buttons, hotkeys, the phone remote, and the Action processor all call this one interface. There is one implementation (`PresentationSession`) and one place for logic like "navigating while Black is active keeps the screen state" (LIVE-014). Going to the slide that is already current changes nothing and fires no events (ACT-013).

### 6.2 `PresentationSession` state

An immutable **`PresentationState`** snapshot: the Service and its `ServiceSequence`, `IsPresenting` and `Mode`, `Selected` and `Current` (`SlideRef`s), `CurrentRemoved` (LIVE-041), `PreviousSlide`, `NextSlide` and `NextItemId`, `Screen` (Normal/Black/Clear/Logo), `ActionsPausedItemId` (ACT-040), and derived positions `ItemNumber`/`ItemCount` and `SlideNumber`/`SlideCount` (shown as "Show 4 of 9", "slide 2 of 6"). Every change produces a new snapshot and raises `StateChanged`. The Output, Previews, operator list highlight, and remote all render from snapshots.

Things that change more often than slides, or that outlive an item, are kept **outside** the snapshot, each with its own change event, so they never cause a re-render: audio status including "playing from item X" (§6.5), the pending delayed Actions (§6.3), and Timer values (§6.4).

### 6.3 Action processor (ACT)

- An internal `ActionProcessor` inside `PresentationSession` (like `TimerService` and `AudioController`), not a separate listener. At each event step the session tells its listeners, then asks the processor to run that step's Actions: `ServiceStarted`, `ShowStarted/Ended`, `SlideDisplayed/Ended`, `TimerExpired`, `AudioEnded`.
- **Event order is fixed and lives in `PresentationSession`** (ACT-005). A move runs: operator audio stop (DEC-020) → `SlideEnded` → `ShowEnded` → display the new slide → `ShowStarted` → `SlideDisplayed`. Starting to present shows the first slide, then raises `ServiceStarted`, then that slide's `ShowStarted` and `SlideDisplayed` (C5.2 decision 6), so `ServiceStarted` Actions can start Timers and set the screen. Each step runs its zero-delay Actions to completion before the next: commands that don't move (screen, audio, Timers) run **at once, inside the step**. This is what makes song A → song B work: an author's `ShowEnded → StopAudio` on A stops A before B's `ShowStarted → StartAudio`, and `SlideEnded → Black` is black before the new slide shows. A command that moves (Next, Previous, Next Show, Previous Show, Go to slide, Go to Show) waits on the session's queue until the running command has finished, and the rest of that Action's commands wait with it, in order; so a move never starts inside another.
- Finds Actions attached to the Service, Service Item, Show (as presented: a Show Copy's local Show) and Slide, and runs them in that order, list order within a level (ACT-006). Only triggers allowed at the level run (`ActionRules.IsAllowed`). "Within this Show" `GoToSlide` targets mean the item the Action belongs to; on a Service-level Action, the current item. `TimerExpired` on a Slide runs only while that slide is current, `AudioEnded` only while the item that played is current.
- **Delays** (C5.2 decision 4): a delayed Action is kept in a list with its due time from `IClock`. The session exposes `NextActionDue` and `RunDueActions()`; the App arms one `DispatcherTimer` for the next due time. Cancelling is removing it from the list; no `CancellationTokenSource` or background tasks. Slide-scoped delays (`SlideDisplayed`, `SlideEnded`, Slide `TimerExpired`) are cancelled at the next slide change, show-scoped ones (`ShowStarted`, `ShowEnded`, `AudioEnded`) at the next item change (ACT-004). A move cancels before its first step, so a delay that starts during a move belongs to where it lands. Service-level delays are cancelled only by `StopPresenting`, which cancels everything (including moves still waiting on the queue). Black, Clear, Logo and Refresh cancel nothing.
- Executes Commands by calling `ICommandApi` with `Origin = Automation`, so Actions and operator input follow identical rules (ACT-020..033). A throwing command goes to `onListenerError` and the rest run (SAFE-006).
- **Loop guard** (ACT-040): a sliding 1-second window on `IClock` counts slide changes made by Actions (not Cues); any operator command empties it. The 21st isn't made: Actions of the **current item** (its slides, Show and Service Item) stop, their delays are cancelled, and the state carries `ActionsPausedItemId` for the operator notice. Service-level Actions still run. The pause ends when the current item changes to a different one.
- Exposes the pending delayed Actions (`PendingActions`: first command in words and due time, with a change event) outside `PresentationState`, like the Timers, for the operator indicator (ACT-043).
- Actions pointing at missing targets are no-ops (ACT-041).

### 6.4 Timers (TMR)

- **Timers are Library-wide** (C5.1c): defined once in `library.json` (`LibrarySettings.Timers`, edited in Settings ▸ Timers), used by name from any Show. `TimerService` (internal to the session) is built from the Library's Timers and reconciled when they change; it keeps which Timers are started and when they end, and computes `TimerValues` on each tick.
- **Time source:** a single tick loop aligned to wall-clock second boundaries (compute the delay to the next whole second, then re-align each tick), not an accumulating `DispatcherTimer` interval (TMR-011). The tick takes its value from the second it was due for, not from the time it woke: `DispatcherTimer` wakes up to 15 ms early (65 of 721 ticks on the church PC), so a tick that wakes early waits again, or a value shows twice. As built: `SecondAlignment` (Engine) computes the delay, the App's `SecondTicker` owns the one `DispatcherTimer` and calls `PresentationSession.TickTimers()`, then raises `Composition.SecondTicked`, which the operator's pending-Action countdown and the End-Live confirmation also use. Countdown-to-clock timers compute `target − IClock.Now` (local time). Duration timers store `endsAtUtc` at start, so they never drift. Stopped timers display the full duration or live remaining time (TMR-014).
- **Expiry:** state machine Stopped → Running → Expired, with `TimerExpired` fired exactly once per start. Late-start for clock timers goes straight to Expired with no trigger (TMR-007/008). Starting an Expired Timer restarts it (TMR-012).
- **Not saved** (TMR-017): runtimes live only in the presentation session. `StopPresenting` resets all to Stopped.
- **Ticks raise `TimersChanged(TimerValues)`** (each Timer's text and warning flag), passed to the Output through `IOutputSurface.ShowTimers`. They don't produce a new `PresentationState` and they don't re-render slides (TMR-010).
- All time access goes through `IClock`, so tests can run a whole Service morning in milliseconds.

### 6.5 Audio and cues (AUD)

- `IAudioPlayer` (`Play(file, from, until, volume)`, `Stop` at once, `FadeOut`, `SetVolume`, `IsPlaying`, `Ended(AudioEndReason)`) and `IPlaybackClock` (`Position`) are Engine-owned interfaces. NAudio implements them in `Audio` (`NAudioPlayer`). A future video player implements the same clock (FUT-002, AUD-020). The App makes two players: one for the service, one shared by the editors' Audio tabs (`EditorAudio`), which is blocked while the service's audio plays (C4.2).
- **Cues:** `CuePoller` (Audio) runs a dedicated thread that reads the position every ~10 ms and posts to the UI thread only when a Cue is due (and once a second for the indicator), where `PresentationSession.ReportAudioPosition()` lets `AudioController` find crossed Cues (`CueCrossing`) and go to the cue's specific slide (self-correcting, AUD-006). Cues are stored as absolute file time (AUD-005). Cues only drive slides while the audio's Show is the current item (AUD-017). A poller failure is logged and the poller pauses 1 s (SAFE-006, C9.1b).
- Starting audio stops any other playing audio, and a start while the same Show's track is already playing is a no-op (AUD-015/016). `StartAudio` does nothing unless the current slide is the first displayable slide of the owning Show (AUD-021). Because ACT-005 displays the new slide before `ShowStarted` runs, a song entered at its first slide starts, and one entered at its last slide (Previous) or a middle slide (click) doesn't. `RestartAudio` from another item first goes back to the first slide of the song's item, then plays (AUD-013).
- **Default device changes.** Plugging in the projector over HDMI often makes it the Windows default audio device. As built (C4.1b): the player uses `WasapiPlayer` with default-device stream routing, so playback should follow the new default device. If the device is invalidated instead, playback ends with `AudioEndReason.DeviceChanged`, which is logged and shown as "Audio stopped: output device changed"; nothing restarts by itself. Not yet checked on real hardware (STATUS Follow-ups, church checklist).
- **Leaving an item with audio playing** is the case where the item level matters. Slide navigation inside the song never touches audio (DEC-013). Moving to a different *item* is a distinct gesture: the first step of such a move is an `ItemChanged` event (with the new item and slide and the command's origin, ACT-005), so the policy lives in one place. The policy is decided (Q-A7, option 3): **an operator-initiated change to a different item stops the audio** (with the 1.5 s fade-out below, AUD-022), and the UI shows a brief "Audio stopped" notice. "Operator-initiated" means anything entering via the command API from the operator UI, hotkeys, clicker, or phone remote: Next/Previous crossing an item boundary, Next/Previous item, clicking another item or a slide in another item. Changes caused by **Actions or Cues** (including `GoToItem` and timer-expiry jumps) do **not** stop audio, so authors keep full control (`ShowEnded → StopAudio` remains available as an explicit Action). Slide moves within the same item never touch audio (DEC-013). Each command carries an `Origin` (Operator or Automation) for this purpose. The FRD records this as DEC-020. AUD-017 still applies when automation moves away from a playing song: audio continues, cues stop driving slides. The state also exposes "audio playing from item X" so the operator UI can show it on the originating item's header even after the operator has moved on.
- **Accuracy:** the Cue clock is the output's reported position (`GetPosition`), never the reader's `CurrentTime` (which jitters up to 28 ms with the buffers). G0 measured the output position running ahead of the heard sound by a per-PC amount: +87 ms on the church PC, +1 ms on the development PC. **Decided (owner, C4.1): no latency offset.** 87 ms is under the ~125 ms people notice and fine for lyrics, so there is no measurement and no setting (AUD-018 note). Output: `WasapiPlayer`, shared mode, 50 ms (clean on the church PC; 100 ms broke down once there).
- **Fade and volume (C10.3):** stop, the `StopAudio` Action, an operator change of item and Stop presenting all fade out over 1.5 s (AUD-022); a track playing to Trim End fades over its last 0.5 s. Engine decides whether to fade (`AudioController.FadeOut`), and the track counts as stopped as soon as the fade begins (no Cues, a late end ignored); a new start cuts a fade. `NAudioPlayer` holds the lengths, with `GainProvider` (volume × fade ramp) and `TrimmedProvider` (Trim End and its fade). Each song has a volume, 0-100%, turn down only (AUD-023), stored in its Audio Track.
- **Reader (G0):** `Mp3FileReader`, which seeks exactly (0.0 ms) on the church's VBR files. `MediaFoundationReader` is off by up to 960 ms on them and isn't used. The readers place the same sound 11 ms apart and Cues are stored as file time, so the reader is fixed for good (AUD-005). After some seeks `Mp3FileReader` returns 50-70 ms of silence before the right audio, so the player primes the reader after a seek (`PrimedReader`). Audio is streamed, never decoded wholesale into RAM.

### 6.6 CCLI and mode

`ServiceMode` has no effect except on CCLI logging (MODE-003). It lives in the **Service state file** `service-state/{id}.json` (LIB-013, D-10; its own folder, because the Service repository loads every `.json` file in `services/`), together with check dismissals. The presentation session writes that file directly, so they never collide with an open Service draft or trigger the LIB-006 overwrite prompt. The last write wins. `StartPresenting(service, mode)` writes the Mode (MODE-005), and `SetMode` (Rehearse → Live while presenting, MODE-002) writes the switch.

Logging is best effort (C6.1, DEC-011): no dialogs and no safety nets. `UsageLogRecorder` (Engine, beside `ServiceStateRecorder`) watches the session: while presenting in Live it builds the Service's log (`UsageLogRules`, Domain) on each state change and writes `logs/ccli/{serviceId}.json` atomically only when the content differs from its last write, replacing any prior file for that Service (CCLI-010, CCLI-013). A failed write is logged and never stops presenting. The log holds every found Show of every Kind in Service order (Show References and Show Copies; a copy's entry carries its origin Show's Id, C10.4), each with a `Reportable` flag (not public domain, with a CCLI number; CCLI-002, CCLI-011). The CSV export (`UsageCsv`, Domain) reads all log files in a date range, keeps the reportable entries and groups by CCLI number, counting distinct Services (CCLI-020).

The Catalog's usage figures (CAT-009, C10.4) come from the same logs: `UsageStatistics.Figures` (Domain) gives each Show its Last used (latest Service date) and Times used (distinct Services dated from a year before today, `IClock`), counting every entry. The Catalog reads all logs on a background task each time it opens and writes the count and time to app.log; `UsageLogRecorder.Saved` updates an open Catalog with this computer's own Live logs. Logs synced from another computer show at the next opening. No index or cache file.

### 6.7 Pre-service check (CHK)

`ServiceCheck` (Engine, `Check/`) runs a list of `ICheckRule`s (one per CHK-001 bullet) over the Service plus the resolved models of its displayable slides (Skipped slides aren't checked) and returns `CheckWarning(rule, target, message, itemId?, slideId?)`. There is no severity: every row is a warning. Rules are independent, so adding one is trivial. Anything WPF or OS-bound comes in as plain inputs from the App, so Engine stays free of WPF: an overflow function (the App passes `TextLayout`, SLD-028), a media-exists function, the Library problems (LIB-009) and whether the Output is full screen on a second display (LIVE-002). Dismissals are stored in the Service state file (LIB-013), keyed by rule and a stable target text, and hidden until Show again. It never blocks (DEC-012). The check runs on demand from the Home screen's check panel and once after presenting starts (CHK-004, at Background priority after the first slide is shown); it isn't re-run on every edit. The zero-delay loop rule builds a small graph of "slide X, when displayed (or entered from another Show) with no delay, goes to slide Y" and reports any cycle (C6.2 decision 7).

---

## 7. Rendering

### 7.1 Layered renderer (FUT-003)

```
OutputWindow
 └─ CanvasHost (letterboxed to canvas aspect, SLD-002)
     ├─ Layer 0: Background    (image or solid color, + future: video)
     ├─ Layer 1: Text          (static text, pre-rendered; Picture Boxes drawn first, under the text)
     ├─ Layer 2: Live text     (timer digits; small, updated per tick)
     └─ Layer 3: Screen state  (Black / Logo overlay)
```

As built (`OutputStage`), layers 0-2 belong to a **slide group**, one per displayed slide: there are two groups for Cut and crossfade, and on the Output a third that holds the next slide unseen at opacity 0, so a fade needn't upload it first (C2.2 decision 9, kept in C9.2b). A crossfade fades one whole group over the other, so a Timer fades with its slide. Layer 3 is one overlay shared by all groups. The Previews use the same `OutputStage`, without the resident group, scaled down in a `Viewbox`.

Picture Boxes (SLD-030, SLD-033) are drawn into layer 1 below every Text Box, each decoded at its box's size, so Clear hides them with the text (C3.1M decision 2). Clear (LIVE-011) hides layers 1 and 2 and keeps layer 0, so the background must be available on its own (see §7.2). Logo with no logo set is the Black overlay (LIVE-012). When not presenting, the Output window is hidden and its stage holds the Black overlay (LIVE-018).

The same `SlideRenderer` builds this visual for the Output, the editor canvas, the operator Preview, and thumbnails, each at its own scale. This is the "one renderer" rule (SLD-026).

### 7.2 Why it's fast on weak hardware

- **Pre-render, don't lay out on the hot path.** For the current, next, and previous slides, the renderer produces frozen bitmaps at output resolution: layer 0 (background) and layer 1 (text) as **two separate bitmaps**, so Clear can show the background alone. Backgrounds are shared by many slides and de-duplicate in the image cache. Showing a slide is then a bitmap swap, which is the <100 ms path (PLT-006). Memory: 1440×900×4 B ≈ 5 MB per bitmap. The window (`PreRenderWindow`) is 3 slides × 2 layers, shared by the Output and the Previews; the outgoing frames during a crossfade and an unpredicted jump add a few more, so about 40 MB worst case, less when backgrounds are shared. Targets of Action jumps (`GoToItem`) aren't predicted (LIVE-008) and render on demand. C9.2a measured a 234 MB working-set peak over 15 minutes at 1440×900 on the development PC.
- **Crossfade = opacity animation between two slide groups.** Each group holds that slide's background, text, and live text (layer 2), so a Timer fades with its slide. This is composited by WPF's render thread and is cheap on integrated graphics. No pixel-shader effects. **G0:** on the church PC a 300 ms fade shows about 15 of 18 frames (6 dropped per fade, longest gap about 33 ms), and the owner judged it smooth on the monitor and the projector, so crossfade stays. The resident next slide (§7.1) cut the drops to 0.2 per fade on average on the development PC (C9.2a) and is kept (C9.2b). Cut remains (LIVE-031).
- **Thumbnails** for the operator and editor lists (LIVE-004) fit 160×100 (about 64 KB each), rendered on the render thread and kept in a byte-capped cache (16 MB). A 200-slide Service is about 13 MB.
- **Pictures for programs** (`SlidePictures`, REM-014, C11.4b) fit 160×100 or 320×200. The small one starts from the thumbnail. They are JPEGs of about 5 and 10 KB, made only when asked for, in a 4 MB cache. One is made at a time, so at most one small job is ahead of the Output's on the render thread. Asking for all of them at every move left slide changes and fades as they were on the development PC (C11.4b).
- **No `DropShadowEffect` or `BlurEffect` on anything the compositor redraws.** They can fall back to software. The text outline (SLD-025a, C10.5) is geometry: each paragraph's `BuildGeometry` stroked outside the letters, then the text drawn on top. The shadow (SLD-025, C3.1c) is a `DropShadowEffect` used only at pre-render, baked into the text bitmap by `RenderTargetBitmap`, so a fade or a cut costs nothing more. Both are measured on the church PC (C9.2).
- **Text via `FormattedText` or `GlyphRun`** into a `DrawingVisual`, not via a `FlowDocument` tree. Lighter, and deterministic.
- Set `RenderOptions.BitmapScalingMode` and `TextOptions` appropriately for projector output (grayscale antialiasing reads better on projectors than ClearType).

### 7.3 Image pipeline (SLD-007)

- On import, the original is **copied into the Library** (LIB-003).
- The first time an image is needed at a size, `ImageCache` decodes the original straight to that size (turned upright per EXIF) and writes the **downscaled copy** to `%LOCALAPPDATA%\ChurchSlides\cache\images\`, named by `(content hash, width, height)`. It is made lazily, when first rendered, not at import. A new output size makes new copies. Content hashes are kept per run, keyed by file length and write time, so each image is hashed once per start (STATUS Follow-up: persist them if the first pass is slow). The startup sweep keeps the folder under 300 MB (`CacheSweep`, C9.2a).
- Later requests decode only the small copy (frozen). An LRU capped at 48 MB keeps recently used images. Many slides share one Template background, so the cache de-duplicates naturally.
- Full-resolution originals are never held in memory during presentation.
- Missing files resolve to a solid dark fallback and a flag for the check (LIB-011).

### 7.4 Timer smoothness (TMR-010, PLT-007)

Timer tokens are laid out as **live text slots** in Layer 2:

- Layout reserves the width of the widest value (`-0:00:00`) and draws each character centered in a **fixed-width cell**, with the value right-aligned in the cells, so the digits keep their places as the TMR-009 format drops leading parts (`m:ss`, and `0:ss` below a minute). Needed for Segoe UI, whose digits differ in width (25 px at 144 px); most other common fonts have tabular figures.
- On each tick only the affected live slot's `DrawingVisual` is redrawn (a few glyphs). Layers 0 and 1 are untouched, and transitions ignore ticks (LIVE-032). On the church PC: redraw 1.8 ms on average, no second skipped or doubled in 12 minutes, each value on screen within 37 ms of its second, and no effect on fades.
- Warning color applies to the slot when remaining ≤ threshold (TMR-006).
- A Timer token stands alone in its Text Box (TMR-009, Q-A3), so the static text layer never needs a hole for it.

### 7.5 Output display handling

- Enumerate monitors via `EnumDisplayMonitors` (P/Invoke), identify the chosen one (stable device name), and position a borderless, topmost window to the monitor's exact **pixel** bounds. Per-monitor DPI v2 avoids scaling surprises.
- If it's unavailable: resizable window on the primary display while presenting, plus a notice on Home from startup (LIVE-002). Display hot-plug (`SystemEvents.DisplaySettingsChanged`) re-evaluates, and an open Settings window's display list follows (`Composition.DisplaysChanged`, LIVE-001).
- `SetThreadExecutionState` prevents sleep and screen blank while presenting.

---

## 8. Editing

### 8.1 Draft-and-commit (SAFE-001/002)

- Opening an object for editing clones it into a **draft**. Edits only touch the draft. **Save** writes it to the Library through the concurrency check. Closing with changes prompts Save / Discard / Cancel.
- Drafts autosave to `%LOCALAPPDATA%\ChurchSlides\drafts\` every 30 s and on focus loss. This never writes into the Library, so Drive never sees half-edited files.
- At startup, a Home notice names any drafts left that differ from their Library object; each editor offers its own draft when opened (SAFE-004, C9.1).
- Shows (C2.3c): `Engine.ShowEditSession` holds the draft, the file stamp and the draft store. The 30 s run from the first change not yet autosaved, a Show back to its saved state has its draft removed, and a restored draft keeps the stamp it was made from, so saving it over a file changed since gives Reload / Save as copy. Our own saves go into `LoadedLibrary` through `Composition.ApplySavedShow`, because the watcher doesn't report them (LIVE-040).
- Services (C2.5): the session logic is one generic `Engine.EditSession<T>`; `ShowEditSession` and `ServiceEditSession` differ only in Save as copy. The App's `EditorFlows` holds the found-draft, Save and close flows both editors share.
- Editing a Service item's slides (C2.5c, SVC-022): the Show Editor works on an `IShowEditTarget`. `CatalogShowTarget` wraps a `ShowEditSession`; `ServiceShowCopyTarget` writes each change straight into the Service Editor's draft (forking a reference into a Show Copy on the first change, with the item, slide and Text Box Ids kept), so there is one draft and one Save per Service. While a copy editor is open the Service Editor's Undo is off and that item can't be removed, reset or reverted; on closing, its changes become one Service undo step. Reload and Save as copy close the copy editors.

### 8.2 Undo/redo (SAFE-003)

- Structural edits (slide add/move/delete, box move, metadata) use a **snapshot (memento) stack**. A Show serialises to a few KB, so 50+ snapshots are trivial, and it's far simpler than per-operation inverse commands.
- Typing is coalesced into one undo step per pause.
- **Decision D-2, as built:** WPF `RichTextBox` has its own undo stack, which would conflict with the app-level stack. `SlideTextEditor` turns it off (`IsUndoEnabled = false`), Ctrl+Z / Ctrl+Y go to the editor's `UndoHistory` (Domain), and snapshots are taken on typing pauses, holding the whole Show plus the slide, box and caret offsets (§8.4). The Show Editor, Service Editor and Template Editor use the same snapshot stack; each user action is one undo step.
### 8.3 Conflict protection (LIB-005..007, DEC-014)

- **Atomic save:** write `{id}.json.saving` then replace via `File.Replace`/move, retrying on `IOException` (Drive may briefly hold a file open). `.saving` files are ignored when loading.
- **Overwrite check:** each loaded object remembers `(lastWriteTime, SHA-256)`. On save, re-check the disk: only a different hash counts as a change (a sync tool re-stamping the file does not), identical content is not rewritten, and a file from a newer schema is never touched. If changed, offer **Reload** or **Save as copy** (LIB-006, AS-08).
- **Watcher:** `FileSystemWatcher` events are debounced and coalesced per path, since Drive produces bursts and temp files. A file is reloaded only if it's not being edited, our own saves are ignored by hash, and the Catalog and search index are updated incrementally (LIB-007, CAT-005).
- **Conflict copies:** files named like sync conflicts or with duplicate `Id`s are listed in a "Library problems" panel, not loaded (LIB-009).
- **Schema:** each file has `SchemaVersion`. Older files migrate in memory via a chain of small migrators over `JsonNode`. A newer file is never written: it can still be presented when it can be read, and an editor shows a message instead of opening it (LIB-004). Current versions (`SchemaVersions`, Domain): Show 2, Service 5, Template 1, Service Template 5, Category list 1, `library.json` 3, Service state 2, usage log 2, Bible 1. Steps since version 1: C5.1c moved Timers into `library.json` (Service, Service Template, `library.json` to 2); C7.2 added the Scripture Item label and dropped verses per slide (Service, Service Template to 3); C10.1 kept a Show Reference's `ShowTitle`, written on every save so a missing Show can be named (SVC-026), and removed `LogPromptDeclined` from the Service state; C10.2 added a Slide's chosen title color (`labelColor`, SHOW-009) and an Audio Track's `volume` below 1 (AUD-023), each written only when set (Service and Service Template step too because they hold whole Shows); C10.4 logs every Show with a `Reportable` flag (usage log 2); C10.9 added `standardFonts` (`library.json` 3). A version-1.0.0 PC therefore can't save Settings once a 1.1.0 PC has saved `library.json`. C11.2d removed the never-used CCLI reporting period from `library.json` without a step: nothing wrote it, and unknown names are ignored on reading.

### 8.4 Rich-text editing (SLD-021/022, TPL-024)

- The slide editor shows a WPF `RichTextBox` per Text Box (inside the same WYSIWYG canvas the renderer draws). When a box is selected for typing, the control is overlaid on the box. Otherwise the renderer's output is shown, so what you see always matches the Output.
- Converters `RichText ⇄ FlowDocument` are written once and unit-tested round-trip. Tokens appear as non-editable "chips": **tagged, shaded runs** that the editor keeps atomic (caret steps over, Backspace and Delete remove whole, a repair step after each change). Chosen at G0: inline UI containers change line heights, so the editor stops matching the Output, and they fail typing after a token. The C0.3 quirk list is in `docs/archive/STATUS-1.1.0.md`.
- Line width (D-4, settled in C2.3b): the spike's "5 px narrower" was the control's own side padding on a new document (5 px each side), not a text difference. With the document's `PagePadding` sides set to 0, a `RichTextBox` exactly as wide as the box breaks lines where the renderer does: every sample and 100 random hymn-line documents agreed at three font sizes and three canvas scales. No widening and no second renderer.
- Typing goes through the control. Toolbar formatting, paste and token insertion go through the model (`RichTextEdit.Format`/`Splice`) and reload the document, so the control's formatting quirks can't reach what is stored.
- Range formatting is stored as run properties. Template defaults apply only where a run leaves a property unset (TPL-024). "Clear formatting" removes run properties (TPL-025).
- Overflow detection uses `FormattedText` measurement against the box geometry (SLD-028).
- The canvas (C2.3c) is the renderer's picture of the slide, resolved with no Service (Variables as markup, VAR-003), with the edited box's text left out and the editor laid over that box. It is re-rendered on each typing pause, not each keystroke. The editor's undo history snapshots the whole Show plus the slide, box and caret offsets.

**This is the highest-risk UI area** (WPF `RichTextBox` has quirks around fonts, paste, and caret behavior). It was the first thing the spike validated (S3, `docs/archive/SPIKE-RESULTS.md`).

---

## 9. Library, search, and local data

### 9.1 Storage layout

As in the FRD §5. One additional rule: IDs are in the file contents and the filename (`{id}.json`), and the contents win if they disagree (a copied file then reads as a duplicate-ID conflict, LIB-009).

Machine-local, never synced (LIB-008), under `%LOCALAPPDATA%\ChurchSlides\`:

```
settings.json        library path, output display (C2.6); remote on/off, port, token (C8.1), App password (C11.4); projector names and ports (C11.5); last chosen Bible (C7.2)
cache\images\        downscaled copies of Library images, per size (§7.3); swept to 300 MB at startup
cache\bibles\        parsed Bible indexes: {id}.verses (one verse per line), {id}.index.json (C7.1)
cache\waveforms\     one 2,000-byte peak file per song (C5.2g); swept to 50 MB at startup
drafts\              autosaved drafts
logs\app.log         diagnostics (SAFE-006)
last-session.json    last Service + slide, and the "running" flag cleared on a clean exit (SAFE-005, C9.1a)
```

There is no search index file: the index is rebuilt in memory at every start (§9.2).

### 9.2 Search (CAT)

- In-memory index (`CatalogSearch`, Storage) filled from the loaded Shows during startup, on the UI thread (§4.3), then incrementally corrected on every Library change (our own saves and the watcher's). No snapshot file until startup is measured to be slow (C1.4 decision 10). Each entry holds a normalised (lowercase, accent-stripped) title, optional CCLI number, slide text and the Show's tags. `SearchQuery.Tag` keeps Shows with that tag (ignoring case and accents); the search text never matches tags, and `Tags()` lists the Catalog's tags in use (CAT-008, C10.2).
- Search-as-you-type is a linear scan over a few thousand short strings. That runs in a millisecond or two, with no need for an inverted index. Title hits rank above lyric hits (CAT-004).
- One `ICatalogSearch` is used by the Catalog, "add to Service", and "fill Placeholder" (CAT-006), the last with Category/Kind filters pre-applied.
- Memory: lyrics for 2,000 Songs is only a few MB.
- The Catalog's list adds Last used and Times used columns from the usage logs (ARCH 6.6), and sorts by Title, Kind, Category, Last used or Times used; a third click on a header goes back to the search ranking (CAT-009, C10.4). The Service Editor's search has neither.

### 9.3 Scripture (SCR)

- `System.Xml.Linq` parse on import, streamed a book at a time (`XmlReader` + `XElement.ReadFrom`), then a compact per-Bible index (book → chapter → byte offset and verse numbers) cached locally. Bible text is loaded on demand when a passage is generated, not held resident. The cache is rebuilt when missing, damaged, of an old format, or when the Library XML's SHA-256 differs (C7.1).
- Verse text keeps everything inside `VERS` except `NOTE` and `XREF`; whitespace collapses; empty verses are dropped (C7.1).
- A Bible's display name and abbreviation are a Library object, `bibles/{id}.json`, beside the original XML (C7.1).
- Our own English book table (names, abbreviations, unique prefixes) plus the Bible's own `bname`/`bsname` feeds the reference parser (`Jn`, `1 Cor`, `Ps 23`, `Rom 8:28,31-39`, `John 3:16; Rom 5:8`). Built in-house, no third-party parser (C7.1).
- A Scripture Item generates ordinary Service-local slides (SCR-008) through the normal Template pipeline, with `reference` as a named Template Box. "Regenerate" rebuilds them after a warning.
- Generation **splits to fit** (SCR-017..020, owner 2026-12-06): whole verses fill each slide's text box at the Template's font and size; a verse too long alone breaks at a sentence, clause or word; slides are balanced; each semicolon segment starts a slide. The Engine stays free of WPF, so the App passes in the renderer's text measurement as a function, as it already does for the pre-service check's overflow rule (`CheckInput.Overflowing`).
- C7.2a: `ScriptureGenerator` (Engine) packs units (whole verses, or pieces of a verse too long alone, cut after the longest fitting prefix ending at `. ! ?`, else `; : ,`, else a word) greedily to get the slide count, then picks the split into that many fitting slides whose longest slide in characters is shortest. Fit is asked of the verse box alone. Verse numbers are runs at 0.6 × the verse box's size before each verse (no superscript). Slide text goes through `ScriptureText.ForSlide` (Scripture): a single-bracket span loses its brackets unless it is two or more capital letters (the NKJV's supplied words go, the ESV's notes stay), and a space is added after `. ! ? : ;` when a letter follows. Each slide is labelled with its own reference (`ReferenceText`), which with ` (ESV)` is also its reference line.
- A Scripture Item has an optional label and shows as a Placeholder while its reference is empty (SCR-021). The label in `ScriptureSpec` (with `VersesPerSlide` dropped) was the C7.2 schema step (§8.3).
- C7.3 (SCR-022): **Insert Scripture** in the Show Editor uses the same generator against the host Show. `ScriptureGenerator.Slides(…, host, slideTemplate)` fits each slide resolved inside the host with `slideTemplate` as its override, and every slide carries it; `Generate` (Scripture Items) is its Show plus `Slides(…, show, null)`. `ScriptureInsertion` (Engine) takes the override from the Scripture Category's default Template, only while that Template exists; otherwise none, and the slides fit what a blank slide resolves to in the host. The lookup chain (Bible, cache, parse) and its error texts are shared with `ScriptureItems.Regenerate`. Inserted slides are ordinary slides: no link back to the reference, no Regenerate.
- The generated Show is in the built-in **Scripture Category** (CAT-010, D-11), whose ID is a fixed constant in `Domain` so both machines agree. Its default Template is the default Scripture Template, so Template resolution has no special case. `categories.json` gains the Scripture Category on first load if it's missing. Deleting it is refused.

---

## 10. Phone remote (REM)

- `Remote` assembly, started only when enabled in local settings. Kestrel on a configurable port serves one embedded static page (plain HTML/CSS/JS, no framework) and a few endpoints.
- **Transport:** `POST /api/next`, `/api/previous`, `/api/screen/{normal|black|clear|logo}` (`SetScreen`) and `/api/goto` (`GoToSlide`, the Slides screen, REM-011) map to `ICommandApi` with `Origin = Operator`. `GET /api/events` is a **Server-Sent Events** stream pushing a `state` event (Show title, slide n of m, slide title and text, next title and text, mode, screen state) within the 300 ms goal (REM-007), and an `outline` event (every Show's slides as text, each card with its Slide title color as `color`, `#RRGGBB` or left out when neutral, drawn as the card's outline; C10.2, SHOW-009) when it changes. Engine `RemoteView` builds both from the snapshot. Details: docs/archive/plans/C8.1.md. SSE is simpler than WebSockets for one-way push and reconnects automatically.
- **Security:** random token in the URL, exchanged for a cookie. Middleware rejects non-private source IPs (REM-004). There are no endpoints for content, mode, or Services (REM-009, DEC-019).
- **Programs (REM-012 to REM-014; C11.4):** `AppApi` serves `/api/app/state`, `/slides`, `/next` and `/previous` to a program such as Sermon Prompter (`docs/APP-API.md`). The App password (HTTP Basic, empty user name) opens only these paths and the phone's cookie only the others; with no password set they answer 401. There is no event stream: the state and the slides are ready-made strings. A move answers with the state after it: `IRemoteCommands.Settled` completes behind the command on the UI thread. `revision` (`RemoteOutlineCache`) changes when the outline is built again, so a program knows when to get the slides again. `/slides/{item}/{slide}/small.jpg` and `medium.jpg` go through `IRemotePictures`: the slide is looked up on the UI thread, behind the operator's input, and drawn on the render thread (§7.2). The `ETag` is a hash of the JPEG, so an unchanged picture is a 304.
- Commands are posted to the UI thread via the dispatcher (`RemoteControl`, §4.1), and state is read from the immutable snapshot. Kestrel never touches editable objects. A command that throws answers 500 and is logged (C9.1b).
- `RemoteControl` (App) loads ASP.NET only while the remote is on, and starts or stops the host when Settings ▸ This computer changes.
- The operator UI shows the URL and a QR code. A first-run note covers the Windows firewall prompt (REM-010).
- Cost note: loading the ASP.NET Core shared framework adds tens of MB once started. Since REM is off by default and SHOULD priority, that cost is only paid when used, and PLT-005 is measured both with and without the remote on.

---

## 10a. Projectors (PRJ; C11.5)

- **`IProjector`** (Engine) sets what is wanted (`SetPower`, `SetBlank`, `Test`) and returns at once; `Status` follows, raised on the projector's own thread. `ProjectorLink` (Projectors) works towards the last wish, not through a queue, and drops a wish once it has come true, so a change by the projector's own remote is shown and not undone.
- **`ProjectorLink.Step`** does the next piece of work and returns how long to wait. The thread only loops over it, so the tests step it on a fake clock against `FakeProjector` (echo, refusals, silence, slow power, an unplugged adapter).
- **Protocol** (`InFocusProtocol`, every time in one place): 9600 8N1, 2 ms between characters; `(PWR?)` then `(BLK?)` every 10 s; `(BSS3)` before `(BLK1)`, so blank is black; nothing is sent for 10 s after a power command, then the state is asked every 2 s, for 60 s at most. An echoed question means off (Power Saving mode); "?" means refused, tried once more.
- **Failures** become `Problem` with a reason and a log line when the state changes, nothing else (SAFE-006). The port is opened again after 5, 10, then every 30 s. A lost line drops a waiting power command (late, it would surprise) and keeps a blank.
- **`ProjectorControl`** (App, owned by `Composition`) keeps one connection per port to match `settings.json` and raises `StatusChanged` on the UI thread. With no port chosen the `Projectors` assembly isn't loaded until Settings opens. Closing waits 2 s at most; a stuck port ends with the process.
- **`ProjectorDriver`** (Engine, owned by `Composition`) decides what is blank: every projector while Black is on, and any with a Blank of its own. It follows `PresentationSession.StateChanged` after `OutputDriver`, so the Output is black first, and never waits. While Black is off, a projector's own Blank is read from its state, so its remote and a blank left from the last run count too; `IProjector.IsBlankChanging` tells a late answer (or a Test) from such a change. A projector that goes away, a closed Service and closing the app give back a picture that Black took.
- **Home:** `ProjectorsViewModel` has the button's signs, the panel's rows and the notices. The panel is drawn in the window like the Go Live label, not a WPF `Popup`, so it takes no focus and no click from the slides. The button is in the toolbar's right-hand part: the left part is clipped in a narrow window, and a panel in it would be too.

---

## 11. Cross-cutting concerns

- **Mode and Rehearse/Live** affect only CCLI logging (DEC-010). There are no mode checks anywhere else in the code, which makes this easy to enforce by review.
- **Hotkeys** (LIVE-020..022) are handled by one `KeyRouter` attached as a `PreviewKeyDown` handler to both the Home window (`MainWindow`) and the Output window, skipped while a text field or an open drop-down has focus. Keys map through `HotkeyMap` to the operator view-model, which calls `ICommandApi`. A clicker sending PageUp/PageDown/`.`/`B` needs no setup. (Clickers only work while one of our windows has focus. See Q-A5.)
- **Logging:** a small file logger (`FileLog`: one file, renamed to `.1` past its cap, so at most two) at `%LOCALAPPDATA%\ChurchSlides\logs\app.log`. No telemetry, since the app works fully offline (PLT-009). Summary lines rather than per-event lines: one "Startup" line, one "Presenting" line per run, swaps over 100 ms, renders with shadow or outline, usage-figure reads (C9.2a).
- **Configuration:** three tiers. *Library settings* (`library.json`, synced: canvas aspect, CCLI licence, logo, transition, copyright format, default Templates, the Variable list, the Timers, the standard fonts), *machine settings* (`settings.json`, local: Library path, Output display, remote, projectors, last Bible), *per-Service state* (`service-state/{id}.json` in the Library: Mode and check dismissals, D-10, §6.6). Category default Templates live in `categories.json`.
- **Accessibility/simplicity:** few dialogs, no "modes" beyond the FRD's, and sensible defaults for every setting (FRD §0.9).

---

## 12. As-built areas

Areas built after v0.3 that the sections above don't cover. Each follows the same rules: logic in Domain, Storage or Engine, tested headless; the App passes in anything WPF- or OS-bound; long work runs off the UI thread and posts back. The chunk plans hold the detail.

### 12.1 Composition and the app shell

- `App.OnStartup` (§4.3) builds one `Composition` (C2.2), the hand-written root that owns the long-lived objects: `FolderLibrary` and `LoadedLibrary`, `CatalogSearch`, the watcher, `SlideModels`, `RenderThread`, `ImageCache`, `Thumbnails`, `SlidePictures`, `PreRenderWindow`, `OutputStage` and Previews, the presentation session and `OutputDriver`, the recorders (`ServiceStateRecorder`, `UsageLogRecorder`, `LastSessionRecorder`), `SecondTicker`, `ActionWaker`, editor audio and waveforms. A smoke test builds it.
- Every Library change, our own saves and the watcher's alike, goes through `Composition.ApplyChanges`: update the search, clear the model cache, apply settings, refresh the session (LIVE-040), raise `LibraryChanged` for open windows. Editor saves call it themselves because the watcher ignores our own writes (`ApplySavedShow` and the like).
- Screens are thin views over tested view-models: `OperatorViewModel` (Home), `CatalogViewModel`, `ServicesViewModel`, `TemplatesViewModel`, `SettingsViewModel`, and the three editor view-models. `ShowEditors`, `ServiceEditors` and `TemplateEditors` open the windows, keep one per object, and ask to save on close. Prompts go through small interfaces (`IEditorPrompts`, `IOperatorPrompts`, …) so view-models test without dialogs.
- `OutputWindow` is placed by `OutputPlacement` from `Displays` (§7.5); `PresentingPower` holds `SetThreadExecutionState` while presenting.
- One copy runs at a time (`SingleInstance`: a named mutex, and an event the second copy sets to bring the first to the front). The installer uses the same mutex (§12.10).

### 12.2 Recovery and safety (SAFE-004..006, LIB-009; C9.1)

- **Last session:** `LastSessionRecorder` (Engine) writes `last-session.json` (`LastSessionStore`, Storage) when presenting starts and stops, and on slide changes at most every 2 s. A failed write is logged and never stops presenting. A `running` flag set at start and cleared by `Composition.Dispose` tells a crash from a clean exit; after a crash the Service reopens with its slide selected and nothing presented (§4.3).
- **Drafts:** `LeftoverDrafts` (Engine) lists drafts that differ from their Library object (deleted objects left out); Home shows a notice and re-checks when an editor closes. Each editor still offers its own draft when opened (§8.1).
- **Exceptions:** `ErrorGuard` (App) is the UI thread's last guard: logs, marks handled, and shows a Home notice for 60 s. Background parts have their own: the watcher's `Failed` (it looks again next tick), `CuePoller`'s failure callback with a 1 s pause, the render thread's dispatcher guard (a failed render keeps the last frame), the remote's 500 answer.
- **Library problems:** files that couldn't be loaded (unreadable, newer schema, duplicate Ids, sync conflict copies) are listed read-only in the **Library problems (N)** panel with Show in folder. No delete or merge in the app.

### 12.3 Variables (VAR; C3.2)

The Library holds the Variable list once in `library.json` (name, kind Text or Long text, optional choices; VAR-009), edited in Settings ▸ Variables (`VariableListEditing`). Values belong to a Service (`ServiceVariables`), filled on the Service Editor's Variables tab, which lists only Variables the Service's slides use. Long text values keep line breaks (VAR-010). Resolution substitutes values (§5.1 step 4); the Show Editor's canvas shows `{{name}}` because it resolves with no Service (VAR-003). An empty or undefined Variable is a `RenderProblem` the check reports.

### 12.4 Service Templates and Placeholders (SVC-030..035; C3.3, C7.4)

- **Save as Service Template** (`ServiceCopying.ToTemplate`) copies a Service, clears Variable values, and replaces a Service Template of the same name; **New Service** can start from one (`ServiceOperations.CreateFromTemplate`). Both mint new Ids and remap internal references (`IdRemapper`, §5). There is no Service Template editor (owner decision).
- A **Placeholder** (`PlaceholderItem`, `PlaceholderSpec`) has a label and optional Kind and Category filters; the Service Editor's search enters *fill mode* with those filters locked (`ShowSearchViewModel.EnterFill`/`ExitFill`). Filling makes a Show Reference; **Clear to Placeholder** goes back. **New Show for this Service** (`ShowItems.FillWithNewShow`) fills it with a blank Show Copy that exists only in this Service. A Scripture Item with no reference also reads as a Placeholder (SCR-021).

### 12.5 Tags and Slide title colors (CAT-008, SHOW-009; C10.2)

- **Tags** are a Show's free words (`ShowTags`: tidied, spelling kept as first used, sorted). The search has a Tag filter that matches tags only, ignoring case and accents, and lists the tags in use (§9.2).
- **Slide title colors:** a palette of 8 (`SlideTitleColors`), contrast-checked for white text. A slide with no chosen color gets one from its title's first word (Verse, Chorus, Bridge, …); a chosen color is stored as a palette name in `labelColor` and applies to every slide with the same title in that Show. The lists draw titles as colored chips (`TitleChip`), and the remote's cards carry the color (§10). FreeShow group colors map to the nearest palette color (§12.8).

### 12.6 Audio editing and waveforms (AUD-008..012; C4.2, C5.2g)

The Show Editor's Audio tab (`AudioTabViewModel`) edits the track, trim, volume and Cues through `AudioEditing` (Domain) and plays through the editors' own player (§6.5), blocked while the service's audio plays. Space taps a Cue while playing; adding the first Cue clears Skipped marks (SVC-025). `CueTimeline` is one drawn element with a time ruler and the waveform. Peaks (`WaveformPeaks`, Audio: 2,000 slices, streamed, cancellable) are read on a below-normal thread only while the tab is shown and nothing is presenting, and kept in `cache\waveforms\` (`WaveformCache`, keyed by a hash of path, size and write time).

### 12.7 Fonts (SLD-021d/e, CHK-001; C10.9)

Fonts are named in the Library but installed per PC. `library.json` holds a **Standard fonts** list (`LibrarySettings.StandardFonts`, edited on Settings ▸ Library through `FontListEditing`). The font menus (`FontMenu`) list the standard fonts first, marking any not installed here, then every installed font A–Z. `InstalledFonts` (App) reads `Fonts.SystemFontFamilies` once. The pre-service check's `MissingFontRule` gets an installed-font function through `CheckInput.FontInstalled` and warns once per missing font used by drawn text, Timer runs, the copyright box or list markers; the Template Editor marks a missing font under its font box. A missing font still falls back silently in rendering (WPF), which is why the check exists.

### 12.8 Imports (IMP-001..003; C10.7, C10.8)

- **New Show from text** (`ShowText.Parse`, Domain): blank lines split slides; a `[…]` line or a section word (Verse 1, Chorus, …) is a slide title; SongSelect's title line and `CCLI Song #` footer fill the Show's Details. `ShowFactory.FromText` builds the Show, `CatalogOperations.CreateFromText` saves it, and the Catalog's dialog previews it.
- **FreeShow import:** `FreeShowFolder.Read` (Storage) reads a FreeShow data folder (shows, global groups, categories; unreadable files listed); `FreeShowShow.Parse` (Domain) converts one show (active layout order, group names as titles, group colors as title colors, text lines as paragraphs, optional bold and italic, metadata, the FreeShow category as a Tag); `CatalogOperations.Import` (Engine) saves the batch off the UI thread with progress, skipping titles already in the Catalog, and reports. The import window stays open and can't close mid-import.
- Imports write ordinary Shows through the normal save path, so they must never produce a bad color or a file the editors couldn't (STATUS, C2.1a note).

### 12.9 Unused media (LIB-012; C10.6)

`MediaReferences` (Domain) lists every media path an object uses (backgrounds, Picture Boxes, audio, the logo, the Shows inside Show Copies and Scripture Items). `MediaFiles.List` (Storage) lists the files under `media/`. `UnusedMedia.Find` (Engine) reads every Library object file fresh, conflict copies, `library.json` and every draft on this computer included; if any file can't be read, it finds nothing rather than risk a wrong list. Settings ▸ Library ▸ **Clean up…** scans off the UI thread, shows a tick list, and moves the ticked files to the Recycle Bin (`ShellRecycleBin`, `SHFileOperation` with undo), scanning again before and after.

### 12.10 Packaging and release (PLT-001, PLT-009; C9.3, C9.6)

- `scripts/publish.ps1` publishes the App self-contained for win-x64 with ReadyToRun composite for x86-64-v1 (§2), then makes a zip (`Read me first.txt` plus a `ChurchSlides` folder) and, when Inno Setup 6 is installed, a setup file beside it. `-Check` imitates the old CPU (`DOTNET_EnableSSE42=0`) to count methods compiled at startup.
- `installer/ChurchSlides.iss`: per-user (no admin) into `%LOCALAPPDATA%\Programs\ChurchSlides`, a fixed AppId so a new version updates in place (the folder is emptied first), Start menu and optional desktop shortcut, the single-instance mutex as `AppMutex`, so setup asks for a running copy to be closed first (it never closes it itself). Uninstall keeps `%LOCALAPPDATA%\ChurchSlides` and the Library.
- One version for every assembly (`<Version>` in `Directory.Build.props`, plus the commit hash), logged at start and shown in Settings ▸ This computer (`AppVersion`). The app icon is drawn from XAML (`scripts/make-icon.ps1`).
- **User guide (HLP-001..003; C11.1):** the App csproj runs `tools/ChurchSlides.HelpBuild` after Build (into `$(OutDir)help`, incremental on `docs/user/**`) and after Publish (into `$(PublishDir)help`), so `dotnet run`, the zip and the installer all carry the guide with no change to `publish.ps1` or the `.iss`. The page header shows `$(Version)`. Pages use relative links only, so they work from `file://` in any folder. A broken guide (front matter, `contents.yml` against the files, links, anchors, `see-also`, images, index *see* entries) fails the build and `dotnet test` (`RealGuideTests`).
- **Search and writing checks (C11.1b):** the build also writes `search-data.js` (one global: each word's topics with the weight of its best field: title, index entries and `index-see.yml` words, summary, body), which `search.js` reads in the page header; it's a script because `fetch` doesn't work on `file://`. Writing checks (USER-DOCS-PLAN 9.6) fail the build: headings per topic type, a one-sentence summary under 25 words, words to avoid, British spellings, and **bold** phrases not in `docs/user-work/UI-LABELS.md` or `bold-allow.txt`; long sentences, long tasks and no `see-also` are notes. A skeleton topic (body only "This page is being written.") skips the heading checks and notes. `--kit` regenerates `GUIDE-MAP.md` and `UI-LABELS.md` (XAML labels per screen, a hand list of labels made in code, the FRD section 3 glossary and screen names); `KitFilesTests` fails when the committed copies are stale. `--report` prints the skeletons and the done MUST/SHOULD requirements no topic `covers`.
- **Help and F1:** **Help** on Home opens `help/index.html` in the default browser (nothing embedded, PLT-004). F1 is WPF's `ApplicationCommands.Help`, bound once for every `Window` in `App.OnStartup`; `HelpTopics` maps the window type to its page and adds the selected tab's `HelpTopics.Anchor`. Windows drops a `#anchor` from a `file:` URL, so `HelpOpener` writes a redirect page to `cache\help-open.html` and opens that. A missing guide shows one message with the folder and the online copy. A test checks every F1 target exists in the built guide.

---

## 13. Testing

- **Headless first.** Domain, Storage, Scripture and Engine are tested test-first with xUnit, fake `IClock` and fake audio, so a whole Service morning runs in milliseconds. Test names carry the requirement ID (CLAUDE.md rule 3). One test project per assembly.
- **Architecture tests** (`DependencyRuleTests`) enforce the dependency rule and keep WPF, Windows-only APIs and ASP.NET out of the headless assemblies.
- **Rendering:** golden PNGs in `tests/ChurchSlides.Rendering.Tests/Golden/`, drawn headlessly by `RenderHarness` (`RenderTargetBitmap` always renders in software, so no graphics card dependence) and compared with small per-pixel and share-of-pixels tolerances. `CHURCHSLIDES_UPDATE_GOLDEN=1` rewrites them for a by-eye check; a failure writes `name.actual.png`.
- **App:** view-models are unit tested with fake prompts; windows get smoke tests (open, render off-screen, close) and leak tests (C9.2a). Some tests use real keyboard focus or the clipboard and are occasionally flaky (STATUS Known issues).
- **Acceptance:** `ChurchSlides.Acceptance.Tests` runs AS scenarios headless on the test sample (AS-01, AS-02, AS-05); AS-07 runs in the Engine tests; `docs/TRACEABILITY.md` maps every AS to its tests. Hardware-bound checks are owner checklists in `docs/checklists/`.
- **Two samples (C11.6):** `StarterLibrary` (`Storage/Samples`) is what **Create sample Library** writes, with no problems in it. `SampleLibrary` (`tests/ChurchSlides.TestSample`, not shipped) is test data with planted problems.
- **Opt-in runs**, skipped unless an environment variable is set: `GuidePictures` (`CHURCHSLIDES_PICTURES`, run by `scripts/pictures.ps1`, takes the guide's pictures), `BaselineRun` (`CHURCHSLIDES_BASELINE`, presents the sample for N minutes and logs figures) and `FreeShowDryRun` (`CHURCHSLIDES_FREESHOW`, converts a real FreeShow folder without saving).
- `scripts/check.ps1` (build with warnings as errors, then every test) runs before each commit.

---

## 14. Decisions (confirmed 2026-11-23)

All recommendations in the table below were accepted.

| ID | Decision | Recommendation | Alternative |
|---|---|---|---|
| D-1 | Output on the main UI thread | Yes. Add a global exception handler and fault guards. | Separate UI thread or process for Output (more isolation, more complexity) |
| D-2 | Undo strategy | App-level snapshot stack, disable `RichTextBox` undo | Per-operation inverse commands (more code) |
| D-3 | Store rich text as our own JSON model, not XAML | Yes | Store `FlowDocument` XAML (less code, locks files to WPF, bigger files) |
| D-4 | Text rendering | `FormattedText` into `DrawingVisual`, with `FlowDocument` for the editor only | `FlowDocument` for Output too (simpler, heavier, less predictable) |
| D-5 | Search | Plain in-memory scan | Embedded search engine (overkill at this size) |
| D-6 | Packaging | Self-contained x64 + ReadyToRun (as built: composite for x86-64-v1, C9.3a; installer and zip, C9.6) | Framework-dependent (small download, needs runtime installed) |
| D-7 | Kestrel for the remote | Yes, lazy-loaded | `HttpListener` (lighter, but URL-ACL and firewall issues without admin rights) |
| D-8 | `ServiceItem` as a sealed class hierarchy with a JSON discriminator | Yes | Single record with nullable fields (as in the FRD sketch) |
| D-9 | .NET 10 LTS rather than 8 | Yes (see §2) | .NET 8 (end of support Nov 2026) |
| D-10 | Mode, check dismissals, and the CCLI-016 answer in a separate Service state file (LIB-013) | Yes. CCLI-016 was withdrawn in C6.1 and its field removed in C10.1, so the file holds the Mode and check dismissals | Keep them in the Service file (conflicts with open drafts and with the other machine's edits) |
| D-11 | Built-in Scripture Category with a fixed ID replaces the "default Scripture Template" Library setting (CAT-010) | Yes | Scripture Shows without a Category, plus a special case in Template resolution |
| D-12 | Fixed event order on slide and item changes (ACT-005/006), owned by `PresentationSession` | Yes | Unordered events (audio and Action ordering bugs) |
| D-13 | Operator screen controls toggle, Action screen commands set, plus `Normal` (ACT-026..028, ACT-033) | Yes | Actions toggle like the operator controls |

---

## 15. Gaps and questions found in the FRD

**Resolutions (2026-11-23).** The original questions are in `docs/archive/ARCHITECTURE-history.md` (A.3).

| ID | Resolution |
|---|---|
| Q-A1 | Actions may be attached to **Service Items** (owned by the Service / Service Template), and `GoToSlide` also supports a "within this Show" target. Catalog Shows stay valid in any Service. Needs an FRD amendment to ACT-002. |
| Q-A2 | Fork preserves Slide IDs. Duplicate and Service Template instantiation mint new IDs and remap references via `IdRemapper`. |
| Q-A3 | A timer token is a **standalone** element in its Text Box (not mid-sentence). Simplest and flicker-proof. |
| Q-A4 | Reversed (owner, 2026-12-06): Scripture generation splits to fit, measuring text with the renderer (SCR-017, §9.3). The pre-service check still flags overflow on the presenting machine. Was: no fit estimation, rely on the check. |
| Q-A5 | No global keyboard hook. Clickers work while one of our windows has focus. |
| Q-A6 | FRD §0 point 6 should say Section 23. Done (FRD v0.2). |
| Q-A7 | **Option 3.** Operator-initiated change to a different item stops audio. Actions and Cues don't. See §6.5. A persistent audio indicator with a Stop button is always visible in the operator UI. |

Open questions in the FRD (v0.5): none. Q-001 and Q-007 were resolved on their defaults (owner, 2026-12-07); Q-002 to Q-006 and Q-008 to Q-012 earlier.

---

## 16. Top risks

Status as of release 1.1.0 (2026-12-10). The owner decided to release before the church visit and treat church findings as post-release fixes (STATUS, 2026-12-10), so `docs/checklists/RELEASE.md` part 3 is where the open items get checked.

| Risk | Impact | Mitigation | Status |
|---|---|---|---|
| WPF `RichTextBox` quirks, or editor and renderer visual mismatch | Editing feels wrong, WYSIWYG breaks (SLD-026) | Own text model; tagged-run chips; model-side formatting and paste (§8.4) | Mitigated: line breaks agree with zero side padding (C2.3b). Typing feel on the church PC not yet checked (S3-4) |
| Crossfade stutters on integrated graphics | LIVE-030 unmet | Bitmap-opacity groups, resident next slide (§7.1, §7.2); Cut-only fallback | 0.2 dropped frames per fade on the development PC (C9.2a); church check at first use |
| Cue accuracy (output latency, VBR MP3 seeking) | AS-03 fails | `Mp3FileReader` (exact seeks), output position (§6.5) | Accepted: no latency offset (owner, C4.1); about 87 ms early at the church |
| Memory over 300 MB | PLT-005 fails | Bounded bitmap and image caches, on-disk downscaled images, small pre-render window | 234 MB peak at 1440×900 on the development PC (C9.2a); church figure at first use |
| Slow cold start from the church PC's hard disk | 15-25 s to the first window after a restart | ReadyToRun composite for x86-64-v1 (C9.3a) | Accepted (S7-1, C9.3b): `Read me first.txt` says to start a minute or two early. The church's Startup line confirms r2r (STATUS Follow-ups) |
| Drive sync bursts, partial files, or locks | Spurious reloads, failed saves | Debounced watcher, hash comparison, retrying atomic writes, ignore `.saving`, Library problems panel (§8.3, C9.1b) | Built; a file held open by a sync tool reads as a problem until its next event (Follow-up) |
| Slide pre-rendering stalls the UI thread | Late Cues (AUD-018), sluggish hotkeys | Dedicated STA render thread (§4.1) | Built (C2.1b) |
| Default audio device switches to the projector's HDMI | Song stops or plays through the projector | Default-device stream routing; device-change end reason and notice (§6.5) | Not yet checked on hardware (church checklist) |
| Church PC runs Windows 10, which no longer gets security updates | Unpatched PC opens a LAN port for the remote | S8 passed; remote off by default | Accepted (C8.1 plan); the remote's first-time note warns |
| Golden-image render tests differ across machines | Flaky tests | Render with a fixed font set, compare with a small tolerance | No golden flakiness recorded; the known flaky tests are keyboard-focus and clipboard tests (STATUS Known issues) |
| Scope creep from comparable apps | Complexity | FRD §2 and §22 are treated as fences | Ongoing; Phase 10 was the owner's reviewed additions (FRD v0.5) |

---

## 17. Next steps

Every chunk to C11.5 is done (release 1.3.0). What's left is outside the code: the church check (`docs/checklists/RELEASE.md` part 3) and the user guide. `docs/STATUS.md` is the list. Revise this document when a post-release fix changes the design.
