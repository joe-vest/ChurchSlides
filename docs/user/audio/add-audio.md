---
id: add-audio
title: Add audio to a Show
summary: Attach a song's audio file to a Show, set its volume, trim the start and end, and start it with the Show.
type: task
index: ["audio: adding to a song", "audio: changing the file", "audio: removing", "audio: trimming", "audio: volume of one song", Choose file…, Trim start, Trim end, Volume, MP3, backing track, recording, "music: adding to a song", "silence: cutting off the start", Start the audio when the Show starts, "The service's audio is playing"]
see-also: [tap-cues, audio-while-presenting, audio-rules, recipe-start-audio, no-sound]
covers: [SHOW-006, AUD-001, AUD-002, AUD-003, AUD-019, AUD-023, ACT-042, LIB-003]
---

Play a recording with a song, such as a backing track. Each Show can have one audio file. You can cut off silence at its start or end, and turn down a loud one.

## Before you start

- Have the song as an MP3 file on this computer.
- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](../shows/find-show.md) and double-click it. The audio then counts in every Service that uses it.

## Steps

1. In the [Show Editor](../screens/show-editor.md#audio), click the **Audio** tab.
2. Click **Choose file…** and choose the MP3 file. ChurchSlides copies it into the Library, so your other computers get it too.
3. Click **▶ Play** to listen. The time counts beside the buttons. Click **■ Stop** to stop.
4. To cut off the start, type the time where the music should begin in **Trim start**, such as "0:02.4". Press <kbd>Enter</kbd>.
5. To cut off the end, type a time in **Trim end** and press <kbd>Enter</kbd>. Leave it empty to play to the end.
6. If the song is louder than the others, drag **Volume** to the left.
7. Look at **Start the audio when the Show starts**. ChurchSlides has selected it for you. Clear it if you want to click **Play** yourself.
8. Click **Save**.

## Result

While you present, the audio starts when you arrive at the song's first slide, or when you click **Play** on Home. The slides don't follow it yet: [tap the Cues](tap-cues.md) for that.

## Change or remove the audio

1. In the Show Editor, click the **Audio** tab.
2. To use a better recording, click **Choose file…**. The new file keeps the trim, the volume and the Cues, so check that they still fit.
3. To take the audio off, click **Remove**. Its trim and all its Cues are lost too. ChurchSlides doesn't ask first, but **Undo** brings them back.
4. Click **Save**.

**Remove** leaves the file itself in the Library. [Clean up unused pictures and audio](../library/clean-up-media.md) deletes files that nothing uses.

## Tips

- Once you've typed a trim, you can drag its yellow marker on the timeline. The parts that don't play are darker.
- **Volume** can only turn a song down, for the service and for this preview. If one song is too quiet, turn the louder ones down.
- Two Shows can use the same file. Each has its own trim, volume and Cues.

## If something goes wrong

- *A trim box turns red.* Type the time as "0:02.4" or "2.4". At least one second must be left between the start and the end.
- *▶ Play is gray and you see "The service's audio is playing".* The editor is silent while a song plays in the service. Wait until it ends.
- *"Audio file missing: …"* The file isn't in the Library on this computer. Wait until Google Drive has finished, or click **Choose file…** and choose it again. If the message stays, click **Save**, close the Show Editor and open it again.
- *You don't hear anything.* See [No sound](../troubleshooting/no-sound.md).
