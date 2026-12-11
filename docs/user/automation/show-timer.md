---
id: show-timer
title: Show a countdown on a slide
summary: Put a Timer on a slide so the congregation sees the countdown.
type: task
index: ["Timer: showing on a slide", "Timer: starting with an Action", "Timer: starting again", "countdown: on a slide", "Insert ▾: Timer", "Start Timer, the Command", "Stop Timer, the Command", "Timer must be alone in its box", "Timer token", "clock on a slide"]
see-also: [timers, recipe-countdown-loop, insert-tokens, text-boxes, actions]
covers: [TMR-004, TMR-005, TMR-009, TMR-012, TMR-013]
---

Show the congregation how long it is until the service starts. A Timer needs a Text Box of its own. The other words on the slide go in another one.

## Before you start

- The Timer must be in the Library: [create it in Settings](timers.md). The sample Library has "ServiceStart" and "FiveMinutes".
- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](../shows/find-show.md) and double-click it. Your changes then count in every Service that uses it.

## Steps

1. In the [Show Editor](../screens/show-editor.md#slides), click the slide in the list on the left.
2. Click **Add Text Box** below the slide. An empty box appears in the middle of the slide.
3. Click **Insert ▾** ▸ **Timer** in the toolbar, and choose the Timer. The token appears in the box, such as `{{timer:ServiceStart}}`.
4. Press <kbd>Ctrl</kbd>+<kbd>A</kbd> to select the token.
5. Choose a large size in the toolbar, and a font or color if you like.
6. Drag the box to its place by the bar along its top edge. To change its size, drag the small square at its bottom right corner.
7. Click **Save**.

## Result

While you present, the countdown starts when this slide shows, and counts every second. It keeps counting when you go to another slide.

| Time left | The slide shows |
|---|---|
| More than an hour | 1:05:09 |
| Minutes | 12:00 or 9:59 |
| Less than a minute | 0:59 |
| Past zero, if the Timer counts on | -0:05 |

## Start it with an Action instead

Do this when the countdown must start at another moment, such as with a Show that doesn't have it on its first slide.

1. In [Settings](../screens/settings.md#timers), click the **Timers** tab. Clear **Start when displayed** for this Timer and click **Save**.
2. On Home, click **Edit Service**, then click the **Actions** tab.
3. In the list on the left, click the Show that should start the Timer. Then click **Add Action**. Beside **When** it says "Show started".
4. Beside **Then**, choose "Start Timer", and choose the Timer in the list after it.
5. Click **Save**.

## Tips

- To show the countdown on several slides, put the Timer on each one. They all show the same time.
- "Start Timer" doesn't disturb a Timer that's running. To start it from the top, use "Stop Timer" and then "Start Timer" in the same Action.
- **Clear** hides the countdown with the other words. The Timer keeps counting.

## If something goes wrong

- *Timer is gray in the **Insert ▾** menu.* The Text Box you're in has words in it. Click **Add Text Box** and try again.
- *A red label says "Timer must be alone in its box".* There are words beside the Timer. Delete them, or move them to another Text Box.
- *The countdown doesn't show at all.* The Timer isn't in the Library, perhaps because someone removed it. **Check** on Home then says that it "isn't defined". [Create it again](timers.md) with the same name.
- *The countdown stays still.* It has reached zero, or nothing started it. If **Start when displayed** is cleared in Settings, the Timer needs an Action to start it.
