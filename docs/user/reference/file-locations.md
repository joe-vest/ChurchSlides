---
id: file-locations
title: Where things are kept
summary: Where the program, your Library's folders, this computer's own data and the log file are kept.
type: reference
index: ["file: where it is kept", "folders: in the Library", "Library folder: what's in it", "program folder", "%LOCALAPPDATA%", "AppData", "settings.json", "library.json", "categories.json", "folders: shows", "folders: services", "folders: templates", "folders: service-templates", "folders: service-state", "folders: media", "folders: bibles", "folders: logs", "app.log", "folders: drafts", "folders: cache", "draft: where it is kept", "last-session.json", "CCLI log: where it is", "log file: where it is", "Bible: removing"]
see-also: [library-and-sync, back-up-library, library-problems, report-a-problem, install]
covers: [LIB-001, LIB-002, LIB-008, CCLI-013]
---

ChurchSlides keeps things in three places: the program, your Library, and this computer's own data. Only the Library goes in Google Drive.

To open a folder below, click in the address bar of File Explorer, type its path and press <kbd>Enter</kbd>. To see where your Library is, look at **Library folder** in [**Settings ▸ This computer**](../screens/settings.md#this-computer).

## The program

| How you installed it | Where it is |
|---|---|
| With the setup file | `%LOCALAPPDATA%\Programs\ChurchSlides` |
| From the zip | The "ChurchSlides" folder you moved, such as one on the C: drive |

Keep the program out of Google Drive. To remove it, see [Install, update or remove ChurchSlides](../start/install.md#remove-churchslides).

## Your Library

Everything you make is in the Library folder, as plain files. Each Show, Service, Template and Service Template is one file. Its name is a long code that ends in ".json", and the title is inside it.

| In the Library folder | What it holds |
|---|---|
| `library.json` | The settings on the **Library**, **Variables** and **Timers** tabs of Settings |
| `categories.json` | The Categories |
| `shows` | One file for each Show in the Catalog |
| `services` | One file for each Service, with its own copies of Shows |
| `templates` | One file for each Template |
| `service-templates` | One file for each Service Template |
| `service-state` | For each Service: whether it was in Rehearse or Live, and which warnings you hid |
| `media\images` | The pictures and backgrounds you chose, copied in |
| `media\audio` | The audio files you chose, copied in |
| `bibles` | Two files for each Bible: the Bible's own file, and one with its name and abbreviation |
| `logs\ccli` | One CCLI log for each Service you took Live. Going Live again updates that log. |

## Rules for the Library folder

- *Change it only in ChurchSlides.* Moving or renaming a file by hand can make it a [Library problem](../library/library-problems.md).
- *A second copy is a problem.* A file with "(1)" or "conflict" in its name, in `shows`, `services`, `templates`, `service-templates`, `service-state` or `bibles`, shows under **Library problems** on Home. A second copy of `library.json` or `categories.json` is left out without a word.
- *No paths to your computer.* Pictures and audio are copied into `media`, so every computer finds them.
- *To remove a Bible,* close ChurchSlides on every computer and move its two files out of `bibles`. There's no button for it. A reading that uses it then warns that "the Bible isn't in this Library".

## This computer's own data

These are in `%LOCALAPPDATA%\ChurchSlides`, outside the Library. Google Drive doesn't copy them, and a [backup of the Library](../library/back-up-library.md) doesn't have them.

| In `%LOCALAPPDATA%\ChurchSlides` | What it holds |
|---|---|
| `settings.json` | The settings on the **This computer** and **Projectors** tabs, the phone remote's access code and **App password**, and the Bible you chose last |
| `drafts` | Changes you haven't saved yet. See ["Unsaved changes" notice at startup](../troubleshooting/drafts-notice.md). |
| `last-session.json` | Where you were while presenting, to [get back there](../present/after-a-crash.md) if ChurchSlides closes |
| `logs\app.log` | The log file, for [reporting a problem](../troubleshooting/report-a-problem.md) |
| `cache` | Small pictures, Bible indexes and audio pictures that ChurchSlides makes again by itself |

You can delete the `cache` folder while ChurchSlides is closed. ChurchSlides makes it again as it needs it.
