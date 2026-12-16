---
id: show-editor
title: Show Editor
summary: Edit a Show's Slides, details, audio and Actions.
type: screen
index: [Show Editor, editing a song, editing slides, Slides tab, Details tab, Audio tab, Actions tab, formatting toolbar, Insert ▾, Slide pane, Slide title, Title color, Auto-advance…, Add Text Box, Add picture…, Delete box, Detach, Reattach, "Text Box: moving and resizing", "right-click menu: of a box", Trim start, Trim end, Volume, Cue, "No slides", "Skipped", ⚡ and ⏵ marks]
see-also: [edit-slide-text, arrange-slides, song-details, add-audio, actions]
covers: [SHOW-001, SHOW-002, SHOW-003, SHOW-008, SHOW-009, SLD-026, AUD-008, AUD-009, ACT-001, ACT-002, SCR-022]
---

![The Show Editor with the first slide of Amazing Grace and the Slide pane open](../images/show-editor.png)

The Show Editor is where you change a Show: its slides, its song details, its audio and its Actions. To open it, double-click a Show in the [Catalog](catalog.md), or click **Edit slides…** in the [Service Editor](service-editor.md) for a Service's own copy.

What people do most here:

- [Type and format slide text](../shows/edit-slide-text.md)
- [Add, duplicate, delete and reorder slides](../shows/arrange-slides.md)
- [Fill in song details: authors, copyright and CCLI number](../shows/song-details.md)
- [Add audio to a Show](../audio/add-audio.md)
- [Add an Action](../automation/actions.md)

A change to a Catalog Show counts in every Service that uses it, unless the Service has [its own copy](../concepts/catalog-and-service-copies.md). Your changes are a draft until you click **Save**: a ● after the title in the title bar means there are some.

## Top of the window

**Undo**, **Redo** and **Save** are at the right end of the row of tabs.

