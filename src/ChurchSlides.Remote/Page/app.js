// ChurchSlides phone remote: the Controls screen (C8.1a) and the Slides screen (C8.1b). Plain script, no framework.
"use strict";

const $ = id => document.getElementById(id);
let connected = false;
let state = { open: false };
let outline = { items: [] };
let tab = "controls";
let chosen = null;     // the Service entry the user picked on the Slides screen; null follows the current Show
let built = null;      // what the cards were last built from, so a state change only moves the highlight
let lastCurrent = null;

function post(path, body) {
  const headers = { "X-ChurchSlides": "1" };
  if (body) headers["Content-Type"] = "application/json";
  fetch(path, { method: "POST", headers, body: body && JSON.stringify(body) }).catch(() => {});
}

function canCommand() { return connected && state.open && state.presenting; }

function send(path) { if (canCommand()) post(path); }

function show(el, visible) { el.hidden = !visible; }

// Decision 5: the picked entry while it can still be chosen, else the current Show, else the first that can be chosen.
function shownEntry(items, chosenItem, currentItem) {
  const choosable = items.filter(i => i.choosable);
  return choosable.find(i => i.item === chosenItem)
    || choosable.find(i => i.item === currentItem)
    || choosable[0]
    || null;
}

function noticeText() { return !state.open ? "No Service open" : !state.presenting ? "Not presenting" : ""; }

function renderControls() {
  const s = state;
  const c = s.current;
  $("show").textContent = s.open && c ? c.show : "";
  $("position").textContent = s.open && c && s.presenting ? `Slide ${c.number} of ${c.count}` : "";
  $("mode").textContent = s.presenting ? (s.mode === "live" ? "Live" : "Rehearse") : "";
  $("mode").className = "mode " + (s.presenting ? s.mode : "");

  const notice = noticeText();
  $("notice").textContent = notice;
  show($("notice"), notice !== "");

  $("title").textContent = c ? c.title : "";
  $("text").textContent = c ? c.text : "";

  const n = s.next;
  show($("next"), !!n);
  if (n) {
    $("next-show").textContent = n.show || "";
    show($("next-show"), !!n.show);
    $("next-title").textContent = n.title;
    $("next-text").textContent = n.text;
  }

  const enabled = canCommand();
  $("previous").disabled = !enabled;
  $("next-button").disabled = !enabled;
  $("screen").disabled = !enabled;
  $("screen").value = s.screen || "normal";
}

function cardFor(entry, slide) {
  const card = document.createElement("button");
  card.type = "button";
  card.className = "card" + (slide.skipped ? " skipped" : "");
  card.dataset.slide = slide.slide;
  if (slide.color) card.style.borderColor = slide.color; // the Slide title color (SHOW-009)
  const head = document.createElement("div");
  head.className = "head";
  const num = document.createElement("span");
  num.className = "num";
  num.textContent = slide.number + ".";
  const title = document.createElement("span");
  title.textContent = slide.title;
  head.append(num, title);
  if (slide.skipped) {
    const tag = document.createElement("span");
    tag.className = "tag";
    tag.textContent = "Skipped";
    head.append(tag);
  }
  const text = document.createElement("div");
  text.className = "text";
  text.textContent = slide.text;
  card.append(head, text);
  card.addEventListener("click", () => {
    if (!canCommand()) return;
    chosen = null; // the Output goes there, so follow it again
    post("/api/goto", { item: entry.item, slide: slide.slide });
  });
  return card;
}

function renderSlides() {
  const current = state.open ? state.current : null;
  if (current && chosen === current.item) chosen = null; // showing the current Show again: follow it from here
  const entry = state.open ? shownEntry(outline.items, chosen, current && current.item) : null;
  $("pick").textContent = entry ? `${entry.number}. ${entry.title} ▾` : "No Shows ▾";
  $("pick").disabled = !state.open || !outline.items.some(i => i.choosable);

  const notice = noticeText();
  $("slides-notice").textContent = notice;
  show($("slides-notice"), notice !== "");

  const cards = $("cards");
  if (built === null || built.outline !== outline || built.entry !== entry) {
    cards.replaceChildren(...(entry ? entry.slides.map(s => cardFor(entry, s)) : []));
    built = { outline, entry };
  }
  cards.classList.toggle("off", !canCommand());
  const projected = state.presenting && current && entry && current.item === entry.item ? current.slide : null;
  for (const card of cards.children) card.classList.toggle("current", card.dataset.slide === projected);

  // Bring the projected card into view when the Output moves, without fighting the user's own scrolling otherwise
  const key = projected && current.item + "/" + projected;
  if (key && key !== lastCurrent && tab === "slides") {
    const card = [...cards.children].find(c => c.dataset.slide === projected);
    if (card) card.scrollIntoView({ block: "nearest" });
  }
  lastCurrent = key;

  const list = $("entries");
  if (!$("picker").hidden) {
    list.replaceChildren(...outline.items.map(i => {
      const li = document.createElement("li");
      const b = document.createElement("button");
      b.type = "button";
      b.disabled = !i.choosable;
      const mark = document.createElement("span");
      mark.className = "mark";
      mark.textContent = current && current.item === i.item ? "▶" : "";
      const label = document.createElement("span");
      label.textContent = `${i.number}. ${i.title}`;
      b.append(mark, label);
      b.addEventListener("click", () => {
        chosen = current && current.item === i.item ? null : i.item; // picking the current Show follows it again
        $("picker").hidden = true;
        render();
      });
      li.append(b);
      return li;
    }));
  }
}

function render() {
  show($("reconnecting"), !connected);
  show($("controls"), tab === "controls");
  show($("slides"), tab === "slides");
  $("tab-controls").classList.toggle("selected", tab === "controls");
  $("tab-slides").classList.toggle("selected", tab === "slides");
  renderControls();
  renderSlides();
}

function connect() {
  const events = new EventSource("/api/events");
  events.addEventListener("open", () => { connected = true; render(); });
  events.addEventListener("state", e => { connected = true; state = JSON.parse(e.data); render(); });
  events.addEventListener("outline", e => { connected = true; outline = JSON.parse(e.data); render(); });
  events.addEventListener("error", () => {
    connected = false;
    render();
    if (events.readyState === EventSource.CLOSED) setTimeout(connect, 3000); // the browser gave up: try again
  });
}

$("previous").addEventListener("click", () => send("/api/previous"));
$("next-button").addEventListener("click", () => send("/api/next"));
$("screen").addEventListener("change", e => send("/api/screen/" + e.target.value));
$("tab-controls").addEventListener("click", () => { tab = "controls"; $("picker").hidden = true; render(); });
$("tab-slides").addEventListener("click", () => {
  if (tab !== "slides") chosen = null; // opening the tab shows the current Show
  tab = "slides";
  lastCurrent = null;
  render();
});
$("pick").addEventListener("click", () => { $("picker").hidden = !$("picker").hidden; render(); });

render();
connect();
