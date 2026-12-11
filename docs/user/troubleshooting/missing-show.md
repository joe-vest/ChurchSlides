---
id: missing-show
title: "Missing show" in a Service
summary: What to do when a Service lists a Show that was deleted or hasn't arrived from Google Drive yet.
type: troubleshooting
index: [Missing show, Unknown Show, "Show: missing from a Service", "Show: deleted from the Catalog", "song: missing from a Service", "Google Drive: a Show hasn't arrived", Song from another computer]
see-also: [get-old-version-back, library-problems, add-shows-to-service, library-and-sync, check-the-service]
covers: [SVC-026, CAT-007]
---

## What you see

On Home and in the Service Editor, a Show in the Service has no slides and says "Missing show". If its title isn't known, it's called "Unknown Show". The Check panel lists it too. In the sample "Sunday Service", the warning is "6. Missing show: Song from another computer."

You can still present the Service. Next passes over the missing Show.

## Why it happens

Most Shows in a Service aren't kept in it. The Service [points at them in the Catalog](../concepts/catalog-and-service-copies.md), and this one isn't there. Google Drive may not have brought it yet, someone may have deleted it, or its file may be damaged.

## Fix

Try these in order, and stop when the Show is back. It comes back by itself, in every Service that uses it.

1. Check that Google Drive on this computer is running, is online and has finished. If the Show was made on another computer, check Google Drive there too.
2. Look at the toolbar on [Home](../screens/home.md). If it has a **Library problems** button, click it. The Show's file may be in that list, and [Library problems](../library/library-problems.md) says what to do.
3. Ask whether someone deleted the Show. If so, [get it back from Google Drive's trash](../library/get-old-version-back.md).
4. If the Show is gone for good, choose the Service on Home and click **Edit Service**. In the **Shows** list, click the missing Show.
5. Find another Show in the search on the right and click **Add**. It goes in below the missing one.
6. Click the missing Show again, then click **Remove** below the list. This takes it out of this Service only.
7. Click **Save**.

If the missing Show was filling a Placeholder, there's a shorter way. Right-click it ▸ **Clear to Placeholder**, and [fill the Placeholder](../prepare/fill-placeholder.md) again.

## Before you delete a Show

When you delete a Show from the Catalog, ChurchSlides asks first. It lists the Services and Service Templates that "refer to it and will show it as missing". If next Sunday's Service is there, click **Cancel**.
