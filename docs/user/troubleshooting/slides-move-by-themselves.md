---
id: slides-move-by-themselves
title: Slides move by themselves, or "Automation paused"
summary: Find what is moving the slides on its own, and get Actions going again after a pause.
type: troubleshooting
index: ["slides: moving by themselves", "slides: changing too fast", "Automation paused for this Show", "Actions changed slides too quickly", "Action: finding the one that moves slides", "auto-advance: turning off", loop guard, "phone remote: someone else is using it"]
see-also: [automation-while-presenting, automation-safety, actions, auto-advance, automation-explained]
covers: [ACT-040, ACT-043, AUD-004]
---

## What you see

One of these:

- The slide changes, and you didn't click anything.
- A yellow message at the bottom of Home says "Automation paused for this Show: Actions changed slides too quickly".

In the middle of a service? Click the slide you need, or click **▶▶** to go to the next Show. Find the cause afterward.

## Why it happens

An Action, a Timer or a song's Cues can move the slides. So can another person with a clicker or the phone remote.

The pause is a safety stop. If Actions change the slide more than 20 times in a second, ChurchSlides stops them and keeps the slide that's showing.

## Fix

1. Rehearse the Service, and watch the toolbar on [Home](../screens/home.md) as the slide changes. [When slides move by themselves](../present/automation-while-presenting.md) explains what it shows.
2. If blue text such as "Next slide in 5 s" counted down, an Action moved the slide. Right-click the slide that was showing and click **Edit…**. The Show Editor opens. For a Song, ChurchSlides first asks [whether to change the Catalog's Song or make a copy](../concepts/catalog-and-service-copies.md).
3. In the Show Editor, open the [**Actions** tab](../screens/show-editor.md#actions). Click **✕** by the Action you don't want, then click **Save**.
4. If the **♪** was green, the song's Cues moved the slide. To change when, [adjust the Cues](../audio/adjust-cues.md).
5. If a countdown had reached zero, look on the [**Actions** tab of the Service Editor](../screens/service-editor.md#actions). An Action there may wait for the Timer.
6. If it was none of these, ask who has the clicker or the phone remote. To shut out old phones, click **Regenerate token…** in [**Settings ▸ This computer**](../screens/settings.md#this-computer), then **Save**. Every phone must then scan the new QR code.

## After "Automation paused"

Go to another Show, and Actions work again. Until then, move through this Show with **▶**.

Usually, the Show's Actions send the slides round in a circle without waiting. Fix that after the service:

1. On Home, click **Check**. Look for a warning that says "Actions with no delay change slides in a loop".
2. Click the warning. An editor opens at the place where the loop starts.
3. On the **Actions** tab, type some seconds in **Wait**, such as 8.
4. Click **Save**.
