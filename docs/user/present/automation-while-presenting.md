---
id: automation-while-presenting
title: When slides move by themselves
summary: What the pending Action note, running Timers and "Automation paused" mean while you present, and what to do.
type: task
index: ["slides: moving by themselves", "Action: waiting", "Next slide in 5 s", blue text in the toolbar, "Automation paused for this Show", "loop: stopping", "announcements: stopping the loop", "countdown: while presenting", "Timer: while presenting", "Cue: while presenting"]
see-also: [automation-explained, slides-move-by-themselves, move-through-slides, audio-while-presenting, automation-safety]
covers: [ACT-040, ACT-043, AUD-017, TMR-004]
---

Slides can move without you because of an Action, a Timer or a song's audio. That's usually planned, and you can always take over with a click.

Home tells you what's going on:

| What you see | What it means |
|---|---|
| Blue text, such as "Next slide in 5 s" | An Action is waiting, and this is the time left. If more than one waits, you see the one that comes first. |
| A green **♪** with a song's title | Audio is playing. If you're on that song, its Cues may move the slides. |
| A countdown on the slide | A Timer is running. It keeps counting when you go to another slide. When it ends, an Action may change the slide. |
| "Automation paused for this Show: Actions changed slides too quickly" | Actions moved the slides more than 20 times in a second, so ChurchSlides stopped them. The slide that was showing stays. |

## Steps

1. On [Home](../screens/home.md), find the reason in the table above. If it's planned, you can let it run.
2. To show another slide now, click it in the large list. An Action that was waiting on the slide you left is canceled.
3. To get out of a loop, such as announcements that go round, click **▶▶**. The next Show starts, and the loop ends.
4. To stop the slides from following a song, click [**Stop**](audio-while-presenting.md). The audio fades out too.
5. If you see "Automation paused", move through this Show with **▶**. Actions work again when you go to another Show.

## Result

The slide you chose is on the Output. It stays until you move on, unless it has an Action or a Cue of its own.

## Try it in the sample

In the sample "Sunday Service", "Service countdown" goes round its three slides, 8 seconds each. At 10:30 the countdown ends, and an Action goes to "Welcome". If you've already moved on, it still goes to "Welcome". If you start after 10:30, the countdown shows 0:00 and this Action doesn't run.

## Tips

- Some Actions keep waiting when you change slides, and their blue text stays. One set off by the start of a Show waits until you leave that Show. One that belongs to the whole Service waits wherever you go.
- If you click the wrong slide during a song, wait for the next Cue. It goes to the right slide.
- There's no switch that turns all Actions off.

## If something goes wrong

- *The slides still move and you can't tell why.* See [Slides move by themselves, or "Automation paused"](../troubleshooting/slides-move-by-themselves.md).
- *You want a Show to stop doing this.* After the service, [change or remove its Action](../automation/actions.md).
