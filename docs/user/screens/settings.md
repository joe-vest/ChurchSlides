---
id: settings
title: Settings
summary: Change the settings for the Library and for this computer.
type: screen
index: [Settings, options, preferences, Canvas, Logo, Transition, Crossfade, CCLI license, Copyright format, Standard fonts, Variables tab, Timers tab, Bibles tab, This computer tab, Projectors tab, Library folder, Output display, Phone remote, Port, Regenerate token…, App password, Version, "Used in: …", "Not used by any Show", "Starts only with a Start Timer Action", "Built-in plain", "Save the settings first", "not installed on this computer"]
see-also: [settings-list, ccli-setup, timers, import-bible, set-up-remote]
covers: [SLD-001, SLD-004, SLD-021d, LIVE-001, LIVE-012, LIVE-030, TMR-001, VAR-009, SCR-004, REM-002, REM-003, REM-012, CCLI-001, LIB-012, PRJ-001]
---

![Settings at the Library tab, with the sample Library's logo and CCLI license](../images/settings.png)

Settings holds the choices for the whole Library and for this computer. To open it, click **Settings** on [Home](home.md). It opens at the **Library** tab.

What people do most here:

- [Set up CCLI details](../ccli/ccli-setup.md)
- [Make your CCLI report](../ccli/ccli-report.md)
- [Create a Timer](../automation/timers.md)
- [Import a Bible](../scripture/import-bible.md)
- [Set up the phone remote](../remote/set-up-remote.md)
- [Set up the projectors](../present/control-projectors.md)

The first four tabs are "Shared by every computer that uses this Library". **This computer** and **Projectors** are "Only for this computer". [Every setting](../reference/settings-list.md) has one row for each, with what it starts as.

## Library

| Control | What it does | More |
|---|---|---|
| **Canvas** | The shape of every slide: **16:10**, **16:9** or **4:3**. A line warns that slides will stretch to the new shape, and **Save** then asks first. Switching back brings the old look back. | [Every setting](../reference/settings-list.md#the-library-tab) |
| **Logo** | The picture that **Logo** on Home shows. **Choose…** picks it, **Remove** takes it away. | [Black, Clear and Logo](../present/black-clear-logo.md) |
| **Transition** | **Cut** changes slides at once. **Crossfade** fades from one to the next; the slider beside it sets how long. | [Every setting](../reference/settings-list.md#the-library-tab) |
| **CCLI license** | Your church's CCLI license number. | [Set up CCLI details](../ccli/ccli-setup.md) |
| **CCLI report** | **From** and **To** set the dates, and **Export CSV…** saves the file. | [Make your CCLI report](../ccli/ccli-report.md) |
| **Copyright format** | The wording of the copyright line on songs. **Reset to default** brings back the first wording. | [Set up CCLI details](../ccli/ccli-setup.md#change-the-wording-of-the-line) |
| **Default Template** | The Template a slide uses when its Show and Category give none. "Built-in plain" is the one ChurchSlides has. | [Choose which Template a Show or slide uses](../templates/choose-template.md) |
| **Standard fonts** | The church's fonts, listed first in the font lists. **Add** puts the font chosen below the list on it; **Move up**, **Move down** and **Remove** work on the selected one. | [Choose fonts that work on every computer](../shows/fonts.md) |
| **Unused media** | **Clean up…** finds pictures and audio that nothing uses. Gray, with the tip "Save the settings first", while the **Library**, **Variables** or **Timers** tab has unsaved changes. | [Clean up unused pictures and audio](../library/clean-up-media.md) |

A font marked "(not installed on this computer)" is missing here, so slides that use it look different on this computer.

## Variables

| Control | What it does | More |
|---|---|---|
| The list on the left | The Variable names every Service can fill in. | [Fill in the Variables](../prepare/fill-in-variables.md) |
| **Add…** | Adds a name. ChurchSlides asks for it. | [Offer choices or allow several lines](../prepare/fill-in-variables.md#offer-choices-or-allow-several-lines) |
| **Remove** | Takes the selected name off the list. Slides that use it keep working, as **Text**. | [Fill in the Variables](../prepare/fill-in-variables.md) |
| **Kind** | **Text** for one line, **Long text** for several. | [Offer choices or allow several lines](../prepare/fill-in-variables.md#offer-choices-or-allow-several-lines) |
| **Choices** | The choices offered in the Service, one per line. Gray for **Long text**. | [Offer choices or allow several lines](../prepare/fill-in-variables.md#offer-choices-or-allow-several-lines) |

The values themselves are filled in each Service, in the [Service Editor](service-editor.md#variables).

## Timers

One box per Timer, with its name at the top. "Used in: …" names the Shows that show it, or says "Not used by any Show".

| Control | What it does | More |
|---|---|---|
| **Add Timer…** | Makes a Timer. ChurchSlides asks for its name, which can't be changed later. | [Create a Timer](../automation/timers.md) |
| **Remove** | Removes the Timer. If Shows use it, ChurchSlides asks first: their Timer boxes will be empty. | [Create a Timer](../automation/timers.md) |
| **Countdown to clock time** | Counts down to a time of day typed beside it, such as "10:30". | [Create a Timer](../automation/timers.md) |
| **Countdown duration** | Counts down for a length typed beside it, such as "5:00". | [Create a Timer](../automation/timers.md) |
| **Hold at zero** or **Count on below zero (-0:05)** | Beside **At zero:**: stops at 0:00, or shows how late it is. | [Create a Timer](../automation/timers.md#how-a-timer-runs) |
| **Warning at** | When the countdown changes color, and the color: "Red", "Orange", "Yellow" or "No color change". | [Create a Timer](../automation/timers.md) |
| **Start when displayed** | Starts the Timer when a slide that shows it comes up. Cleared, it says "Starts only with a Start Timer Action." | [Show a countdown on a slide](../automation/show-timer.md) |

## Bibles

The Bibles for Scripture readings. **Import…** and **Edit…** are saved at once, with no **Save**.

| Control | What it does | More |
|---|---|---|
| The list | Each Bible's **Name** and **Abbreviation**. | [Import a Bible](../scripture/import-bible.md) |
| **Import…** | Adds a Bible from a Zefania XML file. | [Import a Bible](../scripture/import-bible.md) |
| **Edit…** | Changes the selected Bible's name and abbreviation. Double-clicking it does the same. | [Import a Bible](../scripture/import-bible.md) |

There's no button to remove a Bible. See [Where things are kept](../reference/file-locations.md).

## This computer

| Control | What it does | More |
|---|---|---|
| **Library folder** | The folder this computer uses. **Choose another folder…** changes it. After **Save**, ChurchSlides offers "Restart now" or "Later". | [Use another Library folder](../library/change-library-folder.md) |
| **Output display** | The screen for the Output. "Automatic: the first display that isn't the main one" suits most churches. | [Output](output.md) |
| **Phone remote** | **On** lets phones on the same network move the slides. The line below says whether it's running. | [Set up the phone remote](../remote/set-up-remote.md) |
| **Port** | The number in the remote's web address, from 1024 to 65535. | [The phone remote won't connect](../troubleshooting/remote-wont-connect.md) |
| **Regenerate token…** | Makes a new access code. ChurchSlides asks first ("New code"), and every phone must scan the new QR code. | [Set up the phone remote](../remote/set-up-remote.md) |
| **App password** | Lets another program, such as Sermon Prompter, move the slides while the phone remote is on. Empty, no program can. | [Let another program move the slides](../remote/set-up-remote.md#let-another-program-move-the-slides) |
| **Version** | The version of ChurchSlides on this computer. | [Install, update or remove ChurchSlides](../start/install.md) |

## Projectors

One box for each of up to two InFocus projectors. The line at the bottom of a box shows the projector's state, such as "Off", "Warming up…" or "On". A projector with no port says "Not set up".

| Control | What it does | More |
|---|---|---|
| **Name** | What you call the projector, such as "Front". | [Set up the projectors](../present/control-projectors.md) |
| **Port** | The serial port the projector is connected to, or "None". | [Find the port](../present/control-projectors.md#find-the-port) |
| **Test** | Asks the projector for its state. If it's on, it goes blank for 3 seconds. Gray until a port is chosen and saved. | [Set up the projectors](../present/control-projectors.md) |

## Save and close

| Control | What it does | More |
|---|---|---|
| **Save** | Keeps the changes on every tab. Those on the first tabs reach every computer that uses this Library. | [Every setting](../reference/settings-list.md) |
| **Close** | Closes Settings. With unsaved changes, ChurchSlides asks first whether to save them. | [Saving, drafts and undo](../concepts/saving-and-undo.md) |

If another computer changed the Library's settings while you had them open, a line at the bottom says so, and **Save** asks what to do. See ["Changed elsewhere"](../troubleshooting/changed-elsewhere.md).
