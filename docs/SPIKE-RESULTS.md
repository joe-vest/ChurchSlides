# Spike results (G0)

Date: 2026-11-29
Source: the spike program (C0.2 to C0.4) run by the owner on the church PC on 2026-11-29. Raw files: `spike/spike-results-2026-11-29.md` (ReadyToRun build: every automatic figure and the checklist) and `spike/spike-results-2026-11-29-plain.md` (plain build: startup only). Both are git-ignored, so they're only on the development PC. The figures that matter are copied below. Pass criteria are the ones proposed in docs/plans/C0.2.md, C0.3.md and C0.4.md.

## Verdict

**Go.** WPF on .NET 10 runs on the church PC with hardware rendering. The architecture stands, with these changes (made in ARCHITECTURE.md v0.3):

1. **Pre-render on the render thread** (ARCH 4.1). This is now required, not optional. A slide takes 45 ms on average to pre-render, and up to 200 ms. On the UI thread that makes Cues 185-202 ms late at p95.
2. **Audio: `Mp3FileReader`, with the output's position minus a per-PC latency offset** (ARCH 6.5). `MediaFoundationReader` seeks up to 960 ms wrong on the church's VBR files. The offset is +87 ms on the church PC and +1 ms on the development PC, so it can't be a constant.
3. **Crossfade stays**, on the owner's eye check, although it misses the frame-count criterion. Each fade drops about 6 of 18 frames, and the owner saw it as smooth on the monitor and the projector.
4. **Tagged-run token chips** in the editor (ARCH 8.4). Container chips change line heights and fail an edit.
5. **The timer's tick loop must wait out early wakes** (ARCH 6.4). Windows woke the timer up to 15 ms early on 9% of ticks.
6. **ReadyToRun gives almost nothing on this CPU** (ARCH 2, D-6). Packaging (C9.3) has to fix or drop it.

Trim (AUD-003) is **kept**: Trim Start seeks exactly with `Mp3FileReader`, and Trim End stops within 10 ms. The owner's note of 2026-11-23 only dropped trim if seeks were inaccurate.

## The church PC (S8)

| Item | Value |
|---|---|
| Windows | Windows 10 Home 22H2, build 19045.6466 (no longer updated) |
| .NET | 10.0.15, self-contained, runs |
| CPU | Pentium E5400, 2 cores, 2.7 GHz. x86-64-v1 only: no SSE3, SSSE3, SSE4, POPCNT or AVX |
| RAM | 6 GB (about 3.4 GB free) |
| Graphics | NVIDIA GeForce 8400 GS, 2015 driver. WPF tier 2 (hardware), pixel shader 3.0, textures to 8192 px |
| Displays | Two 1440×900 at 60 Hz and 100%: primary DISPLAY2 at (0,0), Output DISPLAY1 at (-1440,0), with a VGA splitter to the projector |
| Sound | One output (Realtek speakers) |
| Disk | Hard disk (cold reads are slow, see S7) |

**S8: pass.** Whether the product should accept a Windows 10 PC that no longer gets updates is still the owner's call (ARCH 16). It matters most for the phone remote, which opens a LAN port (C8.1).

## S1 Output window: pass

- The borderless window lands exactly on DISPLAY1: 1440×900 at (-1440,0), client area equal. First frame 27 ms after Show.
- Eyes: all four edge lines visible on the monitor, no taskbar, no flicker (S1-1, S1-3, S1-4).
- **The projector didn't show the 1-pixel edge lines, but did show the corner marks (S1-2).** The splitter or projector probably scales the 1440×900 signal and blurs single-pixel lines away, or crops a few pixels. Slide content is unaffected. Don't put anything that matters in the outermost few pixels. No product change.

## S2 Slides and crossfade: crossfade kept on the eye check

| Figure (1440×900) | Church PC |
|---|---|
| Pre-render one slide | avg 45 ms, p95 147-161 ms, max 199 ms |
| Of which, background decode and placing (when the background changes) | avg 125-138 ms, p95 160-192 ms |
| Of which, text layer | avg 21-33 ms, p95 30-50 ms |
| Cut, input to frame (PLT-006: < 100 ms) | avg 16 ms, p95 31 ms, max 35 ms: **pass** |
| Cut to a slide that wasn't pre-rendered | avg 71 ms, max 196 ms |
| Crossfade 300 ms, pre-render on the render thread | 15.1 of 18 frames, 5.95 dropped per fade, longest interval avg 33 ms, p95 45 ms |
| Crossfade 300 ms, pre-render on the UI thread | 14.1 of 18 frames, 6.0 dropped per fade, longest interval avg 49 ms, p95 147 ms |
| CPU while stepping | avg 6-10%, peaks 56-66% |

