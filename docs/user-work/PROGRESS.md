# Progress of the user guide

The state of the writing (USER-DOCS-PLAN 9). The `/docs-*` commands keep their state in this file and nowhere else. Statuses: `skeleton` (front matter and "This page is being written." only), `drafted` (written and checked by the writer), `reviewed` (passed a separate `/docs-review` session), `owner-checked` (read by the owner).

## Batches

In order. **Owner** marks a batch that needs the owner: `/docs-next` and `/docs-run` stop before it (W2, W9a, W10) or after it (W3).

| Batch | Topics | Owner | How |
|---|---|---|---|
| W2 | the five model topics | before: written by hand with the owner, who reviews the models in place of a review session | by hand |
| W3 | Quick start, the three lessons, Sunday card | after: the first-time volunteer test. Deferred by the owner (2026-12-11), so later batches go on without it; do it before W10. | `/docs-next` or `/docs-run` |
| W4a | Concepts (8) | | `/docs-run` |
| W4b | Presenting (10) | | `/docs-run` |
| W4c | Troubleshooting (12) | | `/docs-run` |
| W5 | Preparing a Service (10), Scripture (2) | | `/docs-run` |
| W6a | Shows, first 9 | | `/docs-run` |
| W6b | Shows, last 9 | | `/docs-run` |
| W6c | Templates (6) | | `/docs-run` |
| W7 | Audio (4), Automation (7); the recipes tried step by step | | `/docs-run` |
| W8 | Phone remote, CCLI, Library and computers, `install`, `first-start` (12) | | `/docs-run` |
| W9a | Screen reference (10) and the screenshots | before: screenshots need the owner | by hand |
| W9b | Reference tables (8) | | `/docs-run` or by hand |
| W10 | final pass (USER-DOCS-PLAN 9.7): index *see* entries, cross-references, overlaps, phrasebook; Help home and glossary checked against the finished guide | before: the find-it test needs the owner | by hand |

## Topics

In contents order. **Open points** holds what a later session or the owner must still do for that topic.

