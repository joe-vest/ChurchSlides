---
id: insert-tokens
title: Insert a Variable, Timer or song detail into a slide
summary: Put text that fills itself in, such as the preacher's name or a countdown, into a slide.
type: task
index: [Insert ▾, "Variable: putting on a slide", "Variable: new", "New Variable…", "Other name…", "Timer: putting on a slide", "token: inserting", "braces, {{ and }}", "preacher's name: on a slide", "sermon title: on a slide", "Show title: on a slide", "Authors: on a slide", "Copyright: on a slide", "CCLI number: on a slide", Church CCLI licence, "Timer must be alone in its box"]
see-also: [fill-in-variables, show-timer, tokens, song-details, edit-slide-text]
covers: [SLD-027, VAR-001, VAR-002, VAR-003, VAR-006, TMR-009, CCLI-003]
---

Some words change each week, such as the preacher's name. Put a *token* on the slide instead of the words, and ChurchSlides fills it in. In the sample Library, "Welcome" has the tokens `{{sermonTitle}}` and `{{preacher}}`.

## Before you start

- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](find-show.md) and double-click it. Your changes then count in every Service that uses it.
- To change the slides for one Sunday only, [open the Show from the Service](../prepare/edit-show-in-service.md) instead.

## Steps

1. In the [Show Editor](../screens/show-editor.md#slides), click the slide in the list on the left.
2. On the large slide, click in the words where the token should go.
3. Click **Insert ▾** in the toolbar, and choose what you need from [the table below](#what-you-can-insert).
4. For a Variable or a Timer, choose its name. The token appears in the words on a blue background, such as `{{preacher}}`.
5. Click **Save**.

## Result

While you present, the slide shows the real words in place of the token. The same slide works in every Service, because each Service has its own values.

## What you can insert

| Choice | What the slide shows |
|---|---|
| **Variable** | What you typed on the **Variables** tab [of the Service](../prepare/fill-in-variables.md) |
| **Timer** | A countdown. It needs [a Text Box of its own](../automation/show-timer.md). |
| **Show title** | The title of this Show |
| **Authors**, **Copyright** or **CCLI number** | What's on this Show's [**Details** tab](song-details.md) |
| **Church CCLI licence** | Your church's CCLI license number, from [Settings](../ccli/ccli-setup.md) |

## Make a new Variable

1. Click in the words where it should go.
2. Click **Insert ▾** ▸ **Variable** ▸ "New Variable…".
3. Type a name, such as `soloist`. Use only letters, digits and "_", with no spaces.
4. Click "Insert Variable", then click **Save**.

The Variable now shows on the **Variables** tab of every Service that has this Show. Fill it in there each week.

## Tips

- You can make a token bold, larger or another color. Select it and use the toolbar, as with [other words](edit-slide-text.md). The words that replace it look the same.
- To delete a token, click after it and press <kbd>Backspace</kbd> once. It goes as a whole.
- A Song doesn't need **Copyright** on a slide. The [copyright line](../templates/copyright-box.md) comes by itself if the Template has a copyright box.

## If something goes wrong

- *The slide shows `{{preacher}}`, not the name.* That's right in the Show Editor. Look at the slide in the Service Editor or on Home.
- *There's an empty place on the slide.* The Variable isn't filled in, or the song has no such detail. **Check** on Home [warns about empty Variables](../present/check-the-service.md).
- *Timer is gray.* The Text Box already has words in it. [Add an empty one](text-boxes.md#add-another-text-box) and try again.
- *A red label says "Timer must be alone in its box".* There are words beside the Timer. Delete them, or move them to another Text Box.
- *The Timer you want isn't in the list.* [Add it in Settings](../automation/timers.md) first. "Other name…" puts a name on the slide, but doesn't make the Timer.
- *Nothing happens when you choose a token.* No Text Box is selected. Click in the words first.
