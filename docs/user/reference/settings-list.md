---
id: settings-list
title: Every setting
summary: Every setting, where to find it, what it does, and whether it applies to this computer or the whole Library.
type: reference
index: [settings, options, preferences, "Settings: list of", Canvas, "16:10", "16:9", "4:3", "aspect ratio", Logo, Transition, Cut, Crossfade, "CCLI license", "Copyright format", "Reset to default", "Default Template: Library", "Built-in plain", "Standard fonts", "Unused media", "Library folder", "Output display", "Phone remote: On", Port, "Regenerate token…", "App password", Version, "Projectors: name and port", "this computer: settings", "Library: settings shared", "settings: which computer"]
see-also: [settings, ccli-setup, change-library-folder, set-up-remote, fonts]
covers: [SLD-001, LIVE-001, LIVE-030, REM-002, REM-012, LIB-008, CCLI-001, AUD-002, PRJ-001]
---

To open [Settings](../screens/settings.md), click **Settings** on Home. It opens at the **Library** tab.

Settings has two kinds of setting. Those on the **Library**, **Variables**, **Timers** and **Bibles** tabs are kept in the Library, so every computer that uses it gets them. Those on the **This computer** and **Projectors** tabs are only for the computer you're at, so the church computer and a home computer can differ.

Click **Save** at the bottom to keep your changes. The **Bibles** tab is the one exception: **Import…** and **Edit…** are saved at once.

## The Library tab

Shared by every computer that uses this Library. "It starts as" is for a new Library. The sample Library already has a logo, the CCLI license "123456" and its own **Default Template**.

| Setting | What it does | It starts as | More |
|---|---|---|---|
| **Canvas** | The shape of every slide: **16:10**, **16:9** or **4:3**. Choose the shape of your projector's picture. ChurchSlides asks first, because slides stretch to the new shape. | **16:10** | [Settings](../screens/settings.md#library) |
| **Logo** | The picture that **Logo** shows on the Output. **Choose…** picks it, and **Remove** takes it away. | No logo | [Black, Clear and Logo](../present/black-clear-logo.md) |
| **Transition** | How one slide changes to the next: **Cut** at once, or **Crossfade**, for a fade that takes 100 to 1000 ms | **Crossfade**, 300 ms | [Settings](../screens/settings.md#library) |
| **CCLI license** | Your church's CCLI license number, for the copyright line of songs | Empty | [Set up CCLI details](../ccli/ccli-setup.md) |
| **CCLI report** | Not a setting: **From**, **To** and **Export CSV…** make the file for your CCLI report | | [Make your CCLI report](../ccli/ccli-report.md) |
| **Copyright format** | The wording of the copyright line on songs, with [tokens](tokens.md) for the song's details. **Reset to default** brings back the first wording. | The title, authors, copyright, "Used by permission" and your license number | [Set up CCLI details](../ccli/ccli-setup.md#change-the-wording-of-the-line) |
| **Default Template** | The Template a slide uses when its Show and its Category don't give one | "Built-in plain" | [Choose which Template a Show or slide uses](../templates/choose-template.md) |
| **Standard fonts** | The fonts listed first in the font lists. A computer that lacks one marks it. | Empty | [Choose fonts that work on every computer](../shows/fonts.md) |
| **Unused media** | Not a setting: **Clean up…** finds pictures and audio files that nothing uses | | [Clean up unused pictures and audio](../library/clean-up-media.md) |

## The Variables, Timers and Bibles tabs

Shared by every computer that uses this Library.

| Tab | What you set there | More |
|---|---|---|
| **Variables** | The name of each Variable, its **Kind** (**Text** or **Long text**) and its **Choices**. Never the values: each Service has its own. | [Fill in the Variables](../prepare/fill-in-variables.md#offer-choices-or-allow-several-lines) |
| **Timers** | Each Timer: a time of day or a length, what happens at zero, a warning color, and **Start when displayed** | [Create a Timer](../automation/timers.md) |
| **Bibles** | The Bibles for Scripture readings, with their name and abbreviation | [Import a Bible](../scripture/import-bible.md) |

## The This computer tab

Only for this computer. These settings are kept outside the Library, so Google Drive doesn't copy them.

| Setting | What it does | It starts as | More |
|---|---|---|---|
| **Library folder** | The folder this computer uses as its Library. **Choose another folder…** changes it. ChurchSlides then closes and opens again. | The folder you chose the first time | [Use another Library folder](../library/change-library-folder.md) |
| **Output display** | The screen the Output goes full screen on | "Automatic: the first display that isn't the main one" | [The projector shows the desktop](../troubleshooting/projector-shows-desktop.md) |
| **Phone remote** | **On** lets phones on the same network move the slides | Off | [Set up the phone remote](../remote/set-up-remote.md) |
| **Port** | The number in the remote's web address, from 1024 to 65535. Change it only if another program uses it. | 8088 | [The phone remote won't connect](../troubleshooting/remote-wont-connect.md) |
| **Regenerate token…** | Makes a new access code, so every phone must scan the new QR code. ChurchSlides asks first. | | [Set up the phone remote](../remote/set-up-remote.md) |
| **App password** | Lets another program on the network move the slides, while **Phone remote** is on. Any password works. | Empty: no program can | [Let another program move the slides](../remote/set-up-remote.md#let-another-program-move-the-slides) |
| **Version** | Not a setting: the version of ChurchSlides on this computer | | [Install, update or remove ChurchSlides](../start/install.md) |

## The Projectors tab

Only for this computer, and kept outside the Library too. There's one box for each of two projectors.

| Setting | What it does | It starts as | More |
|---|---|---|---|
| **Name** | What you call the projector | "Front" and "Rear" | [Set up the projectors](../present/control-projectors.md) |
| **Port** | The serial port the projector is connected to. Both projectors can't have the same one. | "None" | [Find the port](../present/control-projectors.md#find-the-port) |
| **Test** | Not a setting: shows the projector's state now, and blanks one that is on for 3 seconds | | [Set up the projectors](../present/control-projectors.md) |

## What isn't in Settings

- *Audio.* Sound goes to the Windows sound output, and Windows sets its volume. Each Show with audio has its own **Volume** on its [**Audio** tab](../audio/add-audio.md).
- *A Show's own choices,* such as its Template and the place of its copyright line. They're on the Show's [**Details** tab](../shows/song-details.md).
- *A Category's Template.* It's in [Categories](../shows/manage-categories.md).