| Topic | Batch | Status | Open points |
|---|---|---|---|
| `help-home` | W1 | drafted | Written in W1; W10 reviews it against the finished guide. |
| `start/install` | W8 | reviewed | Agrees with `docs/install/Read me first.txt`. Try the setup steps (below). |
| `start/first-start` | W8 | reviewed |  |
| `start/quick-start` | W3 | reviewed | Only a computer with no Library offers **Create sample Library...**. The page says so; decide whether the app should offer it elsewhere too. |
| `start/quick-start-present` | W3 | reviewed | First-time volunteer test, deferred by the owner (2026-12-11). Try the steps (below). |
| `start/quick-start-prepare` | W3 | reviewed | Try the steps (below). |
| `start/quick-start-new-song` | W3 | reviewed | Try the steps (below). |
| `start/sunday-card` | W3 | reviewed | Must stay on one Letter page: print it again after any change. |
| `concepts/how-it-fits-together` | W4a | reviewed |  |
| `concepts/shows-and-slides` | W4a | reviewed |  |
| `concepts/catalog-and-service-copies` | W2 | owner-checked |  |
| `concepts/templates-explained` | W4a | reviewed |  |
| `concepts/placeholders-and-service-templates` | W4a | reviewed |  |
| `concepts/rehearse-and-live` | W4a | reviewed |  |
| `concepts/automation-explained` | W4a | reviewed |  |
| `concepts/library-and-sync` | W4a | reviewed | Try the Google Drive clash (below). |
| `concepts/saving-and-undo` | W4a | reviewed |  |
| `present/choose-service-to-present` | W4b | reviewed |  |
| `present/start-and-stop-presenting` | W4b | reviewed |  |
| `present/move-through-slides` | W4b | reviewed |  |
| `present/black-clear-logo` | W4b | reviewed |  |
| `present/use-keyboard-or-clicker` | W4b | reviewed |  |
| `present/audio-while-presenting` | W4b | reviewed | Try the steps with a real audio file (below). |
| `present/automation-while-presenting` | W4b | reviewed |  |
| `present/fix-slide-during-service` | W4b | reviewed | Try the steps (below). |
| `present/check-the-service` | W4b | reviewed |  |
| `present/after-a-crash` | W4b | reviewed | Try the Task Manager line (below). |
| `prepare/weekly-routine` | W5 | reviewed |  |
| `prepare/create-service` | W5 | reviewed |  |
| `prepare/add-shows-to-service` | W5 | reviewed |  |
| `prepare/fill-placeholder` | W2 | owner-checked |  |
| `prepare/add-placeholder` | W5 | reviewed |  |
| `prepare/arrange-service` | W5 | reviewed |  |
| `prepare/skip-slides-in-service` | W5 | reviewed |  |
| `prepare/edit-show-in-service` | W5 | reviewed | |
| `prepare/fill-in-variables` | W5 | reviewed |  |
| `prepare/add-scripture-reading` | W5 | reviewed | |
| `prepare/save-service-template` | W5 | reviewed |  |
| `shows/find-show` | W6a | reviewed |  |
| `shows/create-show` | W6a | reviewed |  |
| `shows/new-show-from-text` | W6a | reviewed |  |
| `shows/import-freeshow` | W6a | reviewed | Try the steps on a real FreeShow folder (below). |
| `shows/manage-shows` | W6a | reviewed |  |
| `shows/manage-categories` | W6a | reviewed |  |
| `shows/arrange-slides` | W6a | reviewed |  |
| `shows/edit-slide-text` | W6a | reviewed |  |
| `shows/text-too-long` | W6a | reviewed | Renamed "Make text fit on a slide": a task title starts with a verb. |
| `shows/text-boxes` | W6b | reviewed |  |
| `shows/slide-pictures` | W6b | reviewed |  |
| `shows/slide-background` | W6b | reviewed |  |
| `shows/insert-tokens` | W6b | reviewed |  |
| `shows/insert-scripture-into-show` | W6b | reviewed |  |
| `shows/song-details` | W6b | reviewed | Renamed "Fill in song details: ...": a task title starts with a verb. |
| `shows/skip-slides-by-default` | W6b | reviewed |  |
| `shows/auto-advance` | W6b | reviewed |  |
| `shows/fonts` | W6b | reviewed |  |
| `templates/create-template` | W6c | reviewed |  |
| `templates/copyright-box` | W6c | reviewed | |
| `templates/shadow-outline` | W6c | reviewed |  |
| `templates/template-pictures` | W6c | reviewed |  |
| `templates/choose-template` | W6c | reviewed |  |
| `templates/manage-templates` | W6c | reviewed | |
| `audio/add-audio` | W7 | reviewed | Try the steps with a real MP3 (below). |
| `audio/tap-cues` | W7 | reviewed | Try the steps with a real MP3 (below). There's no button that clears every Cue at once, so "Start over" clears them one by one. If the app gets one, shorten it. |
| `audio/adjust-cues` | W7 | reviewed |  |
| `audio/audio-rules` | W7 | reviewed |  |
| `automation/timers` | W7 | reviewed |  |
| `automation/show-timer` | W7 | reviewed | Try <kbd>Ctrl</kbd>+<kbd>A</kbd> on the token (below). |
| `automation/actions` | W7 | reviewed |  |
| `automation/recipe-countdown-loop` | W7 | reviewed | Run in code, not on the screen (below). |
| `automation/recipe-announcement-loop` | W7 | reviewed |  |
| `automation/recipe-start-audio` | W7 | reviewed | Run in code, not on the screen (below). |
| `automation/automation-safety` | W7 | reviewed |  |
| `scripture/import-bible` | W5 | reviewed | Try a full Bible file (below). |
| `scripture/scripture-slides` | W5 | reviewed |  |
| `remote/set-up-remote` | W8 | reviewed | Try the steps with a real phone (below). |
| `remote/use-remote` | W8 | reviewed | Try the steps with a real phone (below). |
| `ccli/ccli-setup` | W8 | reviewed |  |
| `ccli/ccli-report` | W8 | reviewed | A log made by mistake can only be removed in File Explorer, where its name is a code. The page has the reader check the name in Notepad. If the app gets a button for it, shorten that part. |
| `library/change-library-folder` | W8 | reviewed | |
| `library/two-computers` | W8 | reviewed | Try the Google Drive steps (below). |
| `library/library-problems` | W8 | reviewed |  |
| `library/get-old-version-back` | W8 | reviewed | Try the Google Drive steps (below). |
| `library/back-up-library` | W8 | reviewed |  |
| `library/clean-up-media` | W8 | reviewed | Try it with a Library in Google Drive (below). |
| `screens/home` | W2 | owner-checked | W9a adds the picture (shot list below). |
| `screens/output` | W9a | drafted | Picture to add (shot list below). |
| `screens/catalog` | W9a | drafted | Picture to add (shot list below). |
| `screens/categories` | W9a | drafted | Picture to add (shot list below). |
| `screens/services` | W9a | drafted | Picture to add (shot list below). |
| `screens/templates` | W9a | drafted | Picture to add (shot list below). |
| `screens/settings` | W9a | drafted | Picture to add (shot list below). |
| `screens/show-editor` | W9a | drafted | Picture to add (shot list below). |
| `screens/service-editor` | W9a | drafted | Picture to add (shot list below). |
| `screens/template-editor` | W9a | drafted | Picture to add (shot list below). |
| `screens/dialogs` | W9a | drafted | Picture to add (shot list below). |
| `reference/keyboard` | W2 | owner-checked |  |
| `reference/tokens` | W9b | reviewed |  |
| `reference/triggers-and-commands` | W9b | reviewed |  |
| `reference/check-warnings` | W9b | reviewed |  |
| `reference/scripture-references` | W9b | reviewed |  |
| `reference/settings-list` | W9b | reviewed |  |
| `reference/file-locations` | W9b | reviewed | Try removing a Bible by hand (below). |
| `reference/slide-title-colors` | W9b | reviewed |  |
| `reference/not-in-churchslides` | W9b | reviewed |  |
| `reference/glossary` | W1 | drafted | Written in W1; W10 reviews it against the finished guide. Show Kind wrongly says the Kind decides what counts for CCLI: a CCLI number and no **Public Domain** decide it (CCLI-002). |
| `troubleshooting/troubleshooting` | W4c | reviewed |  |
| `troubleshooting/projector-shows-desktop` | W2 | owner-checked | Try the steps on the projector (below). |
| `troubleshooting/text-cut-off` | W4c | reviewed |  |
| `troubleshooting/wrong-font` | W4c | reviewed | Try installing a font (below). |
| `troubleshooting/changed-elsewhere` | W4c | reviewed |  |
| `troubleshooting/opens-read-only` | W4c | reviewed | Renamed: the old title said the file opens read only, but the editor doesn't open at all, only a message (LIB-004). The Show still presents. |
| `troubleshooting/missing-show` | W4c | reviewed | Try Google Drive's trash (below). |
| `troubleshooting/no-sound` | W4c | reviewed | Try the sound device steps (below). |
| `troubleshooting/slides-move-by-themselves` | W4c | reviewed |  |
| `troubleshooting/remote-wont-connect` | W4c | reviewed | Try the Windows steps with a real phone (below). |
| `troubleshooting/slow-start` | W4c | reviewed | Try the Google Drive setting (below). |
| `troubleshooting/drafts-notice` | W4c | reviewed | |
| `troubleshooting/report-a-problem` | W4c | reviewed |  |

