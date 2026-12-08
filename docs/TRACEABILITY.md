# Traceability: FRD requirement to chunk

Generated from docs/FRD.md in C0.1. Update the Status column (todo / done / partial) and add code/test pointers as chunks complete. Chunk IDs refer to docs/DEVELOPMENT-PLAN.md.

| ID | Priority | Chunk | Status |
|---|---|---|---|
| PLT-001 | MUST | C0.2-C0.4 | partial (G0: the spike runs on the church's Windows 10 22H2; the product is checked again at C9.4) |
| PLT-002 | MUST | C0.2-C0.4 | partial (G0: the spike runs on the church PC, which has an old GeForce 8400 GS, not integrated graphics; the product is checked again at C9.2; C9.2a: the startup line, StartupTimesTests.PLT_002_*; figures from the church visit in C9.2b) |
| PLT-003 | MUST | C0.2-C0.4 | done (G0: .NET 10 and WPF confirmed on the target machine, docs/SPIKE-RESULTS.md) |
| PLT-004 | MUST NOT | C0.2-C0.4 | todo |
| PLT-005 | SHOULD | C9.2 | partial (C2.1b: byte-capped image and thumbnail caches, ImageCacheTests.PLT_005_*; C2.2b: Output groups release their bitmaps, so only the pre-render window holds slides; measured with a real Service in C9.2; C9.2a: disk cache sweep (CacheSweepTests.PLT_005_*), leak tests (LeakTests.PLT_005_*), working-set peak in the presenting summary (PresentingFiguresTests.PLT_005_*), development-PC baseline (BaselineRun); church figures in C9.2b) |
| PLT-006 | SHOULD | C9.2 | partial (C2.1b: PreRenderWindow holds current, next and previous renders, made on the render thread; C2.2b: OutputStage swaps held bitmaps, newest Show wins, resident next slide, OutputStageTests.PLT_006_*, swap time logged; measured on the Output in C9.2; C9.2a: swap p50/p95/max in the presenting summary, only swaps over 100 ms logged one by one, PresentingFiguresTests.PLT_006_*, CompositionTests.PLT_006_*; church figures in C9.2b) |
| PLT-007 | MUST | C9.2 | partial (C5.1b: Timer slots redrawn alone; C9.2a: the slowest Timer redraw in the presenting summary, PresentingFiguresTests.PLT_007_*; by eye at church, docs/checklists/C9.2.md, C9.2b) |
| PLT-008 | MUST | C0.2-C0.4 | done (G0, 2026-11-29: docs/SPIKE-RESULTS.md) |
| PLT-009 | MUST | C0.2-C0.4 | todo |
| LIB-001 | MUST | C1.3 | done (C1.3b: LocalSettings.LibraryPath; C2.6b: Settings, This computer tab, SettingsViewModelTests.LIB_001_*) |
| LIB-002 | MUST | C1.3 | done |
| LIB-003 | MUST | C1.3 | partial (types, file format, no absolute paths in saved files; C2.6a: MediaFiles.Import copies into media/, MediaFilesTests.LIB_003_*; C2.6b: the logo is copied in at Save, SettingsViewModelTests.LIB_003_*; C3.1b: a Template background image is copied in at Save, TemplateEditorViewModelTests.LIB_003_*; C7.1b: a Bible's XML is copied in and its record holds no path, BibleFilesTests.LIB_003_*) |
| LIB-004 | MUST | C1.3, C5.1c | done (C1.3: read-only newer files, migration chain; C5.1ca: the first real steps, Service, Service Template and library.json to version 2, LibraryMigrations, end to end through FolderLibrary, SchemaAndValidationTests.LIB_004_*; dropped Timers logged, CompositionTests.LIB_004_TMR_001_*) |
| LIB-005 | MUST | C1.3 | done |
| LIB-006 | MUST | C1.3, C1.4, C2.3 | done for Shows (C1.3: save-time hash check; C1.4a: watcher; C2.3c: ShowEditSession Save/Reload/SaveAsCopy, ShowEditSessionTests.LIB_006_*, ShowEditorViewModelTests.LIB_006_*); C2.5a: ServiceEditSession through the shared EditSession, ServiceEditSessionTests.LIB_006_*; C2.6a: library.json through SettingsOperations, SettingsOperationsTests.LIB_006_*; C2.6b: Reload or Cancel in the Settings window, SettingsViewModelTests.LIB_006_*; C3.1a: TemplateEditSession, TemplateEditSessionTests.LIB_006_*, Templates.Rename on a deleted file, TemplateOperationsTests.LIB_006_*; the editor's prompts in C3.1b |
| LIB-007 | MUST | C1.4 | done (C1.4a, storage level; C2.3c: the Show editor notes a change and keeps the draft, ShowEditorViewModelTests.LIB_007_*; C2.5b: the Service editor reloads when clean, notes it when dirty, ServiceEditorViewModelTests.LIB_007_*; C2.6b: the Settings window does the same, SettingsViewModelTests.LIB_007_*; C7.1b: Bibles, LoadedLibraryTests.LIB_007_another_machines_*) |
| LIB-008 | MUST | C1.3 | done |
| LIB-009 | SHOULD | C1.4, C9.1 | done (C1.4a: problems detected, C7.1b: in `bibles/` too; C9.1b: Home's read-only Library problems panel with a count and Show in folder, LibraryProblemsTests.LIB_009_*) |
| LIB-010 | MUST | C1.4, C9.1 | done, confirmed in the C9.1 plan (C1.4a: folder check and Unavailable; C2.2a: SampleLibrary.Write, SampleLibraryTests; C2.2b: startup prompt; C2.6b: Choose another folder… and restart, SettingsViewModelTests.LIB_010_*) |
| LIB-011 | SHOULD | C2.1, C6.2 | partial (C2.1: a missing, corrupt or unsupported image is Missing and renders dark gray, never throws; ImageCacheTests.LIB_011_*. Check in C6.2) |
| LIB-012 | SHOULD | C10.6 | todo (raised from COULD, FRD v0.5) |
| CAT-001 | MUST | C2.4 | done (C2.4b: Kind and Category filters in the Catalog, ShowSearchViewModelTests.CAT_001_*; C5.2e: slide count and ♪ / ⚡ marks in the list, ShowSearchViewModelTests.CAT_001_*) |
| CAT-002 | MUST | C2.4 | done (C2.4a: CategoryEditing add/rename/remove with unique names, CatalogOperations.DeleteCategory moves Shows then saves the list, CatalogEditingTests.CAT_002_*, CatalogOperationsTests.CAT_002_*; C2.4b: Categories dialog, CategoriesViewModelTests.CAT_002_*, CatalogWindowTests.CAT_002_*) |
| CAT-003 | MUST | C1.4 | done (C1.4b, storage level; C2.4b: results on every keystroke, ShowSearchViewModelTests.CAT_003_*, CatalogWindowTests.CAT_003_*) |
| CAT-004 | SHOULD | C1.4 | done (C1.4b, storage level; C2.4b: "in lyrics" and "CCLI number" notes after title matches, ShowSearchViewModelTests.CAT_004_*) |
| CAT-005 | MUST | C1.4 | done (C1.4b, storage level; C2.4a: Composition keeps the search in step with our own saves and watcher changes, CompositionTests.CAT_005_*; C2.4b: the Catalog list follows Library changes keeping the selection, ShowSearchViewModelTests.CAT_005_*) |
| CAT-006 | MUST | C2.4 | partial (C2.4b: ShowSearchViewModel/ShowSearchView as one piece with filters that can be preset and locked, ShowSearchViewModelTests.CAT_006_*; used by C2.5; C3.3b fill mode presets and locks Kind and Category per Placeholder; C5.2e: slide count and marks in the Service editor's search too, ServiceEditorViewModelTests.CAT_006_*) |
| CAT-007 | MUST | C2.4 | done (C2.4a: CatalogOperations create, duplicate, rename, recategorize, delete with the draft; ShowUsage for the delete warning, CatalogEditingTests.CAT_007_*, CatalogOperationsTests.CAT_007_*; C2.4b: Catalog buttons, delete warning lists referring Services, CatalogViewModelTests.CAT_007_*) |
| CAT-008 | SHOULD | C10.2 | todo (raised from COULD, FRD v0.5) |
| CAT-009 | SHOULD | C10.4 | todo (raised from COULD, FRD v0.5) |
| SHOW-001 | MUST | C2.4 | done (C2.4a: ShowSlides add, duplicate, delete, move, ShowSlidesTests.SHOW_001_*; C2.4c: editor buttons, Ctrl+Up/Down, drag and drop, empty Shows, ShowEditorShellTests.SHOW_001_*, ShowEditorWindowTests.SHOW_001_*) |
| SHOW-002 | MUST | C2.4 | done (C2.4a: ShowSlides.SetLabel; C2.4c: label field, never rendered, ShowEditorShellTests.SHOW_002_*; C2.7: FRD wording "Slide title") |
| SHOW-003 | MUST | C2.4 | done (C2.4c: Details tab, Save refuses an empty title, ShowEditorShellTests.SHOW_003_*) |
| SHOW-004 | MUST | C2.4 | done (C2.4a: ShowFactory gives the Kind's placement, CatalogEditingTests.SHOW_004_*; C2.4c: Copyright placement on the Details tab, ShowEditorShellTests.SHOW_004_*) |
| SHOW-005 | MUST | C2.4 | done (C2.4c: Default Template on the Details tab, ShowEditorShellTests.SHOW_005_*) |
| SHOW-006 | MUST | C2.4, C4.2 | done (C2.4c Audio tab; C4.2b its contents: file, trim, start box, timeline, transport, Cue list, preview, ShowEditorWindowTests.AUD_009_SAFE_006_*) |
| SHOW-007 | MUST | C2.4 | partial (C2.4c: empty Actions tab; contents in C5.2) |
| SLD-001 | MUST | C1.1 | done (C1.1: types and file format; C2.6b: Canvas setting 16:10, 16:9, 4:3, SettingsViewModelTests.SLD_004_*) |
| SLD-002 | MUST | C2.1 | done (C2.1a: Placement.Canvas, SlideVisual; PlacementTests, golden pillarbox-16x9. The Output window shows it in C2.2) |
| SLD-003 | MUST | C2.1 | done (C2.1a: Placement.Canvas at any size; PlacementTests.SLD_003_*) |
| SLD-004 | SHOULD | C2.6 | done (Q-012: warning only. C2.6a: a saved canvas redraws at the new aspect, no file rewritten, CompositionTests.SLD_004_*; C2.6b: the warning and the confirmation, SettingsViewModelTests.SLD_004_*) |
| SLD-005 | MUST | C1.1 | done (C1.1 types and file format; C2.1a TextLayout sizes runs from canvas height, SlideRendererTests.SLD_005_*, golden images) |
| SLD-006 | MUST | C2.1 | logic done (C1.2a), rendering done (C2.1a: Placement.Background, BackgroundLayer; golden background-fit/fill/stretch); C3.1b: Template background color or image, TemplateEditorViewModelTests.SLD_006_*; C3.1c: the slide background override (Template / Color / Image, the image copied into the Library when chosen), ShowSlidesTests.SLD_006_*, ShowEditorViewModelTests.SLD_006_* |
| SLD-007 | MUST | C2.1 | done (C2.1b: ImageCache decodes at canvas size, caches a downscaled copy keyed by content hash and size, keeps no originals; EXIF orientation; ImageCacheTests.SLD_007_*) |
| SLD-008 | SHOULD | C2.1 | done (C2.1b: JPEG, PNG with transparency, BMP, GIF first frame; WebP through the Windows codec if installed, else Missing; ImageCacheTests.SLD_008_*) |
| SLD-009 | MUST | C1.1 | done (C1.1 types and file format; C2.1 renders by kind, BackgroundLayer) |
| SLD-020 | MUST | C2.3 | done (C2.3c: Add/Delete Text Box, ShowEditorViewModelTests.SLD_020_*) |
| SLD-021 | MUST | C2.3 | done (C2.3a: RichTextEdit, FlowConverter, TextOffsets; C2.3b: SlideTextEditor range formatting, typing, paste, SlideTextEditorTests.SLD_021_*, EditorClipboardTests; C2.3c: Show editor window and toolbar, Edit Show…, OperatorViewModelTests.SLD_021_*) |
| SLD-021a | SHOULD | C3.1L | done (C3.1La: RunFormat.Underline, RunStyle.Underline, drawn by TextLayout, ListAndUnderlineTests.SLD_021a_*, ListLayoutTests.SLD_021a_*, golden underline.png; C3.1Lb: converter, Ctrl+U and **U** button, paste keeps underline, ListEditorTests.SLD_021a_*, EditorClipboardTests.TPL_024_SLD_021a_*, ShowEditorWindowTests.SLD_024_SLD_021a_*) |
| SLD-021b | SHOULD | C3.2 | partial (C3.2a: a line break is a newline in a TextRun, kept by RichTextEdit and drawn by TextLayout with one marker, VariablesTests.SLD_021b_*, LineBreakTests.SLD_021b_*, golden linebreak.png); done in C3.2b: FlowConverter maps a WPF LineBreak to and from a newline, FlowConverterTests.SLD_021b_*, ListEditorTests.SLD_021b_* (Shift+Enter, Enter, Backspace after a line break keeps the marker) |
| SLD-021c | SHOULD | C3.4 | done in C3.4a: FontSizeSteps, SlideTextEditor.StepFontSize and Ctrl+] / Ctrl+[, TemplateEditorViewModel.StepFontSize, A▲ A▼ buttons in both editors, FontSizeStepsTests.SLD_021c_*, SlideTextEditorTests.SLD_021c_*, TemplateEditorViewModelTests.SLD_021c_* |
| SLD-022 | MUST | C2.3 | done (C2.3b/c: WPF RichTextBox as SlideTextEditor inside ShowEditorWindow) |
| SLD-023 | SHOULD | C2.3 | done (C2.3b: vertical alignment in the editor, SlideTextEditorTests.SLD_023_*; C2.3c: per-box alignment and line spacing, ShowEditorViewModelTests.SLD_023_*) |
| SLD-024 | SHOULD | C3.1L | done (C3.1La: Paragraph.List/Indent, RichTextEdit.SetList/ChangeIndent, ListNumbering, resolver markers and indent step, per-paragraph TextLayout, ListAndUnderlineTests.SLD_024_*, ListLayoutTests.SLD_024_*, golden outline.png, sample "Sermon outline" SampleLibraryTests.SLD_024_*; C3.1Lb: FlowConverter lists, toolbar buttons, Tab/Shift+Tab/Enter/Backspace, paste keeps lists, ListEditorTests.SLD_024_*, EditorClipboardTests.SLD_024_*, ShowEditorWindowTests.SLD_024_SLD_021a_*) |
| SLD-025 | SHOULD | C3.1 | done (C3.1c: the Template editor Shadow tick, TemplateEditorViewModelTests.SLD_025_*; drawn at pre-render, SlideRendererTests.SLD_025_*, golden shadow.png; pre-render time in the log, PreRenderTests.SLD_025_*; C5.1b: on Timer slots too, TimerSlotTests.SLD_025_*, golden timer-slot.png). Owner checks the look and time on the church PC |
| SLD-025a | SHOULD | C10.5 | todo (text outline, raised from COULD, FRD v0.5; measured at the church visit) |
| SLD-026 | MUST | C2.3 | done (C2.3b: editor breaks lines like the renderer, EditorAgreementTests.SLD_026_*; C3.1Lb: list lines and their text start agree, EditorAgreementTests.SLD_026_list_*; C2.3c: canvas is the renderer's picture, ShowEditorViewModelTests.SLD_026_*, ShowEditorWindowTests.SLD_026_*) |
| SLD-027 | MUST | C2.3 | done (C2.3a: tokens as tagged runs, markup read as tokens; C2.3b: TokenChips guards, InsertToken, chip copy/paste; C2.3c: Insert menu, ShowEditorViewModelTests.SLD_027_*) |
| SLD-028 | SHOULD | C2.3 | done (C2.1a: the renderer reports overflowing Text Boxes, SlideRendererTests.SLD_028_*; C2.3c: box and slide-row flag, ShowEditorViewModelTests.SLD_028_*) |
| SLD-029 | COULD | none | kept off (owner, 2026-12-07) |
| SLD-030 | SHOULD | C3.1M | done (C3.1Ma: SlidePictureBox, Slide.PictureBoxes written only when set, RenderModel.Pictures, drawn into the text layer under the Text Boxes with Fit/Fill/Stretch clipped to the box and grey when missing, SaveValidation, sample logo on "Sermon outline", PictureBoxTests.SLD_030_*, PictureBoxRenderTests.SLD_030_*, SchemaAndValidationTests.SLD_030_*, SampleLibraryTests.SLD_030_*, golden picture.png; C3.1Mb: both editors, ShowEditorViewModelTests.SLD_032_*, TemplateEditorViewModelTests.SLD_033_*; owner checklist docs/checklists/C3.1M.md) |
| SLD-031 | SHOULD | C3.1M | done (C3.1Ma: SlideImages.LoadAsync decodes each picture through ImageCache at its box's pixel size, transparency kept, PictureBoxRenderTests.SLD_031_*) |
| SLD-032 | SHOULD | C3.1M | done (C3.1Ma: PictureBoxEditing Add/Move/SetFit/Remove/NewGeometry, ShowSlides.SetPictureBoxes, PictureBoxTests.SLD_032_*; C3.1Mb: Show editor Add picture…, select, move, resize, Fit, Delete box, undo, ShowEditorViewModelTests.SLD_032_*, ShowEditorWindowTests.SLD_032_*) |
| SLD-033 | SHOULD | C3.1M | done (C3.1Ma: Template.PictureBoxes drawn before the Slide's, TemplateEditing.SetPictureBoxes, PictureBoxTests.SLD_033_*; C3.1Mb: Template editor picture rows, Add picture… copied at once, Position, Fit, Remove, preview through SlideImages, TemplateEditorViewModelTests.SLD_033_*, TemplateWindowTests.SLD_033_*) |
| TPL-001 | MUST | C1.2, C3.1 | partial (C3.1a: TemplateEditing box rules, TemplateEditingTests.TPL_001_*; hand-edited files, SchemaAndValidationTests.TPL_001_*; C3.1b: the Template editor, TemplateEditorViewModelTests.TPL_001_*, TemplateWindowTests.TPL_001_*) |
| TPL-002 | MUST | C3.1 | partial (C1.2a: fall-through and reporting; C3.1a: create, duplicate, rename, delete and usage, TemplateEditingTests.TPL_002_*, TemplateUsageTests.TPL_002_*, TemplateOperationsTests.TPL_002_*; C3.1b: the Templates window, TemplatesViewModelTests.TPL_002_*) |
| TPL-003 | MUST | C1.2, C3.1 | logic done (C1.2a); C3.1a: a Template save reaches the Output, CompositionTests.TPL_003_*, AS-05 TemplateChangeTests.AS_05_*; C3.1b: an editor save goes into the loaded Library, TemplateEditorViewModelTests.TPL_003_* |
| TPL-010 | MUST | C1.2 | done (C1.2a; C2.4a: ShowSlides.SetTemplateOverride, ShowFactory resolves the new slide's Template; C2.4c: slide Template and Show Default Template drop-downs, ShowEditorShellTests.SHOW_005_TPL_010_*; C2.6a: a saved Library default Template, SettingsOperationsTests.TPL_010_*, CompositionTests.TPL_010_*; C2.6b: the Default Template drop-down, SettingsViewModelTests.TPL_010_*; Category defaults in C3.1) |
| TPL-011 | COULD | none | kept off (owner, 2026-12-07): fork the Show for a special Service |
| TPL-012 | MUST | C3.1 | done (C3.1a: CatalogOperations.SetCategoryTemplate, CatalogEditingTests.TPL_012_*, TemplateOperationsTests.TPL_012_*; C3.1c: the Categories dialog Default Template drop-down, CategoriesViewModelTests.TPL_012_*) |
| TPL-013 | MUST | C1.2, C3.1 | done (C1.2a logic; C3.1a: AS-05 TemplateChangeTests.AS_05_*; C3.1c: a Category default reaches the presenting slide, CompositionTests.TPL_013_*) |
| TPL-020 | MUST | C1.2 | done (C1.2a logic; C2.3c: bound and detached boxes in the Show editor) |
| TPL-021 | MUST | C1.2 | done (C1.2a logic; C2.3c: bound boxes can't move, ShowEditorViewModelTests.TPL_021_*) |
| TPL-022 | MUST | C1.2 | done (C1.2a logic; C2.3c: detached boxes keep their geometry and the Template Box's defaults) |
| TPL-023 | MUST | C1.2 | done (C1.2a logic; C2.3c: Detach/Reattach, Detached badge, ShowEditorViewModelTests.TPL_023_*) |
| TPL-024 | MUST | C1.2 | logic done (C1.2a); C2.3a: defaults on the editor document, KeepBoldItalic for paste; C2.3b: paste keeps bold and italic only, EditorClipboardTests.TPL_024_* |
| TPL-025 | SHOULD | C1.2 | logic done (C1.2a); C2.3b: SlideTextEditor.ClearFormatting, SlideTextEditorTests.TPL_025_*; C3.1La: clears underline, keeps lists and indent, ListAndUnderlineTests.TPL_025_*; C3.1Lb: in the editor, ListEditorTests.TPL_025_* |
| TPL-026 | MUST | C1.2 | done (C1.2a; C2.4a: ShowSlides.AddAfter and ShowFactory, ShowSlidesTests.TPL_026_*; C2.4c: Add slide in the editor, ShowEditorShellTests.TPL_026_*) |
| TPL-027 | MUST | C1.2 | done (C1.2a logic; C2.3c: box flagged in the editor, ShowEditorViewModelTests.TPL_027_*; C3.1a: slides using a box counted for the rename warning, TemplateUsageTests.TPL_027_*; C3.1b: the rename and remove warnings, TemplateEditorViewModelTests.TPL_027_*); Q-001 resolved 2026-12-07, rule kept |
| VAR-001 | MUST | C1.2, C1.3c, C3.2 | logic done (name rule C1.2a; uniqueness checked on save C1.3c; C3.2a: form rows match ignoring case, VariablesTests.VAR_001_*); C3.2b: Settings Add refuses bad and repeated names, SettingsViewModelTests.VAR_001_VAR_009_*, ShowEditorViewModelTests.SLD_027_VAR_001_* |
| VAR-002 | MUST | C1.2, C3.2 | logic done (C1.2a); C3.2b: Insert ▸ Variable lists the names, ShowEditorViewModelTests.VAR_002_*; a value change redraws the Service editor's thumbnails, ServiceVariablesTabTests.VAR_002_* |
| VAR-003 | MUST | C1.2 | logic done (C1.2a); UI in a later chunk |
| VAR-004 | MUST | C1.2, C3.3 | logic done (C1.2b); C3.3a: Save as Service Template keeps names and clears values (ServiceCopyingTests.VAR_004_*); C3.3b: the New dialog starts from a template (ServicesViewModelTests.SVC_003_*) |
| VAR-005 | MUST | C1.2 | logic done (C1.2a); UI in a later chunk |
| VAR-006 | MUST | C1.2 | logic done (C1.2a); C2.3a: RichTextEdit.ExpandToTokens; C2.3b: RichTextEdit.Format, SlideTextEditorTests.VAR_006_* |
| VAR-007 | SHOULD | C3.2 | partial (C2.5b: empty Variables tab in the Service editor; C3.2a: ServiceVariables rows, SetValue and Remove, VariablesTests.VAR_007_*); done in C3.2b: the Service editor's Variables tab (ServiceVariableRow, not-filled count, Tab between values, Remove on unused rows), ServiceVariablesTabTests.VAR_007_*, ServiceWindowTests.VAR_007_*, CompositionTests.LIVE_040_VAR_007_* |
| VAR-008 | MUST NOT | C1.2, C3.2 | done (C3.2a: VariablesTests.VAR_008_the_library_list_never_gives_a_value) |
| VAR-009 | SHOULD | C3.2 | partial (C3.2a: LibrarySettings.Variables in library.json, VariableListEditing, SaveValidation, sample list, VariablesTests.VAR_009_*, SchemaAndValidationTests.VAR_009_*, SampleLibraryTests.VAR_009_*); done in C3.2b: Settings ▸ Variables tab, editable drop-downs in the Service form, SettingsViewModelTests.VAR_009_*, ServiceVariablesTabTests.VAR_009_* |
| VAR-010 | SHOULD | C3.2 | partial (C3.2a: values keep line breaks as newlines, resolved within the token's paragraph and formatting, VariablesTests.VAR_010_*, LineBreakTests.VAR_010_*, golden linebreak.png, sample Show "Catechism"); done in C3.2b: tall Long text boxes with a thumbnail, "too long for its box" mark, ServiceVariablesTabTests.VAR_010_*, ServiceVariablesTabTests.SLD_028_* |
| SVC-001 | MUST | C2.5 | done (C2.5b: Services and Edit Service buttons, ServicesWindow, ServiceEditorWindow, OperatorViewModelTests.SVC_001_*, ServicesViewModelTests.SVC_001_*) |
| SVC-002 | MUST | C2.5 | done for catalog Shows (C2.5a: ServiceItems, ServiceItemsTests.SVC_002_*; C2.5b: editor add, remove, move, drop, undo, ServiceEditorViewModelTests.SVC_002_*, ServiceWindowTests.SVC_002_*); Placeholders: Add and Edit Placeholder in C3.3b (ServicePlaceholderTests.SVC_002_*); Blank slide for one Service (owner, 2026-12-02), relabelled New Show for this Service and titled "New Show" in C7.4 (ServicePlaceholderTests.SVC_002_NewShowForService_*); Scripture: C7.2a `ScriptureItems.New` and `DefaultBible` (ScriptureItemsTests.SVC_002_*), C7.2b Add Scripture and `LastBibleId` (ServiceScriptureTests.SVC_002_*, LocalDataTests.SVC_002_*) |
| SVC-003 | MUST | C2.5 | done (C1.2b duplicate logic; C2.5a ServiceOperations, ServiceDates; C2.5b Services window New/Duplicate/Delete and editor name/date, ServicesViewModelTests.SVC_003_*, ServiceEditorViewModelTests.SVC_003_*) |
| SVC-004 | MUST | C2.5 | done (C2.5a newest first in LoadedLibrary; C2.5b Services window list, ServicesViewModelTests.SVC_004_*, ServiceWindowTests.SVC_004_*) |
| SVC-005 | SHOULD | C3.3 | partial (C3.3a: ServiceCopying.ToTemplate, ServiceTemplateOperations, ServiceCopyingTests.SVC_005_*, ServiceTemplateOperationsTests.SVC_005_*; C3.3b: Save as Service Template button and dialog, replace, left-out list, ServicePlaceholderTests.SVC_005_*; C7.2a: a Scripture slot keeps its label, Bible, Template and settings, ServiceCopyingTests.SVC_005_SCR_021_*) |
| SVC-020 | MUST | C1.2, C2.5 | done (C1.2b logic; C2.5b Add from the Catalog search, ServiceEditorViewModelTests.SVC_020_*) |
| SVC-021 | MUST | C1.2, C2.5 | done (C1.2b logic; C2.5b right-click Skip/Include per Service, ServiceEditorViewModelTests.SVC_021_*) |
| SVC-022 | MUST | C1.2, C2.5 | done (C1.2b logic; C2.5c Edit slides…: Presentations fork on the first change, Songs ask (Q-002), copy editor on the Service draft, ServiceSlideEditingTests.AS_06_SVC_022_*, SVC_022_*, ShowEditorWindowTests.SVC_022_*, CompositionTests.LIVE_040_AS_06_*) |
| SVC-023 | MUST | C1.2, C2.5 | done (C1.2b data kept; C2.5b "Modified for this Service" on Show Copies; C2.5c set by a fork, ServiceSlideEditingTests.AS_06_SVC_022_SVC_023_*) |
| SVC-024 | SHOULD | C2.5 | done (C1.2b logic; C2.5c Revert to catalog version, confirmed, disabled when the catalog Show is gone, ServiceSlideEditingTests.SVC_024_*) |
| SVC-025 | MUST | C1.2, C1.3c, C2.5 | done (C1.2b logic, C1.3c InForce; C2.4c catalog Skip disabled; C2.5b Service Skip/Include disabled with the reason, ServiceEditorViewModelTests.SVC_025_*; C4.2a: the first Cue clears the catalog Skipped marks with a note, AudioEditingTests.SVC_025_*, AudioTabViewModelTests.SVC_025_*) |
| SVC-026 | MUST | C1.2, C1.5, C2.5 | partial (C1.5a: Missing show, passed over; C2.5b: editor label, move and remove, ServiceEditorViewModelTests.SVC_026_*); pre-service check C6.2; C10.1: Show References keep their Show's title, refreshed on every save (ShowTitles.Refresh, ShowTitlesTests.SVC_026_*), the title beside Missing show in the editor, operator list and remote (ServiceEditorViewModelTests.SVC_026_*), the check says "3. Missing show: *title*." (ItemRulesTests.SVC_026_*), done |
| SVC-030 | MUST | C3.3 | logic done (C1.2b instantiate; C3.3a ServiceOperations.CreateFromTemplate, sample "Sunday Morning", SundayBuildTests.AS_01_*); C3.3b: Services window New with Start from, ServicesViewModelTests.SVC_003_* |
| SVC-031 | MUST | C3.3 | partial (C3.3a: ServiceItems.NewPlaceholder/EditPlaceholder, fill through the search with the Placeholder filters, ServiceItemsTests.SVC_031_*, SundayBuildTests.AS_01_*); C3.3b: fill mode in the Service editor, ShowSearchViewModel EnterFill/ExitFill, ServicePlaceholderTests.SVC_031_*, ServiceWindowTests.SVC_031_* |
| SVC-032 | MUST | C3.3 | partial (C3.3a: sample Category "Communion liturgy", SundayBuildTests.AS_01_*); C3.3b: ServicePlaceholderTests.SVC_032_* |
| SVC-033 | SHOULD | C3.3 | partial (C3.3a: ShowItems.ClearToPlaceholder, SkipRulesTests.SVC_033_*); C3.3b: Clear to Placeholder, ServicePlaceholderTests.SVC_033_* |
| SVC-034 | MUST | C1.5, C3.3 | done (C1.5a: passed over in the sequence, ServiceSequenceTests.LIVE_006_SVC_034_*; checked in C3.3a) |
| SVC-035 | MUST | C3.3 | done (C1.2b; C3.3a ServiceCopyingTests.SVC_035_*, ServiceTemplateOperationsTests.SVC_035_*) |
| SVC-036 | MUST | C7.4 | done: `ShowItems.FillWithNewShow`, `ShowCopying.NewBlank` Kind and Category (SkipRulesTests.SVC_036_*, ServiceCopyingTests.SVC_036_*); `ServiceEditorViewModel.NewShowForService`, the Clear question, "For this Service only" (ServicePlaceholderTests.SVC_036_*, ServiceWindowTests.SVC_031_SVC_036_*); sample "Sermon" Placeholder (SampleLibraryTests.SVC_030_SVC_036_*); SundayBuildTests.AS_01_SVC_036_sermon_slot_round_trip |
| AUD-001 | MUST | C4.1 | done in C4.1b: NAudioPlayer on Mp3FileReader (MP3 only, decision 8), NAudioPlayerTests, real playback checked on the development PC |
| AUD-002 | MUST | C4.1 | done in C4.1b: WasapiPlayer shared 50 ms on the default device with stream routing, no volume or device choice; Stop disposes the output, NAudioPlayerTests.AUD_002_*; amended in FRD v0.5 (per-song volume and fade-out, AUD-022/023 in C10.3) |
| AUD-003 | MUST | C4.1 | done in C4.1b: TrimmedProvider ends in samples at Trim End, play seeks to Trim Start, TrimmedProviderTests.AUD_003_*, NAudioPlayerTests.AUD_003_* |
| AUD-004 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_004_*; C4.1b: NAudioPlayer, CuePoller, operator indicator: CuePoller posts when NextCueAt is due, CompositionTests.AS_03_*) |
| AUD-005 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_005_*; C4.1b: NAudioPlayer, CuePoller, operator indicator) |
| AUD-006 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AS_03_AUD_006_*; C4.1b: NAudioPlayer, CuePoller, operator indicator) |
| AUD-007 | MUST | C4.1 | done (the item opens at its first displayable slide, C1.5; C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_021_*: audio starts only there) |
| AUD-008 | MUST | C4.2 | done (C4.2a: Space taps the next slide's Cue while playing, one undo step each, AudioTabViewModelTests.AUD_008_*, AudioEditingTests.AUD_008_*; C4.2b: Space on the Audio tab, not in a text field, key repeat ignored; owner checklist docs/checklists/C4.2.md; C5.2e: ♪ in the Show search list, ShowSearchViewModelTests.CAT_001_AUD_008_ACT_001_marks) |
| AUD-009 | MUST | C4.2 | done (C4.2a: dropped Cue and trim markers are one undo step, the trim stops a second apart, AudioTabViewModelTests.AUD_009_*; C4.2b: CueTimeline with draggable Cue and trim markers, labels on two alternating rows, CueTimelineTests.AUD_009_*) |
| AUD-010 | MUST | C4.2 | done (C4.2a: click plays from the point, the preview follows Cues by crossing as live (CueCrossing shared with AudioController), AudioTabViewModelTests.AUD_010_*, AudioEditingTests.AUD_010_*, CueCrossingTests.AUD_010_*; C4.2b: timeline click seeks, the editors' own player shared by handles and blocked while the service's audio plays, CueTimelineTests.AUD_010_*, CompositionTests.AUD_010_*) |
| AUD-011 | MUST | C4.2 | done (C4.2a: m:ss.f format and parsing, typed Cues and trims, nudges, clamping, CueTimeTests.AUD_011_*, AudioEditingTests.AUD_011_*, AudioTabViewModelTests.AUD_011_*; C4.2b: position text, nudge buttons, Cue and trim fields) |
| AUD-012 | SHOULD | C5.2g | done (docs/plans/C5.2g.md): C5.2ga peaks and cache, WaveformPeaksTests.AUD_012_*, WaveformCacheTests.AUD_012_*; C5.2gb ruler and waveform on the timeline, loading in the background and never while presenting, CueTimelineTests.AUD_012_*, AudioTabViewModelTests.AUD_012_*, EditorWaveformsTests.AUD_012_*, CompositionTests.AUD_012_*; checklist docs/checklists/C5.2g.md |
| AUD-013 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_013_*; C4.1b: NAudioPlayer, CuePoller, operator indicator: Play / Restart and Stop in the toolbar, the indicator from any item, ♪ on the header, OperatorViewModelTests.AUD_013_*) |
| AUD-014 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_014_*; C4.1b: NAudioPlayer, CuePoller, operator indicator: OperatorViewModelTests.AUD_013_play_on_an_item_*) |
| AUD-015 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_015_*; C4.1b: NAudioPlayer, CuePoller, operator indicator: one output at a time, NAudioPlayerTests.AUD_002_*) |
| AUD-016 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_016_*) |
| AUD-017 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_017_*) |
| AUD-018 | MUST | C4.1 | partial (C4.1b: position is the output's played position plus the start, no latency offset (FRD note), primed reads after a seek, 10 ms poller, NAudioPlayerTests.AUD_018_*, PrimedReaderTests.AUD_018_*, CuePollerTests.AUD_018_*; heard on the church PC at G4) |
| AUD-019 | SHOULD | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_016_another_show_with_the_same_file_*) |
| AUD-020 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_020_*; IPlaybackClock for a later video player) |
| TMR-001 | MUST | C5.1, C5.1c | done (reworded 2026-12-02: Library-wide, C5.1c. C5.1ca: LibrarySettings.Timers, TimerListEditing, TimerListEditingTests.TMR_001_*; names checked in library.json, SchemaAndValidationTests.TMR_001_*, ReviewChangesTests.VAR_001_TMR_001_*; resolved from the Library list, TokenResolutionTests.TMR_001_*; the session reads the Library's Timers, TimerTests; the Service editor's Timers tab removed. C5.1cb: Settings ▸ Timers, SettingsTimersViewModelTests.TMR_001_*, SettingsWindowTests) |
| TMR-002 | MUST | C5.1 | done (C5.1a: both types and typed times, TimerTests.TMR_002_*, TimerFormatTests.TMR_002_*; C5.1b: typed in the Timers tab, in Settings ▸ Timers since C5.1cb, SettingsTimersViewModelTests; C5.1ca: TimerListEditingTests.TMR_002_*) |
| TMR-003 | MUST | C5.1 | done (C5.1a: TimerState, TimerTests.TMR_012_*, TMR_005_TMR_007_*, TMR_017_*) |
| TMR-004 | MUST | C5.1 | done (C5.1a: TimerTests.TMR_004_*, OutputDriverTests.TMR_004_*; C5.1b: every stage group draws its slots, OutputStageTests.TMR_010_*, LIVE_032_*) |
| TMR-005 | MUST | C5.1 | done (C5.1a: TimerTests.TMR_005_*, TimerFormatTests.TMR_005_*; C5.1b: Timers tab, in Settings ▸ Timers since C5.1cb, SettingsTimersViewModelTests; C5.1ca: TimerListEditingTests.TMR_005_*; minus keeps its place, TimerSlotTests.TMR_010_*) |
| TMR-006 | MUST | C5.1 | done (C5.1a: warning flag and defaults, TimerTests.TMR_006_*, TimerListEditingTests.TMR_006_*; C5.1b: color on the slot, TimerSlotTests.TMR_006_*, golden timer-slot.png, OutputStageTests.TMR_006_*; tab in Settings ▸ Timers since C5.1cb, SettingsTimersViewModelTests) |
| TMR-007 | MUST | C5.1 | done (C5.1a: TimerExpired event once per start, TimerTests.TMR_007_*, TMR_005_TMR_007_*; its Actions are ACT-015 in C5.2) |
| TMR-008 | MUST | C5.1 | done (C5.1a: TimerTests.TMR_008_*) |
| TMR-009 | MUST | C1.3c (problem report), C2.3 (editor), C5.1 | partial (C1.3c: TimerTokenNotAlone problem; C2.3a: TokenRules shared by editor and resolver; C2.3c: Insert Timer only in an empty box, mixed box flagged, ShowEditorViewModelTests.TMR_009_*; C5.1a: display format, TimerFormatTests.TMR_009_*; C5.1b: drawn in its slot, TimerSlotTests, OutputStageTests.TMR_010_*; C5.1cb: Insert ▸ Timer lists the Library's Timers, ShowEditorViewModelTests.TMR_009_the_insert_timer_list_*); C10.1: `0:ss` below a minute and `-0:05` (FRD v0.5), TimerFormatTests.TMR_009_*, TMR_005_*, done |
| TMR-010 | MUST | C5.1 | done (C2.1a: the renderer reserves and reports each Timer slot, LiveSlot; C5.1a: Reserve on the run, values apart from the state, TimerFormatTests.TMR_010_*, TimerTests.TMR_010_*; C5.1b: widest-digit cells, right-aligned, TimerSlotTests.TMR_010_*; only changed slots redrawn, no swap, OutputStageTests.TMR_010_*) |
| TMR-011 | MUST | C5.1 | done (C5.1a: whole-second ends and alignment arithmetic, TimerTests.TMR_011_*, SecondAlignmentTests.TMR_011_*; C5.1b: SecondTicker, SecondTickerTests.TMR_011_*) |
| TMR-012 | MUST | C5.1 | done (C5.1a: StartTimer / StopTimer on the session, TimerTests.TMR_012_*; run from Actions as ACT-029/030 in C5.2) |
| TMR-013 | MUST | C5.1 | done (C5.1a: TimerTests.TMR_013_*; C5.1ca: TimerListEditingTests.TMR_013_*; C5.1b: Start when displayed in the tab, in Settings ▸ Timers since C5.1cb, SettingsTimersViewModelTests) |
| TMR-014 | MUST | C5.1 | done (C5.1a: TimerTests.TMR_014_*; C5.1b: Stopped values drawn like any other, OutputStageTests.TMR_010_*) |
| TMR-015 | COULD | none | kept off (owner, 2026-12-07); the default format changes instead (TMR-009, C10.1) |
| TMR-016 | MUST | C5.1 | done (C5.1a: TimerTests.TMR_013_TMR_016_*, TMR_016_MODE_002_*) |
| ACT-001 | MUST | C5.2 | done (C5.2a: run with delays, ActionTests.ACT_001_*; C5.2b: ActionEditing, Actions tab view-models and auto-advance, ActionEditingTests.ACT_001_*, ShowActionsTabTests.ACT_001_*, ServiceActionsTabTests.ACT_001_*; C5.2c: Actions tab, Auto-advance… and marks, ShowEditorWindowTests.ACT_001_ACT_010_*, the sample loop SampleLibraryTests.AS_04_ACT_001_*; C5.2e: ⚡ in the Show search list, ShowSearchViewModelTests.CAT_001_AUD_008_ACT_001_marks) |
| ACT-002 | MUST | C5.2 | done (C1.1 model, C1.2b id remap, C5.2a: run at every level, ServiceCopyingTests.ACT_002_*; C5.2b: item Actions edited in the Service editor, ServiceActionsTabTests.ACT_002_*; C5.2c: Actions tabs in both editors, ServiceWindowTests.ACT_002_ACT_015_*) |
| ACT-003 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_003_*) |
| ACT-004 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_004_*) |
| ACT-010 | MUST | C1.3c, C5.2 | done (C1.3c: allowed levels checked on save; C5.2a: runs after the first state, ActionTests.ACT_010_*; C5.2b: ActionRules.TriggersFor offers only these, ActionEditingTests.ACT_010_to_016_*, *ActionsTabTests.ACT_010_to_016_*; C5.2c view) |
| ACT-011 | MUST | C1.3c, C5.2 | done (C1.3c: allowed levels checked on save; C5.2a: runs, ActionTests.ACT_011_*; C5.2b: ActionRules.TriggersFor offers only these, ActionEditingTests.ACT_010_to_016_*, *ActionsTabTests.ACT_010_to_016_*; C5.2c view) |
| ACT-012 | MUST | C1.3c, C5.2 | done (C1.3c: allowed levels checked on save; C5.2a: runs, ActionTests.ACT_011_ACT_012_*; C5.2b: ActionRules.TriggersFor offers only these, ActionEditingTests.ACT_010_to_016_*, *ActionsTabTests.ACT_010_to_016_*; C5.2c view) |
| ACT-013 | MUST | C1.3c, C5.2 | done (C1.3c: allowed levels checked on save; C1.5b, C5.2a: runs, ActionTests.ACT_013_*; C5.2b: ActionRules.TriggersFor offers only these, ActionEditingTests.ACT_010_to_016_*, *ActionsTabTests.ACT_010_to_016_*; C5.2c view) |
| ACT-014 | MUST | C1.3c, C5.2 | done (C1.3c: allowed levels checked on save; C5.2a: runs, ActionTests.ACT_013_ACT_014_*; C5.2b: ActionRules.TriggersFor offers only these, ActionEditingTests.ACT_010_to_016_*, *ActionsTabTests.ACT_010_to_016_*; C5.2c view) |
| ACT-015 | MUST | C1.3c, C5.2 | done (C1.3c: allowed levels checked on save; C5.1a event; C5.2a: runs, ActionTests.ACT_015_*; C5.2b: ActionRules.TriggersFor offers only these, ActionEditingTests.ACT_010_to_016_*, *ActionsTabTests.ACT_010_to_016_*; C5.2c view) |
| ACT-016 | SHOULD | C1.3c, C4.1, C5.2 | done (C1.3c: allowed levels checked on save; C4.1a event; C5.2a: runs while its item is current, ActionTests.ACT_016_*; C5.2b: ActionRules.TriggersFor offers only these, ActionEditingTests.ACT_010_to_016_*, *ActionsTabTests.ACT_010_to_016_*; C5.2c view) |
| ACT-020 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_020_*) |
| ACT-021 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_021_*) |
| ACT-022 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_022_*; C5.2b editing, *ActionsTabTests.ACT_022_*) |
| ACT-023 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_023_*; C5.2b offered only in the Service editor, ActionEditingTests.ACT_023_*, *ActionsTabTests.ACT_023_*) |
| ACT-024 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_024_*) |
| ACT-025 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_025_*) |
| ACT-026 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_026_*) |
| ACT-027 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_027_*) |
| ACT-028 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_028_*) |
| ACT-029 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_029_*) |
| ACT-030 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_030_*) |
| ACT-031 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_031_*) |
| ACT-032 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_032_*) |
| ACT-040 | MUST | C5.2 | done (C5.2a: guard and pause in the engine, ActionTests.ACT_040_*; C5.2c: operator notice, OperatorViewModelTests.ACT_040_*) |
| ACT-041 | MUST | C5.2 | partial (C1.5b, C5.1a, C5.2a: missing targets do nothing, ActionTests.ACT_041_*; the pre-service check is C6.2) |
| ACT-042 | MUST | C5.2 | done (C4.2a: attaching audio adds ShowStarted → StartAudio, AudioEditingTests.ACT_042_*; C5.2a runs it, ActionTests.ACT_005_show_ended_stop_audio_*, ACT_024_ACT_025_AUD_021_*; C5.2c: the Audio tab note about pressing Play removed) |
| ACT-043 | SHOULD | C5.2 | done (C5.2a: PendingActions, NextActionDue, ActionTests.ACT_043_*; C5.2c: toolbar line counting down, ActionWaker, OperatorViewModelTests.ACT_043_*, ActionWakerTests.ACT_004_*) |
| ACT-044 | MUST NOT | C5.2 | done (C5.2: no switch and no cancel button; the pending line has no controls, OperatorViewModel.PendingText) |
| MODE-001 | MUST | C1.3c, C6.1 | done (C1.3c: Mode lives in the state file, not the Service; C6.1: written at start and on a switch, ServiceStateRecorderTests.MODE_005_*, MODE_002_*) |
| MODE-002 | MUST | C6.1 | done (amended 2026-12-06: Rehearse → Live only; C6.1: `PresentationSession.SetMode`, Go Live while Rehearsing, PresentationSessionTests.MODE_002_*, OperatorViewModelTests.MODE_002_*) |
| MODE-003 | MUST | C6.1 | done (C6.1: Rehearse never writes a log, UsageLogRecorderTests.MODE_003_*, AS_07_*) |
| MODE-004 | MUST | C6.1, C8.1 | partial (G1a/C5.2h: the lit Go Live / Rehearse button is the indicator, OperatorViewModelTests.MODE_005_*; read-only on the phone remote comes with C8) |
| CCLI-001 | MUST | C2.6 | done (C2.6a: the licence number saves through SettingsOperations, SettingsOperationsTests.CCLI_001_*; C2.6b: the CCLI licence field, SettingsViewModelTests.CCLI_001_*) |
| CCLI-002 | MUST | C6.1 | done (C6.1: `UsageLogRules.Reportable`, UsageLogRulesTests.CCLI_002_*) |
| CCLI-003 | MUST | C1.2 | logic done (C1.2a); UI in a later chunk |
| CCLI-004 | MUST | C1.2, C1.3c, C2.6 | logic done (C1.2a; cued Shows ignore stale skips C1.3c); C2.6b: Copyright format setting and Reset to default, SettingsViewModelTests.CCLI_004_*; C3.1b: the Template copyright box tick, TemplateEditorViewModelTests.CCLI_004_* |
| CCLI-005 | MUST | C1.2 | logic done (C1.2a); UI in a later chunk |
| CCLI-010 | MUST | C6.1 | done (amended 2026-12-06: written while Live, no dialog; C6.1: `UsageLogRecorder`, UsageLogRecorderTests.CCLI_010_*, AS_07_*) |
| CCLI-011 | MUST | C6.1, C10.4 | done for C6.1 (UsageLogRulesTests.CCLI_011_*, DEC_011_*); C10.4: every Show logged with a reportable flag (FRD v0.5), todo |
| CCLI-012 | MUST | C6.1 | done (C6.1: UsageLogRulesTests.CCLI_012_*) |
| CCLI-013 | MUST | C6.1 | done (C6.1: `logs/ccli/{serviceId}.json`, UsageLogRepositoryTests.CCLI_013_*) |
| CCLI-014 | MUST | C6.1, C10.4 | done for C6.1 (snapshot entries, UsageLogRulesTests.CCLI_012_CCLI_014_*, UsageLogRepositoryTests.CCLI_014_*); C10.4: the reportable flag (FRD v0.5), todo |
| CCLI-015 | MUST | C6.1 | done (C6.1: UsageLogRepositoryTests.CCLI_015_*) |
| CCLI-016 | WITHDRAWN | none | withdrawn (owner, 2026-12-06, C6.1 plan) |
| CCLI-017 | WITHDRAWN | none | withdrawn (owner, 2026-12-06, C6.1 plan) |
| CCLI-020 | MUST | C6.1 | done (C6.1: `UsageCsv`, Settings ▸ Library ▸ CCLI report, UsageCsvTests.CCLI_020_*, SettingsViewModelTests.CCLI_020_*, UsageLogRecorderTests.AS_07_*); C10.4: reportable entries only (FRD v0.5), todo |
| CCLI-021 | WITHDRAWN | none | withdrawn (owner, 2026-12-06, C6.3 plan: Q-005 resolved, CCLI-020 columns kept) |
| CCLI-022 | WITHDRAWN | none | withdrawn (owner, 2026-12-06, C6.1 plan) |
| CCLI-023 | WITHDRAWN | none | withdrawn (owner, 2026-12-06, C6.1 plan) |
| CCLI-024 | MUST NOT | C6.1 | done (C6.1: no write-ins and no submission; the CSV is the only output) |
| LIVE-001 | MUST | C2.2 | done (C2.2b: OutputPlacement picks the chosen or first non-primary display, OutputWindow borderless topmost at exact pixels, OutputPlacementTests.LIVE_001_*; C2.6a: Composition.SetOutputDisplay, CompositionTests.LIVE_001_*; C2.6b: the Output display list, SettingsViewModelTests.LIVE_001_*); C10.1: the Settings list follows display changes (Composition.DisplaysChanged, SettingsViewModel.OnDisplaysChanged, SettingsViewModelTests.LIVE_001_*), done |
| LIVE-002 | MUST | C2.2 | done (C2.2b: windowed fallback on the primary with a notice, re-checked on display changes, OutputPlacementTests.LIVE_002_*, CompositionTests.LIVE_002_*; C2.2c: notice in the status bar, OperatorViewModelTests.LIVE_002_*) |
| LIVE-003 | MUST | C2.2 | done (C2.2a: OutputDriver feeds both Previews the Output's models, Cut; OutputDriverTests. C2.2b: Preview stages share the Output's pre-render window; C2.2c: Current and Next Previews in the operator window) |
| LIVE-004 | MUST | C2.2 | done (C2.1b: Thumbnails at the canvas aspect in a byte-capped cache; C2.2c: virtualized Service list of items and slides, thumbnails loaded when shown, click displays or selects, OperatorViewModelTests.LIVE_004_*, DEC_021_*) |
| LIVE-005 | MUST | C1.5 | done (C1.5a sequence, C1.5b session) |
| LIVE-006 | MUST | C1.5 | done (C1.5a sequence, C1.5b session; C2.2c: item status in the list, header click does nothing, OperatorViewModelTests.LIVE_006_*) |
| LIVE-007 | MUST | C1.5 | done (C1.5a sequence, C1.5b session) |
| LIVE-008 | MUST | C1.5 | done (C1.5b) |
| LIVE-009 | MUST | C1.5 | done (C1.5b) |
| LIVE-016 | MUST | C1.5 | done (C1.5a sequence, C1.5b session; C2.2c: item buttons and header click, two-level list, OperatorViewModelTests.LIVE_016_*) |
| LIVE-010 | MUST | C2.2 | done (C2.2b: OutputStageTests.LIVE_010_*; C2.2c: Black button and B / `.` hotkeys) |
| LIVE-011 | MUST | C2.2 | done (C2.2b: Clear keeps the background, OutputStageTests.LIVE_011_*; C2.2c: Clear button and Esc / C hotkeys; C5.1b: Clear hides Timer slots too, OutputStageTests.LIVE_011_clear_hides_the_timer_*) |
| LIVE-012 | MUST | C2.2 | done (C2.1b: LogoLayer fits the logo in the canvas on black, none set is black; C2.2b: OutputStageTests.LIVE_012_*; C2.2c: Logo button and L hotkey; C2.6a: a saved logo reaches the Logo screen at once, CompositionTests.LIVE_012_*; C2.6b: Choose… and Remove, SettingsViewModelTests.LIVE_012_*) |
| LIVE-013 | MUST | C2.2 | done (C1.5b toggle logic; C2.2b: screen states are exclusive frames, OutputStageTests.LIVE_013_*; C2.2c: the active button is highlighted, OperatorViewModelTests.LIVE_013_*) |
| LIVE-014 | MUST | C1.5 | done (C1.5b) |
| LIVE-015 | MUST NOT | C2.2 | done (C2.2c: no Freeze control or hotkey) |
| LIVE-020 | MUST | C2.2 | done (C2.2c: HotkeyMap, caught in PreviewKeyDown on both windows, HotkeyMapTests.LIVE_020_*, OperatorViewModelTests.LIVE_020_*) |
| LIVE-021 | MUST | C2.2 | done (C2.2c: KeyRouter on the operator and Output windows, skipped in text fields, HotkeyMapTests.LIVE_021_*) |
| LIVE-022 | MUST | C2.2 | done (C2.2c: Page Up/Down, `.` (main and number pad) and B, HotkeyMapTests.LIVE_022_*) |
| LIVE-023 | COULD | none | kept off (owner, 2026-12-07) |
| LIVE-030 | MUST | C2.2 | done (C2.2a: crossfade clamped to 100-1000 ms, OutputDriverTests.LIVE_030_*; C2.2b: two-group crossfade, OutputStageTests.LIVE_030_*; C2.6a: library.json refuses a crossfade outside 100-1000 ms, SchemaAndValidationTests.LIVE_030_*, saved Cut applies at the next change, CompositionTests.LIVE_030_*; C2.6b: Cut / Crossfade and the duration slider, SettingsViewModelTests.LIVE_030_*) |
| LIVE-031 | MUST | C2.2 | done (C2.2b: Cut swaps at once, OutputStageTests.LIVE_031_*; G0 kept the crossfade; C2.6b: the setting stays visible; C9.2a: fades and dropped frames in the presenting summary, PresentingFiguresTests.LIVE_031_*; C9.2b reconsiders from the church figures) |
| LIVE-032 | MUST | C2.2 | partial (C2.2a: Go Live, Stop and Black/Clear/Logo use the setting's transition, OutputDriverTests; C2.2b: screen states fade as frames on the stage; C5.1b: Timer ticks never swap or fade, a fade carries the slot, OutputStageTests.TMR_010_LIVE_032_*, LIVE_032_*) |
| LIVE-033 | MUST NOT | C2.2 | partial (C2.2a: Cut setting sends Cut everywhere, OutputDriverTests.LIVE_033_*) |
| LIVE-040 | SHOULD | C1.5 | done (C1.5b logic; C2.2a: LoadedLibrary.Apply, SlideModels.Clear, OutputDriver.RefreshCurrent cuts; C2.2b: Composition applies watcher updates, CompositionTests.LIVE_040_*; C2.2c: rows rebuilt, position kept, OperatorViewModelTests.LIVE_040_*; C2.3c: our own Show saves, Composition.ApplySavedShow, CompositionTests.LIVE_040_saving_*; C2.5a: our own Service saves, Composition.ApplySavedService, CompositionTests.LIVE_040_a_service_editor_save_*; C2.5c: a fork saved while presenting stays on its slide, CompositionTests.LIVE_040_AS_06_*) |
| REM-001 | SHOULD | C8.1a | done in C8.1a: `RemoteHost`, Kestrel on every interface serving one page from embedded files (RemoteHostTests.REM_009_*); ASP.NET loads only while the remote is on (`RemoteControl`, measured) |
| REM-002 | SHOULD | C8.1a | done in C8.1a: `LocalSettings` RemoteEnabled/RemotePort (LocalDataTests.REM_002_*), Settings ▸ This computer rows and status line (RemoteSettingsTests.REM_002_*), port in use or reserved reported (RemoteHostTests.REM_002_*), 📱 Remote button only while running (OperatorViewModelTests.REM_002_*) |
| REM-003 | SHOULD | C8.1a | done in C8.1a: token cookie, redirect, constant-time check, 401 page (RemoteHostTests.REM_003_*); token made on first enable, Regenerate asks (RemoteSettingsTests.REM_003_*) |
| REM-004 | SHOULD | C8.1a | done in C8.1a: private-address filter (RemoteHostTests.REM_004_*) |
| REM-005 | SHOULD | C8.1a | done in C8.1a: Next, Previous, Screen set (RemoteHostTests.REM_005_*, RemoteControlTests.FUT_004_*); the page's buttons and Screen choice: owner checklist C8.1a |
| REM-006 | SHOULD | C8.1a | done in C8.1a: `RemoteView.State` and `TextOf` (RemoteViewTests.REM_006_*, RemoteViewTests.Q_011_*); the page: owner checklist C8.1a |
| REM-007 | SHOULD | C8.1a, C8.1b | done in C8.1a: SSE state on connect and on change, latest-only per phone, 8 streams (RemoteHostTests.REM_007_*); C8.1b adds the outline event |
| REM-008 | SHOULD | C8.1a | done in C8.1a: large Previous / Next at thumb height (owner checklist C8.1a) |
| REM-009 | MUST NOT | C8.1a, C8.1b | done in C8.1a: only the listed endpoints, POST header required (RemoteHostTests.REM_009_*); C8.1b adds `POST /api/goto` |
| REM-010 | SHOULD | C8.1a | done in C8.1a: first-time note once (RemoteSettingsTests.REM_010_*); firewall blocking can't be detected without administrator rights, so the checklist covers it |
| REM-011 | SHOULD | C8.1b | done in C8.1b: `RemoteView.Outline` (RemoteViewTests.REM_011_*), the outline event sent on connect and only when changed, `POST /api/goto` (RemoteHostTests.REM_011_*), as Operator (RemoteControlTests.REM_011_*); the Slides tab and its follow-the-current-Show rule: owner checklist C8.1b; C10.2: card outline in the Slide title color (FRD v0.5), todo |
| SCR-001 | MUST | C7.1a/b | done headless: C7.1a reader and cache, C7.1b `BibleImport` copies the XML to `bibles/{id}.xml` (BibleImportTests.SCR_001_*); C7.2b Settings ▸ Bibles Import… (SettingsBiblesViewModelTests.SCR_001_*) |
| SCR-002 | MUST | C7.1a | done |
| SCR-003 | MUST | C7.1a | done |
| SCR-004 | MUST | C7.1b | done headless (C7.1b: `Bible` record in `bibles/{id}.json`, name and abbreviation required, abbreviation at most 10 characters, `biblename` as the default name; BibleFilesTests.SCR_004_*, BibleImportTests.SCR_004_*); C7.2b Import… and Edit… with the name and abbreviation offered (SettingsBiblesViewModelTests.SCR_004_*) |
| SCR-005 | MUST | C7.1a | done |
| SCR-006 | MUST | C7.1a | done |
| SCR-007 | MUST | C7.2a/b | done (C7.2a: schema step to 3, `ScriptureSpec.Label`, `VersesPerSlide` dropped, `LibraryMigrations`; SchemaAndValidationTests.SCR_007_*; C7.2b: the Service Editor's Scripture panel, ServiceScriptureTests) |
| SCR-008 | MUST | C7.2a/b | done (C7.2a: `ScriptureGenerator`, `ScriptureItems`; ScriptureGeneratorTests.SCR_008_*, ScriptureItemsTests.SCR_008_*; C7.2b: the panel, Create sample Library makes the sample's slides, ServiceScriptureTests.SCR_008_*, ScriptureItemsTests.SCR_008_LIB_004_*) |
| SCR-009 | MUST | C7.2a/b | done (C7.2a: number runs at 0.6 × size; ScriptureGeneratorTests.SCR_009_*; C7.2b: Verse numbers switch, ServiceScriptureTests.SCR_009_*) |
| SCR-010 | MUST | C7.2a/b | done (C7.2a: `ReferenceText`, the `reference` box, per-slide lines with the abbreviation; ReferenceTextTests.SCR_010_*, ScriptureGeneratorTests.SCR_010_*, ScriptureItemsTests.SCR_010_*; C7.2b: Reference line switch and the no-box notice, ServiceScriptureTests.SCR_009_SCR_010_*) |
| SCR-011 | MUST | C7.2a/b | done (C7.2a: generated slides are ordinary slides in `ScriptureItem.Generated`; C7.2b: Edit slides… through `ServiceShowCopyTarget`, the first change sets `SlidesEdited`; ServiceScriptureTests.SCR_011_*) |
| SCR-012 | MUST | C7.2a/b | done (C7.2a: `SlidesEdited`, every change but the label regenerates and clears it; ScriptureItemsTests.SCR_012_*; C7.2b: the question, Cancel keeps the old value; ServiceScriptureTests.SCR_012_*) |
| SCR-013 | MUST | C1.3c, C7.2a | done (C1.3c: built-in Scripture Category; C7.2a: generated Shows in it with the item's Template, the Category default otherwise; ScriptureGeneratorTests.SCR_008_SCR_013_SCR_016_*) |
| SCR-014 | WITHDRAWN | none | withdrawn (owner, 2026-12-06: replaced by SCR-017) |
| SCR-015 | COULD | none | kept off (owner, 2026-12-07) |
| SCR-016 | MUST NOT | C7.2a/b | done (C7.2a: generated Shows have copyright None; ScriptureGeneratorTests.SCR_008_SCR_013_SCR_016_*) |
| SCR-017 | MUST | C7.2a/b | done headless (C7.2a: ScriptureGeneratorTests.SCR_017_*, AS01_ScriptureSlotTests); C7.2b measures with `SlideMeasure`; projector check in docs/checklists/C7.2.md |
| SCR-018 | MUST | C7.2a/b | done headless (C7.2a: ScriptureGeneratorTests.SCR_018_*) |
| SCR-019 | SHOULD | C7.2a/b | done headless (C7.2a: ScriptureGeneratorTests.SCR_019_*) |
| SCR-020 | MUST | C7.2a/b | done headless (C7.2a: `Passage.Segments`; ReferenceParserTests.SCR_006_SCR_020_*, ScriptureGeneratorTests.SCR_020_*) |
| SCR-021 | MUST | C7.2a/b | done (C7.2a: label, empty reference is an `UnfilledPlaceholder` in the sequence, Save as Service Template keeps the slot, sample slot; ServiceSequenceTests.SCR_021_*, ServiceCopyingTests.SVC_005_SCR_021_*, ScriptureCheckTests, AS01_ScriptureSlotTests; C7.2b: rows show the label as an Empty Placeholder and a filled slot's passage with "for …", ServiceScriptureTests.SCR_021_*) |
| SCR-022 | MUST | C7.3 | done (C7.3: ShowSlides.InsertAfter, ScriptureInsertion, ScriptureGenerator.Slides, InsertScriptureViewModel, ShowEditorViewModel.InsertScripture; ShowSlidesTests.SCR_022_*, ScriptureInsertionTests.SCR_022_*, InsertScriptureViewModelTests.SCR_022_*) |
| CHK-001 | MUST | C6.2a, C6.2b, C7 | done for C6.2 (C6.2a: `ServiceCheck` rules, ItemRulesTests, SlideRulesTests, ActionCheckRulesTests, EnvironmentRulesTests, ServiceCheckTests.CHK_001_*; C6.2b: `Composition.PreServiceCheckInput`, Home panel `CheckPanelViewModel`, CheckPanelViewModelTests.CHK_001_*, OperatorViewModelTests.CHK_001_*; C7.2a: Scripture Items, `ScriptureRule`, ScriptureCheckTests.CHK_001_*) |
| CHK-002 | MUST | C6.2a, C6.2b | done (C6.2a: `CheckDismissals`, `ServiceCheck.Visible`, ServiceCheckTests.CHK_002_*; C6.2b: × and Show again, CheckPanelViewModelTests.CHK_002_*) |
| CHK-003 | SHOULD | C6.2b | done (`OperatorViewModel.OpenWarning`, `ServiceEditors.Open(..., select)`; CheckPanelViewModelTests.CHK_003_*, OperatorViewModelTests.CHK_003_*) |
| CHK-004 | SHOULD | C6.2b | done (runs at Background priority after presenting starts, panel opens with warnings; OperatorViewModelTests.CHK_004_*) |
| SAFE-001 | MUST | C1.3, C2.3 | done for Shows (C1.3: draft store; C2.3c: ShowEditSession drafts, restore/discard on open, Save/Discard/Cancel on close, ShowEditSessionTests.SAFE_001_*, ShowEditorViewModelTests.SAFE_001_*; C2.5a: Service drafts, ServiceEditSessionTests.SAFE_001_*; C2.5b: Service editor restore and close prompt, ServiceEditorViewModelTests.SAFE_001_*; C2.7: a copy editor's Save asks over the copy editor, ServiceSlideEditingTests.SAFE_001_*; C3.1a: Template drafts, TemplateEditSessionTests.SAFE_001_*; C3.1b: Template editor draft and close prompt, TemplateEditorViewModelTests.SAFE_001_*); other editors in their chunks, startup restore of all drafts in C9.1 |
| SAFE-002 | MUST | C1.3, C2.3 | done for Shows (C1.3: draft store, outside the Library; C2.3c: 30 s autosave and on losing focus, ShowEditSessionTests.SAFE_002_*, ShowEditorViewModelTests.SAFE_002_*; C2.5a: Service drafts, ServiceEditSessionTests.SAFE_002_*) |
| SAFE-003 | MUST | C2.3 | done for Shows and Services (C2.3: UndoHistory, whole-Show history, ShowEditorViewModelTests.SAFE_003_*; C2.5b: whole-Service history, 50 steps, ServiceEditorViewModelTests.SVC_002_SAFE_003_*; C3.1b: whole-Template history, 50 steps, TemplateEditorViewModelTests.SAFE_003_*) |
| SAFE-004 | SHOULD | C9.1 | done (C9.1a: LeftoverDraftsTests.SAFE_004_*, CrashReopenTests.SAFE_004_*; Home notice, restoring stays in each editor) |
| SAFE-005 | SHOULD | C9.1 | done (C9.1a: LastSessionStoreTests.SAFE_005_*, LastSessionRecorderTests.SAFE_005_*, CrashReopenTests.SAFE_005_*) |
| SAFE-006 | MUST | C9.1 | done (C1.5b: a throwing session listener doesn't stop a move; C2.2a: a failed Service state save is logged, presenting goes on; C2.2b: a failed render keeps the last frame, OutputStageTests.SAFE_006_*, FileLog never throws, unhandled exceptions logged and handled, the Output can't be closed by itself; C4.1b: a missing or unplayable audio file or a device change shows a notice and presenting goes on, OperatorViewModelTests.SAFE_006_*, NAudioPlayerTests.SAFE_006_*; C9.1b: the watcher, Cue poller and render thread log and carry on, the remote answers 500 and goes on, ErrorGuard logs and shows a Home notice for 60 s, WatchingTests, CuePollerTests, RenderThreadTests, RemoteHostTests and ErrorGuardTests SAFE_006_*) |
| SAFE-007 | MUST NOT | C9.1 | done (no history feature exists; confirmed in the C9.1 plan) |
| IMP-001 | SHOULD | C10.8 | todo (raised from COULD, FRD v0.5) |
| IMP-002 | SHOULD | C10.8 | todo (raised from COULD, FRD v0.5) |
| IMP-003 | SHOULD | C10.7 | todo (raised from COULD, FRD v0.5) |
| IMP-004 | COULD | none | kept off (owner, 2026-12-07): done by hand |
| FUT-001 | MUST | C1.5, C2.1 | partial (C1.1: types and file format; behavior in later chunks) |
| FUT-002 | MUST | C1.5, C2.1 | todo |
| FUT-003 | MUST | C1.5, C2.1 | partial (C2.1a: RenderedSlide keeps background and text layers apart, SlideVisual composes them; the Output uses the same layering in C2.2) |
| FUT-004 | SHOULD | C1.5, C2.1, C8.1a | partial: the phone remote calls the same command API as the Operator (RemoteControlTests.FUT_004_*) |
| SHOW-008 | MUST | C1.2a (flag), C1.2b (rules), C2.4 (UI) | done (C1.2b; C2.4c: Skip check boxes, disabled with the reason for cued audio, ShowEditorShellTests.SHOW_008_*, ShowEditorShellTests.SVC_025_*; C2.7: right-click Skip, catalog editor only) |
| SVC-027 | MUST | C1.2b, C2.5 | done (C1.2b logic; C2.5b Add copies the catalog Skipped marks, ServiceEditorViewModelTests.SVC_020_SVC_027_*; C2.7: no Skipped marks in a copy editor, ServiceSlideEditingTests.SVC_027_*) |
| SVC-028 | SHOULD | C1.2b, C2.5 | done (C1.2b logic; C2.5b Reset to catalog defaults, ServiceEditorViewModelTests.SVC_028_*) |
| LIVE-017 | MUST | C1.5, C2.2 | done (C1.5 logic; C2.2c: greyed with a SKIPPED badge, clicking displays it, OperatorViewModelTests.LIVE_017_*) |
| TPL-014 | MUST | C1.2a | logic done (C1.2a) |
| LIB-013 | MUST | C1.3c, C1.4, C6.1, C6.2 | partial (C1.3c: state file and repository; C1.4a: watched; C2.5a: deleted with its Service, ServiceOperationsTests.LIB_013_*; C6.1: the Mode switch is saved, ServiceStateRecorderTests.MODE_002_*; dismissals in C6.2); C10.1: unused `LogPromptDeclined` dropped, Service state version 2 (SchemaAndValidationTests.LIB_013_*), done |
| CAT-010 | MUST | C1.3c, C2.4, C7.2 | partial (C1.3c: added on load, save refused without it; C2.4a: renamed but never removed, CategoryEditing.CanRemove, CatalogEditingTests.CAT_010_*; C2.4b: Delete disabled with the reason, CategoriesViewModelTests.CAT_010_*; C7.2a: generated Shows go in it, the sample gives it a "Scripture" Template) |
| LIVE-018 | MUST | C1.5, C2.2 | done (C1.5b logic; C2.2a: OutputDriver sends black when not presenting; C2.2b: OutputStageTests.LIVE_018_*, CompositionTests) |
| LIVE-041 | MUST | C1.5 | done (C1.5b) |
| LIVE-042 | SHOULD | C3.4 | done in C3.4b: OperatorViewModel.EditSlideCommand, slide context menu in MainWindow.xaml, ServiceEditors.EditFromOperator, ServiceEditorViewModel.SelectItem, ServiceEditorWindow.EditSlidesAt, OperatorViewModelTests.LIVE_042_*, ServiceOperatorEditingTests.LIVE_042_* |
| LIVE-043 | SHOULD | C3.4 | done in C3.4b: OperatorViewModel.SetSkippedCommand, SlideRow.SkipBlockedReason, ServiceEditorViewModel.SkipAndSave, ServiceSkipping, ServiceEditors.SkipFromOperator, OperatorViewModelTests.LIVE_043_*, ServiceOperatorEditingTests.LIVE_043_*, CompositionTests.LIVE_043_LIVE_040_* |
| MODE-005 | MUST | C1.5, C2.2 | done (C1.5b logic; C2.2a: ServiceStateRecorder writes the Mode, ServiceStateRecorderTests; C2.2b: wired, CompositionTests.LIVE_009_*; C2.2c: Go Live and Rehearse buttons, Mode badge, OperatorViewModelTests.MODE_005_*) |
| MODE-006 | MUST | C5.2h | done (docs/plans/C5.2h.md): `OperatorViewModel.IsEndLiveArmed` (10 s on IClock, checked each second), the label under Go Live without changing the toolbar height, OperatorViewModelTests.MODE_006_*; checklist docs/checklists/C5.2h.md |
| MODE-007 | MUST | C5.2h | done (docs/plans/C5.2h.md): `OperatorViewModel.ConfirmClose`, `IOperatorPrompts` / `OperatorPrompts` (Cancel the default), asked before the editors on closing, OperatorViewModelTests.MODE_007_*; checklist docs/checklists/C5.2h.md |
| ACT-005 | MUST | C1.5, C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_005_*) |
| ACT-006 | MUST | C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_006_*) |
| ACT-033 | MUST | C1.3c, C5.2 | done (C5.2a: run by the ActionProcessor, ActionTests.ACT_033_*) |
| AUD-021 | MUST | C4.1 | done (C4.1a: AudioController rules on a fake player, AudioControllerTests.AUD_021_*) |
| TMR-017 | MUST | C5.1 | done (C5.1a: TimerTests.TMR_017_*) |
| CCLI-018 | WITHDRAWN | none | withdrawn (owner, 2026-12-06, C6.1 plan) |
| SHOW-009 | SHOULD | C10.2 | todo (new in FRD v0.5: Slide title colors) |
| AUD-022 | SHOULD | C10.3 | todo (new in FRD v0.5: fade-out on stop) |
| AUD-023 | SHOULD | C10.2 (field), C10.3 | todo (new in FRD v0.5: per-song volume) |
