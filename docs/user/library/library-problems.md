---
id: library-problems
title: Library problems: files that didn't load
summary: Find out which Library files didn't load and why, and fix them.
type: task
index: [Library problems, Show in folder, conflict copy, "looks like a sync conflict copy", "is not named after an Id", "holds a different Id than its name", "Not a valid ChurchSlides file", "The file can't be read", "It is not loaded", damaged file, "(1) in a file name", duplicate file, "Google Drive: two copies of a file"]
see-also: [library-and-sync, get-old-version-back, missing-show, two-computers, opens-read-only]
covers: [LIB-004, LIB-009]
---

The **Library problems** button shows on Home only when the Library folder has files that ChurchSlides left out. The rest of your Library works, and you can present. Fix this when there's no hurry.

## Before you start

- Save your work and close the editors, on every computer.
- Wait until Google Drive has finished. A file that was still arriving may then load by itself.

## Steps

1. On [Home](../screens/home.md), click **Library problems**. The number on the button says how many files there are.
2. Read the gray line below the file's name. It says why the file wasn't loaded.
3. Find that reason in the table below, and see what to do.
4. Click **Show in folder** beside the file. File Explorer opens with the file selected.
5. Move or replace the file, as the table says.
6. Look at Home again. The file is gone from the list a moment later.

| The line says | What it is | What to do |
|---|---|---|
| "… looks like a sync conflict copy" | A second copy that Google Drive made when two computers saved the same thing | [Choose which copy to keep](#choose-between-two-copies) |
| "… is not named after an Id" | A file that doesn't belong there, or one that someone renamed | Move it to your Desktop. If a Show is missing, see [below](#if-something-goes-wrong). |
| "… holds a different Id than its name" | A file that someone copied or renamed by hand | Move it to your Desktop |
| "Not a valid ChurchSlides file", "The file has no valid schema version" or "The file can't be read" | A damaged file | [Get an older version back](get-old-version-back.md) |
| "This file was saved by a newer version of ChurchSlides" | A file from a computer with a newer ChurchSlides | [Update this computer](../troubleshooting/opens-read-only.md) |

## Result

When no files are left, the **Library problems** button goes away.

## Choose between two copies

ChurchSlides uses the file with the plain name. The other one has something like "(1)" or "conflict" in its name. If it's in the "service-state" folder, move it to your Desktop. It has no slides in it, so you can skip these steps.

1. In File Explorer, right-click the second copy ▸ "Open with" ▸ "Notepad". The title is near the top. Close Notepad without saving.
2. In ChurchSlides, open the Show, Service or Template with that title. Check whether it has the latest changes.
3. If it's right, move the second copy to your Desktop. You're done.
4. If the latest changes are missing, move *both* files to your Desktop. There, add "old" to the name of the one with the plain name.
5. Rename the second copy to exactly the plain name, and move it back into the folder. ChurchSlides loads it by itself.

## Tips

- Move files to your Desktop rather than delete them. Delete them when you're sure that nothing is missing.
- To keep this from happening, wait for Google Drive before you [change computers](two-computers.md).

## If something goes wrong

- *A Show is missing, and one of these files has its title.* Someone renamed the file. Open it in Notepad and find the code after "id" near the top. Name the file with that code and ".json", and put it back in its folder.
- *A Service says "Missing show".* See ["Missing show" in a Service](../troubleshooting/missing-show.md).
- *The line says that another program is using the file.* Wait a minute. If it stays, close ChurchSlides and open it again.
