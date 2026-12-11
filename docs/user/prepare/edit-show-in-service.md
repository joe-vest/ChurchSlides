---
id: edit-show-in-service
title: Change a Show for one Service only
summary: Edit a Show inside a Service without changing the Catalog, and go back to the Catalog version.
type: task
index: [Edit slides…, Make a copy for this Service only, Edit the catalog song, Modified for this Service, Revert to catalog version, "Show: changing for one Service", "song: changing for one Sunday", "announcements: this week's", "The catalog Show was deleted", "Close the Show Editor first"]
see-also: [catalog-and-service-copies, edit-slide-text, skip-slides-in-service, fix-slide-during-service, arrange-slides]
covers: [SVC-022, SVC-023, SVC-024]
---

Change a Show for one Sunday, such as this week's announcements or a song with a different ending. The Service gets [its own copy](../concepts/catalog-and-service-copies.md), and the Catalog stays as it was.

## Before you start

- Open the Service: on [Home](../screens/home.md), choose it in the drop-down list, then click **Edit Service**.
- If you only want to leave out some slides, [skip them](skip-slides-in-service.md). You don't need a copy for that.

## Steps

1. In the [Service Editor](../screens/service-editor.md#shows), click the Show in the **Shows** list. Its slides show in the middle.
2. Double-click the slide you want to change.
3. If it's a Song from the Catalog, ChurchSlides asks what to change. Click **Make a copy for this Service only**. The other choice, **Edit the catalog song**, changes the Song in every Service.
4. The Show Editor opens at the slide. [Change the words](../shows/edit-slide-text.md), or [add and move slides](../shows/arrange-slides.md).
5. Click **Save**. This saves the whole Service, with any other changes you made to it.
6. Close the Show Editor.

## Result

In the **Shows** list, the Show is marked "Modified for this Service". Later changes in the Catalog don't reach it.

## Go back to the Catalog version

Your changes for this Service are lost, so ChurchSlides asks first. Slides you skipped stay skipped.

1. In the **Shows** list, right-click the Show ▸ **Revert to catalog version**.
2. Click "Revert".
3. Click **Save**.

## Tips

- A Presentation doesn't ask. Your first change makes the copy.
- If the change is good for every week, make it [in the Catalog](../shows/find-show.md) instead.

## If something goes wrong

- *You pressed Enter at the question, and the Catalog's song opened.* **Edit the catalog song** is the button that <kbd>Enter</kbd> chooses. Close the Show Editor without changing anything, then double-click the slide again.
- *Revert to catalog version isn't in the menu.* The Show has no copy in this Service, so it already is the Catalog's version. A Scripture reading has [**Regenerate**](add-scripture-reading.md) instead.
- *Revert to catalog version is gray.* Point at it to see the reason. If the Show is open in the Show Editor, close that window. If not, the Catalog has no version to go back to: the Show was deleted there, or it was made for this Service only.
- *Undo is gray in the Service Editor.* A Show from this Service is open in the Show Editor. Undo there, or close that window first.
