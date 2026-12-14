---
id: dialogs
title: Other windows
summary: The smaller windows: new Shows from text, FreeShow import, Scripture, unused media and the phone remote.
type: screen
index: [New Show from text…, Import from FreeShow…, Insert Scripture…, Clean up unused media, Phone Remote window, QR code, "Scan with each phone once.", "No network found", "Save changes to …?", Save, Discard, Reload, Save as copy, Edit the catalog song, Make a copy for this Service only, questions ChurchSlides asks]
see-also: [new-show-from-text, import-freeshow, insert-scripture-into-show, clean-up-media, use-remote]
covers: [IMP-001, IMP-002, IMP-003, SCR-022, LIB-012, REM-003]
---

These are the smaller windows that ChurchSlides opens for one job, and the questions it asks. Each heading below says where its window opens from.

## New Show from text

Opens from **New Show from text…** in the [Catalog](catalog.md). It makes one Show from words you paste.

![The New Show from text window, with pasted words and their slides in Preview](../images/new-show-from-text.png)

| Control | What it does | More |
|---|---|---|
| **Paste the words here** | The box on the left for the words. An empty line starts a new slide. | [How the words become slides](../shows/new-show-from-text.md#how-the-words-become-slides) |
| **Preview** | The slides you'll get, with their Slide titles. It follows as you type. | [Make a Show from pasted lyrics](../shows/new-show-from-text.md) |
| **Title** | The Show's title, filled in from the words when it can be. | [Make a Show from pasted lyrics](../shows/new-show-from-text.md) |
| **Song** or **Presentation** | The Kind of the new Show. | [Shows, Songs and Presentations](../concepts/shows-and-slides.md) |
| **Category** | The new Show's Category. | [Categories](categories.md) |
| **Create** | Saves the Show in the Catalog and opens it in the Show Editor. Gray until there are words, a **Title** and a **Category**. | [Make a Show from pasted lyrics](../shows/new-show-from-text.md) |
| **Cancel** | Closes the window without making a Show. | |

## Import from FreeShow

Opens from **Import from FreeShow…** in the Catalog. It brings shows over from FreeShow, a category at a time.

![The Import from FreeShow window, with a list of FreeShow shows](../images/import-freeshow.png)

| Control | What it does | More |
|---|---|---|
| **Choose folder…** | Picks FreeShow's data folder. The list fills with its shows. | [Import Shows from FreeShow](../shows/import-freeshow.md) |
| **FreeShow category** | Shows only the shows of one FreeShow category. | [Import Shows from FreeShow](../shows/import-freeshow.md) |
| The list | Each show's **Title**, **Slides** and **FreeShow category**. Select the ones to bring over. A show with a **Note**, such as one already in the Catalog, can't be selected. | [Import Shows from FreeShow](../shows/import-freeshow.md) |
| **Select all** and **Select none** | Select every show in the list, or none. | [Import Shows from FreeShow](../shows/import-freeshow.md) |
| **Song** or **Presentation** | The Kind every selected show gets. | [Import Shows from FreeShow](../shows/import-freeshow.md) |
| **Category** | The Category every selected show goes into. | [Import Shows from FreeShow](../shows/import-freeshow.md) |
| **Keep bold and italic** | Keeps bold and italic words, such as a liturgy's people's words. | [Import Shows from FreeShow](../shows/import-freeshow.md) |
| **Import** | Makes the selected shows into Shows, saved at once. The line at the bottom says how many. | [What comes over](../shows/import-freeshow.md#what-comes-over) |
| **Close** | Closes the window. | |

## Insert Scripture

Opens from **📖** or a right-click ▸ **Insert Scripture…** in the [Show Editor](show-editor.md#slides). It adds Bible verses as ordinary slides after the selected slide.

![The Insert Scripture window, with a reference typed](../images/insert-scripture.png)

| Control | What it does | More |
|---|---|---|
| **Bible** | The translation. The one you used last is already chosen. | [Import a Bible](../scripture/import-bible.md) |
| **Reference** | The verses, such as "Rom 8:28-39; Ps 23". The red text below says what's wrong with one it can't read. | [Scripture references you can type](../reference/scripture-references.md) |
| **Verse numbers** | Puts small verse numbers before the verses. | [Insert Scripture into a Show](../shows/insert-scripture-into-show.md) |
| **Reference line** | Puts the reference on each slide, in the Template's box named "reference". | [How Scripture slides are made](../scripture/scripture-slides.md) |
| **Insert** | Adds the slides below the slide you chose. | [Insert Scripture into a Show](../shows/insert-scripture-into-show.md) |
| **Cancel** | Closes the window without adding slides. | |

## Clean up unused media

Opens from **Clean up…** on the [**Library** tab of Settings](settings.md#library). It lists the pictures and audio files that nothing in the Library uses.

![The Clean up unused media window, listing files nothing uses, one of them ticked](../images/clean-up-media.png)

| Control | What it does | More |
|---|---|---|
| The list | Each file's **Name**, **Size** and **Type**. Select the check box of each one to delete. | [Clean up unused pictures and audio](../library/clean-up-media.md) |
| **Select all** and **Select none** | Select every file, or none. | [Clean up unused pictures and audio](../library/clean-up-media.md) |
| **Move to Recycle Bin** | Deletes the selected files from every computer that uses this Library. ChurchSlides doesn't ask first: the Recycle Bin of this computer is the way back. | [Put a file back](../library/clean-up-media.md#put-a-file-back) |
| **Close** | Closes the window. | |

## Phone Remote

Opens from **📱 Remote** on [Home](home.md), which shows only while the phone remote is on. It shows the QR code that connects a phone.

![The Phone Remote window with its QR code](../images/phone-remote.png)

| In the window | What it means | More |
|---|---|---|
| The QR code | Point the phone's camera at it and tap the link. "Scan with each phone once." | [Set up the phone remote](../remote/set-up-remote.md) |
| The web address below it | The same link, to type on a phone that can't scan. | [Use the phone remote](../remote/use-remote.md) |
| "No network found." | The computer isn't on a network, so no phone can connect. | [The phone remote won't connect](../troubleshooting/remote-wont-connect.md) |

The window closes by itself when the remote restarts, for example after a new **Port** or **Regenerate token…**.

## Questions ChurchSlides asks

| Question | The buttons | More |
|---|---|---|
| "Save changes to "…"?", when you close a window with unsaved changes | **Save**, **Discard** or **Cancel** to go back to the window. | [Saving, drafts and undo](../concepts/saving-and-undo.md) |
| ""…" was changed elsewhere since you opened it." | **Reload** takes the other version and drops your changes. **Save as copy** keeps your changes as a new copy. | ["Changed elsewhere": Reload or Save as copy](../troubleshooting/changed-elsewhere.md) |
| What to change, when you edit a Catalog Song in a Service | **Edit the catalog song** changes it in every Service. **Make a copy for this Service only** leaves the Catalog as it is. | [Change a Show for one Service only](../prepare/edit-show-in-service.md) |
| "Go to the next slide after how many seconds?" | Type the seconds, then click **Auto-advance**. | [Make slides advance by themselves](../shows/auto-advance.md) |
| A question when you select **Copyright box** for a box that Shows use: "Their words will show in the first box." | **Use for copyright** makes the change. | [Show the copyright line on songs](../templates/copyright-box.md) |
| A question that asks for a name | Type it, then click **OK**, or **Create** for something new. | |
