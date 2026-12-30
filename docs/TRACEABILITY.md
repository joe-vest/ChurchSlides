# Traceability

Every FRD requirement with its status at the current release. Tests carry the ID with an underscore (CLAUDE.md rule 3), so `grep -r AUD_018 tests` finds them; "No test named for it" marks the requirements no test names (usually ones only a person or the church PC can check). The history of each requirement (which chunk did what) is in `docs/archive/TRACEABILITY-1.1.0.md`.

Statuses: **done** (built, and tested unless the note says otherwise), **met** (a design constraint the architecture satisfies), **not built** (owner decided to keep it off; may come later), **withdrawn** (dropped; the ID isn't reused), **in progress** (part of an open chunk). When a change adds or alters a requirement, add or update its row in the same commit.

At 1.1.0: 279 done, 5 met, 6 not built, 7 withdrawn. Since then: HLP-001..003 added (C11.1a), done; LIB-004 reworded (C11.2d), done; REM-012 and REM-013 added (C11.4a), done; REM-014 added (C11.4b), done; PRJ-001 to PRJ-005 added (C11.5a), done (C11.5b).

| ID | Priority | Status | Note |
|---|---|---|---|
| PLT-001 | MUST | done |  |
| PLT-002 | MUST | done | Church PC figures: RELEASE part 3. |
| PLT-003 | MUST | done | No test named for it. |
| PLT-004 | MUST NOT | met | No browser engine is referenced (check the package list when adding one). |
| PLT-005 | SHOULD | done | Church PC figure: RELEASE part 3 (234 MB peak on the development PC). |
| PLT-006 | SHOULD | done | Church PC figure: RELEASE part 3. |
| PLT-007 | MUST | done | Church PC check: RELEASE part 3. |
| PLT-008 | MUST | done | No test named for it. |
| PLT-009 | MUST | done | No test named for it. |
| LIB-001 | MUST | done |  |
| LIB-002 | MUST | done |  |
| LIB-003 | MUST | done |  |
| LIB-004 | MUST | done | Reworded in C11.2d (FRD 0.7) to what the app does: a newer file is presented but never changed, and an editor shows a message instead of opening. |
| LIB-005 | MUST | done |  |
| LIB-006 | MUST | done |  |
| LIB-007 | MUST | done |  |
| LIB-008 | MUST | done | C11.3b: the Show Editor's Slide pane, open or closed, is kept in `settings.json` (`slidePaneOpen`). C11.4a: so is the App password (`remoteAppPassword`). C11.5a: so are the projectors (`projector1`, `projector2`) |
| LIB-009 | SHOULD | done |  |
| LIB-010 | MUST | done | The sample Library offered with it: StarterLibraryTests (C11.6a). |
| LIB-011 | SHOULD | done |  |
| LIB-012 | SHOULD | done |  |
| CAT-001 | MUST | done |  |
| CAT-002 | MUST | done |  |
| CAT-003 | MUST | done |  |
| CAT-004 | SHOULD | done |  |
| CAT-005 | MUST | done |  |
| CAT-006 | MUST | done |  |
| CAT-007 | MUST | done |  |
| CAT-008 | SHOULD | done |  |
| CAT-009 | SHOULD | done |  |
| SHOW-001 | MUST | done |  |
| SHOW-002 | MUST | done |  |
| SHOW-003 | MUST | done |  |
| SHOW-004 | MUST | done |  |
| SHOW-005 | MUST | done |  |
| SHOW-006 | MUST | done | No test named for it. |
| SHOW-007 | MUST | done | No test named for it. |
| SLD-001 | MUST | done |  |
| SLD-002 | MUST | done |  |
| SLD-003 | MUST | done |  |
| SLD-004 | SHOULD | done |  |
| SLD-005 | MUST | done |  |
| SLD-006 | MUST | done |  |
| SLD-007 | MUST | done |  |
| SLD-008 | SHOULD | done |  |
| SLD-009 | MUST | done | No test named for it. |
| SLD-020 | MUST | done | C11.3c: Add Text Box as a toolbar symbol; Delete box on the right-click menu and the Delete key with the box selected by its frame |
| SLD-021 | MUST | done |  |
| SLD-021a | SHOULD | done |  |
| SLD-021b | SHOULD | done |  |
| SLD-021c | SHOULD | done |  |
| SLD-021d | SHOULD | done |  |
| SLD-021e | SHOULD | done |  |
| SLD-022 | MUST | done | No test named for it. |
| SLD-023 | SHOULD | done | C11.3b: Align, Vertical and Line spacing as symbol drop-downs (`BoxSettingChoices`); the Show Editor's first entry names the Template's value |
| SLD-024 | SHOULD | done |  |
| SLD-025 | SHOULD | done |  |
| SLD-025a | SHOULD | done |  |
| SLD-026 | MUST | done |  |
| SLD-027 | MUST | done |  |
| SLD-028 | SHOULD | done |  |
| SLD-029 | COULD | not built | Kept off (owner, 2026-12-07) |
| SLD-030 | SHOULD | done |  |
| SLD-031 | SHOULD | done | **Add picture…** asks with its own title, "Choose a picture" (C11.2c) |
| SLD-032 | SHOULD | done | C11.3c: moved by the frame, resized by eight handles (`BoxHandles`, `BoxDrag`), Shift on a corner keeps the shape; Delete and the right-click menu delete it |
| SLD-033 | SHOULD | done |  |
| TPL-001 | MUST | done |  |
| TPL-002 | MUST | done |  |
| TPL-003 | MUST | done |  |
| TPL-010 | MUST | done |  |
| TPL-011 | COULD | not built | Kept off (owner, 2026-12-07): fork the Show for a special Service |
| TPL-012 | MUST | done |  |
| TPL-013 | MUST | done |  |
| TPL-020 | MUST | done | No test named for it. |
| TPL-021 | MUST | done |  |
| TPL-022 | MUST | done |  |
| TPL-023 | MUST | done | C11.3c: Detach and Reattach on the box's right-click menu; moving or resizing a bound box asks to detach (`IEditorPrompts.AskDetachOnMove`), Detach and the move as one undo step |
| TPL-024 | MUST | done |  |
| TPL-025 | SHOULD | done |  |
| TPL-026 | MUST | done |  |
| TPL-027 | MUST | done |  |
| VAR-001 | MUST | done |  |
| VAR-002 | MUST | done |  |
| VAR-003 | MUST | done |  |
| VAR-004 | MUST | done |  |
| VAR-005 | MUST | done |  |
| VAR-006 | MUST | done |  |
| VAR-007 | SHOULD | done |  |
| VAR-008 | MUST NOT | done |  |
| VAR-009 | SHOULD | done |  |
| VAR-010 | SHOULD | done |  |
| SVC-001 | MUST | done |  |
| SVC-002 | MUST | done |  |
| SVC-003 | MUST | done |  |
| SVC-004 | MUST | done |  |
| SVC-005 | SHOULD | done |  |
| SVC-020 | MUST | done |  |
| SVC-021 | MUST | done |  |
| SVC-022 | MUST | done |  |
| SVC-023 | MUST | done |  |
| SVC-024 | SHOULD | done |  |
| SVC-025 | MUST | done |  |
| SVC-026 | MUST | done |  |
| SVC-030 | MUST | done |  |
| SVC-031 | MUST | done |  |
| SVC-032 | MUST | done |  |
| SVC-033 | SHOULD | done |  |
| SVC-034 | MUST | done |  |
| SVC-035 | MUST | done |  |
| SVC-036 | MUST | done |  |
| AUD-001 | MUST | done |  |
| AUD-002 | MUST | done |  |
| AUD-003 | MUST | done |  |
| AUD-004 | MUST | done |  |
| AUD-005 | MUST | done |  |
| AUD-006 | MUST | done |  |
| AUD-007 | MUST | done |  |
| AUD-008 | MUST | done |  |
| AUD-009 | MUST | done |  |
| AUD-010 | MUST | done |  |
| AUD-011 | MUST | done |  |
| AUD-012 | SHOULD | done |  |
| AUD-013 | MUST | done |  |
| AUD-014 | MUST | done |  |
| AUD-015 | MUST | done |  |
| AUD-016 | MUST | done |  |
| AUD-017 | MUST | done |  |
| AUD-018 | MUST | done | No latency offset (owner, C4.1); by ear at church, RELEASE part 3. |
| AUD-019 | SHOULD | done |  |
| AUD-020 | MUST | done |  |
| TMR-001 | MUST | done |  |
| TMR-002 | MUST | done |  |
| TMR-003 | MUST | done | No test named for it. |
| TMR-004 | MUST | done |  |
| TMR-005 | MUST | done |  |
| TMR-006 | MUST | done |  |
| TMR-007 | MUST | done |  |
| TMR-008 | MUST | done |  |
| TMR-009 | MUST | done |  |
| TMR-010 | MUST | done |  |
| TMR-011 | MUST | done |  |
| TMR-012 | MUST | done | The **Timers** tab's hint under a Timer not started by display names the Start Timer Action (C11.2c) |
| TMR-013 | MUST | done |  |
| TMR-014 | MUST | done |  |
| TMR-015 | COULD | not built | Kept off (owner, 2026-12-07); the default format changes instead (TMR-009, C10.1) |
| TMR-016 | MUST | done |  |
| ACT-001 | MUST | done |  |
| ACT-002 | MUST | done |  |
| ACT-003 | MUST | done |  |
| ACT-004 | MUST | done |  |
| ACT-010 | MUST | done |  |
| ACT-011 | MUST | done |  |
| ACT-012 | MUST | done |  |
| ACT-013 | MUST | done |  |
| ACT-014 | MUST | done |  |
| ACT-015 | MUST | done |  |
| ACT-016 | SHOULD | done |  |
| ACT-020 | MUST | done |  |
| ACT-021 | MUST | done |  |
| ACT-022 | MUST | done |  |
| ACT-023 | MUST | done |  |
| ACT-024 | MUST | done |  |
| ACT-025 | MUST | done |  |
| ACT-026 | MUST | done |  |
| ACT-027 | MUST | done |  |
| ACT-028 | MUST | done |  |
| ACT-029 | MUST | done |  |
| ACT-030 | MUST | done |  |
| ACT-031 | MUST | done |  |
| ACT-032 | MUST | done |  |
| ACT-040 | MUST | done |  |
| ACT-041 | MUST | done |  |
| ACT-042 | MUST | done |  |
| ACT-043 | SHOULD | done |  |
| ACT-044 | MUST NOT | done | No test named for it. |
| MODE-001 | MUST | done |  |
| MODE-002 | MUST | done |  |
| MODE-003 | MUST | done |  |
| MODE-004 | MUST | done | No test named for it. |
| CCLI-001 | MUST | done |  |
| CCLI-002 | MUST | done | No test named for it. |
| CCLI-003 | MUST | done |  |
| CCLI-004 | MUST | done | Marking a box that slides use asks first (C11.2b) |
| CCLI-005 | MUST | done | No test named for it. |
| CCLI-010 | MUST | done |  |
| CCLI-011 | MUST | done |  |
| CCLI-012 | MUST | done |  |
| CCLI-013 | MUST | done |  |
| CCLI-014 | MUST | done |  |
| CCLI-015 | MUST | done |  |
| CCLI-016 | WITHDRAWN | withdrawn | owner, 2026-12-06, C6.1 plan |
| CCLI-017 | WITHDRAWN | withdrawn | owner, 2026-12-06, C6.1 plan |
| CCLI-020 | MUST | done |  |
| CCLI-021 | WITHDRAWN | withdrawn | owner, 2026-12-06, C6.3 plan: Q-005 resolved, CCLI-020 columns kept |
| CCLI-022 | WITHDRAWN | withdrawn | owner, 2026-12-06, C6.1 plan. Its unused `library.json` fields were removed in C11.2d. |
| CCLI-023 | WITHDRAWN | withdrawn | owner, 2026-12-06, C6.1 plan |
| CCLI-024 | MUST NOT | done | No test named for it. |
| LIVE-001 | MUST | done |  |
| LIVE-002 | MUST | done |  |
| LIVE-003 | MUST | done | No test named for it. |
| LIVE-004 | MUST | done |  |
| LIVE-005 | MUST | done |  |
| LIVE-006 | MUST | done |  |
| LIVE-007 | MUST | done |  |
| LIVE-008 | MUST | done |  |
| LIVE-009 | MUST | done |  |
| LIVE-016 | MUST | done |  |
| LIVE-010 | MUST | done |  |
| LIVE-011 | MUST | done |  |
| LIVE-012 | MUST | done |  |
| LIVE-013 | MUST | done |  |
| LIVE-014 | MUST | done |  |
| LIVE-015 | MUST NOT | done | No test named for it. |
| LIVE-020 | MUST | done |  |
| LIVE-021 | MUST | done |  |
| LIVE-022 | MUST | done |  |
| LIVE-023 | COULD | not built | Kept off (owner, 2026-12-07) |
| LIVE-030 | MUST | done |  |
| LIVE-031 | MUST | done |  |
| LIVE-032 | MUST | done |  |
| LIVE-033 | MUST NOT | done |  |
| LIVE-040 | SHOULD | done |  |
| REM-001 | SHOULD | done | No test named for it. |
| REM-002 | SHOULD | done |  |
| REM-003 | SHOULD | done |  |
| REM-004 | SHOULD | done |  |
| REM-005 | SHOULD | done |  |
| REM-006 | SHOULD | done |  |
| REM-007 | SHOULD | done |  |
| REM-008 | SHOULD | done | No test named for it. |
| REM-009 | MUST NOT | done |  |
| REM-010 | SHOULD | done |  |
| REM-011 | SHOULD | done |  |
| REM-012 | SHOULD | done | C11.4a. `docs/APP-API.md` |
| REM-013 | SHOULD | done | C11.4a. `docs/APP-API.md` |
| REM-014 | SHOULD | done | C11.4b. `docs/APP-API.md` |
| SCR-001 | MUST | done |  |
| SCR-002 | MUST | done |  |
| SCR-003 | MUST | done |  |
| SCR-004 | MUST | done |  |
| SCR-005 | MUST | done |  |
| SCR-006 | MUST | done |  |
| SCR-007 | MUST | done |  |
| SCR-008 | MUST | done |  |
| SCR-009 | MUST | done |  |
| SCR-010 | MUST | done |  |
| SCR-011 | MUST | done |  |
| SCR-012 | MUST | done |  |
| SCR-013 | MUST | done |  |
| SCR-014 | WITHDRAWN | withdrawn | owner, 2026-12-06: replaced by SCR-017 |
| SCR-015 | COULD | not built | Kept off (owner, 2026-12-07) |
| SCR-016 | MUST NOT | done |  |
| SCR-017 | MUST | done |  |
| SCR-018 | MUST | done |  |
| SCR-019 | SHOULD | done |  |
| SCR-020 | MUST | done |  |
| SCR-021 | MUST | done |  |
| SCR-022 | MUST | done |  |
| CHK-001 | MUST | done | Also an unreadable reference whose old slides stay (C11.2b) |
| CHK-002 | MUST | done |  |
| CHK-003 | SHOULD | done |  |
| CHK-004 | SHOULD | done |  |
| SAFE-001 | MUST | done |  |
| SAFE-002 | MUST | done |  |
| SAFE-003 | MUST | done |  |
| SAFE-004 | SHOULD | done |  |
| SAFE-005 | SHOULD | done |  |
| SAFE-006 | MUST | done | A missing audio file is looked for again when the Audio tab is shown or the Show Editor activated (C11.2c) |
| SAFE-007 | MUST NOT | done | No test named for it. |
| IMP-001 | SHOULD | done |  |
| IMP-002 | SHOULD | done |  |
| IMP-003 | SHOULD | done |  |
| IMP-004 | COULD | not built | Kept off (owner, 2026-12-07): done by hand |
| FUT-001 | MUST | met | Media references carry a kind (SLD-009). |
| FUT-002 | MUST | met | `IPlaybackClock` (ARCH 6.5). |
| FUT-003 | MUST | met | Layered `OutputStage` (ARCH 7.1). |
| FUT-004 | SHOULD | met | `ICommandApi` (ARCH 6.1). |
| SHOW-008 | MUST | done |  |
| SVC-027 | MUST | done |  |
| SVC-028 | SHOULD | done |  |
| LIVE-017 | MUST | done |  |
| TPL-014 | MUST | done | A deleted Template shows as "Missing Template" in every Template list (C11.2b) |
| LIB-013 | MUST | done |  |
| CAT-010 | MUST | done |  |
| LIVE-018 | MUST | done |  |
| LIVE-041 | MUST | done |  |
| LIVE-042 | SHOULD | done |  |
| LIVE-043 | SHOULD | done | Also disabled with a reason on a Scripture reading's slides (C11.2a) |
| MODE-005 | MUST | done |  |
| MODE-006 | MUST | done |  |
| MODE-007 | MUST | done |  |
| ACT-005 | MUST | done |  |
| ACT-006 | MUST | done |  |
| ACT-033 | MUST | done |  |
| AUD-021 | MUST | done |  |
| TMR-017 | MUST | done |  |
| CCLI-018 | WITHDRAWN | withdrawn | owner, 2026-12-06, C6.1 plan |
| SHOW-009 | SHOULD | done |  |
| AUD-022 | SHOULD | done |  |
| AUD-023 | SHOULD | done |  |
| HLP-001 | SHOULD | done | C11.1a: the build, Help and shipping. C11.1b: search box, kit files, writing checks, coverage report. C11.2d: an em dash is a writing-check error. |
| HLP-002 | SHOULD | done | Anchors reaching the browser: RELEASE part 2 (church PC's browser). |
| HLP-003 | SHOULD | done |  |
| PRJ-001 | SHOULD | done | C11.5a. The projectors themselves: RELEASE part 3. |
| PRJ-002 | SHOULD | done | C11.5a: state and power in the connection, the state in Settings. C11.5b: the Projectors button, panel and notices on Home. The projectors themselves: RELEASE part 3. |
| PRJ-003 | SHOULD | done | C11.5b: `ProjectorDriver` follows Black. The projectors themselves: RELEASE part 3. |
| PRJ-004 | SHOULD | done | C11.5b: **Blank** and **Show picture** in the panel. The projectors themselves: RELEASE part 3. |
| PRJ-005 | MUST | done | C11.5a: the connection never holds up the app. C11.5b: the Output is told the same with a failing projector. Unplugging a real adapter: RELEASE part 3. |

## Acceptance scenarios (FRD section 25)

| ID | Automated tests | Manual check (docs/checklists/RELEASE.md) |
|---|---|---|
| AS-01 | SundayBuildTests.AS_01_* (the Service from Sunday Morning, Placeholders through the search, Variables, saved and reloaded; the Sermon slot), AS01_ScriptureSlotTests.AS_01_* (Rom 8:28-39 split to fit), SampleLibraryTests.AS_01_*, SundayServiceTests.AS_01_* (C9.4: opened complete from a synced copy of the Library) | home and church PCs with Drive |
| AS-02 | PresentationSessionTests.AS_02_*, SundayServiceTests.AS_02_* (C9.4: Next across the sample Sunday Service) | keyboard, clicker and phone |
| AS-03 | AudioControllerTests.AS_03_*, CompositionTests.AS_03_* | by ear |
| AS-04 | ActionTests.AS_04_*, SampleLibraryTests.AS_04_*, ServiceCopyingTests.AS_04_*, OperatorViewModelTests.AS_04_* | flicker and the jump, by eye |
| AS-05 | TemplateChangeTests.AS_05_*, SlideResolverTests.AS_05_* | on the projector |
| AS-06 | ShowCopyingTests.AS_06_*, ServiceSlideEditingTests.AS_06_*, CompositionTests.AS_06_* | in the Service Editor |
| AS-07 | UsageLogRecorderTests.AS_07_* | with the church's songs |
| AS-08 | WatchingTests.AS_08_* (two Libraries on one folder) | two PCs with Drive |
| AS-09 | BaselineRun (opt-in, development PC: 234 MB peak, p95 0 ms) | the church PC after release (owner, 2026-12-10) |
