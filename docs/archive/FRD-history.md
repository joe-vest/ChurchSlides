# FRD history (to v0.5)

Archived from `docs/FRD.md` on 2026-12-10, at release 1.1.0. The live FRD keeps a one-line version history; this file holds the full change log and the original build order. Section numbers below are the FRD's.

## 24. Suggested build order (non-normative)

Each phase should produce something usable on the church machine.

1. **Spike (PLT-008):** output window, crossfade, rich text, MP3 position, timer smoothness, RAM figures.
2. **Core render and present:** Library loading and saving (LIB), Shows and Slides with rich text (SHOW, SLD), Output and Preview, continuous navigation (LIVE-001 to LIVE-022).
3. **Catalog and Services:** Categories, search, Services, Show References, skipped slides, forking (CAT, SVC-001 to SVC-026).
4. **Templates and Variables:** resolution order, binding and detaching (TPL, VAR).
5. **Service Templates and Placeholders** (SVC-030 to SVC-035).
6. **Audio and Cues** (AUD).
7. **Timers and Actions** (TMR, ACT).
8. **CCLI** (MODE, CCLI) and **pre-service check** (CHK).
9. **Scripture** (SCR).
10. **Phone remote** (REM).
11. **Safety polish** (SAFE-004, SAFE-005), transitions tuning, and optional import (IMP).

---

---

## 26. Change log

**0.2 (2026-11-23)**
- Product name set to ChurchSlides (Q-010).
- Added DEC-020 and amended DEC-013, AUD-014, AUD-017: audio stops on an operator-initiated change to a different Service Item, not on Actions or Cues (resolves Q-003). AUD-013: always-visible audio indicator with Stop.
- Added LIVE-016 and ACT-031/032: item-level navigation (Next item, Previous item, click an item header). Items and slides stay two visible levels.
- ACT-002/011/012/022: Actions may be attached to Service Items, and `GoToSlide` accepts a target within the current Show, so loops and jumps work from catalog Shows.
- TMR-009: a timer token stands alone in its Text Box.
- Section 0 point 6 now points to Section 23.