## Screenshots to take (W9a)

For the owner. The pages are written without pictures, because the build fails on a missing file. Once a PNG is in `docs/user/images/`, the next session puts the line `![alt](../images/<file>)` at the top of the page (first line after the front matter, as in WRITING-GUIDE section 4), compresses it under 150 KB, and removes its row here.

How to take them: the sample Library (**Create sample Library...** into an empty folder), Windows display scaling at 100%, each window at the size it opens at, unless the row says otherwise. Crop to the window, title bar included, with no desktop around it. Nothing drawn on the pictures. <kbd>Alt</kbd>+<kbd>Print Screen</kbd> copies the window in front; paste it into Paint and save as PNG.

| File | Page | What's on screen | Alt text |
|---|---|---|---|
| `home.png` | `screens/home` | Home, maximized on a 1440×900 screen, Rehearsing "Sunday Service", on the first slide of Amazing Grace, Check panel closed | The Home screen rehearsing Sunday Service, on the first verse of Amazing Grace |
| `output.png` | `screens/output` | The Output at 1440×900 with Amazing Grace, verse 1. Easier rendered by `RenderHarness` (USER-DOCS-PLAN 5.4) than shot on a projector | The Output on the projector, showing the first verse of Amazing Grace |
| `catalog.png` | `screens/catalog` | The Catalog as it opens, nothing typed, sorted by title | The Catalog with the sample Library's Shows, sorted by title |
| `categories.png` | `screens/categories` | Categories, with a song Category selected | The Categories window with the sample Library's Categories |
| `services.png` | `screens/services` | Services, **Services** tab, "Sunday Service" selected | The Services window with Sunday Service in the list |
| `templates.png` | `screens/templates` | Templates, with the Library's default Template selected so "Default for: Library" shows | The Templates window with the sample Library's Templates |
| `settings.png` | `screens/settings` | Settings at the **Library** tab | Settings at the Library tab, with the sample Library's logo and CCLI license |
| `show-editor.png` | `screens/show-editor` | Amazing Grace in the Show Editor, **Slides** tab, verse 1 selected, the cursor in its words | The Show Editor with the first slide of Amazing Grace |
| `show-editor-audio.png` | `screens/show-editor` (under **Audio**) | "River of Grace", **Audio** tab, with a real MP3 added and a few Cues tapped | The Audio tab of the Show Editor, with the timeline and a Cue for each slide |
| `show-editor-actions.png` | `screens/show-editor` (under **Actions**) | A Show with an auto-advance slide, **Actions** tab, that slide selected | The Actions tab of the Show Editor, with an Action that moves to the next slide |
| `service-editor.png` | `screens/service-editor` | "Sunday Service" in the Service Editor, **Shows** tab, Amazing Grace selected | The Service Editor with the Shows of Sunday Service |
| `service-editor-variables.png` | `screens/service-editor` (under **Variables**) | The same, **Variables** tab, `preacher` filled in | The Variables tab of the Service Editor, with the preacher filled in |
| `template-editor.png` | `screens/template-editor` | The Library's default Template in the Template Editor, its "body" box selected | The Template Editor with the box for the words selected |
| `new-show-from-text.png` | `screens/dialogs` and lesson 3 | New Show from text, with a short song pasted so **Preview** shows three slides | The New Show from text window, with pasted words and their slides in Preview |
| `import-freeshow.png` | `screens/dialogs` | Import from FreeShow with a real FreeShow folder chosen. Skip it if no folder is at hand | The Import from FreeShow window, with a list of FreeShow shows |
| `insert-scripture.png` | `screens/dialogs` | Insert Scripture, "Rom 8:28-30" typed, both check boxes selected | The Insert Scripture window, with a reference typed |
| `clean-up-media.png` | `screens/dialogs` | Clean up unused media after a picture was added to a slide and the slide deleted, so the list has one file | The Clean up unused media window, listing one picture nothing uses |
| `phone-remote.png` | `screens/dialogs` | The Phone Remote window with the remote on | The Phone Remote window with its QR code |
| `quick-start-rehearse.png` | `start/quick-start-present` | Home a moment after **Rehearse**, the blue **Rehearse** button and the yellow frame on the slide | Home while rehearsing, with the slide on the Output framed in yellow |
| `quick-start-fill.png` | `start/quick-start-prepare` | The Service Editor filling "Opening song", with "Fill from the Catalog" and **Fill** on the right | The Service Editor filling the Placeholder Opening song from the Catalog |

