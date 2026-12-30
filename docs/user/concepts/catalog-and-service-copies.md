---
id: catalog-and-service-copies
title: Catalog Shows and "Modified for this Service"
summary: Why a Service usually shows the Catalog's Show, when it keeps its own copy instead, and what that means for your edits.
type: concept
index: [Modified for this Service, For this Service only, "Catalog: and Services", "Show: own copy in a Service", "copy of a Show, in one Service", Edit the catalog song, Make a copy for this Service only, Revert to catalog version, "lyrics: changing in every Service"]
see-also: [edit-show-in-service, skip-slides-in-service, shows-and-slides, fix-slide-during-service]
covers: [SVC-020, SVC-021, SVC-022, SVC-023, SVC-024, SVC-027, SVC-036]
---

When you add a Show to a [Service](../reference/glossary.md#service), the Service doesn't store the slides. It points at the Show in the [Catalog](../screens/catalog.md), and always shows the Catalog's slides as they are now.

Sometimes a Service needs its own version, such as this week's announcements. Then it keeps a copy of the Show, and the copy no longer follows the Catalog. A note by the Show's title tells you which one you have. All three kinds of Show below can be in one Service:

| Note by the title | Where its slides are | What an edit changes |
|---|---|---|
| None, such as "Amazing Grace" in the sample "Sunday Service" | In the Catalog | A Song: you choose. A Presentation: this Service only. |
| "Modified for this Service", such as announcements you changed for one Sunday | In this Service, copied from the Catalog | This Service only |
| "For this Service only", such as a new sermon | In this Service. The Catalog doesn't have it. | This Service only |

## The rules

- *Presentations are copied without asking.* Edit a Presentation from a Service, and your first change makes that Service's own copy. The Catalog stays as it was.
- *Songs ask first.* Choose **Edit the catalog song** to change the Song in every Service. Choose **Make a copy for this Service only** to leave the others alone.
- *Skipping a slide in a Service never changes the Catalog.* It doesn't make a copy either.
- Slides marked to skip in the Catalog start out skipped when you add the Show. After that, the Service keeps its own choices.
- **Revert to catalog version** goes back to the Catalog's Show. The changes in the Service's copy are lost, so ChurchSlides asks first.

## What this means for you

- Correct a Song's words once, in the Catalog, and every Service that points at it is right. See [Type and format slide text](../shows/edit-slide-text.md).
- A change in the Catalog also changes old Services. To try something different for one Sunday, [change the Show for that Service only](../prepare/edit-show-in-service.md).
- A copy doesn't get later corrections from the Catalog. If a mistake is still there after you fixed the Catalog, look for "Modified for this Service". Then correct the copy too, or [go back to the Catalog version](../prepare/edit-show-in-service.md).
- To sing fewer verses this week, you don't need a copy: [skip the slides](../prepare/skip-slides-in-service.md).
- If you delete a Show from the Catalog, Services that point at it say ["Missing show"](../troubleshooting/missing-show.md). Services with their own copy still have its slides.
