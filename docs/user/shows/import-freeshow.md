---
id: import-freeshow
title: Import Shows from FreeShow
summary: Bring your FreeShow shows into the Catalog in one go.
type: task
index: [FreeShow, Import from FreeShow…, "importing: from FreeShow", "songs: moving from FreeShow", "moving from another program", Select all, Select none, Keep bold and italic, Already in the Catalog, No slides, "Can't be read"]
see-also: [new-show-from-text, manage-shows, manage-categories, templates-explained, arrange-slides]
covers: [IMP-001, IMP-002]
---

If your church used FreeShow before, you can bring its songs and slides into ChurchSlides. FreeShow's own files aren't changed, so you can go on using it.

## Before you start

- Find FreeShow's data folder on this computer, the one with a folder named "Shows" in it. FreeShow usually keeps it in Documents, as "FreeShow".
- [Add the Categories](manage-categories.md) you need. All the Shows you import together get the same Category.

## Steps

1. On [Home](../screens/home.md), click **Catalog**. The [Catalog](../screens/catalog.md) opens.
2. Click **Import from FreeShow…**.
3. Click **Choose folder…** and choose FreeShow's data folder. The list fills with its shows.
4. In the **FreeShow category** list, choose which shows to bring in first, such as your songs.
5. Click **Select all**, or select only the shows you want.
6. At the bottom, select **Song** or **Presentation**. All the selected shows get this Kind.
7. Choose the **Category** for them.
8. Leave **Keep bold and italic** off, unless your slides need it, such as a liturgy with the people's words in bold.
9. Click **Import**. The line at the bottom counts them, then says how many were imported.
10. For the next batch, choose another **FreeShow category** and go on from step 5.
11. Click **Close**.

## Result

The Shows are in the Catalog, saved at once. They have the look of their Category's Template, not of FreeShow.

## What comes over

| In FreeShow | In ChurchSlides |
|---|---|
| The words on the slides | The same words, with no fonts, sizes or colors |
| The order of the slides | The same order. A chorus used twice becomes two slides. |
| Several text boxes on one slide | All their words in one Text Box |
| Several layouts of one show | Only the layout last chosen in FreeShow |
| Names such as "Verse" and "Chorus" | Slide titles, numbered if there are several different ones |
| Colors you chose for those names | The nearest [title color](../reference/slide-title-colors.md) |
| Slides turned off | Slides marked ["Skipped"](skip-slides-by-default.md) |
| Authors, copyright and CCLI number | The same details on the **Details** tab |
| The category | A Tag with that name |

Backgrounds, pictures, audio and timers don't come over. [Give the Category a Template](manage-categories.md) to set the background for all its Shows at once.

## Tips

- Import songs and other slides as separate batches, so each has the right Kind.
- Import one or two shows first. Click **Close**, then open them from the Catalog to see the result.
- **Import** takes every selected show, also those the **FreeShow category** list hides. The number by **Select none** says how many are selected.

## If something goes wrong

- *The list is empty.* You chose the wrong folder. Choose the one that has "Shows" in it.
- *A show can't be selected.* The **Note** column says why. "Already in the Catalog" means that a Show has the same title, so to import it again, [rename or delete](manage-shows.md) that one first. "No slides" and "Can't be read" mean that there's nothing to import.
- *The line at the bottom says "skipped".* Two of the selected shows have the same title, and only the first came over. Rename the other one in FreeShow, then choose the folder again.
- *Words don't fit on the slide.* FreeShow may have used smaller text. [Split the slide](text-too-long.md), or change the size in the [Template](../templates/create-template.md).