The phone remote's QR code holds the access code. If the picture will be public, choose **Regenerate token…** after taking it.

## Steps to try in the app

Steps a writer couldn't confirm from the code or a test, for the owner to try on the sample Library in one sitting. Each line: topic, step, what to look for. Remove a line once tried, fixing the topic if it was wrong.

- `projector-shows-desktop`, step 3: <kbd>Windows</kbd>+<kbd>P</kbd> ▸ "Extend" with the projector connected. The slides move to the projector without restarting.
- `projector-shows-desktop`, step 5: make the projector the main display, then follow the step. After ChurchSlides is opened again, Home is on your own screen and the slides are on the projector.
- `quick-start-present`, all steps, on a computer with one screen: clicking Home sends the "ChurchSlides Output" window behind it, and the **Current** picture shows everything the steps describe.
- `quick-start-prepare`, all steps. The choices, searches and warnings were run in code on the sample Library. Look for the windows opening and closing as the steps say, and the warning in step 3 of "Check it" opening the Service Editor at "Response song".
- `quick-start-new-song`, "Paste the words": copying the words from the browser keeps the empty lines.
- `keyboard`, "While presenting": a real clicker moves the slides and turns Black on and off.
- `library-and-sync`, "When two computers change the same thing": with one computer offline, save the same Show on both, then go online. See whether Google Drive leaves a second file, such as one with "(1)" in its name, and whether Home then shows **Library problems**.
- `fix-slide-during-service`, "Steps", while presenting: the Show Editor opens in front of the Service Editor at the right slide. After **Save** the Output shows the correction, and after a click on Home's title bar the keys move the slides again.
- `audio-while-presenting`, all steps, with a real MP3 added to "River of Grace" (the sample has no audio file): **Play**, **Restart** and **Stop** do what the steps say, and the audio fades out when you go to another Show.
- `after-a-crash`, "If something goes wrong": while you rehearse, end ChurchSlides in Task Manager and open it again. The yellow message shows, and the slide that was showing has the blue frame.
- `wrong-font`, "Fix": install a font with "Install for all users", then open ChurchSlides again. The font is in the font lists and **Check** no longer names it. Also see whether plain "Install", which needs no administrator, is enough.
- `missing-show`, step 3: delete a Show that a Service uses, then restore its file from Google Drive's trash. The Show comes back in the Service without a restart.
- `no-sound`, step 4: while a song plays, choose another output in Windows, then unplug the speakers in use. The sound moves over, or the message "Audio stopped: output device changed" shows and **Play** starts it again.
- `remote-wont-connect`, steps 5 and 6, with a phone: the names "Private network" and "Allow an app through Windows Firewall" on the church computer's Windows, and the name ChurchSlides has in the firewall's list.
- `slow-start`, step 5: what Google Drive for desktop calls the setting that keeps files on the computer ("Mirror files" or "Available offline").
- `import-bible`, steps 3 to 7, with a Zefania XML file of a whole Bible: the name from the file shows, the import finishes in a reasonable time, and a reading from it has the right words.
- `import-freeshow`, steps 3 to 9, with a real FreeShow folder: it's named "FreeShow" in Documents unless someone moved it, its shows fill the list, and an imported song has its slides in the right order.
- `add-audio`, steps 2 to 6, with a real MP3 that starts with silence: the trim cuts it off, the darker part shows on the timeline, and **Volume** changes the sound while it plays.
- `tap-cues`, all steps, with the same MP3: <kbd>Space</kbd> works right after a click on **▶ Play**, and after a click on a slide's title in the list. Then click **■ Stop** and **Undo**: one tap goes at a time.
- `show-timer`, steps 2 to 5: after **Add Text Box**, **Insert ▾** ▸ **Timer** isn't gray, and <kbd>Ctrl</kbd>+<kbd>A</kbd> and a new size make the countdown larger.
- `recipe-countdown-loop`, all steps and "Try it", on a new Show. The choices, the loop and the jump were run in code on the sample Library. Look for the controls being where the steps say.
- `recipe-start-audio`, all three lists, with a real MP3: the audio starts at the first slide, after the wait if there is one, and the next Show comes when it ends.
- `install`, "Steps" and "Remove ChurchSlides": the setup windows have the buttons and the box the steps name, "Windows protected your PC" looks as described, and ChurchSlides is in the list of installed apps.
- `set-up-remote`, steps 4 to 9, with a phone, on a computer where the remote was never on: the message and the Windows question come in that order, and the camera offers the link.
- `use-remote`, all steps, with the same phone: the pages match the words.
- `two-computers`, steps 2, 3 and 7: the name "My Drive" in File Explorer, and what Google Drive calls keeping one folder on the computer. Also whether a church that uses two Google accounts can share the folder; the page asks for one account.
- `get-old-version-back`, steps 5 to 10: Google Drive's names "File information", "Manage versions", "Trash" and "Restore", whether a version downloads with the same file name, and whether ChurchSlides shows the older version by itself.
- `clean-up-media`, step 5, with the Library in Google Drive (both "Mirror files" and online only): **Move to Recycle Bin** works, or the page shows "This Library's drive has no Recycle Bin…".
- `file-locations`, "To remove a Bible": close ChurchSlides, move a Bible's two files out of `bibles`, open it again. The Bible is gone from **Settings ▸ Bibles**, no Library problem shows, and a reading that used it keeps its slides and warns "the Bible isn't in this Library".
- `output`, "Where it goes": with no second display, the "ChurchSlides Output" window can be moved and resized, and the slide stays whole in it.
- `service-editor`, "The Shows list": right-click a Catalog Song ▸ **Edit slides…** asks "Edit the catalog song" or "Make a copy for this Service only", as a double-click on its slide does.
- `settings`, "This computer": after **Choose another folder…** and **Save**, the question offers "Restart now" and "Later", and "Restart now" is gray while presenting.
- `dialogs`, "Phone Remote": the web address under the QR code can be selected and copied.

