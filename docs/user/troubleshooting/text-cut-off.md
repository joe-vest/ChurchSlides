---
id: text-cut-off
title: Text runs off the slide or looks too big
summary: Make words fit when they spill past the edge of a slide or look larger than expected.
type: troubleshooting
index: ["text: runs off the slide", "text: too big", "text: cut off", "text doesn't fit its box", "Text overflows its box", "too long for its box", overflow, "words: missing at the bottom", "Canvas: text too big after a change"]
see-also: [text-too-long, wrong-font, check-the-service, edit-slide-text, create-template]
covers: [SLD-004, SLD-005, SLD-028]
---

## What you see

One of these:

- On the Output, words run past the bottom or the side of the slide, or over other words.
- In the Check panel, a warning ends "doesn't fit its box".
- In the Show Editor, a Text Box has a red frame and "Text overflows its box". Its slide has a red "⚠" in the list.
- In the Service Editor, a Variable says "⚠ too long for its box".

## Why it happens

Each Text Box has a fixed size, and ChurchSlides doesn't shrink the words to fit. There may be too many words, or the font may be missing on this computer. If the Canvas changed shape, the boxes changed with it, but the letters kept their size.

The projector isn't the cause. Text takes up the same part of the slide on every screen.

## Fix

1. On [Home](../screens/home.md#check-panel), click **Check**. If a warning says that a font isn't installed, [fix the font first](wrong-font.md).
2. Click the warning that ends "text doesn't fit its box". The Show Editor opens at that slide. For a Song, ChurchSlides first asks [whether to change the Catalog's Song or make a copy](../concepts/catalog-and-service-copies.md).
3. Take out words, or [move some of them to a second slide](../shows/text-too-long.md). This is the best fix, because the words stay easy to read.
4. If only a little is too long, select the words and click **A▼** until the red frame goes away.
5. Click **Save**, then close the Show Editor.
6. On Home, click **Check again**. The warning is gone.

If a Variable is too long, type a shorter value on the [Variables tab of the Service Editor](../screens/service-editor.md#variables).

## If many slides have the problem

- *They all use the same Template.* Its box may be too small, or its font too big. [Change the Template](../templates/create-template.md) once. This changes every slide that uses it.
- *The warning says "the copyright notice doesn't fit its box".* The box for it is in the Template. [Make the copyright box bigger](../templates/copyright-box.md) there.
- *It started when the Canvas changed.* You can go back to the old shape, on every computer that uses the Library. Open [**Settings ▸ Library**](../screens/settings.md#library), choose the old shape under **Canvas** and click **Save**. Then click "Change canvas". The old look comes back.
