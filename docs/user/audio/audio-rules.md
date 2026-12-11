---
id: audio-rules
title: What starts and stops audio, and why
summary: The rules that decide when a song's audio plays, keeps going or stops while you present.
type: concept
index: ["audio: what starts it", "audio: what stops it", "audio: keeps playing", "audio: doesn't start by itself", "audio: fading out", "Cue: when it moves the slide", "music: under other slides", "Start audio, the Command", "Stop audio, the Command", fade out]
see-also: [audio-while-presenting, add-audio, recipe-start-audio, automation-explained, no-sound]
covers: [AUD-003, AUD-006, AUD-013, AUD-014, AUD-015, AUD-016, AUD-017, AUD-021, AUD-022]
---

A song's audio belongs to its Show. While you present, it plays as long as you stay on that Show, and stops when you move on.

For example, you press <kbd>Page Down</kbd> at the end of "Welcome" and arrive at a song with audio. Its first slide shows, and the audio starts. You click back to the first verse, and the audio plays on. Then you click **▶▶**, and the audio fades out.

## What starts audio

| What happens | Does the audio start? |
|---|---|
| You click **Play** or **Restart** on Home | Yes, from the top. The song's first slide shows. |
| You come from another Show to the song's first slide, or start presenting there | Yes, if **Start the audio when the Show starts** is selected |
| You go back with **◀** and arrive at the song's last slide | No |
| You click a slide in the middle of the song | No |
| An [Action](../automation/actions.md) has the Command "Start audio" | Only while the song's first slide is showing |

The first slide means the first one that isn't skipped.

## What stops audio

| What happens | What the audio does |
|---|---|
| You go to another slide in the same Show | Plays on |
| You use **Black**, **Clear** or **Logo** | Plays on |
| You go to another Show | Fades out |
| An Action goes to another Show | Plays on |
| You click **Stop**, or an Action has the Command "Stop audio" | Fades out |
| You stop presenting | Fades out |
| Another song's audio starts | Stops at once |
| The audio reaches **Trim end**, or the end of the file | Ends by itself. The slide stays. |

## The rules

- *One song at a time.* Two songs never play together.
- *Your clicks come first.* A click, a key, a clicker and the phone remote all count as you. If you go to another Show, the song is over.
- *Actions are planned.* If an Action goes to another Show, the audio plays on. That way, music can play under the next slides.
- *Cues work only on their own Show.* When audio plays on under another Show, its Cues don't move the slides.
- *Audio that's playing doesn't start again.* An Action that starts it a second time does nothing. Only **Restart** goes back to the top.
- *There's no pause.* After **Stop**, **Play** starts from the top.

## What this means for you

- If you arrived in the middle of a song, the audio is silent. [Click **Play**](../present/audio-while-presenting.md) to start it from the first slide.
- If you clicked a wrong slide, click the right one. The audio isn't disturbed, and the next Cue still works.
- If you left a song by mistake, its audio fades out. Go back to the song and click **Play** to start again.
- To choose whether a song starts by itself, [change the check box on its **Audio** tab](../automation/recipe-start-audio.md).
- To have music under several Shows, let [an Action](../automation/actions.md) go to the next Show. If you go there yourself, the music stops.
- If the start, the end or the volume isn't right, [trim the song or turn it down](add-audio.md).