## Notes for the next session

Short notes a writer leaves for later batches: wordings settled, labels missing from `UI-LABELS.md`, links to add once a topic is written. Remove a note once acted on.

- W9a (2026-12-13): the ten screen pages are drafted without pictures; the shot list above has what to take. When the pictures come, add each with the line at the top of its page (and under the **Audio**, **Actions** and **Variables** headings for the tab shots), then the two Quick start ones. Run the build: it fails on a missing image, so add a page's line only once its file is there.
- W9a: the editors' pages open with a "Top of the window" table (**Undo**, **Redo**, **Save**), and the Show Editor and Service Editor split their main tab with `###` headings. "Questions ChurchSlides asks" in `dialogs` holds the prompts from `UI-LABELS.md`.
- W9a: labels made in code and missing from `UI-LABELS.md`, so in quotes: "Add from the Catalog", "Fill from the Catalog", "Variables (… not filled)", "… skipped" (Service Editor), "Default for: …", "Open in the Template Editor: close it to rename or delete the Template." (Templates), "The Scripture Category is built in." (Categories), "Save the settings first", "Starts only with a Start Timer Action.", "(not installed on this computer)" (Settings), "No network found." (Phone Remote), "Save changes to "…"?" and the column names of the Catalog.
- W9b (2026-12-11): the reference tables are written. W9a `settings` can link each control to `settings-list` (one row per setting, with what it starts as), and `show-editor` and `service-editor` the **Actions** tab to `triggers-and-commands`. Every Check message is quoted in `check-warnings`, grouped by what they're about (the panel lists them in another order, so the page doesn't claim one); if a message changes in `ItemRules.cs`, `SlideRules.cs`, `ActionCheckRules.cs` or `EnvironmentRules.cs`, change it there too.
- W9b: labels made in code and missing from `UI-LABELS.md`, so in quotes: "Automatic" and the eight color names under **Title color** (`ShowEditorWindow.xaml.cs`, `SlideTitleColors.cs`), and "Automatic: the first display that isn't the main one" in **Output display** (`SettingsViewModel.cs`). W9a `show-editor` and `settings` need them.
- W8 review (2026-12-11): facts for later batches. A second copy of a "service-state" file is a Library problem too, though it has no title. It holds only the Mode and the hidden warnings (W9b `file-locations`). **Clean up…** is gray for unsaved changes on the **Library**, **Variables** or **Timers** tab, not **This computer** (W9a `settings`).
- W8 (2026-12-11): facts for later batches. Settings opens at the **Library** tab. The **Phone Remote** window closes by itself when the remote restarts, for example after a new port or token. The remote stays on after ChurchSlides is closed and opened. The port must be from 1024 to 65535, and starts as 8088 (W9b `settings-list`). Only a file in the Library's own folders can be a Library problem: a copy of `library.json` or `categories.json` is ignored without a word (W9b `file-locations`).
- W8: labels made in code and missing from `UI-LABELS.md`, so in quotes: "Restart now", "Later" and "New code" (Settings), and everything on the phone's page ("Controls", "Slides", "Next", "Previous", "Screen", "Normal"). W9a `settings` and `dialogs` need them.
- W7 review (2026-12-11): facts for later batches. A Timer for a time of day that nothing has started still shows the time left, but never ends, so no Action runs. Removing a Show from a Service makes an Action's "Go to slide" into it warn about a slide, not a Show (W9b `check-warnings`).
- W7 (2026-12-11): facts for later batches. A delayed or Timer Action in the Service runs wherever you are, so "Go to Show" at zero takes you back to that Show's first slide even if you're already on it. "Timer expired" on a slide runs only while that slide shows. A Placeholder keeps its Actions when it's filled and when it's emptied. A slide has one Cue. "Used in" on the **Timers** tab counts only Catalog Shows.
- W7: labels made in code and missing from `UI-LABELS.md`, so in quotes: "No color change", "Red", "Orange" and "Yellow" (**Timers** tab), "Used in: …" and "Not used by any Show", "Missing slide" and "Missing Show" (**Actions** tab), and all the Triggers and Commands. The code is in `SettingsTimerRow.cs`, `CommandRowViewModel.cs` and `ActionText.cs`. W9a `settings`, `show-editor` and `service-editor`, and W9b `triggers-and-commands`, need them.
- W6c (2026-12-11): facts for later batches. A box added to a Template is only on slides made afterward. A reading gets only the box named "reference", after **Regenerate** (if **Reference line** is selected). A Template can't be renamed in its editor: **Rename…** there is for the box. **Duplicate** copies the saved Template, not unsaved changes. A picture added to a Template is copied into the Library at once, a background only at **Save** (W8 `clean-up-media`). The warning before renaming or removing a box counts Catalog Shows only, not a Service's own copies.
- W6c: labels made in code and missing from `UI-LABELS.md`, so in quotes: "Built-in plain" (Settings), "Category's default (…)" (**Default Template** on the **Details** tab), "Missing Template (…)" (Settings and Categories), "Default for: …" (Templates window), "Picture: …" and the "©" in the **Boxes** list. W9a `templates`, `template-editor` and `settings` need them.
- W6b review (2026-12-11): facts for later batches. Detaching a box doesn't clear "is not in the Template" (W9b `check-warnings`). In the font lists, the standard fonts come first, then a line, then every installed font, the standard ones again too. "Other name…" under **Insert ▾** puts in a Timer's name without making the Timer (W7 `timers`, `show-timer`).
- W6b (2026-12-11): facts for later batches. A slide's own background stays when its Template changes. A new picture on a slide starts as "Fit", a new background as "Fill". The copyright line's usual format already has "©" (W8 `ccli-setup`). A Service made from a Service Template keeps that Template's skips, not the Catalog's marks.
- W6b: auto-advance is an ordinary Action on the slide (Slide displayed, a wait, Next slide), so it's on the **Actions** tab too. On the last slide it goes to the next Show. `show-timer` (W7) explains the Text Box a Timer needs; `insert-tokens` and `text-boxes` link there or have the steps.
- W6b: labels made in code and missing from `UI-LABELS.md`, so in quotes: "New Variable…", "Other name…", "Insert Variable", "Detached", "Show default (…)", and the choices in **Fit** ("Fit", "Fill", "Stretch") and **Copyright placement** ("None", "First slide", "Last slide"). W9a `show-editor` needs them.
- W6a review (2026-12-11): the windows opened from the Catalog (Categories, New Show from text, Import from FreeShow) block every other window until they're closed, so a step that needs the Show Editor must first close them (W9a `categories`).
- W6a (2026-12-11): facts for later batches. A copied slide keeps its title, title color, "Skipped" mark and Actions (auto-advance too), but has no Cue (W7). Deleting a Category moves its Catalog Shows, but not a Service's own copies: those get the Library's Template.
- W6a: labels made in code and missing from `UI-LABELS.md`, so in quotes or plain text: the Catalog's column names "Last used" and "Times used", the marks "in lyrics" and "CCLI number", "Automatic" in **Title color**, and the lists that start with "Align", "Vertical" and "Spacing" in the Show Editor. W9a `catalog` and `show-editor` need them.

