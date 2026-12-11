---
id: automation-safety
title: Automation safety: the loop guard and missing targets
summary: How ChurchSlides stops runaway Actions, and what happens when an Action points at something that is gone.
type: concept
index: [loop guard, "Automation paused for this Show", "Actions changed slides too quickly", "Action: pointing at something deleted", "Missing Show, in an Action", "Missing slide, in an Action", "loop: too fast", "automation: turning off", "Actions with no delay change slides in a loop", "an Action goes to a slide that no longer exists", runaway slides]
see-also: [slides-move-by-themselves, actions, automation-while-presenting, check-warnings, automation-explained]
covers: [ACT-040, ACT-041, ACT-044]
---

Actions can't take over your service. If they change slides too fast, ChurchSlides stops them. If one points at something that's gone, nothing happens.

An example of each:

- Two slides each have an Action that goes to the other one, with a **Wait** of 0. They would flicker without end. ChurchSlides stops them in less than a second.
- The sample "Sunday Service" goes to the first "Welcome" when the countdown ends. If you remove that Show from the Service, the countdown still ends, but nothing jumps. The announcements go on going round.

## The rules

- *The limit is 20.* If Actions change the slide more than 20 times in a second, they're paused for that Show. The slide that's showing stays.
- *Home tells you.* A yellow message says "Automation paused for this Show: Actions changed slides too quickly".
- *The pause ends when you go to another Show.* You don't have to turn anything on again.
- *Only this Show is paused.* You can still click any slide, and its audio and Cues go on. The Service's own Actions work too.
- *Ordinary loops aren't affected.* Announcements that change every 8 seconds are far below the limit.
- *A missing target is passed over.* The other Commands in the same Action still run.

## What can go missing

**Check** on Home finds these before the service.

| What's wrong | The warning says |
|---|---|
| You deleted the slide | "an Action goes to a slide that no longer exists." |
| You removed the Show from the Service | "an Action goes to a Show that isn't in the Service." |
| You removed the Timer in Settings | "an Action waits for Timer …, which isn't defined." It can also say "starts" or "stops". |
| A loop has no wait | "Actions with no delay change slides in a loop" |

On the **Actions** tab, the list shows "Missing slide" or "Missing Show" in place of the one that's gone.

## What this means for you

- If you see "Automation paused", click the slide you need, or **▶▶** to go to the next Show. [Slides move by themselves](../troubleshooting/slides-move-by-themselves.md) says how to repair it afterward.
- Give every loop a wait of a few seconds. The recipe for [looping announcements](recipe-announcement-loop.md) shows how.
- [Check the Service](../present/check-the-service.md) after you delete slides or take out a Show. Then [choose another target or remove the Action](actions.md).
- There's no switch that turns all Actions off. Your own click always works, and [the next Show ends most of what's waiting](../present/automation-while-presenting.md).
