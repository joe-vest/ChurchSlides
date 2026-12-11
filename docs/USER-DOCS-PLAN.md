# User documentation plan

Version: 0.3 (automatic batch runs added, 2026-12-10)
Audience: the product owner (decisions, review) and Claude Code (writing the docs, building C11.1)

This plan says what the user documentation is: who it serves, how it's organized, the full list of topics, how topics are written, how readers find things (contents, index, cross-references, F1), how it's built and shipped, and the order of writing. It is not the docs themselves. C11.1 (the Help button and the docs build) gets its own plan in `docs/plans/C11.1.md`, written from sections 6, 7 and 9 of this one.

---

## 1. Decisions so far (owner, 2026-12-10)

1. **Write in Markdown, ship HTML.** The source is Markdown in `docs/user/`. GitHub shows it formatted online (the repo is public). A release turns it into plain HTML (one stylesheet, nothing that needs a server or the internet) and ships it with the app.
2. **Help button and F1 in the app (C11.1).** **Help** opens the installed guide in the computer's normal browser. That is allowed: the rule against browser engines (PLT-004) is about embedding one in the app. F1 opens the topic for the screen you're on.
3. **No docs website for now.** GitHub's view of the Markdown is the online copy. GitHub Pages can publish the same HTML later without changing anything else.
4. **Two kinds of material:** a **Quick start** that gets a new person running a Service, and a **complete reference** for someone trying to work out how to do something, with contents, an index and cross-references.
5. **Search box, no all-in-one page.** Each page has a small offline search box (section 6.5). There's no single page holding the whole guide.
6. **US Letter and US spelling** in the docs ("license", "color"). Making the app's own text US spelling is a separate follow-up (STATUS).
7. **Screenshots:** about 20, unannotated (section 5.4). **Build library:** Markdig. **Upkeep rule** added to DEVELOPMENT-PLAN (section 8). **Topic list** as section 4. **First-time testers:** recommended after W3 (the Quick start); the owner arranges them when ready.

## 2. Who reads it, and when

| Reader | Situation | What they need | Main sections |
|---|---|---|---|
| **Operator** | Sunday morning, at the desk, maybe nervous, maybe 5 minutes before the service. Non-technical. | The few controls that matter, what to do when something goes wrong, fast | Sunday card, Quick start 1, Presenting, Troubleshooting |
| **Service builder** | Weekday, at home, preparing next Sunday | A repeatable weekly routine: Service from Service Template, fill Placeholders, Variables, Scripture, Check | Quick start 2, Preparing a Service |
| **Content editor** | Adding a new song, fixing lyrics, making a Template, timing audio | Exact steps for one task at a time, and the rules behind them | Quick start 3, Shows, Templates, Audio, Automation |
| **Administrator** | Installing, setting up a second computer, Google Drive, CCLI report, Bibles, fonts, updates | Setup steps, settings, file locations, what to do when files clash | Getting started, Library and computers, Settings, CCLI |

The same person is often all four. The structure is by **task**, so nobody has to know which "role" a topic belongs to.

**Design principle:** a reader arrives with a goal ("make the screen go blank", "the song is on the wrong screen", "add the sermon slides"). Every page is built so they can (1) recognize from its title that it's the right page, (2) do the task without reading anything else first, and (3) jump to the background or the next task if they want to.

## 3. The parts of the documentation

