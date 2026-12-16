---
id: service-editor
title: Service Editor
summary: Put Shows in order for a Service and set its Variables and Actions.
type: screen
index: [Service Editor, editing a Service, order of service, Shows tab, Variables tab, "Variables (… not filled)", Add from the Catalog, Fill from the Catalog, New Show for this Service, Add Placeholder…, Add Scripture, Edit Placeholder…, Clear to Placeholder, Reset to catalog defaults, Revert to catalog version, Save as Service Template…, "⚠ not filled", "⚠ too long for its box", "Not used by any slide", "… skipped"]
see-also: [add-shows-to-service, fill-placeholder, arrange-service, fill-in-variables, add-scripture-reading]
covers: [SVC-002, SVC-020, SVC-023, SVC-031, SVC-036, VAR-007, ACT-002, SCR-021]
---

![The Service Editor with the Shows of Sunday Service](../images/service-editor.png)

The Service Editor is where you build a Service: its Shows and Placeholders in order, this week's Variables, and its Actions. To open it, choose the Service on [Home](home.md) and click **Edit Service**, or double-click it in [Services](services.md).

What people do most here:

- [Add Shows to a Service](../prepare/add-shows-to-service.md)
- [Fill a Placeholder](../prepare/fill-placeholder.md)
- [Reorder or remove Shows in a Service](../prepare/arrange-service.md)
- [Fill in the Variables](../prepare/fill-in-variables.md)
- [Add a Scripture reading](../prepare/add-scripture-reading.md)

Your changes are a draft until you click **Save**: a ● after the title in the title bar means there are some.

## Top of the window

**Name**, **Date** and **Save as Service Template…** are in the top row. **Undo**, **Redo** and **Save** are at the right end of the row of tabs below it.

