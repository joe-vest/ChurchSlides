---
id: tokens
title: Tokens
summary: Every token you can put in a Text Box, such as a Variable, a Timer or the song's title, and what it shows.
type: reference
index: [token, "{{preacher}}", "braces: {{timer:ServiceStart}}", "{{show.title}}", "{{show.authors}}", "{{show.copyright}}", "{{show.ccli}}", "{{church.ccliLicense}}", "braces: on a slide", "Variable: token", "Timer: token", "Timer: how the time looks", "countdown: format", "song details: on a slide", "CCLI license: on a slide", "Insert ▾: choices"]
see-also: [insert-tokens, fill-in-variables, show-timer, song-details, ccli-setup]
covers: [SLD-027, VAR-002, VAR-005, VAR-010, TMR-009, CCLI-003]
---

A token is a name in double braces, such as `{{preacher}}`, that ChurchSlides fills in while you present. To put one on a slide, use **Insert ▾** in the Show Editor, as [Insert a Variable, Timer or song detail](../shows/insert-tokens.md) shows.

## Every token

This table lists the tokens by the choice in **Insert ▾** that puts them in.

| Choice in **Insert ▾** | The token | What the slide shows | Where the words come from |
|---|---|---|---|
| **Variable** | `{{preacher}}`, or any other Variable's name | This Service's value, such as "Pastor Sam" | The **Variables** tab [of the Service](../prepare/fill-in-variables.md) |
| **Timer** | `{{timer:ServiceStart}}`, or any other Timer's name | The time left, such as "4:59" | The Timer [in Settings](../automation/timers.md) |
| **Show title** | `{{show.title}}` | The Show's title, such as "Amazing Grace" | The **Title** on the [**Details** tab](../shows/song-details.md) |
| **Authors** | `{{show.authors}}` | The song's authors | The **Details** tab |
| **Copyright** | `{{show.copyright}}` | The song's copyright | The **Details** tab |
| **CCLI number** | `{{show.ccli}}` | The song's CCLI number | **CCLI Song Number** on the **Details** tab |
| **Church CCLI license** | `{{church.ccliLicense}}` | Your church's CCLI license number | **CCLI license** [in Settings](../ccli/ccli-setup.md) |

The last five tokens also work in **Copyright format** in Settings, for the [copyright line](../templates/copyright-box.md) of songs.

## How tokens behave

| Case | What happens |
|---|---|
| In the Show Editor | The token shows on a blue background, such as `{{preacher}}`. The real words show in the Service Editor, on Home and on the Output. |
| Capital letters | They don't matter: `{{Preacher}}` is the same Variable as `{{preacher}}`. |
| A name with a space or a sign, such as `{{sermon title}}` | It isn't a token. The slide shows it as typed, braces and all. Names use only letters, digits and "_". |
| An empty Variable | The slide shows nothing there. [**Check**](../present/check-the-service.md) on Home warns about it. |
| An empty song detail, such as no authors | The slide shows nothing there. |
| A **Long text** Variable with several lines | Each line is a line on the slide, in the same paragraph. |
| Bold, size or color on a token | The words that replace it look the same. |
| A Timer token with words beside it | It must be alone in its Text Box. A red label says "Timer must be alone in its box", and **Check** warns. See [Show a countdown on a slide](../automation/show-timer.md). |

## How a Timer's time looks

A Timer drops the parts it doesn't need as it counts down. The digits that stay keep their places on the slide, so the countdown doesn't jump about.

| Time left | The slide shows |
|---|---|
| An hour or more | `1:05:09` |
| 10 minutes to an hour | `12:00` |
| 1 to 10 minutes | `9:59` |
| Under a minute | `0:59` |
| Below zero, if the Timer [counts on below zero](../automation/timers.md) | `-0:05`, then `-1:30` |