- W5 (2026-12-11): facts for later batches. There's no button to remove a Bible (W8, W9b `file-locations`). Slides of a reading keep the Bible's old abbreviation, and the split for the old Template, until **Regenerate**. Inserted verses have no **Regenerate**.
- W5: a duplicated Service keeps the Variable values and isn't opened. A Service Template keeps the skips of its Shows, but not a Service's own copy. **Remove** in the Service Editor doesn't ask, even for slides that exist only there.
- W5: button names made in code and missing from `UI-LABELS.md`, so in quotes: "Duplicate Service", "Revert", "Replace". Also "Any", "Songs" and "Presentations" in the Placeholder window, and "Blank" in New Service.

- W4c review (2026-12-11): facts for W5, W6 and W7. The Service Editor's button is **Remove**: "Delete" in `UI-LABELS.md` is only its tooltip, for the key. **Clear to Placeholder** is only in the right-click menu. The **Actions** tab opens at "Show" in its left list, not at the slide, so a step must say to click the slide there. Changing the Canvas asks first ("Change canvas"), and so does **Regenerate token…** ("New code"); these button names are made in code.
- W4c (2026-12-11): facts for later batches. A file from a newer version can be presented, but no editor opens it and the Catalog can't change it (W8 `install`, `two-computers`). Choosing another audio file keeps the trim and the Cues (W7). At most eight phones connect at once, and the first time the remote is turned on a message explains the firewall (W8 `set-up-remote`).
- W4c: Settings has no **Save as copy** when it was changed elsewhere, only **Reload** and **Cancel**. The Service Editor takes the other version by itself if you have no unsaved changes; the Show Editor and Template Editor only say so.