| Control | What it does | More |
|---|---|---|
| **Name** and **Date** | The Service's name and date. The Services list and Home sort by the date. | [Rename or delete a Service](../prepare/create-service.md#rename-or-delete-a-service) |
| **Save as Service Template…** | Keeps this Service's Shows, Placeholders and Variable names as the start of new Services. | [Save a Service as a Service Template](../prepare/save-service-template.md) |
| **Undo** and **Redo** | Take back the last change, or put it back. | [Saving, drafts and undo](../concepts/saving-and-undo.md#how-far-undo-goes) |
| **Save** | Saves the Service. <kbd>Ctrl</kbd>+<kbd>S</kbd> does the same. | [Saving, drafts and undo](../concepts/saving-and-undo.md) |

## Shows

Three columns: the Service's Shows on the left, the slides of the one you selected in the middle, and the Catalog search on the right.

### The Shows list

| Control | What it does | More |
|---|---|---|
| A line in the list | One Show or Placeholder, with its number, title and Kind. "Modified for this Service" or "For this Service only" marks [a Service's own copy](../concepts/catalog-and-service-copies.md). "2 skipped" counts the skipped slides. Drag a line to move it. | [Reorder or remove Shows in a Service](../prepare/arrange-service.md) |
| **New Show for this Service** | Adds an empty Show that only this Service has, or fills the selected Placeholder with one. | [Change a Show for one Service only](../prepare/edit-show-in-service.md) |
| **Add Placeholder…** | Adds an empty slot to fill each week from the Catalog. | [Add or edit a Placeholder](../prepare/add-placeholder.md) |
| **Add Scripture** | Adds a Bible reading below the selected Show. | [Add a Scripture reading](../prepare/add-scripture-reading.md) |
| **Remove** | Takes the selected Show out of the Service, without asking. <kbd>Delete</kbd> does the same. | [Remove a Show](../prepare/arrange-service.md#remove-a-show) |
| **▲** and **▼** | Move the selected Show up or down. | [Reorder or remove Shows in a Service](../prepare/arrange-service.md) |
| Right-click ▸ **Edit Placeholder…** | Changes a Placeholder's name and what can fill it. | [Add or edit a Placeholder](../prepare/add-placeholder.md) |
| Right-click ▸ **Clear to Placeholder** | Empties a filled Placeholder again. | [Fill a Placeholder](../prepare/fill-placeholder.md) |
| Right-click ▸ **Edit slides…** | Opens the Show in the Show Editor. For a Song, ChurchSlides asks whether to change the Catalog or this Service only. | [Change a Show for one Service only](../prepare/edit-show-in-service.md) |
| Right-click ▸ **Reset to catalog defaults** | Skips the slides the Catalog marks "Skipped", and no others. | [Put the Catalog's choices back](../prepare/skip-slides-in-service.md#put-the-catalogs-choices-back) |
| Right-click ▸ **Revert to catalog version** | Throws away this Service's own copy and uses the Catalog's Show again. ChurchSlides asks first. | [Go back to the Catalog version](../prepare/edit-show-in-service.md#go-back-to-the-catalog-version) |

### Slides

The slides of the selected Show. Skipped slides fade and are marked "Skipped".

| Control | What it does | More |
|---|---|---|
| Right-click a slide ▸ **Skip** | Skips the slide in this Service only. Click it again to include it. | [Skip slides for this Service only](../prepare/skip-slides-in-service.md) |
| Right-click a slide ▸ **Edit slides…**, or double-click it | Opens the slide in the Show Editor. | [Change a Show for one Service only](../prepare/edit-show-in-service.md) |

### The Catalog search

On the right, "Add from the Catalog", or "Fill from the Catalog" while a Placeholder is selected. It works like the search in the [Catalog](catalog.md#search). Each Show takes two lines: its title, then how many slides it has, its Kind and its Category.

| Control | What it does | More |
|---|---|---|
| The search box (with a magnifying glass), **Kind**, **Category** and **Tag** | Find the Show you want. While you fill a Placeholder, they're set to what it asks for. | [Add Shows to a Service](../prepare/add-shows-to-service.md) |
| **Add** | Adds the Show you found below the selected Show. <kbd>Enter</kbd> or a double-click does the same. | [Add Shows to a Service](../prepare/add-shows-to-service.md) |
| **Fill** | Takes the place of **Add** while a Placeholder is selected, and fills it. | [Fill a Placeholder](../prepare/fill-placeholder.md) |
| **New Show for this Service** | The same as the button below the Shows list. | [Change a Show for one Service only](../prepare/edit-show-in-service.md) |

### Scripture

Takes the place of the search while a Scripture reading is selected.

| Control | What it does | More |
|---|---|---|
| **Label** | A name such as "Old Testament reading", shown while the reference is empty. | [Add a Scripture reading](../prepare/add-scripture-reading.md) |
| **Bible** | The Bible the verses come from. | [Import a Bible](../scripture/import-bible.md) |
| **Reference** | The verses, such as "Rom 8:28-39; Ps 23". The red text below says what's wrong with one it can't read. | [Scripture references you can type](../reference/scripture-references.md) |
| **Template** | The Template for the reading's slides. | [How Scripture slides are made](../scripture/scripture-slides.md) |
| **Verse numbers** | Puts the verse numbers in the words. | [Add a Scripture reading](../prepare/add-scripture-reading.md) |
| **Reference line** | Puts the reference in the Template's box named "reference". | [How Scripture slides are made](../scripture/scripture-slides.md) |
| **Regenerate** | Makes the slides again from the Bible. Changes you made to them are lost. | [How Scripture slides are made](../scripture/scripture-slides.md) |
| **Edit slides…** | Opens the reading's slides in the Show Editor, for this Service only. | [How Scripture slides are made](../scripture/scripture-slides.md) |

## Variables

One row for each Variable the slides in this Service use. The tab says "Variables (2 not filled)" while some are empty. Press <kbd>Tab</kbd> to go to the next value.

![The Variables tab of the Service Editor, with the preacher filled in](../images/service-editor-variables.png)

| Control | What it does | More |
|---|---|---|
| **Value** | This week's value, such as the preacher's name. A Variable with choices has a drop-down list that also takes typed text. | [Fill in the Variables](../prepare/fill-in-variables.md) |
| **Used in** | The Shows whose slides use the Variable. | [Fill in the Variables](../prepare/fill-in-variables.md) |
| "⚠ not filled" or "⚠ too long for its box" | The value is empty, or doesn't fit on a slide. | [Fill in the Variables](../prepare/fill-in-variables.md) |
| **Remove** | Shows only under "Not used by any slide", and takes the Variable off this Service. | [Fill in the Variables](../prepare/fill-in-variables.md) |

Names, kinds and choices are kept in [Settings ▸ Variables](settings.md#variables).

## Actions

The list on the left starts with "Service", then has each Show. Click the one the Action belongs to, then add the Action on the right. The controls are the same as on the [Show Editor's **Actions** tab](show-editor.md#actions).

| Control | What it does | More |
|---|---|---|
| **Add Action** | Adds an Action to the Service or Show you clicked. | [Add an Action](../automation/actions.md) |
| **When**, **Wait** and **Then** | What starts the Action, how long it waits, and what it does. | [Triggers and Commands](../reference/triggers-and-commands.md) |
| **Add command** | Adds another Command, run after the ones above it. | [Add an Action](../automation/actions.md) |

An Action on a Show here belongs to this Service only. The Show's own Actions are in the Show Editor.
