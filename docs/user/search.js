// ChurchSlides Help search (USER-DOCS-PLAN 6.5, C11.1 decision 13). Reads window.HELP_SEARCH, written by the docs build
// into search-data.js: topics as [path, title, summary], and each word's topics as [topic, weight]. Typed words are
// normalized as the build does (lower case, accents dropped) and match word beginnings; every typed word must match,
// and topics are ranked by the sum of their best weights. Without JavaScript the box stays hidden.
(function () {
  var data = window.HELP_SEARCH, box = document.getElementById("help-search");
  if (!data || !box) return;
  var root = box.getAttribute("data-root") || "";
  var input = box.querySelector("input"), list = box.querySelector("ul");
  var keys = Object.keys(data.words);
  box.hidden = false;

  function normalize(text) {
    return text.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
  }

  function find(query) {
    var typed = normalize(query).split(/[^\p{L}\p{Nd}]+/u).filter(function (w) { return w.length > 0; });
    var scores = null;
    typed.forEach(function (word) {
      var best = {};
      keys.forEach(function (key) {
        if (key.lastIndexOf(word, 0) !== 0) return;
        data.words[key].forEach(function (hit) { best[hit[0]] = Math.max(best[hit[0]] || 0, hit[1]); });
      });
      if (scores === null) { scores = best; return; }
      var both = {};
      for (var t in scores) if (best[t]) both[t] = scores[t] + best[t];
      scores = both;
    });
    if (scores === null) return [];
    return Object.keys(scores).map(Number)
      .sort(function (a, b) { return scores[b] - scores[a] || a - b; })
      .slice(0, 10);
  }

  function show() {
    list.innerHTML = "";
    find(input.value).forEach(function (t) {
      var topic = data.topics[t], item = document.createElement("li"), link = document.createElement("a"), summary = document.createElement("span");
      link.href = root + topic[0] + ".html";
      link.textContent = topic[1];
      summary.textContent = topic[2];
      item.appendChild(link);
      item.appendChild(summary);
      list.appendChild(item);
    });
  }

  input.addEventListener("input", show);
  input.addEventListener("keydown", function (e) {
    if (e.key === "Enter") {
      var first = list.querySelector("a");
      if (first) window.location.href = first.href;
    } else if (e.key === "Escape") {
      input.value = "";
      show();
    }
  });
})();
