---
id: wrong-font
title: The font looks different on the church computer
summary: Make slides look the same on every computer when a font is missing on one of them.
type: troubleshooting
index: ["font: looks different", "font: missing", "font: installing", "isn't installed on this computer", "not installed on this computer", "letters: look different", "church computer: wrong font"]
see-also: [fonts, create-template, edit-slide-text, text-cut-off, check-the-service]
covers: [SLD-021, SLD-021d, SLD-021e]
---

## What you see

The slides look right at home, but at church the letters have another shape. Lines may break in other places, or the words may not fit. You may also see one of these:

- In the Check panel, a warning such as "Font Garamond isn't installed on this computer, so its text will look different here…".
- In a font list, "(not installed on this computer)" after a font's name.
- In the Template Editor, "⚠ Not installed on this computer" by the font.

## Why it happens

Fonts belong to Windows, not to your Library. A slide holds only the *name* of its font. If a computer doesn't have that font, Windows uses another one.

## Fix

Install the font on the computer where the slides look wrong. If you can't, [use another font](#use-another-font-instead).

1. On [Home](../screens/home.md), choose the Service and click **Check**. The warning names the missing font.
2. Copy the font's file to this computer. Check first that the font's license lets you use it there.
3. Right-click the file and choose "Install for all users". Windows may ask for an administrator.
4. Close ChurchSlides and open it again. It finds new fonts only when it starts.
5. Click **Check** again. The warning is gone.

## Use another font instead

1. Open the slides' Template in the [Template Editor](../screens/template-editor.md), and click the box with the text.
2. Choose another **Font**. This changes every slide that uses the Template, in every Service. Click **Save**.
3. On Home, click **Check**. If the font is still named, some words have it as their own formatting.
4. Click the warning to open the slide. Select the words, choose another **Font** and click **Save**.

## So it doesn't happen again

- Put your church's fonts under **Standard fonts** in [**Settings ▸ Library**](../screens/settings.md#library). They come first in every font list, and a computer that lacks one says so. See [Choose fonts that work on every computer](../shows/fonts.md).
- Click **Check** on the church computer before the service. The check at home can't see which fonts the church computer has.
