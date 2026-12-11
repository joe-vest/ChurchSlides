---
id: adjust-cues
title: Adjust Cues on the timeline
summary: Move a slide's Cue to the right moment by dragging, nudging or typing, and test it.
type: task
index: ["Cue: moving", "Cue: testing", "Cue: removing", "Cue: typing its time", timeline, waveform, Clear Cue, "nudging a Cue", "slides: too early or too late", "This Cue is outside the trim and never fires", "−0.1 and +0.1"]
see-also: [tap-cues, add-audio, no-sound, audio-rules]
covers: [AUD-005, AUD-007, AUD-009, AUD-010, AUD-011, AUD-012]
---

When a slide comes a little early or late in a song, move its Cue. You hear and see the result at once, and you don't have to tap the whole song again.

## Before you start

- The song needs [audio](add-audio.md) and [Cues](tap-cues.md).
- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](../shows/find-show.md) and double-click it. Your changes then count in every Service that uses it.

## Steps

1. In the [Show Editor](../screens/show-editor.md#audio), click the **Audio** tab.
2. In the list, click the slide that comes too early or too late. Its marker on the timeline turns white.
3. On the timeline, click a few seconds before that marker. The audio plays from there, and the picture on the right follows the Cues.
4. If the slide came too late, click **−0.1** or **−0.5** to make it earlier. If it came too early, click **+0.1** or **+0.5**. The numbers are seconds.
5. Click before the marker again to test it.
6. Click **■ Stop**, then click **Save**.

## Result

The slide changes at the new moment, in every Service that uses this Show.

## Other ways to change a Cue

- *Drag it.* Drag the Cue's marker along the timeline. This is quick for a large change.
- *Type it.* In the list, type the time in the slide's box, such as "1:23.4", and press <kbd>Enter</kbd>.
- *Remove it.* Click the slide in the list, then click **Clear Cue**. The slide before it then stays until the next Cue.

Click **Save** afterward.

## What the timeline shows

| On the timeline | What it is |
|---|---|
| A blue line with a title | A slide's Cue. A slide with no Slide title shows its number. |
| A white line | The Cue of the slide you selected |
| A yellow line, "Start" or "End" | [The trim](add-audio.md). Drag it to change where the audio starts or stops. |
| A red line | Where the audio is now, while it plays |
| The gray-blue shape | How loud the song is. It helps you find the start of a verse. For a new file it takes a moment to appear, and it waits until you stop presenting. |
| The numbers along the bottom | The time in the file |
| A darker part | It's outside the trim, so it doesn't play in the service. |

## Tips

- A slide comes up as much as a tenth of a second before the sound. That's normal.
- Cues don't have to follow the order of the slides. Each one goes to its own slide.

## If something goes wrong

- *The first slide's box says "start" and you can't type in it.* The first slide shows when the audio starts, so it has no Cue. To change when the audio starts, use **Trim start**.
- *A Cue is faded.* It's outside the trim, so it never does anything. Move the Cue or change the trim.
- *A click on the timeline doesn't play.* You clicked on a marker, which selects it. Click beside it.
- *The timeline is empty.* The Show has no audio file, or the file isn't on this computer. In the sample, "River of Grace" has Cues but no file.
- *Every slide is early in church, but right in the editor.* The speakers there may be late. See [No sound, or the slides move before the music](../troubleshooting/no-sound.md#if-the-slides-and-the-music-dont-match).
