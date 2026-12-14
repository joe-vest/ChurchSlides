---
id: triggers-and-commands
title: Triggers and Commands
summary: Every Trigger that can start an Action and every Command it can run, with where each is allowed.
type: reference
index: [Trigger, Command, "When: choices", "Then: choices", "Service started", "Show started", "Show ended", "Slide displayed", "Slide ended", "Timer expired", "Audio ended", "Next slide", "Previous slide", "Next Show: Command", "Previous Show: Command", "Go to slide", "Go to Show", "Start audio", "Stop audio", "Black: Command", "Clear: Command", "Logo: Command", "Normal", "Start Timer", "Stop Timer", "Action: what can start it", "Action: what it can do"]
see-also: [actions, automation-explained, automation-safety, timers, audio-rules]
covers: [ACT-002, ACT-005, ACT-010, ACT-011, ACT-012, ACT-013, ACT-014, ACT-015, ACT-016, ACT-020, ACT-021, ACT-022, ACT-023, ACT-024, ACT-025, ACT-026, ACT-027, ACT-028, ACT-029, ACT-030, ACT-031, ACT-032, ACT-033]
---

An Action has a Trigger, chosen beside **When**, and one or more Commands, chosen beside **Then**. [Add an Action](../automation/actions.md) shows the steps. Actions run the same way in Rehearse and in Live.

## Triggers

This table lists each choice beside **When**, what sets it off, and where you can choose it. "The Show in a Service" means the Show clicked in the list on the left of the Service Editor's **Actions** tab.

| Trigger | Set off when | Where you can choose it |
|---|---|---|
| "Service started" | You click **Rehearse** or **Go Live** for this Service | The Service |
| "Show started" | The Show comes up, whether you go forward, back or jump to it | A Show, or the Show in a Service |
| "Show ended" | You leave the Show for another one | A Show, or the Show in a Service |
| "Slide displayed" | The slide comes up, from a click, a key, a Cue or an Action. Clicking the slide that's already showing doesn't count. | A slide, or the Show in a Service (then every slide of it counts) |
| "Slide ended" | You leave the slide | A slide, or the Show in a Service (then every slide of it counts) |
| "Timer expired" | The Timer you choose reaches zero. On a slide, only while that slide shows. On the Service, wherever you are. | A slide, or the Service |
| "Audio ended" | The Show's audio reaches its end or its trim end. Not when you or an Action stop it. | A Show |

## When several come at once

Moving to a slide of another Show sets off several Triggers. They come in this order, and the Actions with no wait for one finish before the next comes:

1. If you moved there yourself, the audio of the Show you leave fades out.
2. "Slide ended" for the slide you leave.
3. "Show ended" for the Show you leave.
4. The new slide shows.
5. "Show started" for the new Show.
6. "Slide displayed" for the new slide.

Moving to another slide of the same Show leaves out 3 and 5.

## Commands

This table lists each choice beside **Then**. Every Command can be chosen in both editors, except "Go to Show".

| Command | What it does |
|---|---|
| "Next slide" | The same as **▶**: the next slide, or the first slide of the next Show |
| "Previous slide" | The same as **◀**: the slide before, or the last slide of the Show before |
| "Next Show" | The same as **▶▶**: the first slide of the next Show |
| "Previous Show" | The same as **◀◀**: the first slide of the Show before |
| "Go to slide" | Goes to the slide you choose. In the Show Editor, it's one of this Show's slides. In the Service Editor, you choose the Show first, then its slide. |
| "Go to Show" | Goes to the first slide of the Show you choose. Only in the Service Editor, because a Show doesn't know which Shows are around it. |
| "Start audio" | Plays this Show's audio from its trim start. It works only on the Show's first slide that isn't skipped, and does nothing if that audio is already playing. See [What starts and stops audio](../audio/audio-rules.md). |
| "Stop audio" | Stops the audio that's playing |
| "Black" | Turns **Black** on. If it's already on, nothing changes. |
| "Clear" | Turns **Clear** on. If it's already on, nothing changes. |
| "Logo" | Turns **Logo** on. If it's already on, nothing changes. |
| "Normal" | Turns off **Black**, **Clear** or **Logo**, so the slide shows again |
| "Start Timer" | Starts the Timer you choose. If it's running, nothing changes. If it has ended, it starts again from the top. |
| "Stop Timer" | Stops the Timer you choose and sets it back to the start |

An Action's Commands run from top to bottom. If one points at a slide, Show or Timer that's gone, it does nothing and the others still run. See [Automation safety](../automation/automation-safety.md).

## When an Action is canceled

An Action with a **Wait** is canceled if you move on before the wait is over:

| Trigger | Canceled when |
|---|---|
| "Slide displayed" or "Slide ended", or "Timer expired" on a slide | The slide changes |
| "Show started", "Show ended" or "Audio ended" | You go to another Show |
| Any Trigger on the Service | Never, until you stop presenting |

Stopping presenting cancels every Action that's waiting.
