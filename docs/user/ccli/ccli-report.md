---
id: ccli-report
title: Make your CCLI report
summary: Export the songs you used in a date range as a file for your CCLI report, and see what gets logged.
type: task
index: [CCLI report, "Export CSV…", CSV, Excel, spreadsheet, reporting songs, "CCLI log: what gets logged", "CCLI log: removing", "Go Live: by mistake", "song: missing from the CCLI report", "Uses: in the CCLI report", "From and To: CCLI report", song usage]
see-also: [song-details, rehearse-and-live, ccli-setup, find-show, start-and-stop-presenting]
covers: [CCLI-010, CCLI-011, CCLI-012, CCLI-013, CCLI-014, CCLI-015, CCLI-020, CCLI-024, CAT-009]
---

When CCLI asks which songs your church used, let ChurchSlides make the list. It has been logging the songs each time you [went Live](../concepts/rehearse-and-live.md).

## Steps

1. On [Home](../screens/home.md), click **Settings**. It opens at the [**Library**](../screens/settings.md#library) tab.
2. Beside **CCLI report**, choose the first date in **From** and the last date in **To**. Both days count. At first they say January 1 and today.
3. Click **Export CSV…**. Windows asks where to save the file.
4. Choose a folder, such as Documents, and click "Save".
5. In File Explorer, double-click the file. It opens in Excel or another spreadsheet program.
6. Use the list to fill in your report to CCLI. ChurchSlides doesn't send anything itself.

## Result

You have a file with one row for each song, sorted by title. It has four columns: "CCLI Song Number", "Title", "Authors" and "Uses". "Uses" is the number of Services the song was in, not the number of slides.

## What gets logged

- **Go Live** logs every song in the Service, even one you don't show. **Rehearse** logs nothing.
- The report has only songs with a CCLI number that aren't marked **Public Domain**. In the sample "Sunday Service", that's "Morning Light" and "River of Grace", but not "Amazing Grace".
- The date is the Service's date, not the day you presented it.
- If you change a song while you're Live, the log follows. Going Live again updates that log, so nothing counts twice.
- Deleting a Show or a Service doesn't change the report.

The same logs fill the columns "Last used" and "Times used" in the [Catalog](../shows/find-show.md), for Presentations too.

## Remove a log made by mistake

You only need this if you went Live with a Service you'll never use. Stop presenting first. The songs then no longer count for that Service, on any computer.

1. In **Settings ▸ This computer**, read where your **Library folder** is.
2. In File Explorer, open that folder, then "logs", then "ccli". There's one file for each Service.
3. Click "Date modified" to sort the files, so that the latest log is first.
4. Right-click the file ▸ "Open with" ▸ "Notepad". Check the name after "serviceName", then close Notepad.
5. If it's the right Service, delete the file.

## If something goes wrong

- *A song isn't in the report.* Look at its [song details](../shows/song-details.md). The log keeps the details the song had then, so fix them and go Live with that Service again.
- *The report is empty.* No Service in those dates went Live, or its songs have no CCLI number. Check **From** and **To**.
- *Export CSV… is gray.* The date in **From** is after the one in **To**.
- *"The CCLI report can't be saved".* The file may be open in Excel. Close it there and export again.
- *A song you sang without adding it to the Service isn't there.* ChurchSlides can't know about it. Add it to your report to CCLI yourself.