**0.3 (2026-11-23)**
- Skipping: catalog Skipped marks as a per-Service default (SHOW-008, SVC-027, SVC-028), clarified SVC-021 and SVC-025, and LIVE-017 (skipped slides display when clicked).
- C1.2a: Text Box keeps its Template Box name when detached (TPL-023, section 4 sketch). TPL-014 (resolution never fails, built-in fallback Template, case-insensitive box names). CCLI-004 clarified: first/last displayed slide, no punctuation clean-up. Slide gets `SkippedByDefault` in the section 4 sketch.
- C1.2b: a Show Copy keeps the item's skip list and remembered Placeholder. Forking keeps the Service Item ID and every Slide and Text Box ID, and gives the local Show a new Show ID. Duplicating a Service starts it in Rehearse mode. A catalog Skipped mark is ignored for Shows with audio cues.
- Document review (owner decisions of 2026-11-23):
  - Starting to present: DEC-021, MODE-005, LIVE-009 (Go Live / Rehearse buttons set the Mode; clicking a slide when not presenting only selects it). LIVE-018: Output is black when not presenting. Resolves Q-009.
  - Navigation: Q-004 resolved (LIVE-014). LIVE-006: items with no displayable slide are passed over. LIVE-041: current slide or item removed mid-presentation. LIVE-011: Clear hides all text. LIVE-012: no logo shows black.
  - Actions: ACT-005 order of events on a slide or item change, ACT-006 order across levels. ACT-013/014: `SlideDisplayed` and `SlideEnded` allowed on a Service Item, and re-clicking the current slide doesn't fire `SlideDisplayed`. ACT-026..028 set the screen state (not toggles), new ACT-033 `Normal`. ACT-004: cancellation of Service-level delays and on stop. ACT-016 clarified. ACT-040: the loop guard pauses Actions for the current item only. ACT-002: all item references remapped.
  - Audio: AUD-021 (`StartAudio` only at the Show's first displayable slide), AUD-013 Restart from another item, AUD-016 "already playing" means the same Show. SVC-025: a Service's skip list is ignored once the Show has Cues.
  - Timers: TMR-001 naming rules, TMR-012 starting an Expired Timer restarts it, TMR-017 Timer state isn't saved.
  - Storage: LIB-013 Service state file (Mode, check dismissals, CCLI-016 answer).
  - Scripture: CAT-010 built-in Scripture Category, which replaces the Library setting in SCR-013 (SCR-008 updated).
  - Services: SVC-005 and SVC-030 define Save as Service Template and Scripture Item stubs.
  - CCLI: CCLI-010 Cancel doesn't stop the close, CCLI-018 crash safety net. Q-008 resolved by CCLI-002.
  - CHK-001: more checks. "Placeholder" now means only the Service Item kind (VAR-003, LIB-011 reworded). New open questions Q-011 and Q-012.
- Plan review (2026-11-23): the Service state file moves to its own folder `service-state/` (LIB-013). TMR-009: Timer tokens not standing alone are reported. TMR-006: no warning color means no change, new Timers default to red.
- Owner, 2026-11-24 (during C0.4b): TMR-009's default Timer format drops leading zero parts (`1:05:09`, `12:00`, `9:59`, `:59`), with digits keeping their places. TMR-005 example and TMR-015 options updated to match.
- Owner, 2026-12-01 (C2.5 plan): Q-002 resolved, SVC-022 unchanged (prompt, catalog edit the default).
- Owner, 2026-12-01 (C2.6 plan): Q-012 resolved, SLD-004 is a warning only (no rescaling of box fractions).

**0.4 (2026-12-01)**
- Owner, 2026-12-01: Picture Boxes added as section 7.4 (SLD-030 to SLD-033, SHOULD), glossary term Picture Box (`SlidePictureBox`), section 22 trimmed to match. Always drawn below Text Boxes (no z-order); Templates can have them too (SLD-033). To be built in chunk C3.1M.
- C3.1L (owner, plan agreed 2026-12-01): SLD-024 raised from COULD to SHOULD and reworded (lists and indent over ranges of paragraphs, look from the Template defaults). New SLD-021a SHOULD: underline as range formatting.
- C3.1 (owner, plan agreed 2026-12-01): SLD-025 split. The drop shadow per Template Box is SLD-025 (raised to SHOULD, built in C3.1c); the text outline stays COULD as SLD-025a.
- Owner, C2.7: a slide's label is called **Slide title**, as in the editors (DEC-002, glossary, section 4 sketch, SHOW-002, AUD-009, LIVE-004, REM-006, IMP-001, IMP-003). Meaning unchanged; the code and file name stays `Label`. Placeholder labels keep "label".
- C3.2 (owner, plan agreed 2026-12-01): DEC-009 note and VAR-008 reworded: values stay per Service, the Library keeps a list of Variable names with a kind and choices (new VAR-009), section 22 "Global Variables" becomes "Global Variable values". New VAR-010 (Long text Variables with line breaks) and SLD-021b (Shift+Enter line break within a paragraph). VAR-007: Tab moves between values.
- C3.3 (owner, plan agreed 2026-12-01): VAR-004 note and SVC-005 additions: Save as Service Template clears Variable values (the app makes no defaults) and leaves out Show Copies whose catalog Show no longer exists, telling the user first.
- Owner, 2026-12-02 (after the C3.3 checklist): SVC-002 adds a blank slide for one Service only (a Show Copy with no origin). New Service presets the very next Sunday, a week ahead on a Sunday (SVC-003, no wording change). The operator window's item buttons show ◀◀ and ▶▶ (LIVE-016, no wording change).
- Owner, 2026-12-01 (after C3.2b): new SHOULD requirements, not yet given a chunk: SLD-021c (larger and smaller buttons beside the font size), LIVE-042 (right-click a slide in the operator window: Edit…), LIVE-043 (right-click a slide in the operator window: Skip or Include). Planned as chunk C3.4, after C3.3.
- Owner, 2026-12-02 (C3.4 plan): LIVE-042 reworded. Edit… opens the Service editor at the item and then the slide editor at the slide (was: "without going through the Service editor"). The point was no extra clicks, not no window. The Service editor stays open.
- C4.1 (owner, plan agreed 2026-12-02): AUD-018 note added. Cues use the output's reported position with no latency offset; at the church that is about 87 ms before the sound is heard, under the ~125 ms people notice. Listen for it at G4.
- C5.1c (owner, plan agreed 2026-12-02, after trying C5.1b): Timers are defined once for the Library, not per Service. TMR-001 reworded; DEC-017, the glossary (Service, Service Template, Timer) and the data model updated. Timer state stays per presentation (TMR-017).
- C5.2g (owner, plan agreed 2026-12-04, after trying the Audio tab): AUD-012 raised from COULD to SHOULD and reworded: waveform and a time ruler on the timeline.
- C5.2d (owner, plan agreed 2026-12-04): UI wording. The UI says Show (or Placeholder), never "item"; code and files keep `ServiceItem`. Glossary (Show, Service Item, new "UI wording" paragraph), DEC-020 labels, ACT-023/031/032 UI names, ACT-040 notice, LIVE-016 and AS-04 wording. No behavior change.
- C5.2f (owner, plan agreed 2026-12-04): screen names. Section 3 gets a "Screens" table (Home, Catalog, Categories, Services, Templates, Settings, Show Editor, Service Editor, Template Editor, Output) with each title bar; requirement text says "Home screen", "Show Editor", "Service Editor", "Template Editor". No behavior change.
- C5.2h (owner, plan agreed 2026-12-04): MODE-006 (ending Live takes a second click on Go Live within 10 s) and MODE-007 (closing the app while Live asks first) added. Rehearse unchanged.
- C6.1 (owner, plan agreed 2026-12-06): best-effort CCLI reporting. DEC-011 and CCLI-010: the log is written while Live (at Go Live, and again when its content changes), with no summary dialog. MODE-002: only Rehearse → Live switches mid-presentation; leaving Live goes through MODE-006. MODE-003 and LIB-013 reworded to match. CCLI-016 (log-as-live question), CCLI-017 (Usage Log viewer), CCLI-018 (crash safety net), CCLI-022 and CCLI-023 (reporting period and banners) withdrawn. AS-07 reworded.
- C6.2 (owner, plan agreed 2026-12-06): CHK-001: slides marked Skipped in the Service aren't checked; the display warning covers any Output that isn't full screen on a second display (no display besides the primary, or the chosen one missing); the Scripture checks come with C7. CHK-004: the summary is the Home screen's check panel opening after the first slide is shown.
- C6.3 (owner, plan agreed 2026-12-06): Q-005 resolved on its default. The CSV keeps the CCLI-020 columns and CCLI-021 is withdrawn. The church's licence has no "true-up" obligation.
- C7.1 (owner, plan agreed 2026-12-06): Bible display name and abbreviation in `bibles/{id}.json` (section 5). SCR-003: books outside 1–66 are skipped. SCR-006: chapter ranges, one-chapter books, a bare number after a chapter-crossing range is a verse in the last chapter, semicolon-separated segments across books; English book names plus the Bible's own.
- Scripture (owner, 2026-12-06, discussion after C7.1a): generated slides split to fit instead of a verses-per-slide count (SCR-007 drops it; new SCR-017; SCR-014 withdrawn), long verses split at sentence, clause or word (SCR-018), balanced slides (SCR-019), a new slide at each semicolon segment (SCR-020). A Scripture Item has an optional label and shows as a Placeholder while its reference is empty (SCR-021; SCR-007, SVC-030, glossary Placeholder, UI wording, section 4 sketch). SCR-011 and SCR-012: editing generated slides, and changing the reference, Bible, Template or settings regenerates with a warning. AS-01 fills a Scripture slot from the template. Q-006 resolved: per-slide reference range (SCR-010).
- Scripture in a Show (owner, 2026-12-06, after C7.2b): new SCR-022, Insert Scripture in the Show Editor makes ordinary slides in any Show (one-time, no Regenerate), each with the default Scripture Template as its slide Template override, so sermon slides can mix Scripture and outline in one Show. Scripture Items unchanged, for readings and Service Template slots. Glossary (Scripture Item), SCR-008, SCR-011, SCR-012 and SCR-017 note it. No DEC changed, no schema change.
- Service-only sermon Shows (owner, 2026-12-06, after C7.2b): new SVC-036, a Placeholder can be filled with a new Show for this Service, titled with its label, in its Category, remembering the Placeholder so Save as Service Template keeps the slot. SVC-005 and SVC-031 note it. SVC-002: the "Add blank slide" button is labelled "New Show for this Service". No DEC changed, no schema change.
- C8.1 (owner, plan agreed 2026-12-06): phone remote. REM-005 reworded (Next, Previous and a Screen choice that sets Normal / Black / Clear / Logo; no Next Show / Previous Show). REM-006: header is the Show title and the slide's place in the Show, the next Show's title when it differs, no copyright line, Q-011 resolved (resolved Variables and metadata, Timers by name). New REM-011, the Slides screen. No DEC changed.
- C9.1 (owner, plan agreed 2026-12-07): SAFE-004 reworded (a Home notice names leftover drafts; each editor restores its own; no startup dialog). SAFE-005 reworded (the last Service opens with the last slide selected, not presenting, with no question asked).

**0.5 (2026-12-07)**
- Owner review of everything deferred or out of scope (2026-12-07). Raised from COULD to SHOULD and reworded: LIB-012 (clean up unused media, ticked files to the Recycle Bin), CAT-008 (Tags, no Placeholder filter), CAT-009 (Last used and Times used columns from the usage logs, every Kind, never-used Shows sort last), SLD-025a (text outline per Template Box, like the shadow), IMP-001 and IMP-002 (FreeShow import, with Slide title colors), IMP-003 (New Show from text…). New SHOW-009 (Slide title colors, automatic from the title plus a right-click palette), AUD-022 (fade-out on stop: 1.5 s, 0.5 s at Trim End), AUD-023 (per-song volume, turn down only). AUD-002 and section 22 trimmed to match. CCLI-011, CCLI-014 and CCLI-020: the usage log records every Show with a reportable flag, the report exports only reportable entries; DEC-011 notes it (what is reported is unchanged). TMR-009: `0:59` below a minute and `-0:05` (was `:59`, `-:05`). SVC-026: "Missing show: *title*", the title kept in the Service Item (schema step). LIVE-001: the Settings display list follows display changes. REM-011: slide cards outlined in the Slide title color. Q-001 and Q-007 resolved on their defaults (TPL-027, SHOW-004 lose ASSUMPTION). Glossary Tag and the section 4 sketch updated. Kept off: SLD-029, TPL-011, TMR-015, LIVE-023, SCR-015, IMP-004 and the rest of section 22.
- C10.9 (owner, plan agreed 2026-12-10): new SLD-021d (a Library list of standard fonts, edited in Settings, a missing one marked) and SLD-021e (the font menus list them first and mark missing ones; the Template Editor marks a box font that isn't installed). CHK-001: fonts used by the slides that aren't installed on this computer. library.json schema 3. No DEC changed.
