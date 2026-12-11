---
id: timers
title: Create a Timer
summary: Make a countdown to a time of day or for a length of time, with a warning color and what happens at zero.
type: task
index: [Add Timer…, "Timer: creating", "Timer: changing", "Timer: removing", "Timer: naming", "countdown: creating", "countdown: to a time of day", "countdown: for some minutes", Countdown to clock time, Countdown duration, Hold at zero, Count on below zero, "Warning at", "warning color, of a Timer", Start when displayed, "Starts only with a Start Timer Action", "clock: counting down", "Timer names can only use letters, digits and underscores"]
see-also: [show-timer, recipe-countdown-loop, actions, automation-explained, tokens]
covers: [TMR-001, TMR-002, TMR-003, TMR-004, TMR-005, TMR-006, TMR-007, TMR-008, TMR-012, TMR-013, TMR-014, TMR-016, TMR-017]
---

A Timer counts down to a time of day, such as the start of the service, or for a number of minutes. You make it once, and every Service can use it. The sample Library has one of each: "ServiceStart" and "FiveMinutes".

## Steps

1. On [Home](../screens/home.md), click **Settings**, then click the [**Timers** tab](../screens/settings.md#timers).
2. Click **Add Timer…**.
3. Type a name, such as `ServiceStart`, and click **Add**. Use only letters, digits and "_", with no spaces. You can't change the name later.
4. To count down to a time of day, choose **Countdown to clock time** and type the time beside it, such as "10:30". For the evening, type "7:00 PM" or "19:00".
5. To count down for some minutes instead, choose **Countdown duration** and type how long, such as "5:00".
6. Beside **At zero:**, choose **Hold at zero** to stop at 0:00. Choose **Count on below zero (-0:05)** to show how late you are.
7. In **Warning at**, type when the color should change, such as "1:00" for the last minute.
8. Choose the color in the list after it, or "No color change".
9. Leave **Start when displayed** selected. The Timer then starts when a slide that shows it comes up. If you clear it, "Starts only with a Start Timer Action." shows below, because only an [Action with "Start Timer"](show-timer.md#start-it-with-an-action-instead) can then start it.
10. Click **Save**.

## Result

The Timer is ready on every computer that uses this Library. Nobody sees it until you [put it on a slide](show-timer.md).

## How a Timer runs

| What happens | What the Timer does |
|---|---|
| A slide that shows it comes up | It starts, if **Start when displayed** is selected. |
| Nothing has started it | It shows its full time, such as 5:00. One for a time of day still shows the time left, but no Action runs at zero. |
| You go to another slide | It keeps counting. Every slide that shows it has the same time. |
| It reaches zero | It stays at 0:00 or counts on. An [Action](actions.md) that waits for it runs once. |
| It ended, and its slide comes up again | It doesn't start again. The Command "Start Timer" can do that. |
| It starts after its time of day has passed | It shows 0:00, or how late it is. No Action runs. |
| You stop presenting | It goes back to the start. |

Timers work the same in Rehearse and in Live.

## Change or remove a Timer

A Timer belongs to the whole Library, so a change counts in every Service.

1. On the **Timers** tab, find the Timer. "Used in" says which Catalog Shows have it on a slide.
2. To change it, type the new time or choose other settings.
3. To remove it, click **Remove**. Its place on slides becomes empty, so ChurchSlides asks first if a Catalog Show uses it.
4. Click **Save**.

## Tips

- If the service starts late, change the time of day and click **Save** while you present. A countdown that's still running takes the new time at once.
- For services at different times, make a Timer for each, such as `Service9` and `Service11`.

## If something goes wrong

- *A box turns red.* ChurchSlides can't read the time. For a time of day, type it as "10:30", "10:30 AM" or "22:00". For a length of time, type "5:00", or only the number of minutes.
- *"Timer names can only use letters, digits and underscores, with no spaces."* Type the name as one word, such as `ServiceStart`.
- *The countdown shows 0:00 from the start.* Its time of day has passed. Look for an evening time typed without "PM".
