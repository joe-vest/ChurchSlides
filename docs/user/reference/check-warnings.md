---
id: check-warnings
title: Pre-service check warnings
summary: Every warning the check can show, what it means and how to fix it.
type: reference
index: ["Check: warnings", "warnings: list of", "Placeholder not filled", "Missing show", "the Bible isn't in this Library, so the slides can't be regenerated", "no slides (the reference couldn't be read)", "the reference couldn't be read, so the slides are from an earlier one", "isn't defined in this Service", "Variable: is empty", "is missing: image, audio or logo", "copyright and authors missing", "no CCLI number, and not marked public domain", "isn't installed on this computer", "text doesn't fit its box", "the copyright notice doesn't fit its box", "the Template has no box named", "a Template it uses no longer exists", "no Template is set, so the plain one is used", "an Action goes to a slide that no longer exists", "an Action goes to a Show that isn't in the Service", "which isn't defined", "an audio Cue points at a slide that was deleted", "must be alone in its Text Box", "Actions with no delay change slides in a loop", "No second display"]
see-also: [check-the-service, missing-show, text-too-long, automation-safety, library-problems]
covers: [CHK-001, VAR-005, SVC-026, SVC-034, ACT-041, SLD-028, LIB-011, TPL-014]
---

**Check** on Home lists these warnings. This page groups them by what they are about. [Check the Service before it starts](../present/check-the-service.md) shows how to use it. Each warning only warns: you can always present.

Most warnings start with where the problem is. "5. Response song" is the fifth Show in the Service. "3. Amazing Grace, slide 2 (Chorus)" adds the slide and its Slide title. Click a warning to open that Show, or that slide. Slides that are skipped in the Service aren't checked.

## The Shows in the Service

| The warning says | What it means | How to fix it |
|---|---|---|
| "…: Placeholder not filled." | An empty slot. While you present, it's passed over. | [Fill the Placeholder](../prepare/fill-placeholder.md), or [remove it](../prepare/arrange-service.md) |
| "… Missing show: …" | The Show was deleted from the Catalog, or hasn't arrived from Google Drive yet | See ["Missing show" in a Service](../troubleshooting/missing-show.md) |
| "…: the Bible isn't in this Library, so the slides can't be regenerated." | The reading's Bible isn't in this Library any more. Its slides still show. | Under **Bible**, [choose another one](../prepare/add-scripture-reading.md), or import that Bible again |
| "…: no slides (the reference couldn't be read)." | The reading has a reference, but no slides were made from it | Click the reading and [correct the reference](scripture-references.md) |
| "…: the reference couldn't be read, so the slides are from an earlier one." | The reference was changed and is wrong now, so the slides still show the old reference | Correct the reference and press <kbd>Enter</kbd>, then **Save** |
| "…: copyright and authors missing." It can also say "copyright missing" or "authors missing". | A Song that isn't **Public Domain** lacks details for its copyright line | [Fill in the song details](../shows/song-details.md) |
| "…: no CCLI number, and not marked public domain." | The song can't be reported to CCLI | Type its **CCLI Song Number**, or select **Public Domain** |
| "…: an audio Cue points at a slide that was deleted." | The slides follow the audio, but one Cue belongs to a slide that's gone | [Tap the Cues again](../audio/tap-cues.md), or [adjust them](../audio/adjust-cues.md) |

## Slides and their words

| The warning says | What it means | How to fix it |
|---|---|---|
| "Variable … is empty (used on …)." | No value is typed for this Service. The slide shows nothing there. | [Fill in the Variables](../prepare/fill-in-variables.md) |
| "Variable … isn't defined in this Service (used on …)." | A slide uses the Variable, but the Service has no value for it | [Fill in the Variables](../prepare/fill-in-variables.md) |
| "Font … isn't installed on this computer, so its text will look different here and may not fit (used on …)." | A slide uses a font that this computer doesn't have | See [The font looks different](../troubleshooting/wrong-font.md) |
| "…: text doesn't fit its box." | The words run past the edge of the Text Box | [Make text fit on a slide](../shows/text-too-long.md) |
| "…: the copyright notice doesn't fit its box." | The copyright line is too long for the Template's copyright box | Make the box larger in the [Template Editor](../templates/copyright-box.md), or shorten **Copyright format** in Settings |
| "…: the Template has no box named …, so its text is in the first box." | The slide's Template has no box with that name | [Choose another Template](../templates/choose-template.md), or [add a box with that name](../templates/create-template.md#add-another-box). Detaching the box doesn't clear the warning. |
| "…: a Template it uses no longer exists." | The Template was deleted. The slide uses the next Template in line. | [Choose a Template](../templates/choose-template.md) for the Show or the slide |
| "…: no Template is set, so the plain one is used." | Nothing gives the slide a Template, so it uses a plain one with a black background | Choose a **Default Template** in [Settings](../screens/settings.md#library) |
| "…: Timer … isn't defined." | A countdown on the slide names a Timer that isn't in Settings | [Create the Timer](../automation/timers.md) with that name, or delete the token |
| "…: Timer … must be alone in its Text Box." | There are words beside the countdown | Move the words to [another Text Box](../shows/text-boxes.md) |

## Pictures, audio and the logo

| The warning says | What it means | How to fix it |
|---|---|---|
| "…: the image … is missing." | A background or picture file isn't in the Library. The slide shows a dark gray block. | Wait until Google Drive has finished. If it stays, [choose the picture again](../shows/slide-pictures.md). |
| "…: the audio file … is missing." | The Show's audio file isn't in the Library | Wait until Google Drive has finished. If it stays, [choose the file again](../audio/add-audio.md). |
| "The logo … is missing." | The logo file isn't in the Library | Click **Choose…** beside **Logo** in [Settings](../screens/settings.md#library) |

## Actions

| The warning says | What it means | How to fix it |
|---|---|---|
| "…: an Action goes to a slide that no longer exists." | The slide was deleted, or its Show was taken out of the Service | [Choose another target, or remove the Action](../automation/actions.md#change-or-remove-an-action) |
| "…: an Action goes to a Show that isn't in the Service." | "Go to Show" points at a Show you removed | The same |
| "…: an Action waits for Timer …, which isn't defined." It can also say "starts" or "stops". | The Timer was removed in Settings | [Create the Timer again](../automation/timers.md), or change the Action |
| "…: Actions with no delay change slides in a loop (… slides), which the loop guard would stop." | Slides would go round with no wait, too fast to read | Give one of the Actions a **Wait** of a few seconds. See [Automation safety](../automation/automation-safety.md). |

## This computer and the Library

These warnings aren't about a Show, so clicking them opens nothing.

| The warning says | What it means | How to fix it |
|---|---|---|
| "No second display: the Output will open in a window." | The projector isn't connected, or the chosen display isn't there | See [The projector shows the desktop](../troubleshooting/projector-shows-desktop.md) |
| A file name, then why it didn't load | A file in the Library folder didn't load | See [Library problems](../library/library-problems.md) |
