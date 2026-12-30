---
id: ccli-setup
title: Set up CCLI details
summary: Enter your church's CCLI license number and choose how the copyright line reads.
type: task
index: ["CCLI license number: your church's", CCLI license, Copyright format, "copyright line: changing the wording", Reset to default, "license number: missing on the slide", "{{church.ccliLicense}}", "{{show.copyright}}", "{{show.authors}}", "token: in the copyright line", copyright notice]
see-also: [copyright-box, song-details, ccli-report, tokens]
covers: [CCLI-001, CCLI-003, CCLI-004, VAR-008]
---

Type your church's CCLI license number once. ChurchSlides then puts it in the copyright line of every song that shows one.

## Before you start

- Find your church's license number, for example in a letter or email from CCLI. It isn't the number of a song.

## Steps

1. On [Home](../screens/home.md), click **Settings**. It opens at the [**Library**](../screens/settings.md#library) tab.
2. In the **CCLI license** box, type the number only, such as 123456.
3. Saving changes the copyright line in every Service, on every computer that uses this Library. Click **Save**.

## Result

The copyright line on your songs ends with your license number. Songs marked **Public Domain** have no line, and that's every song in the sample Library.

## Change the wording of the line

You may want this if your license asks for other words. The wording is the same for all songs. The parts in double braces are *tokens*: each slide shows the real words there.

1. On the **Library** tab in **Settings**, click in the **Copyright format** box.
2. Change the words between the tokens, or delete a token you don't want.
3. To add a token, type it exactly as it is in the table below, with the braces.
4. Click **Save**. This changes every song, in every Service.

To get the first wording back, click **Reset to default**, then **Save**.

| Token | What the slide shows |
|---|---|
| `{{show.title}}` | The song's title |
| `{{show.authors}}` | Who wrote it |
| `{{show.copyright}}` | The year and the owner, such as "2024 Sample Music" |
| `{{show.ccli}}` | The CCLI number of the song |
| `{{church.ccliLicense}}` | Your church's license number |

## Tips

- The license number is the same in every Service, so it isn't one of the [Variables](../prepare/fill-in-variables.md) you fill in each week.
- You can put the number on any slide, such as the last one. In the Show Editor, [insert the token](../shows/insert-tokens.md) **Church CCLI license**.

## If something goes wrong

- *A song has no copyright line.* Its Template needs a [copyright box](../templates/copyright-box.md), and the song must not be **Public Domain**.
- *The line has gaps.* [Fill in the song's authors and copyright](../shows/song-details.md).
- *The line shows a token in braces.* It's probably misspelled in **Copyright format**. Compare it with the table.
- *The longer line doesn't fit.* Make the [copyright box](../templates/copyright-box.md) larger, or its text smaller.
