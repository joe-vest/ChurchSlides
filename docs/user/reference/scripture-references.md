---
id: scripture-references
title: Scripture references you can type
summary: The forms of Bible reference ChurchSlides understands, with examples.
type: reference
index: ["Reference: forms", "Bible reference: typing", "verses: range", "chapters: range", "book names: short forms", abbreviations, semicolon, comma, "No book called", "could be", "This Bible has no", "has no verse 0", "ends before it starts", "isn't in this Bible", "can't be part of a reference", "Expected a number"]
see-also: [add-scripture-reading, insert-scripture-into-show, scripture-slides, import-bible]
covers: [SCR-006, SCR-020]
---

You type a reference in the **Reference** box of a [Scripture reading](../prepare/add-scripture-reading.md), or when you [insert Scripture into a Show](../shows/insert-scripture-into-show.md). This page lists what you can type there.

## Forms you can type

| You want | Type | You get |
|---|---|---|
| One verse | `John 3:16` | John 3:16 |
| Several verses | `Jn 3:16-18` | John 3:16 to 18 |
| Verses into the next chapter | `John 3:16-4:2` | John 3:16 to 4:2 |
| A whole chapter | `Ps 23` | All of Psalm 23 |
| Several whole chapters | `Ps 23-24` | Psalms 23 and 24 |
| A book with a number | `1 Cor 13:4-7` | 1 Corinthians 13:4 to 7 |
| Parts of one chapter | `Rom 8:28,31-39` | Romans 8:28, then 8:31 to 39 |
| A verse after a range | `John 3:16-4:2,5` | John 3:16 to 4:2, then 4:5 |
| A verse in a book with one chapter | `Jude 3` | Jude, verse 3 |
| Two places | `John 3:16; Rom 5:8` | John 3:16, then Romans 5:8 |
| Two places in one book | `John 3:16; 4:2` | John 3:16, then John 4:2 |

## The rules

- *A semicolon starts a new slide.* Each place you separate with ";" begins on a slide of its own, so each slide's reference line names one place.
- *A comma stays in the same place.* After a comma, a number on its own is a verse if the part before it had verses, or a chapter if it didn't.
- *After a semicolon, the book can be left out.* `John 3:16; 4:2` stays in John, and starts with a chapter.
- *A book with one chapter takes verses.* `Jude 3` is verse 3, and `Obad 1-4` is verses 1 to 4.
- *Spaces, dots and capital letters don't matter.* `1cor 13:4`, `1 Cor. 13:4` and `1 COR 13:4` are the same.
- *A number before a book can be a digit or Roman.* `2 Tim`, `2Tim` and `II Tim` are the same.
- *A dash can be short or long.* `Rom 8:28-39` and `Rom 8:28–39` are the same.
- *A verse that comes twice is shown once.*

## Book names

ChurchSlides knows the full English name of every book and its usual short forms. It also knows the names in your Bible's own file, so a Bible in another language works with its own names.

| Kind of name | Examples |
|---|---|
| The full name | `Genesis`, `Song of Solomon`, `Song of Songs`, `Revelation` |
| A usual short form | `Gen`, `Ex`, `Ps`, `Isa`, `Mt`, `Mk`, `Lk`, `Jn`, `Rom`, `Heb`, `Rev` |
| The start of the full name, 3 letters or more | `Deuter`, `Philipp`, `Lament` |

If the start fits more than one book, ChurchSlides names them. For example, it says "'Jo' could be Joshua, Job, Joel, Jonah or John." The short forms always win: `Phil` is Philippians, and `Jud` is Jude.

## If ChurchSlides can't read it

ChurchSlides says what's wrong, in red text under the **Reference** box. In a Service, the old slides stay until the reference is right. With two places or more, the message starts with the one that's wrong, such as "In 'Rom 5:80': …".

| The red text says | What to do |
|---|---|
| "No book called '…'." | Check the spelling, or type the full name |
| "'…' could be …" | Type more of the name, or a short form from the table above |
| "This Bible has no …" | The Bible has only part of the books, such as only the New Testament. Choose another Bible. |
| "… has 150 chapters.", "… has 31 verses." or "… has no chapter …" | The chapter or verse isn't in the book. Check the number. |
| "… has no verse 0." | Verses start at 1 |
| "… isn't in this Bible." | This Bible leaves those verses out. Choose another Bible, or other verses. |
| "The range … ends before it starts." | Put the smaller number first, such as `8:28-39` |
| "'…' can't be part of a reference." | Take out the sign it names. Use only digits, ":", "-", "," and ";". |
| "Expected a number after '…'.", or a verse or chapter number | A number is missing, for example after a ":" |
| "Expected ',' or ';' after '…'." | Two parts need a comma or a semicolon between them |
| "Start with a book name, such as John 3:16." | The book name is missing. Put it first. |
| "Expected a reference after ';'." | Delete the ";" at the end, or type the place after it |
| "Expected a reference before ';'." | Delete the ";" at the start, or type the place before it |
| "Type a Bible reference such as John 3:16." | The box is empty |