- **Measured criterion (under 1 dropped frame per fade): fail.** The fade runs at about 45 frames per second instead of 60.
- **Eyes (S2-1, S2-3): smooth on the monitor and the projector** with the render thread. On the UI thread it was "smooth enough but not as good" (S2-2). The UI-thread runs also show 150 ms hitches (p95 longest interval).
- **Decision:** crossfade stays, with pre-render on the render thread. Cut stays available (LIVE-031). C2.1 tries keeping the next slide's layers resident (on screen at opacity 0) to see whether that cuts the drops.
- On the development PC, fades dropped more frames the longer the gap since the last one. On the church PC the drops are the same whether fades are 0.6 s apart (S2) or 15 s apart (S5): about 6 per fade. So on this PC it's a steady rate, not the gap.
- Eyes: Cut has no noticeable delay (S2-6). Black, Clear and Logo show and hide at once, and Clear keeps the background (S2-7). Text is sharp on the projector, except white text on light backgrounds (S2-4).
- **S2-5 (Fit, Fill and Stretch looked the same): not settled.** The spike's placement code is correct. Only one background was 4:3 (`commun1.jpg`, 929×700). The others are 16:10 like the screen (1440×900, 1586×992, 1920×1200, where all three modes do look the same) or 16:9. The likeliest cause is that a 16:10 image was selected. The product's placement math gets unit tests in C2.1, and the owner checks fit modes by eye at G1.

## S3 Rich text: D-3 and D-4 confirmed, tagged-run chips

| Figure | Church PC | Criterion |
|---|---|---|
| Round trip: 9 samples and 500 random documents, both chip designs | all unchanged | S3-a pass |
| Scripted edits (bold across runs, recolor part of a token, type inside bold, delete across paragraphs, bold two tokens, Clear formatting, chip caret and delete, copy and paste a token, Timer token refused beside text) | all as expected with tagged-run chips; container chips fail "type right after a token" | S3-c pass (tagged-run) |
| Editor and renderer line breaks | same on every sample except the long one (one word wraps early); random hymn lines 12 of 100 differ at the box width, 2 of 100 with the editor 5 px wider | S3-b pass with the allowance |
| Extra editor width needed | 5 px (same as the development PC) | |
| Unset properties stay unset | yes | S3-e pass |
| Renderer per slide (text layer) | avg 14 ms, p95 28 ms | S3-d pass (about 30) |
| Renderer with a geometry outline (SLD-025) | avg 62 ms, p95 168 ms | cost recorded |
| Keystroke to next frame, 200-word box | avg 39 ms, p95 60 ms, max 92 ms | S3-d: avg passes 50 ms, p95 doesn't |
| Undo by snapshot (D-2), caret restored | yes | |

- **Chip design: tagged-run.** Container chips draw 82-98% of pixels differently from the renderer, make lines taller (148 against 119 px) and can wrap a lone Timer token onto two lines. Tagged-run chips match the renderer and pass every scripted edit. They need the guards in the STATUS quirk list (caret, typing beside, repair after each change).
- **Line width:** the allowance is 5 px on both PCs at these sizes. C2.3 still checks whether it grows with font size before choosing between widening the editor and drawing the editor's `FlowDocument`.
- **Outline and shadow (SLD-025, COULD):** 62 ms on average per slide on the render thread. Affordable for pre-render, where it would add to the 45 ms slide. Not decided now: SLD-025 is a COULD, and its chunk decides.
- **Typing:** the measured keystroke time is fine on average but has 60-90 ms peaks. The owner didn't try typing on the church PC (S3-4). Check it by hand when the real editor (C2.3) first runs there.
- **Not done by eye (S3-1 to S3-6).** S3-2, S3-3, S3-5 and S3-6 are covered by the automatic figures above. **S3-1 (paste mode) is still the owner's choice.** It doesn't depend on the PC, so it can be tried on the owner's PC (Word) and in a browser before C2.3 is planned.

## S4 Audio: Mp3FileReader, output position, per-PC offset

Five church songs, all VBR (32-320 kbps, 48 kHz, Xing header), 3:45 to 5:24.

| Figure | `Mp3FileReader` | `MediaFoundationReader` |
|---|---|---|
| Seek error, 12 seeks per file (S4-a: ≤ 20 ms) | **0.0 ms** on every seek | mean 270-520 ms, max 961 ms, both directions |
| Open | 0-2 ms (418 ms for the first file opened, cold disk) | 2-254 ms |
| Seek and play, command to first sound (AUD-010) | avg 118-129 ms, max 184 ms | avg 559-569 ms, max 826 ms |
| Trim Start, first sound heard | 0.0 ms from Trim Start | 529 ms early |
| Trim End, last sound heard (S4-b: ≤ 20 ms) | +0.1 ms (WaveOut), -9.9 ms (WasapiPlayer 50 ms) | 541-551 ms early |
| Decoder offset against the other reader | | +11.0 ms on every file |

