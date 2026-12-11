---
id: automation-explained
title: Timers, Actions and Cues
summary: How Timers, Actions and audio Cues make things happen on their own, and what your clicks do to them.
type: concept
index: [automation, "Timer: how it works", "Action: how it works", "Cue: how it works", Trigger, Command, "slides: moving by themselves", countdown, "delay, of an Action", "audio: when you click another Show", blue text in the toolbar]
see-also: [actions, timers, tap-cues, automation-while-presenting, audio-rules]
covers: [ACT-001, ACT-002, ACT-003, ACT-004, ACT-015, ACT-044, TMR-004, TMR-013, TMR-017, AUD-004, AUD-006, AUD-014, AUD-017]
---

Three things can happen on their own while you present. *Timers* count down, *Actions* do something at a set moment, and *Cues* move the slides in time with a song's audio.

The sample "Sunday Service" opens with "Service countdown", which uses two of them:

1. The slide shows the Timer "ServiceStart", which counts down to 10:30. Showing the slide starts the Timer.
2. Each of its three slides has an Action: after 8 seconds, go to another slide. So they go round and round.
3. The Service has an Action too: when the Timer ends, go to "Welcome".

## What an Action is made of

| Part | What it says | Example |
|---|---|---|
| **When** | The Trigger: what starts it | The slide is displayed |
| **Wait** | How long to wait first, if at all | 8 seconds |
| **Then** | One or more Commands, done in order | Go to the next slide |

You can put an Action in four places. An Action on a slide or a Show goes with that Show into every Service. An Action on a Service, or on one Show in a Service, belongs to that Service only.

## The rules

- *A Timer keeps counting when you go to another slide.* Every slide that shows it has the same time.
- *Moving on cancels what was waiting.* If a slide is waiting to move on and you go to another slide first, its Action is canceled.
- *The Service's own Actions don't mind where you are.* If the countdown ends while you're on another Show, the sample still goes to "Welcome".
- *A Cue goes to one exact slide.* If you click the wrong slide during a song, the next Cue puts it right.
- *Rehearse and Live are the same.* Every Timer, Action and Cue works in both.
- *Stopping clears everything.* When you stop presenting, the audio stops, waiting Actions are canceled and Timers go back to the start.

## What your clicks do to the audio

- Go to another slide in the same Show, and the audio plays on.
- Go to another Show, and the audio fades out. That's true for a click, a key, a clicker and the phone remote.
- If an Action goes to another Show, the audio plays on. It can be music under the next slides, and its Cues don't move them.

## What this means for you

- You're always in charge. Click any slide, and it shows at once. See [Move through slides and Shows](../present/move-through-slides.md).
- Blue text in Home's toolbar, such as "Next slide in 5 s", tells you which Action is waiting. See [When slides move by themselves](../present/automation-while-presenting.md).
- There's no switch that turns all Actions off. To stop a loop, go to the next Show.
- Rehearse a Service that has Actions, so nothing surprises you on Sunday.
- To build your own, start from a recipe, such as the [countdown with looping announcements](../automation/recipe-countdown-loop.md). Or [add an Action](../automation/actions.md) yourself.
- To make slides follow a recording, [tap the Cues](../audio/tap-cues.md) once. They're kept with the Song.
