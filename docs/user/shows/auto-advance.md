---
id: auto-advance
title: Make slides advance by themselves
summary: Have a slide move on to the next one after a few seconds.
type: task
index: [Auto-advance…, No auto-advance, "slides: moving on by themselves", "slides: timed", "seconds: before the next slide", "⏵ 8 s", "announcements: moving on by themselves", slideshow, "Action: moving to the next slide"]
see-also: [recipe-announcement-loop, actions, automation-while-presenting, slides-move-by-themselves, tap-cues]
covers: [ACT-013, ACT-020]
---

Let slides such as announcements change on their own before the service. You set the time for each slide.

## Before you start

- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](find-show.md) and double-click it. Your changes then count in every Service that uses it.
- To change the slides for one Sunday only, [open the Show from the Service](../prepare/edit-show-in-service.md) instead.

## Steps

1. In the [Show Editor](../screens/show-editor.md#slides), right-click the slide in the list on the left ▸ **Auto-advance…**.
2. Type how many seconds the slide should show, such as "8" or "2.5".
3. Click **Auto-advance**. The slide gets a mark in the list, such as "⏵ 8 s".
4. Do the same for each slide that should move on by itself.
5. Click **Save**.

## Result

While you present, the slide shows for that time, and then the next one comes. This works in Rehearse and in Live. Blue text on Home, such as "Next slide in 5 s", [counts down](../present/automation-while-presenting.md).

## Change the time, or turn it off

1. To change the time, right-click the slide ▸ **Auto-advance…** and type the new number.
2. To turn it off, right-click the slide ▸ **No auto-advance**.
3. Click **Save**.

## Tips

- The last slide of a Show moves on to the next Show. If you want to wait there, don't set a time for the last slide.
- To go back to the first slide and start again, use the recipe for [looping announcements](../automation/recipe-announcement-loop.md).
- You can always go on sooner. If you change the slide yourself, the waiting move is canceled.

## If something goes wrong

- *"Type the wait in seconds, more than 0, for example 8 or 2.5."* Type only a number, without "seconds" after it.
- *A slide stays too long.* It has no time of its own. Look for the slide without a "⏵" in the list.
- *The slides don't follow the singing.* People don't sing at the same speed each time. For a song with a recording, [tap the Cues](../audio/tap-cues.md) instead.