- **S4-a: pass with `Mp3FileReader`.** The product uses it, and never `MediaFoundationReader` (ARCH 6.5 had it the other way round). Cues are stored as file time, so the reader is chosen for good (AUD-005).
- **Quirk:** after 1 to 4 of 12 seeks, `Mp3FileReader` returns about 50-70 ms of silence before the right audio. Seen on the development PC too. C4.1 must guard against it.

| Output (with `Mp3FileReader`) | Position − heard, offset | What's left after the offset | Dropouts |
|---|---|---|---|
| WaveOut 100 ms | +86.8 ms | p95 0.1 ms, max 3.3 ms | 0 |
| WasapiPlayer shared 50 ms | +86.7 ms | p95 0.1 ms, max 2.3 ms | 0 |
| WasapiPlayer shared 100 ms | (broken run) | 23 of 83 windows matched, CPU spike to 200% | 4 jumps, 2 capture gaps |

- **S4-b: pass** with WaveOut and with WasapiPlayer 50 ms. The output's position minus a fixed offset tracks the sound within 3.3 ms. The reader's own `CurrentTime` jitters up to 28 ms (WaveOut), so Cues use the output's position.
- **The offset is +87 ms on the church PC and +1 ms on the development PC.** Without it, every Cue fires 87 ms early, outside AUD-018's 50 ms. So the offset is a property of the PC, not a constant. **C4.1 decides how the product gets it:** an automatic measurement (the spike's loopback method, which works but is a fair amount of code) or a machine-local setting calibrated by ear with a Sync check like the spike's. Either way it's local data, not Library data.
- **WasapiPlayer 100 ms failed once** on the church PC, with a CPU spike. It worked on the development PC. Something else on the PC may have hit that run, but there's no reason to take the risk: **C4.1 chooses between WaveOut 100 ms and WasapiPlayer 50 ms.** Both were clean.
- **S4-e: pass.** Playing adds 0.3-2.1 MB working set and about 1-3% CPU.
- Eyes and ears: a song plays cleanly while slides change (S4-1). The Sync flash and click are together (S4-2). Tap playback changes slides where tapped (S4-3). Click-to-seek feels immediate (S4-5).

### Cues while slides pre-render (S4-c)

Twenty Cues 2 s apart, a slide pre-rendered every 500 ms. Lateness runs from the moment the Cue position is heard to the frame *after* the change, so it's an upper bound by up to one frame (17 ms).

| Run | Cue heard to slide shown | Poller to UI thread |
|---|---|---|
| Pre-render on the UI thread, default timer | avg 71 ms, **p95 202 ms**, max 244 ms | p95 164 ms |
| Pre-render on the UI thread, 1 ms timer | avg 73 ms, **p95 185 ms**, max 187 ms | p95 167 ms |
| Pre-render on the render thread, default timer | avg 39 ms, **p95 52.8 ms**, max 62 ms | p95 0.3 ms |
| Pre-render on the render thread, 1 ms timer | avg 36 ms, **p95 53.0 ms**, max 53 ms | p95 0.2 ms |

- **The render thread is required** (ARCH 4.1). On the UI thread, a Cue that lands during a pre-render waits for it.
- With the render thread, p95 is 53 ms against the 50 ms target, and that figure includes up to one extra frame by design. The real lateness is within AUD-018. The owner's Sync and Tap checks agree.
- **`timeBeginPeriod(1)` isn't needed.** It shortens the poller's sleep (11 ms instead of 20 ms) but doesn't change the result.

### Device change (S4-d, S4-4): not tested

