// The DPS calculator (dps-calculator.html): its numbers are in dps-data.js (tools/wiki_dps.py), its
// rules the game server's (StatsManager), as in tools/wiki_dps.py: change both together.
(function () {
  "use strict";

  // Which shots of a volley hit a monster `dist` tiles away, aimed as well as it can be: a shot hits
  // within half a tile of the monster's middle and starts 0.3 tiles in front of you, so the ones that
  // hit are those within one angle of each other. worth[n] is what shot n does; gives [their worth
  // together, how many]. Shots that weave are taken to fly straight.
  function hits(gap, worth, dist, range) {
    var far = Math.max(0, dist - 0.8), all = [worth.reduce(function (a, b) { return a + b; }, 0), worth.length];
    if (range < far) return [0, 0];
    if (!far) return all;
    var span = 2 * Math.atan(0.5 / far) * 180 / Math.PI, best = [0, 0];
    var at = worth.map(function (_, n) { return (gap * n) % 360; });
    at.forEach(function (from) {
      var sum = 0, count = 0;
      at.forEach(function (a, n) {
        if (((a - from) % 360 + 360) % 360 <= span + 1e-9) { sum += worth[n]; count++; }
      });
      if (sum > best[0]) best = [sum, count];
    });
    return best;
  }

  // Damage a second of weapon w = {k: [[min, max, ignores defense]], v: [volleys, each shot's place in
  // k], gap: degrees between shots, r: rate of fire, d: range} with s = {att, dex, def, dist, damaging,
  // berserk, broken, exposed, curse}.
  function work(w, s) {
    var mult = (0.5 + s.att / 75 * 1.5) * (s.damaging ? 1.25 : 1);
    var rate = (0.0015 + s.dex / 75 * 0.0065) * 1000 * (s.berserk ? 1.25 : 1) * w.r;
    var low = Infinity, high = 0;
    var mean = w.k.map(function (k) {
      var def = (k[2] || s.broken ? 0 : s.def) - (s.exposed ? 20 : 0);
      var last = Math.max(k[0], k[1] - 1), sum = 0;  // the highest roll is one below the item's highest
      for (var roll = k[0]; roll <= last; roll++) {
        var d = Math.floor(roll * mult);
        d = Math.max(d * 0.1, d - def);
        if (s.curse) d *= 1.25;
        d = Math.floor(d);
        sum += d;
        low = Math.min(low, d);
        high = Math.max(high, d);
      }
      return sum / (last - k[0] + 1);
    });
    var volley = 0, hit = 0;
    w.v.forEach(function (v) {  // a weapon whose volleys take turns has more than one
      var h = hits(w.gap, v.map(function (k) { return mean[k]; }), s.dist, w.d);
      volley += h[0] / w.v.length;
      hit += h[1] / w.v.length;
    });
    return { dps: volley * rate, rate: rate, low: low, high: high, shots: w.v[0].length, hit: hit };
  }

  if (typeof module !== "undefined") { module.exports = { work: work }; return; }

  var D = window.DPS_DATA, box = document.getElementById("dps");
  if (!D || !box) return;
  var $ = function (id) { return document.getElementById("dps-" + id); };
  var EFFECTS = ["damaging", "berserk", "broken", "exposed", "curse"];
  var EFFECT_NAMES = { damaging: "Damaging", berserk: "Berserk", broken: "Armor Broken", exposed: "Exposed", curse: "Cursed" };
  var OWN = ["min", "max", "shots", "rate"];
  var GEAR = [["ability", 1], ["armor", 2], ["ring", 3]];
  var GROUPS = { tiered: "Tiered", untiered: "Untiered", set: "Sets", legendary: "Legendary", ethereal: "Ethereal", ascended: "Enthroned" };
  var DEFENSE = 50, DISTANCE = 3, FEW = 10;
  var all = false;

  function el(tag, text, cls) {
    var e = document.createElement(tag);
    if (text !== undefined) e.textContent = text;
    if (cls) e.className = cls;
    return e;
  }
  function option(value, text) {
    var o = el("option", text);
    o.value = value;
    return o;
  }
  // the options of a select, in the groups group(x) names
  function fill(select, first, list, group, make) {
    select.textContent = "";
    first.forEach(function (o) { select.appendChild(o); });
    var at = null, name;
    list.forEach(function (x) {
      var g = group(x);
      if (!at || g !== name) {
        at = document.createElement("optgroup");
        at.label = name = g;
        select.appendChild(at);
      }
      at.appendChild(make(x));
    });
  }
  function whole(n) { return Math.round(n).toLocaleString("en-US"); }
  function signed(n) { return (n < 0 ? "\u2212" : "+") + whole(Math.abs(n)); }
  function by(list, id) { return list.filter(function (x) { return (x.id || x[0]) === id; })[0]; }
  function number(id) {
    var n = parseFloat($(id).value), lo = +$(id).min, hi = +$(id).max;
    return isFinite(n) ? Math.min(hi, Math.max(lo, n)) : lo;
  }

  function classNow() { return by(D.classes, $("class").value) || D.classes[0]; }
  function weaponsNow() { return D.weapons[classNow().slots[0]]; }

  // a class picked: its highest stats, its weapons (its highest tier to start with), and the gear that
  // changes its damage
  function setClass(id) {
    var c = by(D.classes, id) || by(D.classes, "wizard") || D.classes[0];
    $("class").value = c.id;
    $("att").value = c.a;
    $("dex").value = c.x;
    var list = D.weapons[c.slots[0]];
    var tiered = list.filter(function (w) { return w.g === "tiered"; }).reverse();
    var others = list.filter(function (w) { return w.g !== "tiered"; });
    fill($("weapon"), [], tiered.concat(others), function (w) { return GROUPS[w.g] || w.t; },
      function (w) { return option(w.id, w.n + (w.g === "tiered" ? " (" + w.t + ")" : "")); });
    $("weapon").appendChild(option("own", "One that isn't listed\u2026"));
    $("weapon").value = (tiered[0] || list[0]).id;
    GEAR.forEach(function (g) {
      var slot = c.slots[g[1]], kind = $(g[0] + "-kind");
      if (kind) kind.textContent = D.kinds[slot] || kind.textContent;
      fill($(g[0]), [option("", "One that adds neither, or none")], D.gear[slot] || [], function () { return "Changes your damage"; },
        function (i) {
          var what = [];
          if (i[3]) what.push(signed(i[3]) + " Attack");
          if (i[4]) what.push(signed(i[4]) + " Dexterity");
          return option(i[0], i[1] + " (" + what.join(", ") + ")");
        });
    });
  }

  // the target: a dungeon's boss, "" for a monster with DEFENSE, or "any" for one typed in
  function setBoss(id) {
    var b = by(D.bosses, id);
    $("boss").value = b || id === "any" ? id : "";
    if (b) $("def").value = b[3];
    else if (id !== "any") $("def").value = DEFENSE;
  }

  // what's worn besides the weapon: [Attack, Dexterity]
  function worn() {
    var c = classNow(), a = 0, x = 0;
    GEAR.forEach(function (g) {
      var i = by(D.gear[c.slots[g[1]]] || [], $(g[0]).value);
      if (i) { a += i[3]; x += i[4]; }
    });
    return [a, x];
  }

  function setup(w) {
    var g = worn(), s = { att: Math.max(0, number("att") + g[0] + w.a), dex: Math.max(0, number("dex") + g[1] + w.x), def: number("def"), dist: number("dist") };
    EFFECTS.forEach(function (e) { s[e] = $(e).checked; });
    return s;
  }

  // a weapon typed in: all its shots reach and hit
  function own() {
    var lo = Math.floor(number("min")), hi = Math.max(lo, Math.floor(number("max"))), volley = [];
    for (var n = Math.floor(number("shots")); n > 0; n--) volley.push(0);
    return { id: "own", n: "weapon", a: 0, x: 0, r: number("rate") / 100, gap: 0, d: 99, k: [[lo, hi, $("pierce").checked ? 1 : 0]], v: [volley] };
  }

  function time(seconds) {
    var t = Math.round(seconds);
    if (t < 1) return "under a second";
    if (t < 60) return t + (t === 1 ? " second" : " seconds");
    return Math.floor(t / 60) + " min" + (t % 60 ? " " + t % 60 + " s" : "");
  }

  function show() {
    var c = classNow(), w = $("weapon").value === "own" ? own() : by(weaponsNow(), $("weapon").value) || weaponsNow()[0];
    var s = setup(w), r = work(w, s), boss = by(D.bosses, $("boss").value);
    var rows = weaponsNow().map(function (x) { return { w: x, r: work(x, setup(x)) }; });
    rows.sort(function (a, b) { return b.r.dps - a.r.dps; });

    // the form's pictures and notes
    $("class-art").innerHTML = c.s;  // the site's own sprites
    $("weapon-art").innerHTML = w.s || "";
    $("boss-art").innerHTML = boss ? boss[6] : D.monster;
    $("own").hidden = w.id !== "own";
    $("any").hidden = $("boss").value !== "any";
    $("boss-note").textContent = boss ? whole(boss[3]) + " defense, " + whole(boss[4]) + " health" : $("boss").value ? "" : DEFENSE + " defense";
    $("dist-now").textContent = s.dist ? s.dist + (s.dist === 1 ? " tile" : " tiles") : "Right on top of it";
    var changes = [];
    if (number("att") !== c.a || number("dex") !== c.x) changes.push(number("att") + " Attack, " + number("dex") + " Dexterity");
    GEAR.forEach(function (g) {
      var i = by(D.gear[c.slots[g[1]]] || [], $(g[0]).value);
      if (i) changes.push(i[1]);
    });
    if (s.dist !== DISTANCE) changes.push($("dist-now").textContent.toLowerCase() + (s.dist ? " away" : ""));
    EFFECTS.forEach(function (e) { if (s[e]) changes.push(EFFECT_NAMES[e]); });
    $("opt-now").textContent = changes.length ? changes.join(" \u00b7 ") : "stats, other gear, distance, effects";

    // the answer, in words
    $("n").textContent = whole(r.dps);
    var say = $("say");
    say.textContent = "";
    function line() {
      var p = el("p");
      [].forEach.call(arguments, function (x) { p.appendChild(typeof x === "string" ? document.createTextNode(x) : x); });
      say.appendChild(p);
    }
    if (!r.hit) line("The " + w.n + " doesn't reach that far. Stand closer, or pick a weapon with more range.");
    else if (boss) line("You'd beat ", el("b", boss[1]), " alone in about ", el("b", time(boss[4] / r.dps)), ".");
    if (r.hit && r.hit < r.shots) line("Only " + r.hit + " of its " + r.shots + " shots hit from here. Closer in, more do.");
    if (r.hit) {
      var a = work(w, more(s, "att")).dps - r.dps, x = work(w, more(s, "dex")).dps - r.dps;
      line("Each extra point of ", el("b", "Attack"), " adds " + whole(a) + ", and of ", el("b", "Dexterity"), " " + whole(x) + ".");
    }
    if (w.h) {
      var link = el("a", "Where to get the " + w.n);
      link.href = w.h;
      line(link);
    }

    var dl = $("more");
    dl.textContent = "";
    function row(name, value) {
      var d = el("div");
      d.appendChild(el("dt", name));
      d.appendChild(el("dd", value));
      dl.appendChild(d);
    }
    row("Each hit does", r.low === r.high ? whole(r.low) : whole(r.low) + "\u2013" + whole(r.high));
    row("Shots that hit", r.hit + " of " + r.shots);
    row("Times you fire a second", r.rate.toFixed(2));
    row("Attack, gear included", String(s.att));
    row("Dexterity, gear included", String(s.dex));
    row("Monster's defense", String(s.def));
    if (w.id !== "own") row("Weapon's range", +w.d.toFixed(1) + " tiles");
    list(rows, w, r);
  }

  function more(s, stat) {
    var t = {};
    for (var k in s) t[k] = s[k];
    t[stat] += 1;
    return t;
  }

  // every weapon of the class's kind with the same setup; a click uses it
  function list(rows, mine, now) {
    var ol = $("list"), top = rows[0].r.dps || 1;
    ol.textContent = "";
    rows.forEach(function (x, n) {
      var on = x.w.id === mine.id;
      if (!all && n >= FEW && !on) return;
      var li = el("li"), b = el("button"), name = el("span", undefined, "dps-name"), bar = el("i", undefined, "dps-bar");
      b.type = "button";
      b.setAttribute("aria-pressed", String(on));
      b.innerHTML = x.w.s;
      name.appendChild(el("b", x.w.n));
      name.appendChild(el("small", x.w.t));
      b.appendChild(name);
      b.appendChild(el("span", whole(x.r.dps), "dps-num"));
      var pct = now.dps ? Math.round((x.r.dps / now.dps - 1) * 100) : 0;
      b.appendChild(el("span", on ? "yours" : !x.r.hit ? "too far" : pct ? signed(pct) + "%" : "same", "dps-pct" + (on ? "" : pct > 0 ? " up" : pct < 0 ? " down" : "")));
      bar.style.width = x.r.dps / top * 100 + "%";
      b.appendChild(bar);
      b.addEventListener("click", function () {
        $("weapon").value = x.w.id;
        changed();
        var pressed = ol.querySelector('[aria-pressed="true"]');
        if (pressed) pressed.focus({ preventScroll: true });
      });
      li.appendChild(b);
      ol.appendChild(li);
    });
    $("all").hidden = rows.length <= FEW;
    $("all").textContent = all ? "Show fewer" : "Show all " + rows.length + " weapons";
  }

  // --- the setup in the address, after the #, so a link opens it ----------------------------------
  function link() {
    var c = classNow(), p = new URLSearchParams();
    p.set("class", c.id);
    p.set("weapon", $("weapon").value);
    if ($("weapon").value === "own") p.set("own", OWN.map(number).concat($("pierce").checked ? 1 : 0).join("-"));
    if (number("att") !== c.a) p.set("att", number("att"));
    if (number("dex") !== c.x) p.set("dex", number("dex"));
    GEAR.forEach(function (g) { if ($(g[0]).value) p.set(g[0], $(g[0]).value); });
    if ($("boss").value === "any") p.set("def", number("def"));
    else if ($("boss").value) p.set("boss", $("boss").value);
    if (number("dist") !== DISTANCE) p.set("dist", number("dist"));
    var on = EFFECTS.filter(function (e) { return $(e).checked; });
    if (on.length) p.set("with", on.join("-"));
    return "#" + p;
  }

  // the setup of an address's part after the #; nothing in it is the page as it starts
  function read(hash) {
    var p = new URLSearchParams(hash);
    function choose(id) {  // only what's on the list
      var v = p.get(id), s = $(id);
      if (v && [].some.call(s.options, function (o) { return o.value === v; })) s.value = v;
    }
    function type(id, value) {
      $(id).value = value;
      $(id).value = number(id);
    }
    setClass(p.get("class"));
    ["weapon", "ability", "armor", "ring"].forEach(choose);
    ["att", "dex"].forEach(function (k) { if (p.get(k)) type(k, p.get(k)); });
    var mine = (p.get("own") || "").split("-");
    if (mine.length === 5) {
      OWN.forEach(function (k, i) { type(k, mine[i]); });
      $("pierce").checked = mine[4] === "1";
    }
    setBoss(p.get("def") ? "any" : p.get("boss"));
    if (p.get("def")) type("def", p.get("def"));
    type("dist", p.get("dist") || DISTANCE);
    var on = (p.get("with") || "").split("-");
    EFFECTS.forEach(function (e) { $(e).checked = on.indexOf(e) >= 0; });
    show();
  }

  function changed() {
    history.replaceState(null, "", link());
    show();
  }

  // --- the form -----------------------------------------------------------------------------------
  D.classes.slice().sort(function (a, b) { return a.n < b.n ? -1 : 1; }).forEach(function (c) { $("class").appendChild(option(c.id, c.n)); });
  fill($("boss"), [option("", "An average monster"), option("any", "I'll type its defense\u2026")], D.bosses,
    function (b) { return (D.levels[b[5] - 1] || "Other") + " dungeons"; }, function (b) { return option(b[0], b[2] + ": " + b[1]); });

  box.addEventListener("input", function (e) {
    if (!e.target.id) return;
    var id = e.target.id.slice(4);
    if (id === "class") setClass(e.target.value);
    if (id === "boss") setBoss(e.target.value);
    changed();
  });
  // a number typed past what it can be is put right once it's left
  box.addEventListener("change", function (e) { if (e.target.type === "number") e.target.value = number(e.target.id.slice(4)); });
  box.querySelector("form").addEventListener("submit", function (e) { e.preventDefault(); });
  $("all").addEventListener("click", function () { all = !all; show(); });
  $("reset").addEventListener("click", function () {
    history.replaceState(null, "", location.pathname + location.search);
    $("opt").open = false;
    read("");
  });
  $("copy").addEventListener("click", function () {
    var b = this;
    function said(text) {
      b.textContent = text;
      setTimeout(function () { b.textContent = "Copy link"; }, 2000);
    }
    history.replaceState(null, "", link());
    if (navigator.clipboard) navigator.clipboard.writeText(location.href).then(function () { said("Copied"); }, function () { said("It's in the address bar"); });
    else said("It's in the address bar");
  });
  addEventListener("hashchange", function () { if (location.hash.indexOf("=") > 0) read(location.hash.slice(1)); });

  box.hidden = false;
  read(location.hash.indexOf("=") > 0 ? location.hash.slice(1) : "");
})();
