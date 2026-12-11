---
id: no-sound
title: No sound, or the slides move before the music
summary: Get a song's audio playing and the slides back in time with it.
type: troubleshooting
index: [no sound, "audio: no sound", "audio: not playing", "Audio file missing", "Audio file can't be played", "Audio stopped: output device changed", "Audio stopped: playback failed", "music: slides are early or late", "Cue: early or late", "speakers: wrong ones", Bluetooth speaker, volume]
see-also: [audio-while-presenting, adjust-cues, add-audio, audio-rules]
covers: [AUD-001, AUD-002, AUD-017, AUD-018, AUD-021, AUD-023]
---

## What you see

One of these:

- The song is on the screen, but you hear nothing.
- A yellow message at the bottom of Home starts "Audio file missing", "Audio file can't be played" or "Audio stopped".
- You hear the music, but the slides change too early, too late or not at all.

## Why it happens

Either the audio isn't playing, or it plays somewhere you can't hear it. ChurchSlides sends sound to the device that Windows uses, and that may be the projector. The **♪** in Home's toolbar tells you which: it's green while audio plays.

## Fix

1. Look at the **♪** on [Home](../screens/home.md). If it's green and the time beside it counts, go to step 4.
2. If a yellow message shows, find it in the table below.
3. If the **♪** is gray, [go to the song and click **Play**](../present/audio-while-presenting.md). The audio starts by itself only if it's set to, and only when you arrive at the song's first slide. If **Play** isn't there, the song has no audio, or you aren't presenting.
4. In Windows, click the speaker beside the clock. Turn the volume up, and choose the speakers or the sound desk as the output.
5. Check the cable to the sound desk, and the volume there.
6. If only this song is too quiet, open it in the Show Editor after the service. On the [**Audio** tab](../screens/show-editor.md#audio), turn up **Volume** if it's below 100%, then click **Save**.

| Message | What to do |
|---|---|
| "Audio file missing: …" | The file isn't in the Library on this computer. Wait until Google Drive has finished, then click **Play**. If it doesn't come, [choose the file again](../audio/add-audio.md). In the sample, "River of Grace" always shows this, because it has no file. |
| "Audio file can't be played: …" | The file is damaged or isn't a real MP3, or Windows has nothing to play it on. Try another song. If that one plays, choose a new file for this one. |
| "Audio stopped: output device changed" | The speakers were unplugged or switched. Check them in Windows, then click **Play**. The song starts from the top. |
| "Audio stopped: playback failed" | Click **Play** to start from the top. If it happens again, [report it](report-a-problem.md). |

## If the slides and the music don't match

During the service, click the right slide yourself. The audio plays on, and the next Cue still works. Afterward, find the cause:

- *The slides don't move at all.* They follow the audio only while it plays and the song is on the Output. The song also needs [Cues](../audio/tap-cues.md).
- *Every slide is early.* Wireless speakers, such as Bluetooth ones, play the sound late. Use a cable.
- *Some slides are early or late.* [Move their Cues](../audio/adjust-cues.md) on the **Audio** tab. A slide that comes up a tenth of a second early is normal.
- *It went wrong after you chose another file.* A new file keeps the old Cues. [Tap them again](../audio/tap-cues.md).
