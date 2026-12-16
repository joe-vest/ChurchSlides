---
id: text-too-long
title: Make text fit on a slide
summary: What the overflow mark means and how to make the words fit on the slide.
type: task
index: ["overflow: in the Show Editor", "text: too long for the slide", "red frame", "⚠ on a slide", "slide: splitting in two", "verse: splitting over two slides", "words: too many on a slide", "A box on this slide has a problem", "Text overflows its box: in the Show Editor"]
see-also: [text-cut-off, edit-slide-text, arrange-slides, text-boxes, check-the-service]
covers: [SLD-028]
---

Each Text Box has a fixed size, and ChurchSlides doesn't shrink the words to fit. If there are too many, the box gets a red frame with "Text overflows its box", and the slide gets a red "⚠" in the list. The best fix is to put half of the words on a second slide, because they stay easy to read.

## Before you start

- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](find-show.md) and double-click it. Your changes then count in every Service that uses it.
- To change the slides for one Sunday only, [open the Show from the Service](../prepare/edit-show-in-service.md) instead.

## Steps

1. In the [Show Editor](../screens/show-editor.md#slides), right-click the slide with the "⚠" in the list on the left ▸ **Duplicate slide**. The copy goes in below it, with the same Slide title.
2. Click the first of the two slides in the list.
3. On the large slide, select the second half of the words and press <kbd>Delete</kbd>.
4. Click the second slide in the list.
5. On the large slide, select the first half of the words and press <kbd>Delete</kbd>.
6. Look at both slides. The red frame is gone.
7. Click **Save**.

## Result

The words are on two slides that follow each other, and none are cut off. If the Show is from the Catalog, every Service that uses it has both slides.

## If only a little is too long

Try these on the same slide, in this order. Stop when the red frame goes away.

1. Look for empty lines at the end of the text, and delete them.
2. Select all the words, and click **A▼** once or twice. Much smaller text is hard to read from the back.
3. Click **Line spacing** in the toolbar and choose a smaller number, such as "0.8".
4. If the slide has free space around the box, [detach the box and make it bigger](text-boxes.md).
5. Click **Save**.

## Tips

- If many slides have the problem, [change their Template](../templates/create-template.md) once instead of each slide.
- **Check** on Home [finds every slide](../present/check-the-service.md) in a Service with text that doesn't fit.

## If something goes wrong

- *The slide has a "⚠", but its text fits.* The red label above the box says why. The box may not be in the Template, or a Timer [needs a box of its own](../automation/show-timer.md).
- *The slide is fine here, but not in the Service.* A Variable is longer there than its name here. [Type a shorter value](../prepare/fill-in-variables.md), or leave more room on the slide.
- *The text fits at home, but not at church.* [A font may be missing](../troubleshooting/wrong-font.md) on the church computer.
- *The song has audio.* The new slide has no Cue yet. [Set one](../audio/adjust-cues.md) for the moment the second half starts.
