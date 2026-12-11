---
id: actions
title: Add an Action
summary: Make something happen on its own: choose where the Action goes, what starts it, a delay and its Commands.
type: task
index: [Add Action, Add command, "Action: adding", "Action: changing", "Action: removing", "Action: order", "Action: for one Service only", "Trigger: choosing", "Command: choosing", "When, Wait, Then", "delay, of an Action", "automation: setting up", "⚡", "Go to Show, the Command", "Go to slide, the Command", "Show started", "Slide displayed", "Timer expired", "Audio ended", "Service started"]
see-also: [triggers-and-commands, automation-explained, recipe-countdown-loop, recipe-announcement-loop, automation-safety]
covers: [SHOW-007, ACT-001, ACT-002, ACT-004, ACT-006, ACT-010, ACT-011, ACT-012, ACT-013, ACT-014, ACT-015, ACT-016, ACT-020, ACT-021, ACT-022, ACT-023, ACT-024, ACT-025, ACT-026, ACT-027, ACT-028, ACT-029, ACT-030, ACT-031, ACT-032, ACT-033]
---

An Action does something for you while you present, such as going to the next Show when a countdown ends. It has three parts: when it starts, how long it waits, and what it does then.

For common jobs there's a shorter way: [make slides advance by themselves](../shows/auto-advance.md), or follow a recipe for a [countdown](recipe-countdown-loop.md) or [looping announcements](recipe-announcement-loop.md).

## Before you start

- Choose where the Action belongs, from [the table below](#where-to-put-an-action).
- For a slide or a Show, open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](../shows/find-show.md) and double-click it. The Action then counts in every Service that uses it.
- For one Service only, choose the Service on Home and click **Edit Service**.

## Steps

1. In the [Show Editor](../screens/show-editor.md#actions) or the [Service Editor](../screens/service-editor.md#actions), click the **Actions** tab.
2. In the list on the left, click the slide or the Show that the Action belongs to. The first line is the whole Show or the whole Service.
3. Click **Add Action**. A new Action appears at the bottom.
4. Beside **When**, choose what starts it. For "Timer expired", also choose the Timer.
5. In **Wait**, type how many seconds to wait first, such as 8. Leave 0 to do it at once.
6. Beside **Then**, choose what it does. Some choices have another list beside them, for the Show, the slide or the Timer.
7. To do more, click **Add command** and choose again. The Commands run from top to bottom.
8. Click **Save**.

## Result

The line in the list on the left has a "⚡". The Action runs each time you present, in Rehearse and in Live. [Rehearse](../present/start-and-stop-presenting.md) the Service to try it.

## Where to put an Action

| It belongs to | In the list on the left, click | What can start it |
|---|---|---|
| One slide, in every Service | The slide, in the Show Editor | "Slide displayed", "Slide ended", "Timer expired" |
| A Show, in every Service | "Show", in the Show Editor | "Show started", "Show ended", "Audio ended" |
| A Show, in this Service only | The Show, in the Service Editor | "Show started", "Show ended", "Slide displayed", "Slide ended" |
| The whole Service | "Service", in the Service Editor | "Service started", "Timer expired" |

On a Show in the Service Editor, "Slide displayed" and "Slide ended" count for every slide of that Show. On a slide, "Timer expired" works only if that slide is showing when the Timer ends.

[Triggers and Commands](../reference/triggers-and-commands.md) explains every choice.

## Change or remove an Action

1. On the **Actions** tab, click the slide, the Show or the Service in the list on the left.
2. Change what's beside **When**, **Wait** or **Then**.
3. To remove the Action, click **✕** at its top right. ChurchSlides doesn't ask first, but **Undo** brings it back. The **✕** beside a Command removes only that Command.
4. Click **Save**.

## Tips

- If you move on before the wait is over, the Action is canceled. An Action of a slide ends with the slide, and one of a Show usually ends with the Show. Only the Service's own Actions wait wherever you go.
- To have the Actions of a Service every week, [save it as a Service Template](../prepare/save-service-template.md).
- If two Actions start at the same moment, the Service's run first, then the Show's, then the slide's. **▲** and **▼** change the order in one list.

## If something goes wrong

- *You can't find "Go to Show".* It's only in the Service Editor, because a Show doesn't know which Shows are around it. In the Show Editor, use "Next Show".
- *The **Wait** box turns red.* Type only the seconds, such as 8 or 2.5.
- *"Start audio" does nothing.* It works only [while the song's first slide is showing](../audio/audio-rules.md).
- *The list says "Missing Show" or "Missing slide".* It was removed or deleted. Choose another one. [Automation safety](automation-safety.md) explains what happens if you don't.
- *Slides change too fast, or go round.* See [Slides move by themselves](../troubleshooting/slides-move-by-themselves.md).