The church PC has one sound output, so there was nothing to switch to. The spike logged no device events. Device change is Windows behaviour rather than this PC's, so C4.1 tests it on the development PC. On a later visit, check whether a projector or HDMI device ever appears in the church PC's Sound settings (ARCH 16's original concern).

## S5 Timer: pass

12 minutes, Segoe UI at 144 px, counting down from 11:00, warning at 1:00, then negative, over the church backgrounds. Crossfades every 15 s for the second half.

| Figure | Church PC | Criterion |
|---|---|---|
| Seconds skipped / shown twice (721 ticks) | 0 / 0 | S5-a pass |
| Whole second to the frame showing it | p95 20 ms (no fades), 31 ms (fades); max 37 ms | S5-a pass (≤ 100 ms) |
| Slot redraw per tick | avg 1.8 ms, p95 2.1 ms, max 4.9 ms | S5-b: avg passes, max over 2 ms |
| Timer woke before the whole second | 65 of 721 ticks, by up to 15 ms | the tick loop must wait again |
| Plain 1 s `DispatcherTimer` | 20 ms behind the wall clock after 12 minutes | why ARCH 6.4 re-aligns |
| Fades with the timer | 5.79 dropped per fade against S2's 5.95 | S5-b pass |
| CPU | avg under 1%, peaks 19-30% | |
| Digit width spread at 144 px | Segoe UI 25 px, Georgia 30 px; Arial, Calibri, Verdana, Tahoma, Times New Roman, Consolas 0 | fixed cells needed for Segoe UI |

- Eyes: no flicker on the monitor or the projector (S5-1), digits don't jiggle (S5-2), red from 1:00 and a minus sign after zero (S5-3), readable through the crossfades (S5-4). The TMR-009 format (`m:ss`, then `:ss`, then `-:01`) was on screen.
- The redraw maximum of 4.9 ms on a once-a-second tick costs nothing that matters. S5-b is accepted.
- **C5.1:** `TimerService`'s tick loop takes the value from the due second, and waits again if it wakes early (ARCH 6.4).

## S6 Memory and decode: PLT-005 just over

| Figure | Church PC |
|---|---|
| Idle, after a full GC | working set 134 MB (managed 5 MB) |
| Typical Service loaded (47 slides, 6 backgrounds, thumbnails) | 135 MB |
| While presenting it | **max 304 MB** (PLT-005: ≤ 300 MB) |
| Presenting, after a full GC | 226 MB |
| 47 thumbnails at 160×100 | 429 ms, 2.9 MB |
| Background decode, first / second read | 25-111 ms / 22-96 ms |
| Background decode from a 1440×900 JPEG cache copy | 22-44 ms |

- **PLT-005 is 4 MB over** at the peak. Almost none of it is managed memory (5-6 MB). It's WPF and Direct3D surfaces for the bitmaps, so it goes up and down with the pre-render window. The spike also carries all its test tabs. The product must keep the bitmap window as small as ARCH 7.2 says and measure again at AS-09 (C9.2). C2.1 could also draw the decoded background directly instead of rasterizing it into a second output-size bitmap.
- The cache copy (ARCH 7.3) roughly halves decode time for the larger originals (111 → 22 ms, 106 → 26 ms). Keep it.

## S7 Startup: warm fine, cold slow, ReadyToRun not working

| Launch (after a restart, uptime 5-7 min) | Build | To first frame | Methods compiled at startup |
|---|---|---|---|
| 1st | ReadyToRun | 25.3 s | 3,340 |
| 2nd | ReadyToRun + Kestrel | 4.8 s | 1,949 |
| 3rd | plain | 15.0 s | 2,681 |
| 4th | ReadyToRun | 2.2 s | 1,592 |
| 5th | ReadyToRun + Kestrel | 2.4 s | 1,853 |
| 6th | plain | 2.5 s | 1,997 |

- **Warm: 2.2-2.9 s**, within the 3 s guide. Kestrel adds 0.1-0.3 s warm.
- **Cold: 15-25 s**, against the 10 s guide. The first launch after login read everything from a cold hard disk while Windows was still busy starting up. The order also favoured the later launches, so these figures aren't a fair r2r-against-plain comparison.
- **ReadyToRun code is mostly rejected on this CPU.** The development PC's r2r build compiles about 840 methods at startup; the church PC compiles 1,600-3,300, about as many as the plain build. The likely cause: ReadyToRun code is compiled for newer CPUs (x86-64-v2) by default, and the E5400 is x86-64-v1, so the runtime rejects it and compiles at startup instead.
- **For packaging (C9.3, D-6):** try publishing the ReadyToRun code for x86-64-v1, including the framework (composite ReadyToRun), and check the method count. The development PC can probably imitate the old CPU by switching off those instruction sets in the runtime, and a quick check on the church PC confirms it. If it can't be fixed, plain publishing is as fast and smaller.
- **S7-1 (is startup acceptable?) is still the owner's call.** Until packaging is fixed, open the app a minute or two before the service.

## Open items

| Item | Who | Needed by |
|---|---|---|
| Paste mode from Word and web pages (S3-1) | owner, on any PC | C2.3 plan |
| Is a 15-25 s cold start acceptable, or must packaging fix it (S7-1) | owner | C9.3 |
| Accept a Windows 10 PC with no updates, especially for the remote (S8) | owner | C8.1 |
| Fit, Fill and Stretch by eye on the 4:3 image (S2-5) | owner | G1 |
| Typing feel in the real editor on the church PC (S3-4) | owner | first church run with C2.3 |
| Latency offset: measured automatically or calibrated by ear | C4.1 plan | C4.1 |
| WaveOut 100 ms or WasapiPlayer 50 ms | C4.1 plan | C4.1 |
| Device change mid-song, on the development PC (S4-d) | C4.1 | C4.1, auto-resume at G4 |
| Fewer dropped frames per fade (resident next slide) | C2.1 | C2.1 |
| ReadyToRun for x86-64-v1 | C9.3 | C9.3 |