| Control | What it does | More |
|---|---|---|
| **Undo** | Takes back the last change. <kbd>Ctrl</kbd>+<kbd>Z</kbd> does the same. | [Saving, drafts and undo](../concepts/saving-and-undo.md#how-far-undo-goes) |
| **Redo** | Puts back what **Undo** took away. <kbd>Ctrl</kbd>+<kbd>Y</kbd> does the same. | [Saving, drafts and undo](../concepts/saving-and-undo.md#how-far-undo-goes) |
| **Save** | Saves the Show. <kbd>Ctrl</kbd>+<kbd>S</kbd> does the same. | [Saving, drafts and undo](../concepts/saving-and-undo.md) |

A line under the tabs shows only when a draft was brought back, or when the file was [changed on another computer](../troubleshooting/changed-elsewhere.md).

## Slides

The list of slides is on the left and the large slide in the middle. The toolbar is across the top, and the Slide pane on the right. The large slide looks as it will on the Output.

### The list of slides

| Control | What it does | More |
|---|---|---|
| A slide in the list | Click it to show it in the large slide. Drag it to move it. "Skipped" marks a slide that new Services skip. A red ⚠ means a box has a problem, such as words that don't fit. ⏵ and a time means it advances by itself; ⚡ means it has other Actions. | [Add, duplicate, delete and reorder slides](../shows/arrange-slides.md) |
| **+** | Adds an empty slide after the selected one. | [Add, duplicate, delete and reorder slides](../shows/arrange-slides.md) |
| **⧉** | Duplicates the selected slide. | [Add, duplicate, delete and reorder slides](../shows/arrange-slides.md) |
| **📖** | Adds Bible verses as slides after the selected one. | [Insert Scripture into a Show](../shows/insert-scripture-into-show.md) |
| **🗑** | Deletes the selected slide. | [Add, duplicate, delete and reorder slides](../shows/arrange-slides.md) |
| **▲** and **▼** | Move the selected slide up or down. Click the slide in the list a second time first to use <kbd>Ctrl</kbd>+<kbd>↑</kbd> and <kbd>Ctrl</kbd>+<kbd>↓</kbd>. | [Add, duplicate, delete and reorder slides](../shows/arrange-slides.md) |
| Right-click a slide ▸ **Skip** | Marks the slide so that new Services skip it. Click it again to take the mark off. | [Skip a slide by default in every new Service](../shows/skip-slides-by-default.md) |
| Right-click a slide ▸ **Title color** | Colors the Slide title in the lists, or "Automatic" to let ChurchSlides choose. | [Slide title colors](../reference/slide-title-colors.md) |
| Right-click a slide ▸ **Auto-advance…** or **No auto-advance** | Makes the slide move on by itself after some seconds, or stops it doing so. | [Make slides advance by themselves](../shows/auto-advance.md) |
| Right-click a slide ▸ **Duplicate slide**, **Insert Scripture…** or **Delete slide** | The same as the buttons in two rows below the list. | [Add, duplicate, delete and reorder slides](../shows/arrange-slides.md) |

A Show with no slides says "No slides." in the middle. Click **Add slide** there to start.

### The toolbar

It works on the words you selected in the large slide, or on all the words of a box if you clicked its frame. Most buttons are symbols: point at one to see its name.

| Control | What it does | More |
|---|---|---|
| The font list and the size list | The font and its size. The church's standard fonts come first. | [Choose fonts that work on every computer](../shows/fonts.md) |
| **A▲** and **A▼** | Make the words larger or smaller. | [What the toolbar does](../shows/edit-slide-text.md#what-the-toolbar-does) |
| The color button and **▾** | The color of the words. Click one, or type its code, such as "#FFD700", and click **Set**. **Template default** takes your color off again. | [What the toolbar does](../shows/edit-slide-text.md#what-the-toolbar-does) |
| **B**, **I** and **U** | Bold, italic and underline. | [What the toolbar does](../shows/edit-slide-text.md#what-the-toolbar-does) |
| The Bullets and Numbering buttons | Make the lines into a list, with dots or with numbers. | [What the toolbar does](../shows/edit-slide-text.md#what-the-toolbar-does) |
| **⇤** and **⇥** | Move a list line out or in. | [What the toolbar does](../shows/edit-slide-text.md#what-the-toolbar-does) |
| **Clear formatting** | The A with an eraser. Takes your formatting off, so the words follow the Template again. | [Take formatting off again](../shows/edit-slide-text.md#take-formatting-off-again) |
| **Align**, **Vertical** and **Line spacing** | Where the words sit in the box, side to side and top to bottom, and the space between lines. Each button shows the setting in effect; click it for the list. The first choice, such as "Template (Center)", follows the Template. | [What the toolbar does](../shows/edit-slide-text.md#what-the-toolbar-does) |
| **Fit** | For a selected picture, in place of the text controls: "Fit", "Fill" or "Stretch". | [Put a picture or logo on a slide](../shows/slide-pictures.md) |
| **Insert ▾** | Puts a **Variable**, a **Timer**, the **Show title**, **Authors**, **Copyright**, **CCLI number** or **Church CCLI license** into the words. Its choices are gray until the cursor is in a Text Box. | [Insert a Variable, Timer or song detail into a slide](../shows/insert-tokens.md) |
| **Add Text Box** | The frame with lines in it. Adds a box for words to this slide. | [Add another Text Box](../shows/text-boxes.md#add-another-text-box) |
| **Add picture…** | The frame with a hill and a sun. Adds a picture, such as a logo, to this slide. Pictures are always below the words. | [Put a picture or logo on a slide](../shows/slide-pictures.md) |
| **Slide** | At the right end. Opens and closes the Slide pane. ChurchSlides remembers on this computer whether it was open. | [The Slide pane](#the-slide-pane) |

### The Slide pane

On the right of the large slide, while **Slide** is on. The large slide gets narrower to make room.

| Control | What it does | More |
|---|---|---|
| **Slide title** | A name for the slide, such as "Verse 1", seen only in the lists, never on the Output. | [Name a slide and color its title](../shows/arrange-slides.md#name-a-slide-and-color-its-title) |
| **Template** | This slide's own Template, or "Show default (…)" to follow the Show. | [Give the slide another Template](../shows/slide-background.md#give-the-slide-another-template) |
| **Background** | **Template** uses the Template's background. The color button gives the slide a color, **Choose image…** a picture, and **Fit** sets how the picture fills the slide. | [Change a slide's background or Template](../shows/slide-background.md) |

### The large slide

| Control | What it does | More |
|---|---|---|
| Inside a box | Click to type. A red frame means the words don't fit. | [Make text fit on a slide](../shows/text-too-long.md) |
| A box's frame | Click it to select the whole box: the toolbar then changes all its words, and <kbd>Delete</kbd> deletes the box. Drag it to move the box. | [Add, move, detach and reattach Text Boxes](../shows/text-boxes.md) |
| The eight small squares | Show on the selected box. Drag one to resize the box. Hold <kbd>Shift</kbd> on a corner to keep a picture's shape. | [Add, move, detach and reattach Text Boxes](../shows/text-boxes.md) |
| Right-click a box ▸ **Delete box** | Deletes the Text Box or picture. | [Add, move, detach and reattach Text Boxes](../shows/text-boxes.md) |
| Right-click a box ▸ **Detach** | Lets the box keep its own place, so it no longer follows the Template. It's then marked "Detached". | [Add, move, detach and reattach Text Boxes](../shows/text-boxes.md) |
| Right-click a box ▸ **Reattach** | Makes a detached box follow the Template again. | [Put a box back where the Template has it](../shows/text-boxes.md#put-a-box-back-where-the-template-has-it) |

When you move or resize a box that follows the Template, ChurchSlides asks "Detach this box from the Template?" as you let go. **Detach** keeps the new place; **Cancel** puts the box back. Right-click inside the words you're typing for "Cut", "Copy" and "Paste", with the box's choices below them.

## Details

The song details. A box is saved in the draft when you press <kbd>Enter</kbd> or click elsewhere.

| Control | What it does | More |
|---|---|---|
| **Title** | The Show's title. It can't be empty. | [Fill in song details](../shows/song-details.md) |
| **Kind** | Song or Presentation. | [Shows, Songs and Presentations](../concepts/shows-and-slides.md) |
| **Category** | The Show's Category. "Choose a Category: this Show's Category was deleted." shows when it needs a new one. | [Duplicate, rename, change the Category of, or delete a Show](../shows/manage-shows.md) |
| **Tags** | Words to filter the Catalog by. Type one and press <kbd>Enter</kbd>; **×** removes one. | [Add Tags](../shows/song-details.md#add-tags) |
| **Authors**, **Copyright** and **CCLI Song Number** | The song's details for the copyright line and the CCLI report. | [Fill in song details](../shows/song-details.md) |
| **Public Domain** | For a song nobody holds the rights to. It isn't logged for CCLI. | [What Public Domain changes](../shows/song-details.md#what-public-domain-changes) |
| **Copyright placement** | Where the copyright line shows: "None", "First slide" or "Last slide". | [Show the copyright line on songs](../templates/copyright-box.md) |
| **Default Template** | The Template for the Show's slides. "Category's default (…)" follows its Category. | [Choose which Template a Show or slide uses](../templates/choose-template.md) |

## Audio

The song's audio file and the Cues that make the slides follow it. The picture on the right shows the slide at the place you're playing.

![The Audio tab of the Show Editor, with the timeline and a Cue for each slide](../images/show-editor-audio.png)

| Control | What it does | More |
|---|---|---|
| **Audio file** | **Choose file…** picks an MP3, copied into the Library. **Remove** takes the audio, its Cues and its start Action away. | [Add audio to a Show](../audio/add-audio.md) |
| **Trim start** and **Trim end** | Cut silence off the start and the end, such as "0:02.4". | [Add audio to a Show](../audio/add-audio.md) |
| **Volume** | Turns this song down, when you present and when you try it here. | [Add audio to a Show](../audio/add-audio.md) |
| **Start the audio when the Show starts** | Plays the audio when the Show's first slide comes up. | [Recipe: start a song's audio automatically](../automation/recipe-start-audio.md) |
| **▶ Play** and **■ Stop** | Play the audio from **Trim start** to **Trim end**, and stop it. While it plays, <kbd>Space</kbd> sets the next slide's Cue. | [Time the slides to the audio by tapping](../audio/tap-cues.md) |
| The timeline | Click it to play from there. Drag a Cue's marker to move it, or a trim marker to trim. | [What the timeline shows](../audio/adjust-cues.md#what-the-timeline-shows) |
| The list of slides and Cues | Each slide's Cue. Type a time, such as "1:23.4", to set one. | [Other ways to change a Cue](../audio/adjust-cues.md#other-ways-to-change-a-cue) |
| **−0.5**, **−0.1**, **+0.1** and **+0.5** | Move the selected slide's Cue earlier or later. | [Adjust Cues on the timeline](../audio/adjust-cues.md) |
| **Clear Cue** | Removes the selected slide's Cue. | [Adjust Cues on the timeline](../audio/adjust-cues.md) |

## Actions

The list on the left starts with "Show", then has each slide. Click the one the Action belongs to, then add the Action on the right.

![The Actions tab of the Show Editor, with an Action that moves to the next slide](../images/show-editor-actions.png)

| Control | What it does | More |
|---|---|---|
| **Add Action** | Adds an Action to the Show or slide you clicked. | [Add an Action](../automation/actions.md) |
| **When** | What starts the Action, such as "Slide displayed". | [Triggers and Commands](../reference/triggers-and-commands.md) |
| **Wait** | How many seconds to wait first. 0 runs it at once. | [Add an Action](../automation/actions.md) |
| **Then** | What the Action does, such as "Next slide". | [Triggers and Commands](../reference/triggers-and-commands.md) |
| **Add command** | Adds another Command, run after the ones above it. | [Add an Action](../automation/actions.md) |
| **▲**, **▼** and **✕** | Run an Action or a Command earlier or later, or remove it. | [Add an Action](../automation/actions.md) |

Actions run while presenting, in Rehearse and Live alike. "Missing slide" or "Missing Show" means a Command points at something that was deleted. See [Automation safety](../automation/automation-safety.md).
