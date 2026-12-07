// ChurchSlides phone remote: the Controls screen (C8.1a). Plain script, no framework.
"use strict";

const $ = id => document.getElementById(id);
let connected = false;
let state = { open: false };

function send(path) {
  if (!connected || !state.presenting) return;
  fetch(path, { method: "POST", headers: { "X-ChurchSlides": "1" } }).catch(() => {});
}

function show(el, visible) { el.hidden = !visible; }

function render() {
  const s = state;
  const c = s.current;
  $("show").textContent = s.open && c ? c.show : "";
  $("position").textContent = s.open && c && s.presenting ? `Slide ${c.number} of ${c.count}` : "";
  $("mode").textContent = s.presenting ? (s.mode === "live" ? "Live" : "Rehearse") : "";
  $("mode").className = "mode " + (s.presenting ? s.mode : "");

  const notice = !s.open ? "No Service open" : !s.presenting ? "Not presenting" : "";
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

  const enabled = connected && s.open && s.presenting;
  $("previous").disabled = !enabled;
  $("next-button").disabled = !enabled;
  $("screen").disabled = !enabled;
  $("screen").value = s.screen || "normal";
  show($("reconnecting"), !connected);
}

function connect() {
  const events = new EventSource("/api/events");
  events.addEventListener("open", () => { connected = true; render(); });
  events.addEventListener("state", e => { connected = true; state = JSON.parse(e.data); render(); });
  events.addEventListener("error", () => {
    connected = false;
    render();
    if (events.readyState === EventSource.CLOSED) setTimeout(connect, 3000); // the browser gave up: try again
  });
}

$("previous").addEventListener("click", () => send("/api/previous"));
$("next-button").addEventListener("click", () => send("/api/next"));
$("screen").addEventListener("change", e => send("/api/screen/" + e.target.value));

render();
connect();
