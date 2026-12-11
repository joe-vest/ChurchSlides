---
id: skip-slides-by-default
title: Skip a slide by default in every new Service
summary: Mark a slide in the Catalog so new Services leave it out unless you include it.
type: task
index: ["Skip: in the Catalog", "Skipped: in the Show Editor", "verse: leaving out every time", "verse: seldom sung", "slide: hiding by default", "Audio cues need every slide", "hidden slides"]
see-also: [skip-slides-in-service, arrange-slides, catalog-and-service-copies, fix-slide-during-service, add-shows-to-service]
covers: [SHOW-008, SVC-027]
---

Some songs have a verse you seldom sing. Mark it once in the Catalog, and it starts out skipped each time you add the song to a Service. In the sample Library, "Verse 3" of "Amazing Grace" is marked like this.

## Before you start

- Open the Show from the Catalog: on [Home](../screens/home.md), click **Catalog**, [find the Show](find-show.md) and double-click it.

## Steps

1. In the [Show Editor](../screens/show-editor.md#slides), right-click the slide in the list on the left ▸ **Skip**. The slide fades and is marked "Skipped".
2. Do the same for each slide you want to leave out.
3. To take a mark off, right-click the slide ▸ **Skip** again.
4. Click **Save**.

## Result

From now on, the slide is skipped when you add the Show to a Service or fill a Placeholder with it. You can still [include it](../prepare/skip-slides-in-service.md) there for that Service.

## Services that already have the Show

The mark doesn't change them. Each Service keeps its own choices, and so does a Service Template that already has the Show.

You can use the new marks in one of these Services. Any other slides you skipped or included for this Show there then go back to the Catalog's marks too. ChurchSlides doesn't ask first.

1. In the [Service Editor](../screens/service-editor.md#shows), right-click the Show in the **Shows** list ▸ **Reset to catalog defaults**.
2. Click **Save**.

For a Service Template, do this in a Service made from it. Then [save that Service](../prepare/save-service-template.md) under the Service Template's name.

## Tips

- For this Sunday only, don't mark the slide in the Catalog. [Skip it in the Service](../prepare/skip-slides-in-service.md).
- If you never sing the verse, you can [delete the slide](arrange-slides.md). A marked slide stays there for when you need it.

## If something goes wrong

- *Skip is gray.* The song's audio has [Cues](../concepts/automation-explained.md), and they need every slide. Point at **Skip** to see the reason.
- *Skip isn't in the menu.* You opened the Show from a Service, and it's that Service's own copy. Skip the slide [in the Service Editor](../prepare/skip-slides-in-service.md) instead.
- *A marked slide still shows in a Service.* The Show was there before you marked the slide. Use **Reset to catalog defaults**, as above.
