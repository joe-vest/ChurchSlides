---
id: projector-shows-desktop
title: The projector shows the desktop, or the slides are on the wrong screen
summary: Get the slides onto the projector when it shows the Windows desktop or the wrong window.
type: troubleshooting
index: ["projector: shows the desktop", "projector: not detected", slides on the wrong screen, slides on the laptop, Output display, No second display found, "Output display isn't connected", second screen, duplicate or extend, HDMI]
see-also: [output, start-and-stop-presenting, black-clear-logo, troubleshooting]
covers: [LIVE-001, LIVE-002, LIVE-018, SLD-002]
---

## What you see

One of these:

- The projector shows the Windows desktop, or the same picture as your own screen.
- The slides are in a small window on your own screen.
- The slides cover your own screen, and Home is on the projector.
- A yellow message at the bottom of Home starts "No second display found" or "The Output display".

## Why it happens

ChurchSlides puts the slides on the first display that *isn't* the main display in Windows. If Windows sees only one display, the slides go in a window on that one. If Windows has the projector as its main display, the slides go to your own screen instead.

## Fix

Try these in order, and stop when the slides are on the projector.

1. Check that the projector is on and its cable is in at both ends.
2. Check that ChurchSlides is open. If you closed it, the slides closed with it, so open it again.
3. Press <kbd>Windows</kbd>+<kbd>P</kbd> and choose "Extend". With "Duplicate" or "PC screen only", Windows gives ChurchSlides one display.
4. Look at the bottom of [Home](../screens/home.md#notices). If it still says "No second display found", Windows can't see the projector. Try another cable or port, or restart the projector.
5. If Home is on the projector, make your own screen the main one. In Windows, open "Display settings", click your own screen, then select "Make this my main display". Close ChurchSlides and open it again.
6. In ChurchSlides, open **Settings ▸ This computer**. Under **Output display**, choose the projector, then click **Save**. The slides move at once.

The projector's line in that list has its number and size, such as "Display 2 · 1920×1080". The main display's line ends in "(main)".

## If the projector is black

A black projector is a different thing. The slides are in the right place, but nothing is showing yet:

- You haven't started. Click [**Rehearse** or **Go Live**](../present/start-and-stop-presenting.md).
- **Black** is on. Click [**Black**](../present/black-clear-logo.md) again to bring the slide back.

Black bars at the edges only mean that the projector and your slides have different shapes. To change the shape of the slides, see **Canvas** in [Settings](../screens/settings.md#library).
