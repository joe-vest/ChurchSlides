# Architecture history (to v0.4)

Archived from `docs/ARCHITECTURE.md` (Appendix A) on 2026-12-10, at release 1.1.0. Section references inside (§4.1, §7.2, …) are to ARCHITECTURE.md. Not current design.

### A.1 Spike plan (PLT-008, formerly §12)

The spike is a throwaway WPF app, run on the **actual church machine** *before* feature work. Each item has a pass/fail criterion and we record working set and CPU.

| # | Question | Pass criterion |
|---|---|---|
| S1 | Borderless full-screen Output on the second display at 1440×900, correct pixel size under DPI scaling | Exact bounds, no taskbar, no flicker on show |
| S2 | Crossfade between two image-backed slides rendered to bitmaps | Smooth at 300 ms, CPU stays low, no dropped frames visible. Else Cut-only |
| S3 | Rich-text editing: mixed fonts, sizes, colors, bold/italic, paste, and `RichText ⇄ FlowDocument` round trip. Draw the same content in the `FormattedText` renderer | Editor and renderer agree visually. No corruption on round trip |
| S4 | MP3 trim and seek accuracy, position readout, cue accuracy: compare `Mp3FileReader` vs `MediaFoundationReader`, WaveOut vs WASAPI. Also: Cue latency while the UI thread pre-renders slides, and what happens when the default audio device changes mid-song (plug the projector's HDMI in and out) | Cue fires within 50 ms of audible position, with pre-rendering running. Seek to trim start is accurate on a VBR file. Device change doesn't crash |
| S5 | One-second timer with fixed-cell digits over a background, running for 10+ minutes | No flicker, no neighbour shift, no drift vs wall clock |
| S6 | Memory: 3 Songs, 5 Presentations, backgrounds, the §7.2 pre-render window. Time to pre-render one slide on the UI thread | Working set ≤ 300 MB (PLT-005). Record idle and presenting. Record pre-render time (decides the render thread, §4.1) |
| S7 | Startup time and self-contained ReadyToRun size, with and without Kestrel loaded | Acceptable startup. Record numbers |
| S8 | .NET 10 on the church's Windows 10 build. Record the exact Windows version and whether it still gets updates | Runs, and WPF uses sane rendering tier. The build is on Microsoft's .NET 10 supported-OS list |

The spikes are built as **one program** with a tab per area and an on-screen checklist that records the figures to a file, so G0 needs one visit to the church. Results go into `docs/SPIKE-RESULTS.md`, and the architecture is revised where reality disagrees (especially S2, S3, S4).

**Run on 2026-11-29 (G0): go.** S1, S3, S4 (with `Mp3FileReader`), S5 and S8 pass. S2's frame count misses its criterion, but the owner judged the fade smooth, so crossfade stays. S6 is 4 MB over PLT-005 at its peak. S7 is fine warm (2-3 s) but slow cold (15-25 s), and ReadyToRun is mostly rejected by the CPU. Details and open items in `docs/SPIKE-RESULTS.md`.

### A.2 Original build order (formerly §13)

The order proposed before the work started. The build followed `docs/DEVELOPMENT-PLAN.md` instead (milestones M0 to M10, Templates before audio, then Phase 10 for the owner's additions); `docs/TRACEABILITY.md` maps each requirement and acceptance scenario to its chunk and tests. Kept for the record.

| Phase | Deliverable | Main modules | FRD |
|---|---|---|---|
| 0 | Spike (§A.1) | throwaway | PLT-008 |
| 1 | Library I/O, Shows/Slides with rich text, Output, continuous navigation, hotkeys | Domain, Storage, Rendering, Engine, App | LIB, SHOW, SLD, LIVE |
| 2 | Catalog, search, Services, references, skips, fork | Storage, Engine, App | CAT, SVC-001..026 |
| 3 | Templates, binding, Variables | Domain, Rendering | TPL, VAR |
| 4 | Service Templates, Placeholders | Engine, App | SVC-030..035 |
| 5 | Audio and cue editor | Audio, Engine, App | AUD |
| 6 | Timers and Actions | Engine, Rendering | TMR, ACT |
| 7 | Mode, CCLI, pre-service check | Engine | MODE, CCLI, CHK |
| 8 | Scripture | Scripture | SCR |
| 9 | Phone remote | Remote | REM |
| 10 | Safety polish, transition tuning, optional imports | all | SAFE, IMP |

Acceptance scenarios AS-01..AS-09 become automated integration tests wherever the Engine can run headless (AS-02, 03, 04, 06, 07 are largely Engine-only with a fake clock and fake audio). AS-01, 05, 08, 09 need the real file system or hardware.

### A.3 Questions raised on the FRD (formerly in §15)

Resolutions are in §15.

**Q-A1: Where do loop and jump Actions live? (ACT-002, ACT-022/023, AS-04).**
`GoToItem(itemId)` and `GoToSlide(itemId, slideId)` name a **Service Item ID**, which only exists inside one Service. But AS-04's loop (announcement slides auto-advance, then `GoToItem` back to the first announcement) puts Actions on Slides of a catalog Show. A catalog Show can't know a Service Item's ID. Options:
1. **Item-level Actions.** Allow Actions on a Service Item (a ServiceItem-scoped overlay), so the Service or Service Template owns the "loop back" Action.
2. **Relative targets.** Add `GoToSlide` within the current Show, and `GoToItem` by *relative* or *named* target (for example "first slide of this item", "item labelled Welcome").
3. **Show Copy only.** Loop Actions are only valid on Service-local copies.

I recommend (1) plus the simple "within this Show" form from (2). Actions on catalog Shows then stay valid in any Service. Service Template instantiation also needs the `IdRemapper` for Item IDs (§5).

**Q-A7: Leaving a song with audio playing (refines FRD Q-003, DEC-013).**
DEC-013 says manual navigation never stops audio, which is clearly right for slide moves within the song. When the operator jumps to a *different item* (Next item, clicking another item, an Action's `GoToItem`), options are:
1. Audio keeps playing, cues stop driving slides (FRD default, AUD-017). The operator stops it manually.
2. Item jumps stop audio, slide moves don't.
3. Item jumps stop audio only when initiated by the operator, not by Actions or Cues.
4. Ask the operator (a prompt mid-service is probably bad).

I lean towards (2) or (3) with the stop being explicit in the UI ("Audio stopped"), but this is your call. Related: should the operator UI keep a persistent audio indicator showing which song is playing plus Stop, since the current item may no longer be that song?

**Q-A2: Cross-show Action references on copy.** If the Q-A1 answer is (2) or (3), forking and duplicating must remap slide and item IDs. I've assumed preserving Slide IDs on fork and minting plus remapping on duplicate (§5).

**Q-A3: Timer tokens inside running text (TMR-009/010).** Confirm that a timer token is a **standalone** element in a Text Box, or that mid-sentence use with a fixed-width digit cell is acceptable. The first is simpler and bulletproof.

**Q-A4: Text overflow and Scripture.** With no auto-fit in release 1 (SLD-029), do we want Scripture generation to *estimate* fit and warn, or just rely on the check (CHK-001)?

**Q-A5: Clickers when another application has focus.** LIVE-021 covers our own windows. Do you want an optional global keyboard hook so clickers work while the app isn't focused? It's a small addition, but with some security-software and reliability tradeoffs, so I've left it out.

**Q-A6: FRD housekeeping.** §0 point 6 says open questions are in "Section 18", but they are in Section 23. Not blocking.
