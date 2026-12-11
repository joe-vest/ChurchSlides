---
id: new-show-from-text
title: Make a Show from pasted lyrics
summary: Paste lyrics, including text copied from SongSelect, and get a Song with one slide per verse.
type: task
index: [New Show from text…, "lyrics: pasting", "lyrics: splitting into slides", SongSelect, "song: from pasted lyrics", "hymn: from pasted lyrics", "words: pasting a whole song", Paste the words here, "Slide title: from pasted text", "Paste the words first", "(no text)", "importing: lyrics"]
see-also: [create-show, song-details, arrange-slides, quick-start-new-song, import-freeshow]
covers: [IMP-003]
---

If you have the words of a song, from SongSelect, a document or an email, paste them all at once. ChurchSlides makes a slide for each verse.

## Before you start

- Copy the words: select them, then press <kbd>Ctrl</kbd>+<kbd>C</kbd>.

## Steps

1. On [Home](../screens/home.md), click **Catalog**. The [Catalog](../screens/catalog.md) opens.
2. Click **New Show from text…**.
3. Click in the **Paste the words here** box and press <kbd>Ctrl</kbd>+<kbd>V</kbd>. **Preview** shows the slides you'll get.
4. If the slides aren't right, change the words in the box on the left. [The rules are below](#how-the-words-become-slides), and **Preview** follows as you type.
5. Look at the **Title** box. If it's empty or wrong, type the title.
6. Select **Song** or **Presentation**.
7. Choose a **Category**.
8. Click **Create**. The Show is saved in the Catalog, and the Show Editor opens with its slides.

## Result

The Show is in the Catalog, with a Slide title on each slide that had one. Look through the slides once, because a long verse may [not fit](text-too-long.md).

## How the words become slides

| In the text | What you get |
|---|---|
| An empty line | A new slide |
| A line such as "Verse 1", "Chorus" or "Bridge" at the start of a verse | The Slide title. It isn't shown to the congregation. |
| Any words in square brackets on their own line, such as "[Last time]" | A new slide with that Slide title |
| A verse with no title | The Slide title of the slide before it |
| One line at the top, then an empty line, then a verse with a title | The **Title** of the Show |
| The lines at the end of SongSelect's text, from "CCLI Song #" on | Authors, copyright and CCLI number, on the **Details** tab |

Nothing is repeated for you. If the text has "Chorus" a second time without its words, that slide is empty and **Preview** says "(no text)". Paste the words there too, or delete the line and [duplicate the slide](arrange-slides.md) later.

## Tips

- To split a long verse over two slides, put an empty line in the middle of it. Both slides get the same Slide title.
- The words come in without fonts or colors, so the slides look the way [their Template](../concepts/templates-explained.md) says.
- This works once. If you change the words later, change them [on the slides](edit-slide-text.md).

## If something goes wrong

- *All the words are on one slide.* There are no empty lines between the verses. Add them in the box.
- *Each line is a slide of its own.* There's an empty line after every line, as some web pages do. Delete the extra ones.
- *A title such as "Verse 1 (softly)" is on the slide as words.* ChurchSlides doesn't know it as a title. Put it in square brackets.
- *Create is gray.* Point at it to see why. "Paste the words first." means that there are no slides yet, and "Type a title for the Show." that **Title** is empty.
