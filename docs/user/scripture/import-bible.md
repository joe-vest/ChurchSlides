---
id: import-bible
title: Import a Bible
summary: Add a Bible translation from a Zefania XML file and give it a name and abbreviation.
type: task
index: ["Bible: importing", "Bible: name and abbreviation", "Bible: adding a translation", Import…, Zefania XML, "translation: adding", "This file isn't a Zefania XML Bible", "KJV, ESV and other translations", "abbreviation: on the reference line"]
see-also: [add-scripture-reading, scripture-slides, insert-scripture-into-show, scripture-references, file-locations]
covers: [SCR-001, SCR-003, SCR-004]
---

ChurchSlides makes Scripture slides from a Bible in your Library. You import each translation once, and every computer that uses the Library has it.

## Before you start

- You need the translation as a *Zefania XML* file, a common format for Bible programs. Its name ends in ".xml". ChurchSlides comes without a full Bible.
- Check that your church may show the translation. Many newer ones are under copyright.

## Steps

1. On [Home](../screens/home.md), click **Settings**.
2. In [Settings](../screens/settings.md#bibles), click the **Bibles** tab.
3. Click **Import…**. Windows asks for a file.
4. Choose the XML file and confirm. A small window shows the name from the file.
5. Change the name if you like. This is what you choose from when you add a reading.
6. Check the abbreviation, such as "KJV". It shows on the slides, as in "John 3:16 (KJV)". It can have at most 10 characters.
7. Click **Import**.

## Result

The Bible is in the list. It's saved at once, so you don't need to click **Save**. You can now [add a Scripture reading](../prepare/add-scripture-reading.md).

## Change the name or abbreviation

1. In **Settings ▸ Bibles**, click the Bible.
2. Click **Edit…**.
3. Change the name or the abbreviation, then click **Save**.

Slides you already made keep the old abbreviation. To change them, click the reading in the Service Editor, then click **Regenerate**.

## Tips

- ChurchSlides copies the file into the Library. You can move or delete the one you chose.
- You can import as many translations as you like, and choose one for each reading.
- There's no button to remove a Bible. One you don't use does no harm.

## If something goes wrong

- *"This file isn't a Zefania XML Bible…"* The file is in another format, or it's damaged. Nothing was imported. Look for the same translation as Zefania XML.
- *"Bible: the abbreviation can be at most 10 characters."* Click **Import…** again and type a shorter one.
- *A book is missing.* ChurchSlides reads the 66 books from Genesis to Revelation. It leaves out others, such as Tobit. If one of the 66 is missing, the file doesn't have it.
