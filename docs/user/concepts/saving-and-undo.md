---
id: saving-and-undo
title: Saving, drafts and undo
summary: When your changes reach the Library, how drafts protect unsaved work, and how far undo goes back.
type: concept
index: [Save, saving, draft, unsaved changes, Undo, Redo, "● in the title bar", autosave, Discard, Restore draft, "version: going back to an older one", history, crash, power cut, "changes: lost or kept"]
see-also: [drafts-notice, after-a-crash, get-old-version-back, changed-elsewhere, library-and-sync]
covers: [SAFE-001, SAFE-002, SAFE-003, SAFE-004, SAFE-007, LIB-005]
---

While you edit, your changes are a *draft* on this computer. They reach your [Library](library-and-sync.md), and everyone who uses it, only when you click **Save**.

For example, you correct a word in "Amazing Grace" in the Show Editor. A ● shows after the title in the title bar: you have unsaved changes. Home still has the old word. Click **Save**, and the ● goes away and every Service that uses the Song has the new word.

## The rules

- *Closing asks first.* If there are unsaved changes, choose **Save**, **Discard** or **Cancel**. **Discard** throws them away for good.
- *Drafts are kept for you.* ChurchSlides stores your draft every 30 seconds, and each time you go to another window. After a crash or a power cut you lose about half a minute at most.
- *A draft stays on this computer.* The other computers don't see it.
- *A save is all or nothing.* If the power fails while you save, the old file is still whole.
- *Slides you edit from a Service are saved with the Service.* **Save** in either window saves both. This isn't so for a Song you chose to change in the Catalog: it has its own **Save**.

## What's saved at once

Some changes have no draft and no **Save** button. They count as soon as you make them:

- In the Catalog and the lists of Services and Templates: new, duplicate, rename and delete. In the Catalog, also **Change Category** and imported Shows.
- In Categories: everything, including the **Default Template**.
- On Home: **Skip** and **Include** on a slide.
- In Settings: importing or editing a Bible.

The rest of Settings has a **Save** button, but keeps no draft.

## How far undo goes

Undo works in the Show Editor, the Service Editor and the Template Editor. Press <kbd>Ctrl</kbd>+<kbd>Z</kbd> to undo and <kbd>Ctrl</kbd>+<kbd>Y</kbd> to redo.

- The Show Editor remembers about 100 steps, the other two about 50.
- Undo still works after you save. Click **Save** again to keep what you went back to.
- Closing the window ends it. The next time you open the editor, undo starts fresh.
- A delete in the Catalog, Services or Templates can't be undone.

## What this means for you

- Save when you finish a piece of work, and always before you go to another computer.
- If you don't see your change on Home, look for the ● in the editor's title bar. Then click **Save**.
- If Home says "Unsaved changes are waiting", open what it names. You can then [restore the draft or discard it](../troubleshooting/drafts-notice.md).
- ChurchSlides keeps no older versions. Google Drive does, so you can often [get an older version of a file back](../library/get-old-version-back.md).
- If ChurchSlides closed while you were presenting, see [If ChurchSlides closed unexpectedly](../present/after-a-crash.md).
