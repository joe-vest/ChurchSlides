---
id: placeholders-and-service-templates
title: Placeholders and Service Templates
summary: How a Service Template works as your weekly blueprint, with Placeholders for the parts that change each week.
type: concept
index: ["Placeholder: what it is", "Service Template: what it is", Empty Placeholder, weekly blueprint, "order of service: the usual one", "liturgy: a different one each week", rotating liturgy, "Scripture reading: empty slot", "sermon: new every week", "Service Template: changing one"]
see-also: [fill-placeholder, add-placeholder, save-service-template, create-service, add-scripture-reading]
covers: [SVC-005, SVC-030, SVC-031, SVC-032, SVC-033, SVC-034, SVC-035, SVC-036, VAR-004, SCR-021]
---

A *Service Template* is the usual order of your service, ready to use again each week. The parts that change are *Placeholders*: empty slots with a name, such as "Opening song".

The sample Service Template, "Sunday Morning", looks like this:

| In the list | What it is | What you do each week |
|---|---|---|
| "Service countdown" | A Show that's always there | Nothing |
| "Welcome" | A Show that's always there | Fill in its [Variables](../prepare/fill-in-variables.md), such as `preacher` |
| "Opening song" | Placeholder for any Song | Choose a Song |
| "Catechism" | A Show that's always there | Fill in its Variables |
| "Hymn" | Placeholder for the Category Hymns | Choose a hymn |
| "Scripture reading" | Empty Bible reading | Type a reference |
| "Sermon" | Placeholder for any Presentation | Choose one, or make a new one |
| "Communion liturgy" | Placeholder for the Category Communion liturgy | Choose this week's version |
| "Response song" | Placeholder for the Category Worship | Choose a Song |
| "Doxology" and "Blessing" | Shows that are always there | Nothing |

## The rules

- *A new Service is a copy.* It gets the Shows, Placeholders, Variables and Actions of the Service Template. Changing the Service Template later doesn't change Services you already made.
- *A Placeholder can narrow the choice.* It can ask for one Category, one Kind or both. The search then lists only the Shows that fit.
- *A filled Placeholder remembers what it was.* You can empty it and choose again.
- *An empty Placeholder is never shown.* It's passed over while you present, and the [pre-service check](../present/check-the-service.md) warns you.
- *A Bible reading with no reference counts as empty too.* Its name, Bible and settings are kept for next time.

## Two patterns worth knowing

*A part with several versions.* Say you have two Communion liturgies and use one each week. Put both in a Category of their own, and make a Placeholder for that Category. Each week you choose from those two only.

*A part that's new every week.* For a sermon, right-click the Placeholder ▸ **New Show for this Service**. The slides stay in that Service and don't fill up your Catalog.

## What this means for you

- Start each week from the Service Template, then [fill the Placeholders](../prepare/fill-placeholder.md) and [type the Bible reference](../prepare/add-scripture-reading.md).
- A Service Template has no editor of its own. Change a Service, then [save it as a Service Template](../prepare/save-service-template.md) under the same name, which replaces the old one.
- Saving a Service as a Service Template doesn't change the Service. In the Service Template, the filled Placeholders, Bible references and Variables are empty again. A Show you changed for that Service is the Catalog's version again.
- If you replace a Service Template, next week's Service may already be made from the old one. Change that Service too.
- To add a slot for something new, [add a Placeholder](../prepare/add-placeholder.md).
