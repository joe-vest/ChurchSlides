---
id: recipe-countdown-loop
title: Recipe: countdown to the service with looping announcements
summary: Loop the announcements while a countdown runs, then move to the first song when it reaches zero.
type: task
index: ["recipe: countdown with announcements", "countdown: before the service", "countdown: going to the first song", "announcements: with a countdown", "announcements: going round", "loop: until the service starts", "Timer: doing something at zero", "before the service: slides", pre-service slides]
see-also: [timers, show-timer, recipe-announcement-loop, actions, automation-while-presenting]
covers: [ACT-013, ACT-015, ACT-020, ACT-022, ACT-023, ACT-031, TMR-006, TMR-007, TMR-008]
---

Before the service, the announcements go round with a countdown on each. When the countdown ends, the first song comes up by itself.

The sample "Sunday Service" works like this: "Service countdown" goes round its three slides, then "Welcome" comes up.

## Before you start

- [Create a Timer](timers.md) that counts down to the start of your service. The sample has `ServiceStart`, for 10:30.
- Make a Show with your announcements, at least two slides. [Put the Timer on each slide](show-timer.md), in a Text Box of its own.
- [Add the Show to the Service](../prepare/add-shows-to-service.md), before the first song.
- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](../shows/find-show.md) and double-click it. The loop then works in every Service that uses it.

## Steps

1. In the [Show Editor](../screens/show-editor.md#slides), right-click the first slide in the list on the left ▸ **Auto-advance…**. Type 8 and click **Auto-advance**.
2. Do the same for every other slide, *except the last one*.
3. Click the **Actions** tab. In the list on the left, click the last slide.
4. Click **Add Action**. Beside **When** it says "Slide displayed", which is right.
5. In **Wait**, type 8.
6. Beside **Then**, choose "Go to slide". The list after it has the first slide already chosen.
7. Click **Save** and close the Show Editor.
8. On Home, choose the Service and click **Edit Service**. In the [Service Editor](../screens/service-editor.md#actions), click the **Actions** tab. "Service" is selected in the list on the left.
9. Click **Add Action**.
10. Beside **When**, choose "Timer expired", and choose your Timer in the list after it.
11. Beside **Then**, choose "Go to Show", and choose the first song in the list after it.
12. Click **Save**.

## Result

[Start presenting](../present/start-and-stop-presenting.md) at the first announcement, before the countdown ends. The slides go round, 8 seconds each. Near the end, the countdown takes the warning color you chose for the Timer. At zero, the first song comes up.

## Try it

1. In Settings, on the **Timers** tab, change the Timer to two minutes from now. Click **Save**.
2. On Home, click the first announcement, then click **Rehearse**. Watch the loop and the jump to the song.
3. Click **Rehearse** to stop.
4. In Settings, change the Timer back and click **Save**.

## Don't jump if you've already moved on

The Action in the Service runs wherever you are. If you start the song early, the countdown still ends later, and takes you back to the song's first slide. To avoid that, let the announcements do the jump:

1. In the Service Editor, on the **Actions** tab, click **✕** at the top right of the Action you made. Click **Save**.
2. In the Show Editor, on the **Actions** tab, click the first announcement in the list on the left.
3. Click **Add Action**. Choose "Timer expired" and your Timer, then choose "Next Show" beside **Then**.
4. Do the same for every other announcement.
5. Click **Save**.

The jump now happens only while an announcement is showing. It goes to the Show that comes next, in every Service that has these announcements.

## Tips

- To have this every week, [save the Service as a Service Template](../prepare/save-service-template.md). "Go to Show" can also point at a Placeholder, such as "Opening song".
- To start the song early, click **▶▶**. The loop ends at once.

## If something goes wrong

- *The loop goes on after the countdown shows 0:00.* You started presenting after the Timer's time, so its Action doesn't run. The same happens if **Start when displayed** is cleared for the Timer. Click **▶▶**.
- *At zero, nothing happens.* "Go to Show" may point at a Placeholder that's still empty. **Check** on Home warns about it. [Fill it](../prepare/fill-placeholder.md).
- *The slides leave the loop too soon.* The last slide is skipped in this Service, or it advances by itself too. [Looping announcements](recipe-announcement-loop.md#if-something-goes-wrong) says how to fix it.
