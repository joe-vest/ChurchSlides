---
id: templates-explained
title: How Templates decide the look
summary: Which Template a slide uses, how Text Boxes follow it, and why your own formatting always wins.
type: concept
index: ["Template: which one a slide uses", "Template: order", "Default Template: how it works", "Text Box: following a Template", "detached Text Box", "formatting: why it stays", Clear formatting, "copyright box: what it is", look of slides, theme, "background: where it comes from", "font: where it comes from"]
see-also: [choose-template, create-template, text-boxes, copyright-box, catalog-and-service-copies]
covers: [TPL-001, TPL-003, TPL-010, TPL-012, TPL-013, TPL-014, TPL-020, TPL-021, TPL-022, TPL-024, TPL-027, CCLI-004]
---

A *Template* decides how slides look: the background, where the text sits, and its font, size and color. Slides hold the words and follow a Template for the rest.

Each slide uses the first Template it finds, looking in this order:

| ChurchSlides looks at | Where you choose it | In the sample Library |
|---|---|---|
| 1. The slide | Show Editor, **Slides** tab, **Template** | No slide has its own |
| 2. The Show | Show Editor, **Details** tab, **Default Template** | "Blessing" has its own, "Worship" |
| 3. The Show's Category | [Categories](../screens/categories.md), **Default Template** | "Amazing Grace" is in Hymns, so it uses the "Hymns" Template |
| 4. The Library | **Settings ▸ Library**, **Default Template** | "Welcome" is in a Category with no Template, so it uses the Library's, also called "Welcome" |

## The rules

- *A Template is followed, not copied.* Change a Template, and every slide that uses it changes when you click **Save**. That includes a slide on the Output.
- *Your own formatting always wins.* If you made a word red on a slide, it stays red whatever the Template says. **Clear formatting** gives it the Template's look again.
- *A Text Box follows the Template's box of the same name.* It takes its place and its text style from there.
- *A detached Text Box keeps its own place.* When you move a box, ChurchSlides asks first whether to **Detach** it. It still uses the Template's font, size and color.
- *Shadow and outline come only from the Template.* You can't set them on one slide.
- *Nothing gets lost.* If the new Template has no box of that name, the text goes in its first box. The Show Editor and the [pre-service check](../present/check-the-service.md) point it out.
- *There's always a Template.* If one is deleted, its slides use the next one in the order. If there's none at all, they're plain white on black.

## The copyright box

A Template can have one copyright box. You never type in it. ChurchSlides fills it with the song's copyright line, on the first or last slide you show.

A song marked **Public Domain** has no line. That's every song in the sample Library, such as "Amazing Grace".

## What this means for you

- To make all your hymns look the same, [give their Category a Template](../shows/manage-categories.md). New hymns then look right from the start.
- To change the look of every song at once, [edit the Template](../templates/create-template.md), not the songs.
- To give one Show or one slide another look, [choose its own Template](../templates/choose-template.md).
- If some words don't change with the Template, they have their own formatting. Select them and click **Clear formatting**. See [Type and format slide text](../shows/edit-slide-text.md).
- If a Text Box stays in the wrong place, it may be detached. [Reattach it](../shows/text-boxes.md).
- If the copyright line is missing, see [Show the copyright line on songs](../templates/copyright-box.md).
