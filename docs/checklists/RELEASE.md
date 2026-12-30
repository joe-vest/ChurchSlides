# Release checklist

Manual checks for a release. They cover what the automated tests can't: what things look like, how they feel, the installer, real displays and sound, and two PCs sharing a Library through Google Drive. Tick each line or note what was wrong.

- **Every release:** parts 1 and 2 (about an hour), on the development PC.
- **First use at church, and after any release that changes rendering, audio, startup or packaging:** part 3 too, on the church PC with the projector.
- **A change to one area:** that area's line in part 2, plus the detailed checklist for the chunk that built it in `docs/archive/checklists/Cx.y.md` if you want more depth. A new chunk adds its own lines here.

Logs are in `%LOCALAPPDATA%\ChurchSlides\logs\app.log`. The lines that matter start with **Startup**, **Presenting**, **Pre-render**, **Output swap** (only swaps over 100 ms) and **Timer redraw** (only over 10 ms).

Version: ____ Date: ____ PC: ____

## 1. Build and install

- [ ] `./scripts/check.ps1` passes. `./scripts/publish.ps1` prints the folder, zip and setup sizes. The version in `Directory.Build.props` is the new one.
- [ ] **Fresh install** with the setup file on a PC with no .NET and the network off: no admin prompt; Start menu entry; the app starts. Settings ▸ This computer and the log's first line show the new version.
- [ ] **Update** over the previous version: setup asks you to close a running ChurchSlides and doesn't close it itself; afterwards settings, the Library and drafts are all still there.
- [ ] **Zip route:** follow `Read me first.txt` (Unblock, Extract All, the folder, a shortcut); the app starts.
- [ ] **Uninstall:** the program folder and Start menu entry are gone; `%LOCALAPPDATA%\ChurchSlides` and the Library stay.
- [ ] A second start brings the running copy to the front, with no second window.

## 2. Regression pass on the sample Library

Start with **Create sample Library** into an empty folder (rename `settings.json` first to get the offer, and put it back afterwards).

