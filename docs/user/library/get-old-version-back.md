---
id: get-old-version-back
title: Get an older version of a file back
summary: Use Google Drive's version history and trash to recover a Show or Service as it was before.
type: task
index: [older version, version history, "undo: after saving", trash, restore, "Show: getting a deleted one back", "Service: getting a deleted one back", "Template: getting a deleted one back", deleted by mistake, "saved by mistake", "Google Drive: older versions", recover, "file names: in the Library"]
see-also: [back-up-library, saving-and-undo, missing-show, library-problems, file-locations]
covers: [SAFE-007]
---

ChurchSlides keeps no older versions, but Google Drive does, usually for 30 days. If your Library is there, you can bring back a Show, Service or Template as it was before.

If you deleted it, go to [Get a deleted file back](#get-a-deleted-file-back).

## Before you start

- Close the editor if it's open. If you haven't saved yet, close without saving, and the older version is still there.
- Find the Library: it's beside **Library folder** in [**Settings ▸ This computer**](../screens/settings.md#this-computer).

Each file has a long code as its name, not its title. These are the folders:

| What you want back | Folder |
|---|---|
| A Show | "shows" |
| A Service | "services" |
| A Template | "templates" |
| A Service Template | "service-templates" |

## Steps

1. In File Explorer, open the Library folder, then the folder from the table.
2. Click "Date modified" to sort the files. The file you saved last is at the top.
3. Right-click the file ▸ "Open with" ▸ "Notepad". Check the title near the top, then close Notepad without saving.
4. Copy the file to your Desktop, so that you can go back to it.
5. In your web browser, open drive.google.com. Go to the same folder and find the file with the same name.
6. Right-click the file ▸ "File information" ▸ "Manage versions".
7. Find the version with the date you want, and download it.
8. In your Downloads folder, check the file's name. It must be exactly the same as in the Library, with no "(1)" in it. Rename it if it isn't.
9. The next step replaces today's version on every computer. Copy the downloaded file into the folder from step 1.
10. When Windows asks, choose to replace the file.

## Result

ChurchSlides loads the older version by itself. Open it and check it. A Show is now the older one in every Service that points at it in the Catalog.

## Get a deleted file back

1. In your web browser, open drive.google.com and click "Trash".
2. Find the file by the day it was deleted. Its name is a long code that ends in ".json".
3. Right-click the file ▸ "Restore".
4. Wait until Google Drive has finished on your computer. The Show, Service or Template comes back by itself, and a Show is back in its Services too.

## Tips

- If you aren't sure which deleted file it is, restore one and look in ChurchSlides. If it's the wrong one, delete it there again.
- If you only want some words from the older version, write them down, then put today's file back from your Desktop.

## If something goes wrong

- *Your Library isn't in Google Drive, or the version is too old.* Use [your own backup](back-up-library.md), if you have one.
- *Home has a Library problems button.* The file's name isn't exactly right, or an extra copy is in the folder. See [Library problems](library-problems.md).
- *A picture or audio file is missing too.* Look for it in the trash by its own name. If you [cleaned up the Library](clean-up-media.md), look in the Recycle Bin of that computer first.
