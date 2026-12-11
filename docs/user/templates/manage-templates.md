---
id: manage-templates
title: Duplicate, rename or delete a Template
summary: Copy a Template, give it a new name, or delete one you no longer use.
type: task
index: ["Template: duplicating", "Template: copying", "Template: renaming", "Template: deleting", "Template: where it's used", Duplicate, Rename, Delete, "Default for:", "Open in the Template Editor: close it to rename or delete the Template", "There is already a Template called", "These use it and will use the next Template in line", "a Template it uses no longer exists"]
see-also: [create-template, choose-template, templates-explained, get-old-version-back]
covers: [TPL-002, TPL-010, TPL-014]
---

Look after your Templates with the buttons in the Templates window. Each change is saved at once, and no **Undo** button takes it back.

## Steps

1. On [Home](../screens/home.md), click **Templates**.
2. In the [Templates](../screens/templates.md) window, click the Template.
3. Click the button for what you want to do:
   - **Duplicate** makes a copy at once. Its name ends in "(copy)", and the copy is selected, so you can rename it.
   - **Rename** asks for the new name. Type it and click **OK**. Slides that use the Template keep their look.
   - **Delete** removes the Template for good. [Read this first](#before-you-delete).

## Result

The list shows the change, and every computer with this Library gets it.

## Before you delete

Slides that use the Template aren't lost, but their look changes. They use [the next Template in line](../concepts/templates-explained.md): the Show's, the Category's or the Library's.

1. In the Templates window, click the Template.
2. Click **Delete**. ChurchSlides asks first.
3. Read the question. It lists the Categories, Shows, Services and Service Templates that use the Template, and says if it's the Library default.
4. If one of them still needs this look, click **Cancel** and [choose another Template](choose-template.md) for it first.
5. If not, click **Delete**.

## Tips

- "Default for: Library, Hymns" under a name means that the whole Library and the Hymns Category use this Template.
- Before a big change, duplicate the Template. You then still have the old look if you don't like the new one.
- No slide uses a copy until you choose it. Changes to the copy don't touch the first Template.

## If something goes wrong

- *Rename and Delete are gray.* The Template is open in the Template Editor. Close that window first.
- *The copy doesn't have your latest changes.* **Duplicate** copies the saved Template. In the Template Editor, click **Save** first, then duplicate it again.
- *"There is already a Template called …"* Two Templates can't have the same name. Capitals make no difference.
- *Check says "a Template it uses no longer exists".* The slides use the next Template in line. Open the Show or slide that the warning names. Its Template list says "Missing Template". Choose another one, or the default at the top. If the list doesn't say that, look at the Show's Category, then at the Library's Template in **Settings**.
- *"… was changed or deleted elsewhere."* Another computer changed the Template at the same time. The list now shows the latest, so try again.
- *You deleted the wrong Template.* If the Library is in Google Drive, [get it back from the trash](../library/get-old-version-back.md). The slides then use it again.
