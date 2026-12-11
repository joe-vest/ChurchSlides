---
id: report-a-problem
title: Report a problem
summary: Find the log file and know what to send when you report a problem.
type: troubleshooting
index: [reporting a problem, log file, app.log, "Something went wrong and was written to the log", bug, support, "Version: finding it"]
see-also: [troubleshooting, after-a-crash, file-locations]
covers: [SAFE-006]
---

## What you see

A yellow message at the bottom of Home starts "Something went wrong and was written to the log…". It gives the time, and goes away after a minute. Or ChurchSlides does something wrong, and [Troubleshooting](troubleshooting.md) has no answer.

## Why it happens

When something fails inside ChurchSlides, it writes the details to a *log file* and carries on. That file helps to find the cause. It stays on this computer: ChurchSlides never sends it anywhere.

## Fix

During a service, carry on. Do this afterward, on the computer that had the problem.

1. Write down the time, what you did, what you expected and what happened. If it's about one Show or Service, write down its name. A picture of the screen helps too.
2. In ChurchSlides, open [**Settings ▸ This computer**](../screens/settings.md#this-computer). Write down everything after **Version**.
3. Open File Explorer in Windows. Click in the address bar, type `%LOCALAPPDATA%\ChurchSlides\logs` and press <kbd>Enter</kbd>.
4. Find the file "app.log". Windows may show it as "app". If there's also an "app.log.1", it holds older lines, so take both.
5. Send the files and your notes to the person who looks after ChurchSlides at your church.

Do this soon. The log is kept small, so its oldest lines are lost after a while.

## What's in the log

The log is plain text, so you can open it and look before you send it. It has times, error details, and the names of some Shows, Services, files and folders. A folder's name can include your Windows user name.
