---
id: create-template
title: Create or edit a Template
summary: Make a Template, or change one: its background, its Text Boxes, their fonts and where they sit.
type: task
index: ["Template: creating", "Template: editing", "Template: naming a new one", "Template: background", "Template: adding a box", "New Template", Add box, "Rename…", Text defaults, "Position (% of the screen)", "font: for all slides", "text: size on all slides", "text: place on all slides", "background: for all slides", "design of slides", "look of slides: changing", "box named reference", "A Template needs at least one box for slide text"]
see-also: [templates-explained, choose-template, copyright-box, shadow-outline, manage-templates]
covers: [TPL-001, TPL-002, TPL-003, TPL-027, SLD-006]
---

A [Template](../concepts/templates-explained.md) sets the background of your slides, and the place, font, size and color of the words. Change it once, and every slide that uses it follows.

## Before you start

- For a background picture, have a PNG, JPEG or BMP file ready.
- To start from a Template you like, [duplicate it](manage-templates.md) and change the copy.

## Steps

1. On [Home](../screens/home.md), click **Templates**. The [Templates](../screens/templates.md) window opens.
2. To make a new Template, click **New**. To change one, double-click it. The [Template Editor](../screens/template-editor.md) opens.
3. For a background picture, click **Choose image…** at the top and choose the file. The **Fit** list beside it sets [how the picture fills the slide](../shows/slide-background.md#how-a-picture-fills-the-slide).
4. For a background color, click the color button beside **Background** and choose one.
5. In the **Boxes** list on the left, click the box for the words. In a new Template it's called "body".
6. To move the box, drag its frame on the picture of the slide.
7. To change its size, drag one of the eight small squares around it.
8. Under **Text defaults** on the right, choose the font, the size and the color. [The table below](#what-the-text-defaults-do) has the rest.
9. Your changes reach every slide that uses this Template, in every Service, also on the Output. When you're ready, click **Save**.
10. Close the window. A Template can't be renamed while it's open.
11. To name a new Template, click **Rename** in the Templates window, type the name and click **OK**.

## Result

The Template is in the list for every computer that uses this Library. No slide uses a new Template yet: [choose it](choose-template.md) for a Category, a Show or a slide.

## What the text defaults do

They count for the box you selected, so set each box by itself. The words in the picture are only samples: the name of the box, and a made-up copyright line.

| Control | What it does |
|---|---|
| The font list | Changes the font. Pick one that [all your computers have](../shows/fonts.md). |
| The size list, **A▲** and **A▼** | Change the size. The text takes up the same part of the slide on every screen. |
| The color button, with a **▾** | Changes the color. Click one, or type its code, such as "#FFD700", and click **Set**. |
| **B** and **I** | Bold and italic, on or off |
| **Align** | Puts the words at the left, in the center or at the right. Like the next two, it's a button with a symbol for its setting; click it and choose. |
| **Vertical** | Puts the words at the top, in the middle or at the bottom of the box |
| **Line spacing** | Sets the space between lines |
| **Shadow** and **Outline** | Make words [easier to read on a picture](shadow-outline.md) |

## Add another box

Do this for a second text in its own place, such as the reference line of a [Bible reading](../scripture/scripture-slides.md).

1. In the Template Editor, click **Add box** above the **Boxes** list. A box called "box 2" appears in the middle.
2. Right-click it in the list ▸ **Rename…**, type a name and click **OK**. For the reference line, the name must be "reference".
3. Drag the box to its place, and set its text.
4. Click **Save**.

Slides you add from now on have this box too, but slides you already have don't get it. To add the reference line to a Bible reading you already made, click **Regenerate** on it in the Service Editor. If you edited its slides, those edits are lost, so ChurchSlides asks first.

## Tips

- To place a box exactly, type numbers under **Position (% of the screen)** and press <kbd>Enter</kbd>. **X** and **Y** are its left and top edges, **W** and **H** its width and height.
- **Undo** takes back a change. After you save, click **Undo** and then **Save** to go back.

## If something goes wrong

- *Some words don't change with the Template.* They have their own formatting. Select them in the Show Editor and [click Clear formatting](../shows/edit-slide-text.md#take-formatting-off-again).
- *Words no longer fit after you changed the box or the size.* [Check the Service](../present/check-the-service.md) to find those slides. Bible readings were divided for the old size: click **Regenerate** on them, which [replaces any edits to their slides](../scripture/scripture-slides.md).
- *ChurchSlides warns that slides use the box.* You're renaming or removing a box that has words in it. They move to the Template's first box, and the Check panel lists them. Click **Cancel** to keep the box as it is.
- *"A Template needs at least one box for slide text."* This is the last box for words, so you can't remove it.