**Present (LIVE, AS-02)**
- [ ] No Output at startup (the notice shows if there's no second display); **Go Live** or **Rehearse** opens it full screen on the second display (or in a window), and stopping closes it. Clicking a slide before then only selects it.
- [ ] Next, Previous, ◀◀ ▶▶, a slide click and an item header click all work, cross Show boundaries, pass over Skipped slides (Amazing Grace, Verse 3), and stop at the ends. Keyboard and clicker work from Home and from the Output.
- [ ] Black, Clear and Logo toggle and stay on while you navigate. Crossfades look smooth; Cut (Settings ▸ Library) appears at once.
- [ ] Right-click a slide ▸ **Edit…** opens it in the Show Editor; **Skip** / **Include** greys the row at once (LIVE-042, LIVE-043). On a slide of the Scripture reading, **Skip** is gray and pointing at it shows why.
- [ ] Edit a Show used by the presented Service and save: the Output updates and the position is kept (LIVE-040).
- [ ] The first click on the lit Go Live shows "Click again to end Live"; a second click ends it. Closing while Live asks first (MODE-006, MODE-007).

**Edit Shows (SLD, SHOW)**
- [ ] Show Editor: type, bold, italic, underline, font, size (A▲ A▼), color, lists and indent, Shift+Enter, Insert ▸ Variable and Timer chips, paste from Word (only bold and italic kept). The canvas matches the Output.
- [ ] Undo and redo across typing and slide moves. Close with changes asks Save / Discard / Cancel.
- [ ] Add picture…, move, resize, Fit, Delete box (SLD-030). Slide background override. Right-click ▸ Title color applies to every slide with that title (SHOW-009).
- [ ] Details: Tags (add, suggestions, remove), CCLI number, copyright (CAT-008).
- [ ] Audio tab: attach an MP3, waveform and ruler appear, tap Cues with Space while playing, drag a Cue and a trim marker, Volume slider (AUD-008..012, AUD-023). Rename the MP3 in the Library's `media/audio` folder: "Audio file missing" shows; rename it back and click the Show Editor: the notice goes and **Play** works (SAFE-006).
- [ ] 📖 Insert Scripture makes slides in the Show (SCR-022).
- [ ] Slide list buttons: two even rows (+ ⧉ 📖 🗑, then ▲ ▼); with no Bible, 🗑 sits third and the buttons keep their size. With the scroll bar showing, the gap left of a thumbnail matches the gap right of it (C11.3a, SHOW-001).
- [ ] Undo, Redo and Save sit at the right end of the tab row in the Show Editor and the Service Editor, and in the Background row of the Template Editor; no editor repeats its title under the title bar. The Show Editor's notice line appears under the tabs only when there is a notice (draft restored, changed elsewhere) (C11.3a).
- [ ] Insert ▾ still opens with no cursor in a Text Box (click outside every box, or select a picture), but every entry is greyed (C11.3a, SLD-027).
- [ ] The toolbar symbols read as Word's: Bullets, Numbering, Clear formatting, and the Align, Vertical and Line spacing buttons; each tooltip names it (C11.3b).
- [ ] Align, Vertical and Line spacing: the button shows the icon in effect; the list starts with "Template (…)" naming the Template's value, the current entry checked. In the Template Editor the three sit in one row with no Template entry (C11.3b, SLD-023).
- [ ] **Slide** at the right of the Show Editor's toolbar opens and closes the Slide pane (Slide title, Template, Background); the slide grows into the room. A new Show Editor opens the pane the way the last one was left, also after a restart (C11.3b, LIB-008).
- [ ] Moving and resizing feel standard in the Show Editor and the Template Editor: drag a box's frame (the edge, four-way arrow) to move it, any of the eight handles to resize it; the outline and handles follow the mouse and, in the Show Editor, the words of the box being typed in follow too. Esc during a drag puts the box back. A picture's outline follows and the picture jumps on drop; Shift on a picture's corner keeps its shape (C11.3c, SLD-032).
- [ ] A click on a Text Box's frame selects the box (solid outline, eight handles, no cursor) and the toolbar formats all its text; a click inside puts the cursor in the text (C11.3c).
- [ ] Moving or resizing a box that follows the Template asks "Detach this box from the Template?": **Detach** moves it and shows the Detached badge, one Undo puts it back; **Cancel** puts it back unchanged (C11.3c, TPL-023).
- [ ] Delete deletes a box selected by its frame, or a selected picture; with the cursor in text it deletes text. In the Template Editor it removes the selected box unless a text field has the cursor (C11.3c).
- [ ] Right-click a box's frame or a picture in the Show Editor: Delete box, then Detach or Reattach. Right-click in the text being typed: Cut, Copy, Paste, then the same box entries. Template Editor: right-click a box on the canvas or in the Boxes list for Rename…, Remove and Copyright box (a check mark on the copyright box). Add Text Box and Add picture… are symbols on the toolbar; Add box and Add picture… at the top of the Boxes list (C11.3c).
- [ ] The guide (F1 in each editor) matches the windows: the pictures of the Show Editor, Service Editor and Template Editor, the Slide pane, the symbol buttons named by their tips, and the right-click menus of boxes (C11.3d, HLP-001).

**Catalog (CAT, IMP)**
- [ ] Search by title and by lyric (title hits first), Kind, Category and Tag filters. Sort by each column header (Last used and Times used fill in after a moment; never-used Shows always below) (CAT-009).
- [ ] New, rename, duplicate, delete a Show; Categories window.
- [ ] **New Show from text…** with a SongSelect copy: titles, slides and the CCLI footer come out right (IMP-003).
- [ ] **Import from FreeShow…** on a FreeShow folder: flags, filter, **Select all**, a small batch imports with title colors and Tags; running it again skips them (IMP-001).

**Services (SVC, VAR, SCR)**
- [ ] New Service from **Sunday Morning**: Placeholders fill through the locked search, **New Show for this Service** fills one with a blank Show, Clear to Placeholder works (SVC-030..036).
- [ ] Variables tab: fill preacher and sermon title, a Long text value with line breaks; the slides show them (VAR-007..010).
- [ ] Edit slides… on a song makes it "For this Service only"; the Catalog's Show is unchanged (AS-06).
- [ ] Scripture: fill "Scripture reading" with `Rom 8:28-39`: slides split to fit, labelled with their verses; change the reference: it warns before replacing hand edits (SCR-017..021). Type `Jhon 3:16` and save: the old slides stay and **Check** names the reading (CHK-001).
- [ ] Save as Service Template, then a new Service from it.

**Templates and Settings (TPL, LIB)**
- [ ] Template Editor: change a box's position, font, shadow and outline (SLD-025, SLD-025a); every slide using it changes on its next display; a box moved on a slide keeps its place (AS-05). Selecting **Copyright box** for a box slides use asks first, and Cancel clears the check box again (CCLI-004). A font not installed shows "⚠ Not installed on this computer".
- [ ] Settings ▸ Library: canvas aspect, logo, copyright format, Standard fonts (font menus list them first), CCLI report CSV. Settings ▸ Variables, Timers, Bibles (Import…). Settings ▸ This computer: Output display, phone remote.
- [ ] Settings ▸ Library ▸ Unused media **Clean up…**: lists only unused files; moving one puts it in the Recycle Bin (LIB-012).

**Timers, Actions, audio (TMR, ACT, AUD)**
- [ ] Present the sample's **Service countdown** (AS-04): slides advance every 8 s and loop, the countdown counts without flicker and turns to its warning color, the pending line counts down beside ♪, and the Service moves on when the Timer expires.
- [ ] A song with audio: Play at its first slide, Cues move slides, Next mid-song doesn't stop the music (AS-03); moving to another Show by hand fades it out (DEC-020, AUD-022); Stop fades.

**Projectors (PRJ)**
- [ ] With no port chosen, Settings ▸ Projectors says "Not set up" twice, and the app starts and closes as before (C11.5a, PRJ-001).
- [ ] With the old ProjectorController in Debug mode as a projector on the other end of a serial line: the state is right with it answering, echoing (Off) and closed (Problem, then back by itself when it opens again). **Test** blanks it for 3 seconds. Swapping the two ports and saving keeps both connected (C11.5a, PRJ-001, PRJ-002).
- [ ] With an adapter switched off or unplugged: Settings, Home and closing the app never freeze (C11.5a, PRJ-005).
- [ ] With no port chosen, Home has no **Projectors** button. With one, the panel opens under it, its buttons are readable, and after a click in it the arrow keys still move the slides (C11.5b, PRJ-001, PRJ-002).
- [ ] Against the Debug mode projector: **Turn on**, **Turn off** (two clicks), **Blank** and **Show picture**; **Black** on, off and on quickly ends blank, and off ends with the picture; closing the app with **Black** on leaves the picture showing (C11.5b, PRJ-002 to PRJ-004).
- [ ] The development-PC baseline (`CHURCHSLIDES_BASELINE`) or the **Presenting** line with both projectors connected, against without: slide change ____ / ____ ms, working set ____ / ____ MB (C11.5b, PLT-005, PLT-006).

**Check, CCLI, remote, recovery (CHK, CCLI, REM, SAFE)**
- [ ] **Check** on Home finds nothing in the sample's two Services, apart from the second display. Rename a picture in `media/images` and add a Placeholder to the Service: both are listed; a row click opens the place; × dismisses; Show again brings it back (CHK-001..004).
- [ ] Rehearse writes no CCLI log; Go Live writes one (`logs/ccli/` in the Library); the CSV lists only reportable songs (AS-07, CCLI-010, CCLI-020).
- [ ] Phone remote: the QR code opens the page on a phone on the same Wi-Fi; Next, Previous, Black, Clear, Logo work; the Slides tab lists the Shows, and tapping a card goes there (REM).
- [ ] App password (Settings ▸ This computer): with one set, `curl -u ":password" http://<this PC>:8088/api/app/state` from another computer answers with the slides, and `-X POST …/api/app/next` moves the slide; with the field empty both answer 401. Phones stay connected after the password changes (C11.4a, REM-012, REM-013).
- [ ] Pictures for programs: with an `item` and `slide` from `/api/app/slides`, `curl -u ":password" -o slide.jpg http://<this PC>:8088/api/app/slides/<item>/<slide>/medium.jpg` saves a picture of that slide (C11.4b, REM-014).
- [ ] End the app with Task Manager while presenting, then start it: the Service reopens with the slide selected and nothing on the Output. Leave a Show Editor with unsaved changes and kill it: Home says drafts are waiting and the editor offers the draft (SAFE-004, SAFE-005). Esc on that question keeps the draft: the changes are there (SAFE-001).
- [ ] Copy a Show's file in the Library folder (a duplicate Id): **Library problems (1)** appears, with Show in folder (LIB-009).
- [ ] Two PCs, one Drive Library: save the same Show on both; the second refuses and offers Reload or Save as copy (AS-08). (Only when storage or editing changed.)

**Help (HLP)**
- [ ] **Help** on Home opens Help home in the default browser; the header shows this version; sidebar, Contents, Index and Previous / Next work; typing in the search box (for example "show ed") lists matching topics, and Enter opens the first (HLP-001).
- [ ] F1 on each screen opens its page: Home, Output, Catalog, Categories, Services, Templates, Settings, Show Editor, Service Editor, Template Editor, New Show from text, Import from FreeShow, Insert Scripture, Clean up unused media, Phone Remote, and the Library prompt at first start. On a tab (Settings ▸ Bibles, Show Editor ▸ Audio), the browser scrolls to that tab's heading (HLP-002). Do this once on the church PC's browser too.
- [ ] Rename the program's `help` folder: Help and F1 show the message naming the folder and the online copy, and nothing else happens. Rename it back (HLP-003).

## 3. At church, with the projector

Install the release the way the church PC will use it. Write figures next to the items.

- [ ] Restart the PC. Start ChurchSlides (cold), close it, start it again (warm): ____ / ____ s. Copy both **Startup** lines: ____ (several thousand methods compiled means the precompiled code wasn't used on this CPU: report it).
- [ ] The projector shows the desktop until presenting; then the Output is full screen on it, the right size, and Home keeps the focus. Clicker: Next, Previous and its black key.
- [ ] Open this week's Service after Drive has synced: everything is there and **Check** shows nothing missing (AS-01). Any fonts it reports as missing? ____
- [ ] Present it as on a Sunday for 20 minutes (songs with audio, the reading, the sermon slides). Crossfades smooth? ____ Working set in the status bar: ____ MB (under 300, PLT-005). Stop and copy the **Presenting** line: ____
- [ ] With **Cut** for a few slides: each appears at once; the Presenting line's p95 and max under 100 ms: ____ Set Crossfade back.
- [ ] The countdown over crossfades for two minutes: no flicker, jumps or moving text. Any **Timer redraw** lines? ____
- [ ] Shadow and outline look right on the projector. "Pre-render … ms" with them vs without: ____ / ____. Do they lag? ____
- [ ] Fit, Fill and Stretch on a background of another shape than the projector look as named. Thumbnail size about right? ____
- [ ] Song audio: Cues land on time by ear (the output runs about 87 ms early at the church, accepted). If the PC has a second sound output, change the default device mid-song: the sound follows, or stops with "Audio stopped: output device changed", and presenting carries on: ____
- [ ] After a restart, do the first slides or thumbnails take noticeably long the first time? ____
- [ ] Working set after starting: ____ MB; after an hour of editing (open and close Shows and the Service Editor): ____ MB. Still climbing? ____
- [ ] Projectors (close ProjectorController first: only one program can use a port). Settings ▸ Projectors: each shows the right state at start, and the right one goes blank with **Test**. State right after using its own remote, on and off: ____ While cooling down, what does it say? ____ (C11.5a, PRJ-001, PRJ-002)
- [ ] Unplug a projector's adapter during Rehearse: the slides carry on, Home shows ⚠ and a yellow message, and it reconnects when plugged in again: ____ ChurchSlides must not close (C11.5a, PRJ-005).
- [ ] Projectors panel, each projector: seconds from **Turn on** to "On": ____ / ____; from **Turn off** to "Off": ____ / ____. **Black** during Live: seconds to dark ____ and back ____; is the gray glow gone? ____ Is a blank still there after turning it off and on? ____ (C11.5b, PRJ-002, PRJ-003)
- [ ] Phone remote on the church Wi-Fi (the first-time firewall prompt: allow on private networks).
- [ ] Rehearse, then Go Live part way: one CCLI log; stop and Go Live again: still one (AS-07).

Notes: ____
