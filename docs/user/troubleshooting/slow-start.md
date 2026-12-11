---
id: slow-start
title: ChurchSlides is slow to start
summary: Why ChurchSlides can take a while to open on an older computer, and what helps.
type: troubleshooting
index: ["ChurchSlides: slow to start", "ChurchSlides: doesn't open", slow computer, old computer, "starting: takes a long time", "nothing happens when you open ChurchSlides"]
see-also: [first-start, report-a-problem, library-and-sync]
covers: [PLT-002]
---

## What you see

You open ChurchSlides, and for a while nothing seems to happen. On an older computer, the first start after you turn it on can take 15 to 25 seconds. Later starts take a few seconds.

## Why it happens

The first time, Windows reads the whole program from the disk. Windows is often still busy with its own startup, and Google Drive may be bringing files too. ChurchSlides also reads your Shows, Services and Templates before it opens.

## Fix

1. Turn the computer on early, so Windows and Google Drive can finish first.
2. Open ChurchSlides a minute or two before you need it. Click once and wait. Clicking again doesn't make it faster.
3. Leave ChurchSlides open until the service is over. You can choose another Service without closing it.
4. Check where your Library is, in [**Settings ▸ This computer**](../screens/settings.md#this-computer) under **Library folder**. A folder on a USB stick or a network drive is slower than one on the computer's own disk.
5. If your Library is in Google Drive, set Google Drive to keep the Library's files on this computer, not only online.
6. If it still takes more than a minute every time, [report it](report-a-problem.md). The log file says how long each part of the start took.

## If it never opens

1. Look for a small window that asks for your Library folder. It may be behind another window. See [Choose your Library the first time](../start/first-start.md).
2. If there's nothing after two minutes, restart the computer and try again.
3. If that doesn't help, [send the log file](report-a-problem.md).
