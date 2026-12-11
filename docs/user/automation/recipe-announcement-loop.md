---
id: recipe-announcement-loop
title: Recipe: loop announcements until the operator moves on
summary: Keep the announcement slides cycling until you press Next Show.
type: task
index: ["recipe: looping announcements", "announcements: going round", "announcements: looping", "loop: announcements", "slides: repeating", "slideshow: going round", "Go to slide: back to the first", "loop: stopping"]
see-also: [auto-advance, recipe-countdown-loop, actions, automation-while-presenting]
covers: [ACT-013, ACT-020, ACT-022]
---

Let the announcements go round by themselves before or after the service. They go on until you move to the next Show.

## Before you start

- Make a Show with your announcements, at least two slides. A [new Presentation](../shows/create-show.md) is best.
- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](../shows/find-show.md) and double-click it. Your changes then count in every Service that uses it.
- To do it for one Sunday only, [open the Show from the Service](../prepare/edit-show-in-service.md) instead.

## Steps

1. In the [Show Editor](../screens/show-editor.md#slides), right-click the first slide in the list on the left ▸ **Auto-advance…**.
2. Type how many seconds the slide should show, such as 8, and click **Auto-advance**.
3. Do the same for every other slide, *except the last one*.
4. Click the **Actions** tab. In the list on the left, click the last slide.
5. Click **Add Action**. Beside **When** it says "Slide displayed", which is right.
6. In **Wait**, type 8.
7. Beside **Then**, choose "Go to slide". The list after it has the first slide already chosen.
8. Click **Save**.

## Result

While you present, the slides go round, 8 seconds each. Click **▶▶** on Home to end the loop and go to the next Show.

## Tips

- Blue text on Home, such as "Next slide in 5 s", [counts down](../present/automation-while-presenting.md) to the next change.
- You can click any announcement to show it now. The loop goes on from there.
- To end the loop by itself at a set time, use the [countdown recipe](recipe-countdown-loop.md).

## If something goes wrong

- *The loop leaves for the next Show, and the last slide shows first.* The last slide advances by itself too. In the Show Editor, right-click it ▸ **No auto-advance**.
- *The loop leaves for the next Show, and the last slide never shows.* It's skipped in this Service. [Include it again](../prepare/skip-slides-in-service.md).
- *A new slide at the end never shows.* The slide before it still goes back to the first one. [Move the new slide up](../shows/arrange-slides.md), so that the one with the Action is last again. Then give the new slide **Auto-advance…**.
- *The slides go round much too fast.* The wait is 0 on the last slide. Type the seconds in **Wait** on the **Actions** tab.
- *The loop stops at one slide.* That slide has no Action. Look for a slide without a "⏵" or "⚡" in the list.
