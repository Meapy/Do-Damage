// The wiki's live parts (tools/wiki_site.py builds the pages): the search beside every page over
// window.WIKI_INDEX (loaded by palette.js the first time someone searches), the boxes that filter a
// list, the page list folding on phones, and "On this page" following the reader.
(function () {
  "use strict";

  var nav = document.querySelector(".dw-nav");
  var narrow = matchMedia("(max-width: 900px)");
  function fold() { if (nav) nav.open = !narrow.matches; }
  fold();
  if (narrow.addEventListener) narrow.addEventListener("change", fold);

  // --- Search ---------------------------------------------------------------------------------
  var index = window.WIKI_INDEX || null;
  var waiting = [];
  // the index's links are from the wiki's root; pages in dungeons/, classes/ and equipment/ are a folder down
  var root = /\/wiki\/(?:dungeons|classes|equipment)\//.test(location.pathname) ? "../" : "";
  function need() {
    if (index) return;
    var got = function (all) { index = all; waiting.forEach(function (f) { f(); }); waiting = []; };
    if (window.ddWikiIndex) { window.ddWikiIndex(got); return; }
    var s = document.createElement("script");  // palette.js didn't load: fetch it here
    s.src = root + "search-index.js";
    s.onload = function () { got(window.WIKI_INDEX || []); };
    document.head.appendChild(s);
  }

  // words that say nothing about what's wanted ("how do I get potions" looks for "potions")
  var STOP = " a an and are can do does for from get how i in is it me my of on or the to what where which who why with you your ";
  function words(q) {
    return q.toLowerCase().replace(/[^\w\s'-]+/g, " ").split(/\s+/).filter(function (w) {
      return (w.length > 1 || /\d/.test(w)) && STOP.indexOf(" " + w + " ") < 0;
    });
  }
  // "potions" finds "potion", "dungeons" finds "dungeon"
  function stem(w) { return w.length > 4 && /s$/.test(w) && !/ss$/.test(w) ? w.replace(/(es|s)$/, "") : w; }

  function score(entry, terms) {
    var head = entry.h.toLowerCase(), page = entry.p.toLowerCase(), text = entry.t.toLowerCase();
    var total = 0, missed = 0;
    // the words together, as typed, count most
    var phrase = terms.join(" ");
    if (terms.length > 1) {
      if (head.indexOf(phrase) >= 0) total += 20;
      if (text.indexOf(phrase) >= 0) total += 10;
    }
    if (head === phrase) total += 30;
    for (var i = 0; i < terms.length; i++) {
      var t = stem(terms[i]), s = 0;
      if (head.indexOf(t) >= 0) s += head.indexOf(t) === 0 ? 12 : 8;
      if (page.indexOf(t) >= 0) s += 2;
      var at = text.indexOf(t);
      if (at >= 0) s += 3 + Math.min(4, text.split(t).length - 1);
      if (!s) missed++;
      total += s;
    }
    // every word should be found; one missing out of three or more is let off, ranked lower
    if (missed && (terms.length < 3 || missed > 1)) return 0;
    return missed ? total / 2 : total;
  }

  function snippet(text, terms) {
    var low = text.toLowerCase(), at = -1;
    for (var i = 0; i < terms.length && at < 0; i++) at = low.indexOf(stem(terms[i]));
    var start = Math.max(0, at - 50);
    var cut = text.slice(start, start + 150);
    return (start > 0 ? "…" : "") + cut + (start + 150 < text.length ? "…" : "");
  }

  // a span of the text with the words found in <mark>, built as nodes so no text is read as HTML
  function mark(cls, text, terms) {
    var span = document.createElement("span");
    span.className = cls;
    var found = terms.map(stem).sort(function (a, b) { return b.length - a.length; })
      .map(function (t) { return t.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"); });
    var parts = found.length ? text.split(new RegExp("(" + found.join("|") + ")", "i")) : [text];
    parts.forEach(function (part, i) {
      if (!part) return;
      if (i % 2) {
        var m = document.createElement("mark");
        m.textContent = part;
        span.appendChild(m);
      } else {
        span.appendChild(document.createTextNode(part));
      }
    });
    return span;
  }

  function searchBox(input, list) {
    var picked = -1;
    function show() {
      var terms = words(input.value);
      list.innerHTML = "";
      picked = -1;
      if (!terms.length) { list.hidden = true; return; }
      if (!index) {
        waiting.push(show);
        need();
        if (index) return;  // it was loaded already, and show() has run again with it
        var wait = document.createElement("li");
        wait.className = "none";
        wait.textContent = "Loading the search…";
        list.appendChild(wait);
        list.hidden = false;
        return;
      }
      var hits = [];
      index.forEach(function (e) {
        var s = score(e, terms);
        if (s) hits.push({ e: e, s: s });
      });
      hits.sort(function (a, b) { return b.s - a.s; });
      hits = hits.slice(0, 12);
      if (!hits.length) {
        var none = document.createElement("li");
        none.className = "none";
        none.textContent = "Nothing found. Try one word, like a dungeon, item, class or command.";
        list.appendChild(none);
      }
      hits.forEach(function (h) {
        var li = document.createElement("li");
        var a = document.createElement("a");
        a.href = root + h.e.u;
        a.appendChild(mark("r-head", h.e.h, terms));
        a.appendChild(mark("r-page", h.e.p, []));
        a.appendChild(mark("r-text", snippet(h.e.t, terms), terms));
        li.appendChild(a);
        list.appendChild(li);
      });
      list.hidden = false;
    }

    function move(step) {
      var links = list.querySelectorAll("a");
      if (!links.length) return;
      picked = (picked + step + links.length) % links.length;
      links.forEach(function (l, i) { l.classList.toggle("on", i === picked); });
      links[picked].scrollIntoView({ block: "nearest" });
    }

    input.addEventListener("input", show);
    input.addEventListener("focus", function () { need(); if (input.value) show(); });
    input.addEventListener("keydown", function (e) {
      if (e.key === "ArrowDown") { move(1); e.preventDefault(); }
      else if (e.key === "ArrowUp") { move(-1); e.preventDefault(); }
      else if (e.key === "Enter") {
        var links = list.querySelectorAll("a");
        var go = links[picked >= 0 ? picked : 0];
        if (go) location.href = go.href;
      } else if (e.key === "Escape") { input.value = ""; show(); input.blur(); }
    });
    document.addEventListener("click", function (e) {
      if (!list.parentNode.contains(e.target)) list.hidden = true;
    });
    return show;
  }

  var input = document.getElementById("wiki-q");
  var list = document.getElementById("wiki-results");
  if (input && list) {
    var showSide = searchBox(input, list);
    // "/" jumps to the search, as on many sites
    document.addEventListener("keydown", function (e) {
      if (e.key === "/" && !/INPUT|TEXTAREA/.test(document.activeElement.tagName)) {
        input.focus();
        e.preventDefault();
      }
    });
    var q = new URLSearchParams(location.search).get("q");
    if (q) { input.value = q; showSide(); }
  }

  // --- Filters: <input data-filter="selector"> hides what doesn't match, and any group left empty -
  document.querySelectorAll("input[data-filter]").forEach(function (box) {
    var sel = box.getAttribute("data-filter");
    var items = document.querySelectorAll(sel);
    box.addEventListener("input", function () {
      var terms = words(box.value);
      items.forEach(function (el) {
        var hay = el.getAttribute("data-search") || el.textContent.toLowerCase();
        el.hidden = !terms.every(function (t) { return hay.indexOf(t) >= 0; });
      });
      document.querySelectorAll(".dw-prose section").forEach(function (group) {
        if (group.querySelector(sel)) group.hidden = !group.querySelector(sel + ":not([hidden])");
      });
    });
  });

  // --- Copy: <button data-copy="text"> puts it on the clipboard, and says so ----------------------
  document.addEventListener("click", function (e) {
    var b = e.target.closest ? e.target.closest("[data-copy]") : null;
    if (!b || b.disabled) return;
    var text = b.getAttribute("data-copy"), was = b.innerHTML;
    function say(word) {
      b.textContent = word;
      b.disabled = true;
      setTimeout(function () { b.innerHTML = was; b.disabled = false; }, 1400);
    }
    // (no clipboard to write to: the command itself, to copy by hand)
    if (!navigator.clipboard) { window.prompt("Paste this in the game's chat", text); return; }
    navigator.clipboard.writeText(text).then(function () { say("Copied"); }, function () { window.prompt("Paste this in the game's chat", text); });
  });

  // a link to an item opens it
  function openTarget() {
    var id = decodeURIComponent(location.hash.slice(1));
    var el = id && document.getElementById(id);
    if (el && el.tagName === "DETAILS") el.open = true;
  }
  addEventListener("hashchange", openTarget);
  openTarget();

  // --- "On this page": the section being read is marked ------------------------------------------
  var heads = [], byId = {};
  document.querySelectorAll(".dw-toc a[href^='#']").forEach(function (a) {
    var h = document.getElementById(decodeURIComponent(a.getAttribute("href").slice(1)));
    if (h) { byId[h.id] = a; heads.push(h); }
  });
  var lit = null, queued = false;
  function markToc() {
    queued = false;
    var line = innerHeight / 3, now = null;
    for (var i = 0; i < heads.length; i++) {
      if (heads[i].getBoundingClientRect().top <= line) now = heads[i]; else break;
    }
    var a = now ? byId[now.id] : null;
    if (a === lit) return;
    if (lit) lit.removeAttribute("aria-current");
    lit = a;
    if (a) a.setAttribute("aria-current", "true");
  }
  if (heads.length) {
    addEventListener("scroll", function () {
      if (!queued) { queued = true; requestAnimationFrame(markToc); }
    }, { passive: true });
    markToc();
  }
})();
