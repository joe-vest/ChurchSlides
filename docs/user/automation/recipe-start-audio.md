---
id: recipe-start-audio
title: Recipe: start a song's audio automatically
summary: Have a song's audio start by itself when its Show comes up.
type: task
index: ["recipe: starting audio", "audio: starting by itself", "audio: starting after a wait", "audio: starting in one Service only", "audio: going on when it ends", Start the audio when the Show starts, "Start audio, the Command", "Audio ended, the Trigger", "music: starting automatically", autoplay]
see-also: [add-audio, audio-rules, audio-while-presenting, actions, tap-cues]
covers: [ACT-011, ACT-016, ACT-024, ACT-042, AUD-021]
---

When the song comes up, its audio starts, and you don't have to click **Play**. For most songs it's one check box.

## Before you start

- The song needs [an audio file](../audio/add-audio.md).
- Open the Show: on [Home](../screens/home.md), click **Catalog**, [find the Show](../shows/find-show.md) and double-click it. Your changes then count in every Service that uses it.

## Steps

1. In the [Show Editor](../screens/show-editor.md#audio), click the **Audio** tab.
2. Select **Start the audio when the Show starts**. ChurchSlides selects it when you add the file, so it may be selected already.
3. Click **Save**.

## Result

The audio starts each time you come from another Show to the song's first slide, in Rehearse and in Live. If you arrive at a later slide, it stays silent, and you can click **Play**.

## In one Service only, or after a wait

First clear the check box in the Show and click **Save**. If you don't, the audio still starts at once, and in every Service. Once it's cleared, you click **Play** yourself in your other Services.

1. On Home, choose the Service and click **Edit Service**. In the [Service Editor](../screens/service-editor.md#actions), click the **Actions** tab.
2. In the list on the left, click the song. Then click **Add Action**. Beside **When** it says "Show started", which is right.
3. To give people time to stand up, type some seconds in **Wait**, such as 5.
4. Beside **Then**, choose "Start audio".
5. Click **Save**.

## Go to the next Show when the audio ends

1. In the Show Editor, click the **Actions** tab. "Show" is selected in the list on the left.
2. Click **Add Action**. Beside **When**, choose "Audio ended".
3. Beside **Then**, choose "Next Show".
4. Click **Save**.

This happens only when the audio plays to its end. If you click **Stop**, the slide stays.

## Tips

- Try it: click **Rehearse**, go to the Show before the song, then click **▶▶**.
- To make the slides follow the audio too, [tap the Cues](../audio/tap-cues.md).

## If something goes wrong

- *The audio doesn't start.* You arrived at a slide in the middle, or went to another slide before the wait was over. Click **Play**.
- *It starts at once, though you typed a wait.* The check box on the **Audio** tab is still selected. Clear it.
- *It starts, but you hear nothing.* See [No sound](../troubleshooting/no-sound.md).