- W4b (2026-12-11): "Save all" (Skip on Home while the Service Editor has unsaved changes) is made in code and missing from `UI-LABELS.md`, so `fix-slide-during-service` has it in quotes.
- W4b: facts for later batches. ChurchSlides opens the Service with the latest date, not the last one used. **Clear** hides pictures on the slide too, not only words. Stopping the audio and playing again starts from the top: there's no pause. The "Automation paused" message has no button: going to another Show ends it.
- W4a (2026-12-11): labels made in code and missing from `UI-LABELS.md`, so in quotes or plain text: "Restore draft" and "Discard draft" (in `after-a-crash` and `drafts-notice`), and the names of Triggers and Commands such as "Slide displayed" and "Next slide" (W7, W9b). The code is in `WindowPrompts.cs` and `ActionText.cs`.
- W4a: facts for later batches. A Service Template has no editor: it's replaced by saving a Service under the same name. Settings keeps no draft. Shadow and outline come only from the Template. A Timer's Action on the Service runs wherever you are, but on a slide only while that slide shows.
- W3 review (2026-12-11): two facts for W8 (W4b has them). **Go Live** logs every song in the Service, shown or not (CCLI-011). Presenting starts at the selected slide, and stopping selects the slide you were on, so Go Live after a rehearsal starts there.
- W3 (2026-12-11): the lessons split *Steps* into parts with `###` headings, each with its own short numbered list. Only lessons do this: other tasks keep one list of at most 12 steps.
- W3: `help.css` now leaves the breadcrumb and *See also* out of printed pages, so the Sunday card fits on one page.
- W3: "Start from" (the New Service window) is made in code and missing from `UI-LABELS.md`, so lesson 2 has it in quotes.
- W2 (2026-12-11): the five models are written and agreed by the owner. The wordings they settled are in WRITING-GUIDE (rules 2.3, 2.9, 2.12, 2.13 and the phrasebook).
- W1 (2026-12-10): every topic's `covers` was mapped from FRD and TRACEABILITY. Correct it if the topic ends up covering more or less.
- W1: Help home and the glossary are written. W10 checks them against the finished guide (links, wording, the 12 tasks).
- W1: some titles are shorter than USER-DOCS-PLAN section 4, whose title column also holds notes (for example "Start and stop presenting"). The notes there still say what each topic must cover.

## Questions for the owner

A writer or reviewer who reaches something only the owner can decide adds it here and stops (CLAUDE.md rule 8). `/docs-next` and `/docs-run` stop while a question is open. Once answered, move the answer to the topic's **Open points** or the phrasebook, and delete the question.

None.