| Part | Kind (what it's for) | Shape |
|---|---|---|
| **Help home** | Way in | "What do you want to do?": the 12 most common tasks as links, plus *New here? Quick start* and *Something wrong? Troubleshooting*. Every page links back to it. |
| **Getting started** | Setup | Install, first start, choosing the Library |
| **Quick start** | Learning by doing | Three short guided lessons on the **sample Library**, each finished in 10 to 15 minutes, each ending with a working result |
| **Sunday card** | At the desk | One printable page: start, present, navigate, Black/Clear/Logo, stop audio, end Live, three emergencies |
| **Concepts** | Understanding | Short explanations of how the parts fit together and the rules behind them ("why did my edit change every Service?") |
| **How-to topics** | Doing | One task per topic, grouped by area. Most of the guide. |
| **Screen reference** | Looking up a control | One page per screen (FRD section 3 Screens), every button, box, tab and right-click menu explained. This is where F1 lands. |
| **Reference tables** | Looking up a fact | Keyboard, tokens, Triggers and Commands, pre-service check warnings, settings, file locations, what ChurchSlides doesn't do |
| **Troubleshooting** | Fixing | Symptom → cause → fix, titled with what the reader *sees* |
| **Glossary** | Words | Every glossary term (FRD section 3) in plain words, each linking to its main topic |
| **Index** | Finding | A–Z, generated from topic keywords, including the words people use that the app doesn't (section 6.3) |
| **Contents** | Finding | Generated from the topic list; also the sidebar on every page |

`docs/install/Read me first.txt` stays as it is (it's read before anything is installed). It gains one line pointing to Help once installed. The guide's Install topic becomes the full version and the two must agree.

## 4. Topic inventory

Every topic has a stable **id** (its file name without `.md`; also its HTML file name and its F1 target). Types: **T** task, **C** concept, **S** screen, **R** reference, **Q** troubleshooting. Titles of task topics start with a verb and use the app's words. About 115 topics; most are short (half a page).

### 4.1 Getting started (`start/`)
| id | Type | Title | Notes |
|---|---|---|---|
| `install` | T | Install, update or remove ChurchSlides | From *Read me first*; setup file and zip; updating every computer |
| `first-start` | T | Choose your Library the first time | Choose folder / Create sample Library; Output display |
| `quick-start` | T | Quick start | What the three lessons cover; how to make the sample Library |
| `quick-start-present` | T | Lesson 1: Run a Service | Open the sample Service, Rehearse, Next/Previous across Shows, Black/Clear/Logo, the countdown Timer, end |
| `quick-start-prepare` | T | Lesson 2: Prepare next Sunday's Service | New Service from *Sunday Morning*, fill the Placeholders (incl. the rotating Communion liturgy), set `preacher`, type a Scripture reference, Check, Go Live |
| `quick-start-new-song` | T | Lesson 3: Add a new song | New Show from text (paste lyrics), Details and CCLI number, fix a slide, add it to the Service |
| `sunday-card` | R | Sunday card (print this) | One US Letter page, print stylesheet |

### 4.2 Concepts (`concepts/`)
| id | Title | Explains |
|---|---|---|
| `how-it-fits-together` | How ChurchSlides is organized | Library → Catalog, Templates, Services; Service → Shows → Slides (diagram); the Screens and what each is for |
| `shows-and-slides` | Shows, Songs and Presentations | Flat slide list, Slide titles and colors, repeated choruses are duplicate slides (DEC-002/003), Kinds |
| `catalog-and-service-copies` | Catalog Shows and "Modified for this Service" | References vs copies; why a song edit asks and a Presentation edit doesn't (SVC-022); skipping is per Service; old Services change when the catalog does (DEC-007) |
| `templates-explained` | How Templates decide the look | The resolution order (slide, Show, Category, Library default), bound vs detached Text Boxes, your own formatting always wins, the copyright box |
| `placeholders-and-service-templates` | Placeholders and Service Templates | The weekly blueprint, filters, the rotating-liturgy pattern, Scripture slots |
| `rehearse-and-live` | Rehearse and Go Live | Identical except CCLI logging; when to use which; ending Live takes two clicks |
| `automation-explained` | Timers, Actions and Cues | Trigger + delay + Commands; levels; Timers run on their own; Cues follow the audio; what an operator click does to audio (DEC-020) |
| `library-and-sync` | Your Library, Google Drive and two computers | One folder of files, Drive syncs it, what the app does about clashes, drafts stay on the computer |
| `saving-and-undo` | Saving, drafts and undo | Draft until Save, autosave, undo, the drafts notice, crash recovery, no version history (use Drive's) |

### 4.3 Presenting (`present/`)
| id | Title |
|---|---|
| `choose-service-to-present` | Choose the Service to present |
| `start-and-stop-presenting` | Start presenting: Rehearse or Go Live, and stopping (incl. two-click end of Live, closing while Live) |
| `move-through-slides` | Move through slides and Shows (continuous Next/Previous, Next Show, clicking, skipped slides) |
| `black-clear-logo` | Make the screen black, clear the text, or show the logo |
| `use-keyboard-or-clicker` | Use the keyboard or a presentation clicker |
| `audio-while-presenting` | Play, restart and stop a song's audio |
| `automation-while-presenting` | When slides move by themselves (pending Action note, Timers, "Automation paused") |
| `fix-slide-during-service` | Fix a typo or skip a slide during the service (right-click Edit…, Skip/Include) |
| `check-the-service` | Check the Service before it starts (warnings, dismiss, Check again, the automatic check) |
| `after-a-crash` | If ChurchSlides closed unexpectedly |

### 4.4 Preparing a Service (`prepare/`)
| id | Title |
|---|---|
| `weekly-routine` | The weekly routine, start to finish (a checklist linking the topics below) |
| `create-service` | Create, duplicate, rename or delete a Service |
| `add-shows-to-service` | Add Shows to a Service (search, Kind, Category, Tag filters) |
| `fill-placeholder` | Fill a Placeholder (incl. New Show for this Service, Clear to Placeholder) |
| `add-placeholder` | Add or edit a Placeholder |
| `arrange-service` | Reorder or remove Shows in a Service |
| `skip-slides-in-service` | Skip slides for this Service only (Reset to catalog defaults; why it's off for Shows with audio Cues) |
| `edit-show-in-service` | Change a Show for one Service only (the song prompt, Revert to catalog version) |
| `fill-in-variables` | Fill in the Variables (preacher, sermon title, …) |
| `add-scripture-reading` | Add a Scripture reading (label, Bible, reference, verse numbers, reference line, Regenerate) |
| `save-service-template` | Save a Service as a Service Template |

### 4.5 Shows: Catalog and Show Editor (`shows/`)
| id | Title |
|---|---|
| `find-show` | Find a Show in the Catalog (search, filters, Last used / Times used) |
| `create-show` | Create a new Song or Presentation |
| `new-show-from-text` | Make a Show from pasted lyrics (incl. SongSelect text) |
| `import-freeshow` | Import Shows from FreeShow |
| `manage-shows` | Duplicate, rename, change the Category of, or delete a Show |
| `manage-categories` | Add, rename or remove Categories, and give a Category a default Template |
| `arrange-slides` | Add, duplicate, delete and reorder slides; Slide titles and title colors |
| `edit-slide-text` | Type and format slide text (fonts, sizes, bold, lists, line breaks, Clear formatting) |
| `text-too-long` | When text doesn't fit (the overflow mark, what to do) |
| `text-boxes` | Add, move, detach and reattach Text Boxes |
| `slide-pictures` | Put a picture or logo on a slide |
| `slide-background` | Change a slide's background or Template |
| `insert-tokens` | Insert a Variable, Timer or song detail into a slide |
| `insert-scripture-into-show` | Insert Scripture into a Show (e.g. sermon slides) |
| `song-details` | Song details: authors, copyright, CCLI number, copyright placement, Tags |
| `skip-slides-by-default` | Skip a slide by default in every new Service |
| `auto-advance` | Make slides advance by themselves |
| `fonts` | Choose fonts that work on every computer (standard fonts, "not installed") |

### 4.6 Templates (`templates/`)
| id | Title |
|---|---|
| `create-template` | Create or edit a Template (boxes, text defaults, background, position) |
| `copyright-box` | Show the copyright line on songs |
| `shadow-outline` | Add a shadow or outline to text |
| `template-pictures` | Put a logo on every slide of a Template |
| `choose-template` | Choose which Template a Show or slide uses |
| `manage-templates` | Duplicate, rename or delete a Template |

### 4.7 Audio (`audio/`)
| id | Title |
|---|---|
| `add-audio` | Add audio to a Show (file, volume, trim, start with the Show) |
| `tap-cues` | Time the slides to the audio by tapping |
| `adjust-cues` | Adjust Cues on the timeline (drag, nudge, type, test) |
| `audio-rules` | (C) What starts and stops audio, and why |

### 4.8 Automation (`automation/`)
| id | Title |
|---|---|
| `timers` | Create a Timer (countdown to a time or a duration, warning color, at zero) |
| `show-timer` | Show a countdown on a slide |
| `actions` | Add an Action (where, Trigger, delay, Commands) |
| `recipe-countdown-loop` | Recipe: countdown to the service with looping announcements (the FRD section 12 scenario, step by step) |
| `recipe-announcement-loop` | Recipe: loop announcements until the operator moves on |
| `recipe-start-audio` | Recipe: start a song's audio automatically |
| `automation-safety` | (C) Automation safety: the loop guard and missing targets |

### 4.9 Scripture (`scripture/`)
| id | Title |
|---|---|
| `import-bible` | Import a Bible (Zefania XML, display name, abbreviation) |
| `scripture-slides` | (C) How Scripture slides are made (split to fit, balanced slides, editing them, Regenerate) |

### 4.10 Phone remote (`remote/`)
| id | Title |
|---|---|
| `set-up-remote` | Set up the phone remote (turn on, Windows firewall, QR code, Regenerate token) |
| `use-remote` | Use the phone remote (controls screen, Slides screen) |

### 4.11 CCLI (`ccli/`)
| id | Title |
|---|---|
| `ccli-setup` | Set up CCLI details (licence number, copyright format) |
| `ccli-report` | Make your CCLI report (Export CSV; what gets logged; removing a log made by mistake) |

### 4.12 Library and computers (`library/`)
| id | Title |
|---|---|
| `change-library-folder` | Use another Library folder |
| `two-computers` | Use ChurchSlides on two computers (Drive mirror mode, update both, "changed elsewhere") |
| `library-problems` | Library problems: files that didn't load |
| `get-old-version-back` | Get an older version of a file back (Google Drive version history and trash) |
| `back-up-library` | Back up your Library |
| `clean-up-media` | Clean up unused pictures and audio |

### 4.13 Screen reference (`screens/`) — F1 targets
One page per screen, with a heading (and anchor) per tab or panel, so F1 can land on the part in use.

| id | Screen | Anchors |
|---|---|---|
| `home` | Home | toolbar, service-list, preview, check-panel, notices |
| `output` | Output | — |
| `catalog` | Catalog | — |
| `categories` | Categories | — |
| `services` | Services | services, service-templates |
| `templates` | Templates | — |
| `settings` | Settings | library, this-computer, variables, timers, bibles |
| `show-editor` | Show Editor | slides, details, audio, actions |
| `service-editor` | Service Editor | shows, variables, actions |
| `template-editor` | Template Editor | — |
| `dialogs` | Other windows | new-show-from-text, import-from-freeshow, insert-scripture, clean-up-unused-media, phone-remote (headings use the window titles; C11.1a) |

### 4.14 Reference tables (`reference/`)
| id | Title |
|---|---|
| `keyboard` | Keyboard shortcuts (presenting, editors, Cue tapping) |
| `tokens` | Tokens: `{{variable}}`, `{{timer:Name}}`, `{{show.title}}` and the rest |
| `triggers-and-commands` | Triggers and Commands (each: when it fires / what it does, where it's allowed) |
| `check-warnings` | Every pre-service check warning: what it means, how to fix it |
| `scripture-references` | Scripture references you can type |
| `settings-list` | Every setting: where it is, what it does, this computer or the Library |
| `file-locations` | Where things are kept (program, Library folders, this computer's data, the log) |
| `slide-title-colors` | Slide title colors and the automatic rule |
| `not-in-churchslides` | What ChurchSlides doesn't do (no video, stage display, freeze, sections, text view, …) and what to do instead |

### 4.15 Troubleshooting (`troubleshooting/`)
Titled with what the reader sees. Each: *What you see*, *Why*, *Fix*, *See also*.

| id | Title |
|---|---|
| `troubleshooting` | Troubleshooting (the list, grouped: projector, slides, audio, files, remote, startup) |
| `projector-shows-desktop` | The projector shows the desktop, or the slides are on the wrong screen |
| `text-cut-off` | Text runs off the slide or looks too big |
| `wrong-font` | The font looks different on the church computer |
| `changed-elsewhere` | "Changed elsewhere": Reload or Save as copy |
| `opens-read-only` | A file opens read only (newer version) |
| `missing-show` | "Missing show" in a Service |
| `no-sound` | No sound, or the slides move before the music |
| `slides-move-by-themselves` | Slides move by themselves, or "Automation paused" |
| `remote-wont-connect` | The phone remote won't connect |
| `slow-start` | ChurchSlides is slow to start |
| `drafts-notice` | "Unsaved changes" notice at startup |
| `report-a-problem` | Report a problem (the log file, what to send) |

### 4.16 Back matter
| id | Title |
|---|---|
| `glossary` | Glossary |
| `index` | Index (generated) |
| `contents` | Contents (generated) |
| `help-home` | Help home (the landing page; becomes `index.html`) |

## 5. How a topic is written

### 5.1 Source file shape

Each topic is one Markdown file with a short header block ("front matter"):

```markdown
---
id: fill-placeholder
title: Fill a Placeholder
summary: Choose the Show for an empty slot in a Service, such as this week's opening song.
type: task
index: [Placeholder: filling, opening song, choosing a song for a slot, New Show for this Service]
see-also: [placeholders-and-service-templates, add-placeholder, add-shows-to-service]
covers: [SVC-031, SVC-033, SVC-036]
---
```

- `summary` is one sentence. It appears under the title, in the contents, on the Help home and in search results. It says what the reader gets, not what the screen is.
- `index` lists index entries (section 6.3). `Term: subterm` makes a two-level entry.
- `see-also` lists 2 to 5 topic ids, best first.
- `covers` lists the FRD requirement IDs the topic documents. It is never shown to readers. It ties the docs to TRACEABILITY: when a change touches `SVC-031`, a search for `SVC-031` in `docs/user/` finds the topics to update.

### 5.2 Fixed layouts per type

**Task:**
1. Title (verb first) and summary.
2. *Before you start* (only if needed): what must exist or be open, linked.
3. *Steps*: numbered, one action per step, starting with where ("In the Service Editor, …"). A step's result goes in the same step after a dash, if it isn't obvious.
4. *Result*: one sentence on what you now have.
5. *Tips* (optional, at most 3).
6. *If something goes wrong* (optional): the likely problems, linked to Troubleshooting.
7. *See also* (generated from `see-also`).

**Concept:** what it is (two sentences), a picture or example, the rules as a short list, "What this means for you" (practical consequences), see also.

**Screen:** a screenshot, what the screen is for (one sentence), how to open it, then a table per area: *Control* | *What it does* | *More* (link to the task). Every visible button, box, tab and right-click item appears, with the exact label.

**Troubleshooting:** *What you see* (the exact message in quotes, if there is one), *Why it happens*, *Fix* (numbered), *See also*.

### 5.3 Writing rules

1. **The app's words, exactly.** Glossary terms (FRD section 3) capitalized as there: Show, Slide, Service, Placeholder, Template, Variable, Timer, Action, Cue. Screen names exactly (Home, Show Editor, …). Never "item", "Service Item", "project", "playlist", "group", "section": the UI says Show or Placeholder (FRD section 3, UI wording). Other words people use belong in the **index** only (section 6.3).
2. **UI labels in bold, exactly as shown**, including the `…`: **Fill**, **New Show for this Service**, **Save as Service Template…**. Paths use ▸: **Settings ▸ This computer ▸ Output display**. Keys in `<kbd>`: <kbd>Page Down</kbd>.
3. **You, imperative, present tense.** "Press **Go Live**." Not "the user should click".
4. **Short.** Sentences under about 20 words, paragraphs of 3 sentences or fewer, steps of one action. Aim for a reading age of about 12 (plain words: "pick", "show", "change").
5. **Goal first.** Start a sentence with why or where, then the action: "To end Live, press **Go Live** again twice."
6. **No "simply", "just", "easily"**, no jokes, no exclamation marks.
7. **Name consequences before they happen.** If a step changes every Service, deletes something, or writes a CCLI log, say so in the step, before the button.
8. **Examples from the sample Library** (Amazing Grace, Morning Light, Sunday Morning, `preacher`, ServiceStart), so a reader with the sample Library open sees the same thing.
9. **No requirement IDs, chunk numbers or code names** in the text readers see (they live in `covers`).
10. **US spelling** ("license", "color", "canceled"). Where the app currently shows a British spelling (for example "Church CCLI licence"), quote the label exactly as shown in bold, and use US spelling everywhere else. When the app is changed to US spelling (STATUS follow-up), those labels change with it.
11. **One topic, one task.** If a topic needs "Or, to do X…", X becomes its own topic and gets a link.

### 5.4 Pictures

- **Screenshots** only where they earn their keep: one per screen page (section 4.13), and in the Quick start lessons where the reader must find something on a crowded screen. About 20 in all. No callout numbers drawn on images (they break with every UI change): the table under the picture names the parts.
- Taken from the **sample Library** at a fixed window size, the Output at 1440×900 (the church projector). PNG, compressed, under 150 KB each, `alt` text that says what the picture shows.
- **Slide examples** (what a Template, a shadow, verse numbers look like) are rendered by the existing `RenderHarness` from the sample Library, so they never drift from the real renderer and can be regenerated by a script.
- File names follow the topic: `images/show-editor.png`, `images/show-editor-audio.png`.
- A screenshot is retaken when its screen changes; the screen reference page's `covers` makes that findable.

## 6. Finding things

### 6.1 On every HTML page
- Header: **ChurchSlides Help**, version (the installed version, so it always matches), links to Help home, Contents, Index, Quick start, Troubleshooting.
- Left sidebar: the contents tree, current topic highlighted, the current part opened.
- Breadcrumb under the title: Help ▸ Preparing a Service ▸ Fill a Placeholder.
- Previous / Next at the bottom, in contents order (so a part reads like a chapter).
- *See also* box at the end.
- Search box in the header (section 6.5).
- Works with no JavaScript (except search), prints cleanly on US Letter (sidebar and header hidden), readable at 1024 px wide and at 150% zoom.

### 6.2 Contents
Generated from one ordered list (`docs/user/contents.yml`: parts, then topic ids). The sidebar, the Contents page, Previous/Next and the breadcrumb all come from it, so they can't disagree. A topic file not in the list, or a list entry with no file, fails the build.

### 6.3 Index
- Generated A–Z from every topic's `index` entries, two levels (`Placeholder ▸ filling`, `Placeholder ▸ adding`), each linking to the topic.
- **The index is where other people's words live.** A separate `docs/user/index-see.yml` holds *see* entries that point readers from their words to the app's: *Playlist → see Service*, *Song list → see Catalog*, *Lyrics → see Slide text*, *Blank screen → see Black*, *Countdown → see Timer*, *Hymn → see Song*, *Project → see Service*, *Background music → see Audio*, *Freeze → see What ChurchSlides doesn't do*. This keeps the text to the glossary words (rule 1) while still catching every search.
- Every glossary term, every screen name, every button that has a task topic, and every warning message has an entry.
- The build fails if a *see* entry points at a term that has no entries.

### 6.4 Cross-references
- Links are ordinary relative Markdown links (`[Fill a Placeholder](../prepare/fill-placeholder.md)`), so they work on GitHub; the build turns them into `.html` links. A heading link uses its anchor (`../screens/settings.md#this-computer`).
- **Inline links** go to a prerequisite ("Before you start: [create the Service](…)") and to the concept that explains a surprise ("this is because the Show is [Modified for this Service](…)"). Not every mention of a term is linked: a glossary term is linked on its first use in a concept topic only.
- **See also** at the end of every topic.
- **Glossary** entries each link to their main concept topic and their screen.
- **Screen reference ↔ tasks:** every row of a screen table links to the task topic for that control; every task topic's first step names the screen and links to its reference page.
- The build fails on any link to a missing file or anchor.

### 6.5 Search
- A **search box** in every page's header. Typing shows a short list of matching topics: title and summary, best match first. Pressing Enter or clicking opens the topic.
- It runs in the browser from a word list the docs build writes (`search.js`), with no server and no internet. Small: a few KB of script plus the list.
- **Ranking:** a match in the title counts most, then index entries (so a reader's own word such as "playlist" finds the Service topics through `index-see.yml`), then the summary, then the body. Matching ignores case and accents and takes word beginnings ("plac" finds Placeholder).
- Without JavaScript the box is hidden and everything else still works (the Contents and Index remain).
- There's no all-in-one page. Printing is per topic (the Sunday card, the weekly routine).

### 6.6 F1 and the Help button (the C11.1 side)
- **Help** on the Home toolbar opens Help home.
- **F1** in any screen opens that screen's reference page; where the screen has tabs, the anchor for the tab in use (`screens/show-editor.html#audio`). The mapping is a small table in the App, and a test checks that every target exists in the built guide.
- Each screen reference page starts with links to the 3 to 6 most common tasks on that screen, so F1 → task is one click.

## 7. Build and ship (what C11.1 will design)

1. **Source:** `docs/user/` (topics in the part folders of section 4, `images/`, `contents.yml`, `index-see.yml`, `help.css`, page template).
2. **Build:** a small .NET console tool turns the Markdown into HTML, with the Markdig library (build-time only, nothing shipped). It also builds the sidebar, breadcrumbs, Previous/Next, See also, the Contents and Index pages and the search word list, and checks: every link and anchor, every `see-also` id, `contents.yml` ↔ files, index *see* entries, front matter present, images exist and have `alt` text.
3. **Test:** a docs test in `dotnet test` (so `check.ps1` runs it) builds the guide into a temp folder and fails on any check above, and checks the F1 table's targets.
4. **Ship:** `publish.ps1` builds the guide into the published app folder (`ChurchSlides/help/`), so the zip and the installer carry it with no installer change beyond what C11.1 finds. Running from source, Help uses a guide built into the output folder (C11.1 decides how).
5. **Version:** the page header shows the app version; the guide is always the one for the installed version.

**Proposed FRD wording** (for the C11.1 plan to settle; a new short section, prefix HLP):

| ID | Priority | Requirement |
|---|---|---|
| HLP-001 | SHOULD | The app ships its user guide as HTML files in its program folder and works fully offline (PLT-009). **Help** on the Home screen opens the guide's home page in the computer's default browser. No browser engine is embedded (PLT-004). |
| HLP-002 | SHOULD | F1 in any screen (FRD section 3, Screens) opens the guide's page for that screen, at the part for the tab in use where the screen has tabs. |
| HLP-003 | SHOULD | If the guide's files are missing, Help and F1 show a short message naming the folder and the online copy, and nothing else happens. |

## 8. Keeping it right

1. **Same commit as the change.** When a chunk or small fix changes something a user sees (a label, a step, a rule), it updates the topics whose `covers` names the requirement IDs touched, and retakes any screenshot of a changed screen. This is in DEVELOPMENT-PLAN section 2 step C and section 3 (owner, 2026-12-10). It applies once `docs/user/` exists (W1).
2. **Sample Library changes** re-run the three Quick start lessons, since they depend on its content.
3. **Release checklist:** `RELEASE.md` part 2 gets "Help opens; F1 on each screen opens its page; Quick start lesson 1 still matches the app".
4. **Coverage report:** the docs build lists FRD requirements that are built, MUST or SHOULD, user-facing, and named in no topic's `covers` (a report, not a failure; developer-only IDs such as PLT-003 are on a short ignore list).
5. **Label checks:** bold labels in topics must exist in the app (section 9.6), and W9 makes the screen reference list every control in `UI-LABELS.md`.

## 9. How the writing is done: sessions and consistency

The guide is about 115 files written over many sessions. Claude remembers nothing between sessions, and a session that tries to hold the whole guide runs out of room and starts to drift. So consistency must not depend on memory. It comes from five things kept in the repo: a short writing kit every session reads, model topics to copy, a progress file, a fixed routine, and automatic checks.

### 9.1 The writing kit (`docs/user-work/`, not shipped)

| File | Holds |
|---|---|
| `WRITING-GUIDE.md` | The rules of sections 5 and 6 cut down to what a writer needs (3 to 4 pages), the topic layouts as fill-in templates, the self-review checklist, and the **phrasebook** (9.3) |
| `GUIDE-MAP.md` | Generated by the docs build: every topic's id, title, type and summary, in contents order. The whole guide in about 120 lines, so a session can link to any topic, and avoid repeating one, without reading it |
| `UI-LABELS.md` | Generated by the docs build from the App's XAML: every visible label, button, tab and menu item, per screen. Writers copy labels from here, never from memory |
| `PROGRESS.md` | One row per topic: status (skeleton, drafted, reviewed, owner-checked) and open points. Plus **Notes for the next session** and **Questions for the owner** |

### 9.2 Model topics

Before the bulk of the writing, one topic of each type is written and agreed with the owner (step W2). Every later session reads them and copies their shape, tone and level of detail. Examples hold a style better than rules do.

| Type | Model topic |
|---|---|
| Task | `fill-placeholder` |
| Concept | `catalog-and-service-copies` |
| Screen | `home` |
| Troubleshooting | `projector-shows-desktop` |
| Reference table | `keyboard` |

### 9.3 The phrasebook

Whenever a session settles how to say something, it adds a line to the phrasebook, so later sessions say it the same way. Starting entries:

- "Click" for anything on screen; "press" for keys only.
- "Choose" for drop-downs and lists, "select" for check boxes ("select **Verse numbers**"), "type" for text boxes.
- "Right-click a slide ▸ **Skip**" for right-click menus.
- "The Output" for what the congregation sees; "the projector" only for the device.
- "Open the Show Editor", not "go to" or "launch".

### 9.4 One session, one batch

Each writing session starts fresh and handles one **batch**: 6 to 12 topics from one part of section 4. A project command, `/docs-write <batch>` (in `.claude/commands/`, made in W1), sets out the routine:

1. **Read only this:** `CLAUDE.md`, `WRITING-GUIDE.md`, the model topics, `PROGRESS.md`, `GUIDE-MAP.md`, the batch's skeleton files, the FRD rows named in their `covers`, the `UI-LABELS.md` sections for the screens involved, and the view-models or XAML needed to confirm a behavior. Not the rest of the guide.
2. **Write** the batch. Link freely to any topic in `GUIDE-MAP.md`: every file exists from W1, so links resolve before their targets are written.
3. **Check:** build the guide (section 7 and 9.6). Walk each task through in the app on the sample Library where possible. Claude can't watch the WPF UI easily (DEVELOPMENT-PLAN section 5), so steps it couldn't confirm from the code or a view-model test are listed in `PROGRESS.md` for the owner to try.
4. **Self-review** against the checklist in `WRITING-GUIDE.md`.
5. **Hand over:** update `PROGRESS.md` and the phrasebook, then commit (`Docs: W6a Shows, part 1`).

A batch that can't finish in one session stops at a topic boundary, records where in `PROGRESS.md`, and commits. Nothing is carried over in the conversation.

### 9.5 Separate review

After each batch, a **separate fresh session** runs `/docs-review <batch>`. It reads the writing kit, the model topics and the batch, but not the writer's notes. It checks each topic against the rules and the app, fixes what's wrong, and marks the topics *reviewed*. A reviewer who didn't write the text catches what the writer stopped seeing. Then the owner reads the batch and marks it *owner-checked*.

### 9.6 Automatic checks (in the docs test)

Mechanical rules are checked by the build, not by memory. Besides the link checks of section 7:

- Required front matter; a summary of one sentence under about 25 words; the required headings for the topic's type.
- **Words to avoid:** "item", "Service Item", "project", "playlist", "simply", "just", "easily", and British spellings ("colour", "licence", "cancelled") outside a quoted label.
- **Bold labels exist:** every **bold** phrase is a label in `UI-LABELS.md`, a glossary term, a screen name, or on a short allow-list. A renamed button breaks the docs build, not the reader.
- Warnings, not failures: sentences over 25 words, task topics over 12 steps (split them), topics with no `see-also`.
- A **skeleton** topic, whose body is only "This page is being written." (headings allowed), skips the heading checks and the warnings until it's written (owner, 2026-12-10). `--report` lists the skeletons.

C11.1's plan sizes this work and may split it (for example C11.1a: build tool, Help and F1; C11.1b: search, label list and the writing checks).

### 9.7 Order of work

Each step is reviewed by the owner before the next. Steps W1 onward are writing, not code: commit as `Docs: …`, no chunk number, but `check.ps1` must stay green because the docs test builds the guide.

| Step | What | Done when |
|---|---|---|
| **C11.1** | Plan, then build: docs build tool, docs test and checks (9.6), search (6.5), `GUIDE-MAP.md` and `UI-LABELS.md` generation, `publish.ps1`, **Help** and F1, the FRD HLP rows | Help and F1 open the right pages from the installed app; check.ps1 green |
| **W1** | Skeleton and kit: every topic file from section 4 with front matter and summary only, `contents.yml`, Help home, glossary entries, empty `index-see.yml`; `WRITING-GUIDE.md`, `PROGRESS.md`, `/docs-write`, `/docs-review`, `/docs-next`, `/docs-run` (9.8) | Guide builds with every link resolving; owner reads `GUIDE-MAP.md` and agrees the structure |
| **W2** | The five model topics (9.2) | Owner agrees them as the models |
| **W3** | Quick start (3 lessons) and Sunday card | A new volunteer follows lesson 1 on the sample Library without help (section 10) |
| **W4** | Concepts, Presenting, Troubleshooting (the operator's path) | Reviewed and owner-checked |
| **W5** | Preparing a Service, Scripture | Reviewed and owner-checked |
| **W6a, W6b** | Shows (18 topics, in two parts), then Templates | Reviewed and owner-checked |
| **W7** | Audio, Automation (the recipes tested in the app step by step) | Recipes work exactly as written |
| **W8** | Phone remote, CCLI, Library and computers, Getting started | Reviewed and owner-checked |
| **W9** | Screen reference and reference tables; screenshots | Every control in `UI-LABELS.md` appears in the screen reference; F1 lands well |
| **W10** | Final pass: index (*see* entries from the owner's and volunteers' own words), cross-references, a read of `GUIDE-MAP.md` for overlaps and gaps, the phrasebook applied across the guide | Find-it test passes (section 10) |

### 9.8 Running the batches: by hand or automatically

Each batch runs in a fresh context either way. What changes is who starts it.

**By hand (always available).** `/docs-next` reads `PROGRESS.md` and does the next thing due: write the next batch that isn't drafted, or review the next batch that's drafted but not reviewed. A step is then `/clear` followed by `/docs-next`, with nothing else to type.

**Automatically (for long runs).** `/docs-run <from> <to>` (for example `/docs-run W4 W8`) makes the session a driver. For each batch in order it:

1. Starts a **writer** agent, with nothing from the driver's conversation in its context, that follows `/docs-write <batch>` and commits.
2. Starts a separate **reviewer** agent that follows `/docs-review <batch>` and commits.
3. Reads only the two agents' short reports and `PROGRESS.md`, then goes on to the next batch.

The driver writes nothing itself, so its own context grows by a few lines per batch and a whole run fits in one session. It doesn't push.

**Stop rules.** The driver stops, reports, and waits for the owner when:

- `check.ps1` (the docs test) fails after a batch and the agent couldn't fix it;
- an agent adds a question to **Questions for the owner** in `PROGRESS.md`;
- a batch ends unfinished;
- a batch is due that needs the owner (below);
- it reaches `<to>`.

Steps Claude couldn't confirm in the app don't stop the run: they collect in `PROGRESS.md` for the owner to try in one sitting.

**When to use which:**

| Steps | How |
|---|---|
| C11.1 (plan and build) | By hand: it needs the owner's answers, and it's code |
| W1, W2 | By hand: they set the structure and the models that later batches copy |
| W3 | Writing can run automatically; the run stops after it for the volunteer test |
| W4 to W8 | `/docs-run`. Suggested: run W4 alone and review it, then run W5 to W8 |
| W9, W10 | By hand, or partly automatic: screenshots and the find-it test need the owner |

The owner reviews automatically run batches afterwards (marking them *owner-checked* in `PROGRESS.md`), in one or two sittings. Running unattended costs about the same tokens as running by hand; it saves the owner's time, not tokens.

`/docs-next` and `/docs-run` are made in W1 with the rest of the kit, and tried on W2's batch by hand before the first automatic run.

## 10. Testing with real users

- **First-time test** (after W3): someone at church who has never used ChurchSlides does Quick start lesson 1, then is asked to "make the screen black", "go back to the second song", "stop the music" using only the guide. Note where they hesitate, the words they search for (they go into `index-see.yml`), and what they misread. Fix and repeat with one more person.
- **Find-it test** (after W10): give a volunteer five questions ("How do I add this week's sermon slides?", "The song is on the laptop screen, not the projector", …) and see whether they reach the right topic from Help home, the contents or the index within a minute.
- **Sunday test:** the Sunday card is used at a real service; anything the operator needed and couldn't find goes in.

## 11. Out of scope

- Video tutorials, a hosted website, translations into other languages, in-app tooltips beyond what exists, embedded help panes, an all-in-one page or a PDF manual (add later only if someone asks for a printed manual).
- Developer docs (FRD, ARCHITECTURE and the rest stay as they are).

## 12. Questions for the owner

None open. Answered 2026-12-10 (section 1): search box, no all-in-one page; about 20 unannotated screenshots; US Letter; US spelling; Markdig; first-time testers after W3, arranged by the owner; the upkeep rule added to DEVELOPMENT-PLAN; the topic list as it stands.
