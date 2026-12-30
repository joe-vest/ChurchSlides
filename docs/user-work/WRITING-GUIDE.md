# Writing guide

For every session that writes or reviews the user guide (`docs/user/`). It is USER-DOCS-PLAN sections 5 and 6 cut down to what a writer needs. Read it whole before writing. Copy the shape of the **model topics** (section 7) more than the rules: examples hold a style better than rules do.

Not shipped. The other kit files: `GUIDE-MAP.md` (every topic, generated), `UI-LABELS.md` (every label in the app, generated), `PROGRESS.md` (status, notes, questions), `bold-allow.txt` (bold phrases that aren't labels; keep it short).

## 1. Who reads it

The same person is often all four: the **operator** on Sunday (nervous, five minutes before the service, non-technical), the **service builder** preparing next Sunday at home, the **content editor** adding a song or a Template, the **administrator** installing and setting up computers. Write so a reader who lands on any page from search can (1) tell from the title it's the right page, (2) do the task without reading anything else first, (3) follow a link to the background or the next task.

## 2. Writing rules

1. **The app's words, exactly.** Glossary terms capitalized as the app does: Library, Catalog, Show, Slide, Text Box, Template, Category, Tag, Service, Placeholder, Service Template, Variable, Timer, Action, Trigger, Command, Cue, Bible, Output, Preview. Screen names exactly: Home, Catalog, Categories, Services, Templates, Settings, Show Editor, Service Editor, Template Editor, Output.
2. **Never** "item", "Service Item", "project", "playlist", "group", "section". The app says Show or Placeholder. A Service's own copy of a Show is marked "Modified for this Service" (or "For this Service only"). Readers' own words go in the `index` front matter only, and in `index-see.yml` (W10).
3. **UI labels in bold, exactly as shown, copied from `UI-LABELS.md`**, including `…`: **Fill**, **New Show for this Service**. Paths use ▸: **Settings ▸ This computer**. Keys in `<kbd>`: <kbd>Page Down</kbd>. The build fails on a bold phrase that isn't a label, a glossary term, a screen name or in `bold-allow.txt`. Bold is only for what the reader clicks, chooses or types into. Text the app only *displays* (messages, badges, status words) goes in "quotes", exactly as shown: "Empty Placeholder", "Missing show", "Click again to end Live". So do names from Windows ("Extend"). Don't bold for emphasis; use *italics* for that, rarely.
4. **You, imperative, present tense.** "Click **Go Live**." Not "the user should click".
5. **Short.** Sentences under 20 words (the build warns over 25), paragraphs of 3 sentences or fewer, one action per step. Plain words, reading age about 12: "pick", "show", "change".
6. **Goal first.** Start with why or where, then the action: "To end Live, click **Go Live** twice."
7. **No** "simply", "just", "easily", jokes or exclamation marks.
8. **Name consequences before they happen.** If a step changes every Service, deletes something or writes a CCLI log, say so in that step, before the button.
9. **Examples from the sample Library**: Amazing Grace, Leaning on the Everlasting Arms (verses and choruses), `preacher`, ServiceStart. The *Services* are "Sunday Service" and "Christmas Service", with nothing missing or empty in them. Every song is Public Domain and none has audio, so for copyright lines, the CCLI report and Cues describe a song without naming one. "Sunday Morning" is the *Service Template*, with the Placeholders "Opening song", "Hymn", "Communion liturgy", "Response song" and "Sermon". A reader with the sample Library open sees the same thing.
10. **No requirement IDs, chunk numbers or code names** in text readers see. They live in `covers`.
11. **US spelling**: license, color, canceled, organize, gray. The app uses US spelling too (C11.2d), so labels quoted in bold agree.
12. **One topic, one task.** If a topic needs "Or, to do X…", X is its own topic: link to it. A task page may have up to two short extra headings after *Result* for closely related actions, at most 5 steps each (model: "Empty it again" in `fill-placeholder`). Anything longer is its own topic.
13. **No em dashes (U+2014), anywhere**: not in topics, the kit files or commit messages. Write two sentences, or use a comma or colon. Where a dash is needed (a range, "A–Z"), use an en dash (–).

## 3. Front matter

```markdown
---
id: fill-placeholder
title: Fill a Placeholder
summary: Choose the Show for an empty slot in a Service, such as this week's opening song.
type: task
index: [Placeholder: filling, opening song, choosing a song for a slot]
see-also: [placeholders-and-service-templates, add-placeholder, add-shows-to-service]
covers: [SVC-031, SVC-033, SVC-036]
---
```

- `id` is the file name. `type`: `task`, `concept`, `screen`, `reference`, `troubleshooting`.
- `title`: a task starts with a verb; a troubleshooting title says what the reader sees.
- `summary`: one sentence, under 25 words, saying what the reader gets (not what the screen is). No abbreviations with full stops ("e.g.") because the check counts them as sentence ends.
- `index`: the entries for the A–Z index. `Term: subterm` makes two levels. Put an entry in double quotes when it has a colon or a comma; the quotes don't show. Use one form of a term across the guide: the singular (`slide: timed`, not `slides: timed`) and a label exactly as `UI-LABELS.md` has it, `…` included. Include the app's words for the task, every button the topic is about, every message it explains, and the words a reader might use instead ("blank screen", "lyrics", "hymn").
- `see-also`: 2 to 5 topic ids, best first. The build makes the *See also* box from it: don't write one by hand.
- `covers`: the FRD requirement IDs the topic documents. W1 filled it in; correct it if the topic ends up covering more or less. Never shown to readers.

## 4. Layouts

The build checks the headings in **bold** below (exact text). A skeleton page (body only "This page is being written.") skips the checks until it's written: replace that line when you write the page.

### Task

```markdown
One or two sentences: when you'd do this and what you get. (Optional.)

## Before you start

- What must exist or be open, linked. (Only if needed.)

## Steps

1. In the [Service Editor](../screens/service-editor.md), click the Placeholder in the **Shows** list. The search on the right is ready for you to type.
2. Click **Fill**.
3. …

## Result

One sentence: what you now have.

## Tips

- At most three.

## If something goes wrong

- The likely problem, linked to its Troubleshooting page.
```

Required: **Steps**, **Result**. At most 12 steps (the build warns): split a longer task. The first step names the screen and links to its screen page. Each step says where first, then one action. If its result isn't obvious, say it in a plain second sentence in the same step, with no dash before it.

Under *If something goes wrong*, each line opens with what the reader sees, in italics, then the fix: "*The Show you want isn't in the list.* It may be in another Category."

### Concept

```markdown
What it is, in two sentences.

An example from the sample Library, or a small diagram (a list or a table is fine).

## The rules

- Short list.

## What this means for you

- Practical consequences, each with a link to the task that deals with it.
```

Required: **What this means for you**.

### Screen

```markdown
![The Home screen with the sample Service open](../images/home.png)

What the screen is for, in one sentence. How to open it.

A short sentence, then a list of 3 to 6 links to the tasks done most on this screen.

## Toolbar

| Control | What it does | More |
|---|---|---|
| **Go Live** | Starts presenting and logs songs for CCLI. | [Start and stop presenting](../present/start-and-stop-presenting.md) |
```

Keep the existing headings: F1 opens them by anchor. Every visible button, box, tab and right-click item in `UI-LABELS.md` for that screen gets a row, with the exact label. Screenshots come in W9a; until then leave the picture out.

### Troubleshooting

```markdown
## What you see

The symptom, with the exact message in quotes if there is one.

## Why it happens

One to three sentences.

## Fix

1. Numbered steps.
```

Required: **What you see**, **Why it happens**, **Fix**.

### Reference

No fixed headings. Mostly tables, one row per fact, sorted the way a reader looks things up. A short sentence before each table says what it lists.

## 5. Links

- Ordinary relative Markdown links to the `.md` file: `[Fill a Placeholder](../prepare/fill-placeholder.md)`, or to a heading: `[Settings](../screens/settings.md#this-computer)`. The build turns them into `.html` and fails on a missing file or heading.
- Every topic file exists from W1, so link to any topic in `GUIDE-MAP.md` even if it isn't written yet.
- Link inline to a **prerequisite** ("Before you start: [create the Service](…)") and to the **concept that explains a surprise** ("because the Show is [Modified for this Service](…)").
- Don't link every mention. In a concept topic, link a glossary term on its first use only.
- Every task's first step names its screen and links to the screen page. Every row of a screen table links to the task for that control.
- Link text is the target's title, or a short phrase from the sentence. Never "click here".

## 6. Pictures (brief)

Screenshots only on screen pages and where a Quick start lesson needs one: about 20 in all, made in W9a. PNG under 150 KB (`home.png` under 250 KB, since it shows many slides) in `docs/user/images/`, named after the topic (`show-editor-audio.png`), taken on the sample Library, with alt text that says what it shows. No numbers or arrows drawn on them. Before W9a, write the page without pictures. `scripts/pictures.ps1` takes all of them again in about a minute (`GuidePictures` in the App tests); add a new picture there.

## 7. Model topics

Written in W2 and agreed by the owner. Read the one for your topic's type before writing, and copy its shape, tone and level of detail.

| Type | Model |
|---|---|
| Task | `prepare/fill-placeholder.md` |
| Concept | `concepts/catalog-and-service-copies.md` |
| Screen | `screens/home.md` |
| Troubleshooting | `troubleshooting/projector-shows-desktop.md` |
| Reference | `reference/keyboard.md` |

## 8. The app's words

`UI-LABELS.md` lists every label the app shows, per screen, generated from the XAML. Copy labels from it, never from memory. If a label you need isn't there (made in code), find it in the view-model and add it to `KitFiles.CodeLabels` only in a code change; in a writing batch, describe it in plain text and add a line to **Notes for the next session** in `PROGRESS.md`.

To confirm a behavior, read the view-model or its tests (`tests/ChurchSlides.App.Tests`), not the whole App. A step you couldn't confirm from code or a test goes in **Steps to try in the app** in `PROGRESS.md`.

## 9. Self-review checklist

Before you hand over, check each topic:

- [ ] The title alone tells a reader it's the right page.
- [ ] The summary says what the reader gets, in one sentence.
- [ ] A reader who lands here from search can do the task without reading another page first.
- [ ] Every bold label is copied from `UI-LABELS.md`; messages and badges are in quotes, not bold.
- [ ] No em dashes (`grep -rn $'\u2014' docs/user docs/user-work` finds nothing).
- [ ] No "item", "project", "playlist", "group", "section", "simply", "just", "easily"; US spelling.
- [ ] Every step is one action and starts with where.
- [ ] Consequences (changes every Service, deletes, writes a CCLI log) are named before the button.
- [ ] Examples come from the sample Library.
- [ ] The first step links to the screen page; prerequisites and surprises are linked.
- [ ] `index`, `see-also` and `covers` are filled in.
- [ ] Nothing contradicts another topic in `GUIDE-MAP.md` (same task told two ways).
- [ ] The build passes with no new warnings.

## 10. Phrasebook

How things are said, so every page says them the same way. Add a line whenever you settle a wording.

- "Click" for anything on screen; "press" for keys only.
- "Choose" for drop-downs and lists, "select" for check boxes ("select **Verse numbers**"), "type" for text boxes.
- "Right-click a slide ▸ **Skip**" for right-click menus.
- "The Output" for what the congregation sees; "the projector" only for the device.
- "Open the Show Editor", not "go to" or "launch".
- "The drop-down list" for a drop-down with no label, with where it is.
- "Passed over" for what Next does with skipped slides, empty Placeholders and missing Shows.
- "ChurchSlides asks first" for a confirmation, with what would be lost in the same sentence or the one before.
- "Shows only when…" for a control that isn't always there.
- "Gray" for a control that's turned off. Say why.
- "Yellow messages at the bottom of Home" for notices. A long message is quoted from its start, then "…".
- "The large list" for the Service list on Home. "The **Current** picture" for the Preview of the Output.
- "Fill it with "Doxology"" for choosing a Show and clicking **Fill**, once a page has shown the clicks.
- "Stop presenting", "end Live": Rehearse stops with one click, Live ends with two.
- "**Go Live** logs every song in the Service", not "the songs you show": a song counts even if it isn't shown.
- "After a rehearsal, click the first slide before you click **Go Live**": presenting starts where you stopped.
- "A ● after the title in the title bar" for unsaved changes. "Draft" for the unsaved changes themselves.
- "Points at" for a Service and its Catalog Show, "follows" for a slide and its Template.
- "The audio fades out" when the operator goes to another Show; "the audio plays on" when it isn't affected.
- "Saved at once" for changes with no draft and no **Save** button.
- "Going Live again updates that log", not "writes it again": each Service has one log.
- "The lit button" for **Black**, **Clear** or **Logo** while it's on. "Click it again" turns it off.
- "Click the title bar of Home" to make the keys and the clicker work again: a click on a slide would show that slide.
- "Hide a warning" for **×** in the Check panel, "bring it back" for **Show again**. "Dismissed" only in quotes.
- "The slides follow the audio" for a song with Cues.
- "Set off by" for what starts an Action, in text that doesn't name its Trigger.
- "Wait until Google Drive has finished" for files that haven't arrived. "Comes back by itself" for a Show that arrives late.
- "The Check panel" for where warnings are; "a warning that ends/says "…"" to point at one.
- "Close ChurchSlides and open it again", not "restart ChurchSlides".
- "The person who looks after ChurchSlides at your church" for whoever gets a problem report.
- "In the list on the left, click the slide" before anything on an **Actions** tab: the tab opens at the Show or the Service.
- "Click **Remove**" to take a Show out of a Service. "Delete" is for the Catalog and the other lists.
- "Click the Show that the new one should follow" before anything that adds to a Service: it goes in below the selected one.
- "Skipped slides fade and are marked "Skipped"" in the Service Editor; the badge on Home is "SKIPPED".
- "A reading" for a Scripture reading once the page has named it. "Makes the slides again" for **Regenerate**.
- "Empty" for a Placeholder, a reading or a Variable with nothing in it; "not filled" only in quotes.
- "Open the Show: on Home, click **Catalog**, find the Show and double-click it" under *Before you start* for anything in the Show Editor. Add that it counts in every Service that uses it.
- "The large slide" for the slide you edit in the Show Editor; "the list on the left" for its slides. "The box's frame" for a Text Box's outline.
- "A red frame" and "a red "⚠" in the list" for text that doesn't fit. "Split the slide" for putting half the words on a second one.
- "Click the slide in the list a second time" before <kbd>Ctrl</kbd>+<kbd>↑</kbd> or <kbd>Ctrl</kbd>+<kbd>↓</kbd> in the Show Editor: after one click, the keys work in the words.
- "Drag its frame" to move a Text Box or picture (the pointer is a four-way arrow there), "drag one of the eight small squares around it" to resize it. "Click the box's frame" to select the whole box.
- A symbol button is named by its tip, in bold when the tip is a label (**Align**, **Clear formatting**, **Add Text Box**), with what it looks like the first time on a page: "the frame with lines in it". "The Bullets and Numbering buttons" in plain text, since their tips carry the shortcut.
- "Right-click the box ▸ **Delete box**" for a box's commands; they are only on its right-click menu.
- "The Slide pane on the right" for **Slide title**, **Template** and **Background** in the Show Editor. "If the pane is closed, click **Slide** at the right end of the toolbar."
- "A token" for what **Insert ▾** puts in the words; "the real words" for what it shows while presenting.
- "Its own background" or "its own Template" for a slide that doesn't follow the Template or the Show.
- "Mark a slide" for **Skip** in the Catalog's Show, "skip a slide" for **Skip** in a Service.
- "ChurchSlides has copied the file into the Library, so your other computers get it too" after choosing a picture.
- "**Check** on Home names a missing file" for a picture that's a dark gray block or background.
- "Saving changes every slide that uses the Template, in every Service", before the button, in the **Save** step of anything done in the Template Editor.
- "The box for the words" for a Template's ordinary box, "the copyright box" for the other one. "The picture of the slide" for the preview in the Template Editor.
- "The next Template in line" for what a slide uses when its Template is deleted.
- "Click **Add Action**", then "Beside **When**", "In **Wait**" and "Beside **Then**" for the parts of an Action. Triggers and Commands are in quotes: "Show started", "Go to Show".
- "Beside **When** it says "Show started", which is right" when a new Action already has the right choice.
- "Goes round" for a loop of slides, "leaves the loop" when it ends. "At zero" for the moment a Timer ends.
- "The picture on the right" for the preview on the **Audio** tab, "its marker on the timeline" for a Cue there. "Tap" for pressing <kbd>Space</kbd> to set a Cue.
- "Tap" for anything on the phone. The phone's buttons are in quotes, not bold: "Next", "Screen".
- "Wait until Google Drive has finished" before and after anything that changes files in the Library by hand. "Move it to your Desktop" rather than "delete it".
- "The folder that has "shows", "services" and "templates" in it" for how to recognize a Library folder.
- "Right-click the file ▸ "Open with" ▸ "Notepad"", then "close Notepad without saving", to see which Show a file is.
- "The plain name" for the file ChurchSlides loads, "the second copy" for the one with "(1)" or "conflict" in its name.
- "Shared by every computer that uses this Library" and "Only for this computer" for where a setting applies, as Settings says it.
- "The warning says" for the column that quotes a Check warning, "The red text says" for an error under a box.
- "It starts as" for what a setting is in a new Library. Say before the table what the sample Library has instead.
- "Top of the window" for the heading of an editor's **Undo**, **Redo** and **Save**, on its screen page. In the Show Editor and the Service Editor they are "at the right end of the row of tabs". "Gray, with the tip "…"" for a turned-off control that explains itself.
- "Opens from **…** in the …" as the first line under a window's heading in `dialogs`, so a reader who lands there knows how they got there.
