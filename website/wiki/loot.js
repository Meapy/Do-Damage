// The loot calculator (loot-calculator.html): what drops is in loot-data.js (tools/wiki_loot.py), and
// the rules here are the game server's (Loot.Handle in Loots.cs). tools/check_loot.js compares the two:
// change them together.
(function () {
  "use strict";

  // --- the rules ------------------------------------------------------------------------------------
  // s is the player: {share (0-1, of the damage), drop, weekend, legend, hard, maxed (on or off), guild
  // (0-4), champ (0-0.04), glow ("", rare, epic, legendary, empowered), now (ms)}

  // what the timed events running now multiply by
  function events(D, now) {
    var e = { potionChance: 1, potionAmount: 1, relicChance: 1, whiteChance: 1, crucibleWhiteChance: 1 };
    D.events.forEach(function (x) {
      if (now >= x.from && now < x.to) for (var k in e) e[k] *= Math.max(1, x[k] || 1);
    });
    return e;
  }

  function rounded(share) { return Math.round(share * 1e4) / 1e4; }

  // the loot boosts together, the share of the damage in it
  function boost(D, s) {
    var r = D.rules;
    return 1 + (s.drop ? r.lootDrop : 0) + (s.legend ? r.legend : 0) + (s.weekend ? r.weekend : 0) + r.event + (s.champ || 0) +
      (s.guild ? r.guild[s.guild - 1] : 0) + rounded(s.share) + (r.glows[s.glow] || 0);
  }

  // an item's chance from a drop with this chance of its own; extra is the monster's own loot boost, rate
  // the Arena's (its pets drop less there)
  function itemChance(D, s, e, i, own, extra, arena) {
    var it = D.items[i], r = D.rules, f = it.f, b = boost(D, s) + extra, white = it.b === 6;
    if (f.indexOf("r") >= 0) own = Math.min(1, own * e.relicChance);
    if (f.indexOf("s") >= 0) own *= e.potionChance;
    else if (white) own *= e.whiteChance * (f.indexOf("c") >= 0 ? e.crucibleWhiteChance : 1);
    if (it.m && s.maxed) own *= r.maxedPotionRate;
    if (s.hard) own *= white ? r.hardWhite : f.indexOf("r") >= 0 ? r.hardRelic : 1;
    if (s.empowered) {  // a realm event come Empowered: its Realmforged item three times as likely instead
      if (f.indexOf("f") >= 0) own *= r.empoweredForged;
      else b += r.empoweredBoost;
    }
    return Math.min(1, own * b) * (f.indexOf("p") >= 0 ? r.petDropRate * (arena ? r.arenaPets : 1) : 1);
  }

  // what one drop can give: [[item, its chance]], of which a kill gives one at most
  function picks(D, s, e, row, extra, arena) {
    if (row[0] >= 0) return [[row[0], itemChance(D, s, e, row[0], row[1], extra, arena)]];
    var pool = D.pools[-1 - row[0]].of, all = 0;
    pool.forEach(function (x) { all += x[1]; });
    return pool.map(function (x) { return [x[0], x[1] / all * itemChance(D, s, e, x[0], row[1], extra, arena)]; });
  }

  var SEASONS = { winter: [12, 1, 2], spring: [3, 4, 5], summer: [5, 6, 7, 8], fall: [9, 10, 11] };

  // every roll a kill of this monster makes for the player: {of: [[item, chance]], need: the share of the
  // damage it takes more than, months: when it drops (or nothing), pool: its number, n: how many come}
  function rolls(D, m, s) {
    var e = events(D, s.now), out = [];
    var t = {};
    for (var k in s) t[k] = s[k];
    t.empowered = s.glow === "empowered" && m.r;
    if (!m.q && t.glow !== "empowered") t.glow = "";
    function add(row, extra) {
      var more = row[3] || {}, of = picks(D, t, e, row, extra, m.a);
      // an item one player is sure of now and then, and the others rarely (Oryx's incantations)
      if (more.one) of[0][1] = 1 - (1 - of[0][1]) * (1 - more.one / Math.max(1, Math.round(1 / Math.max(s.share, 0.01))));
      out.push({ of: of, need: row[2], months: more.season ? SEASONS[more.season] : null, repeat: more.repeat,
        pool: row[0] < 0 ? -1 - row[0] : -1, n: of.length === 1 && D.items[of[0][0]].f.indexOf("s") >= 0 ? e.potionAmount : 1 });
    }
    m.l.forEach(function (l) { D.tables[l[0]].forEach(function (row) { add(row, l[1]); }); });
    if (m.w) D.winter.forEach(function (row) { add(row, m.l.length ? m.l[0][1] : 0); out[out.length - 1].months = D.winterMonths; });
    // what the monster's own code hands out: no boost counts
    (m.x || []).forEach(function (x) {
      var c = x[1] * (x[2] === "duat" && D.items[x[0]].b === 6 ? e.whiteChance : 1);
      out.push({ of: [[x[0], Math.min(1, c)]], need: x[2] === "realm" ? D.rules.realmThreshold - 1e-9 : 0, pool: -1, n: 1, flat: true });
    });
    var month = new Date(s.now).getUTCMonth() + 1, share = rounded(s.share);
    out.forEach(function (r) {
      r.season = r.months && r.months.indexOf(month) < 0;
      r.locked = !(share > r.need);
      r.off = r.season || r.locked;
    });
    if (m.a) arena(D, out);
    return out;
  }

  // a boss in the Arena keeps half the items it rolled, rounded up: what's left of each one's chance,
  // over how many of the others come with it
  function arena(D, list) {
    var on = list.filter(function (r) { return !r.off; });
    var chance = on.map(function (r) { return r.of.reduce(function (a, x) { return a + x[1]; }, 0); });
    on.forEach(function (r, n) {
      var many = [1];  // many[k]: the chance that k of the others drop
      chance.forEach(function (c, j) {
        if (j === n) return;
        for (var k = many.length; k >= 0; k--) many[k] = (many[k] || 0) * (1 - c) + (k ? many[k - 1] * c : 0);
      });
      r.keep = many.reduce(function (a, p, k) { return a + p * Math.ceil((k + 1) * D.rules.arenaShare - 1e-9) / (k + 1); }, 0);
    });
  }

  // {item: {p: the chance of at least one a kill, n: how many a kill on average, need, off}} of a monster
  function drops(D, m, s) {
    var out = {};
    function add(i, p, r, box) {
      var x = out[i] || (out[i] = { i: i, none: 1, n: 0, need: 1, off: true, pools: [] });
      if (r.pool >= 0 && x.pools.indexOf(r.pool) < 0) x.pools.push(r.pool);
      if (box !== undefined) x.box = box;
      if (r.repeat !== undefined) x.repeat = r.repeat;
      if (r.off) {
        if (x.off) {  // why there's none: the season first
          x.need = Math.min(x.need, r.need);
          if (r.season) x.months = r.months;
          x.locked = r.locked && !r.season;
          x.would = Math.max(x.would || 0, p);
        }
        return;
      }
      x.off = false;
      delete x.months;
      x.locked = false;
      x.need = Math.min(x.need, r.need);
      x.none *= 1 - p;
      x.n += p * r.n;
    }
    rolls(D, m, s).forEach(function (r) {
      r.of.forEach(function (o) {
        var p = o[1] * (r.keep === undefined ? 1 : r.keep), box = D.boxes[o[0]];
        add(o[0], p, r);
        if (box) box.forEach(function (piece) { add(piece, p / box.length, r, o[0]); });
      });
    });
    for (var i in out) out[i].p = 1 - out[i].none;
    return out;
  }

  // the kills for this chance of at least one
  function kills(p, sure) {
    if (!(p > 0)) return Infinity;
    return p >= sure ? 1 : Math.ceil(Math.log(1 - sure) / Math.log(1 - p) - 1e-9);
  }

  // the kills for this chance of every one of them, each with its own chance a kill
  function killsForAll(ps, sure) {
    if (ps.some(function (p) { return !(p > 0); })) return Infinity;
    function got(k) { return ps.reduce(function (a, p) { return a * (1 - Math.pow(1 - p, k)); }, 1); }
    var lo = 0, hi = 1;
    while (got(hi) < sure) hi *= 2;
    while (hi - lo > 1) {
      var mid = Math.floor((lo + hi) / 2);
      if (got(mid) < sure) lo = mid; else hi = mid;
    }
    return hi;
  }

  // one kill, rolled as the server does: the items that drop
  function kill(D, list, random) {
    var got = [], isArena = false;
    list.forEach(function (r) {
      if (r.off) return;
      if (r.keep !== undefined) isArena = true;
      var c = random();
      for (var j = 0; j < r.of.length; j++) {
        c -= r.of[j][1];
        if (c < 0) {
          for (var n = r.n; n > 0; n--) got.push(r.of[j][0]);
          break;
        }
      }
    });
    if (isArena) {
      for (var i = got.length - 1; i > 0; i--) {
        var j = Math.floor(random() * (i + 1)), x = got[i];
        got[i] = got[j];
        got[j] = x;
      }
      got.length = Math.ceil(got.length * D.rules.arenaShare - 1e-9);
    }
    return got;
  }

  if (typeof module !== "undefined") {
    module.exports = { rolls: rolls, drops: drops, kills: kills, killsForAll: killsForAll, kill: kill, picks: picks, events: events };
    return;
  }

  // --- the page ---------------------------------------------------------------------------------------
  var D = window.LOOT_DATA, box = document.getElementById("lc");
  if (!D || !box) return;
  var $ = function (id) { return document.getElementById("lc-" + id); };
  var MONTHS = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
  var CHECKS = ["drop", "weekend", "legend", "hard", "maxed"], FEW = 10, MOST = 200000, KEY = "loot-wishes";
  var view = {}, all = false, sim = null, wishes = [], itemAt = {}, monsterAt = {}, sources = null;

  function el(tag, text, cls) {
    var e = document.createElement(tag);
    if (text !== undefined && text !== null) e.textContent = text;
    if (cls) e.className = cls;
    return e;
  }
  function sprite(s) {
    var i = el("i", null, "spr" + (s ? " sh" + s[0] : " none"));
    i.setAttribute("aria-hidden", "true");
    if (s) i.style.cssText = "width:" + s[1] + "px;height:" + s[2] + "px;background-size:" + s[3] + "px auto;background-position:" + s[4] + "px " + s[5] + "px";
    return i;
  }
  function button(text, act, cls) {
    var b = el("button", text, cls);
    b.type = "button";
    b.addEventListener("click", act);
    return b;
  }
  function whole(n) { return Math.round(n).toLocaleString("en-US"); }
  function percent(p) {
    var x = p * 100;
    return (x >= 99.95 ? "100" : x >= 99 ? x.toFixed(1).replace(/\.0$/, "") : x >= 10 ? x.toFixed(0) : x >= 1 ? x.toFixed(1).replace(/\.0$/, "") : +x.toPrecision(2)) + "%";
  }
  function odds(p) {
    if (p >= 0.9995) return "Every kill";
    if (p >= 0.5) return percent(p);
    return "1 in " + (p > 0.1 ? (1 / p).toFixed(1).replace(/\.0$/, "") : whole(1 / p));
  }
  function times(n) { return n === 1 ? "1 kill" : whole(n) + " kills"; }
  function months(list) {
    var names = list.map(function (m) { return MONTHS[m - 1]; });
    return list.length > 2 ? names[0] + " to " + names[names.length - 1] : names.join(" and ");
  }
  function edge(i) { return "bag" + D.items[i].b; }
  // the sentences of an answer: each a paragraph of text and nodes
  function say(into, parts) {
    var p = el("p");
    parts.forEach(function (x) { if (x) p.appendChild(typeof x === "string" ? document.createTextNode(x) : x); });
    into.appendChild(p);
  }
  function bold(x) { return el("b", x); }
  function the(name) { return /^(the|an?) |^[^ ]+['\u2019]s? /i.test(name) ? "" : "the "; }
  function link(text, href) {
    var a = el("a", text);
    a.href = href;
    return a;
  }

  // --- the player ---
  function isWeekend(now) { var d = new Date(now).getUTCDay(); return d === 0 || d === 6; }
  function number(id) {
    var n = parseFloat($(id).value), e = $(id);
    return isFinite(n) ? Math.min(+e.max, Math.max(+e.min, n)) : +e.min;
  }
  // the share slider's 0-100 as a share, finer at the low end where the thresholds are: 0.5% to 100%
  function slide(v) { return v <= 0 ? 0.001 : Math.round(0.002 * Math.pow(500, v / 100) * 1000) / 1000; }
  function unslide(share) { return Math.max(0, Math.round(Math.log(share / 0.002) / Math.log(500) * 100)); }
  var ownShare = null;  // a share from an address, kept exactly until the slider moves
  function shareNow() { return $("group").value === "own" ? ownShare || slide(+$("share").value) : +$("group").value; }
  function player() {
    var s = { share: shareNow(), guild: +$("guild").value, champ: number("champ") / 100, glow: $("glow").value, now: Date.now() };
    CHECKS.forEach(function (c) { s[c] = $(c).checked; });
    return s;
  }

  // every monster's drops for this player, worked out once a change
  function table() {
    if (!sources) {
      var s = player();
      sources = { s: s, of: D.monsters.map(function (m) { return drops(D, m, s); }) };
    }
    return sources;
  }

  // where an item drops: [{m: monster's number, d: its drop}], the likeliest first, then those that can't
  // give it now
  function from(i) {
    var out = [];
    table().of.forEach(function (d, m) {
      if (d[i]) out.push({ m: m, d: d[i], out: D.monsters[m].mo && D.monsters[m].mo.indexOf(new Date(sources.s.now).getUTCMonth() + 1) < 0 });
    });
    return out.sort(function (a, b) {
      return (a.out || a.d.off ? 1 : 0) - (b.out || b.d.off ? 1 : 0) || (b.d.off ? b.d.would - a.d.would : b.d.p - a.d.p) || D.monsters[b.m].o - D.monsters[a.m].o;
    });
  }
  function open(x) { return !x.out && !x.d.off; }
  function why(x) {
    if (x.out) return "Only in " + months(D.monsters[x.m].mo);
    if (x.d.months) return "Only in " + months(x.d.months);
    return "Needs more than " + percent(x.d.need) + " of the damage";
  }

  // --- the answer ---
  function show() {
    sources = null;
    var s = table().s;
    notes(s);
    if (view.item !== undefined) showItem(view.item);
    else showMonster(view.from);
    showWishes();
  }

  function heading(art, name, small, href) {
    var w = $("what");
    w.textContent = "";
    var pic = el("span", null, "dps-art");
    pic.appendChild(sprite(art));
    w.appendChild(pic);
    var text = el("div");
    text.appendChild(href ? link(name, href) : el("b", name));
    text.firstChild.className = "lc-name";
    if (small) text.appendChild(el("small", small));
    w.appendChild(text);
  }

  function whose(text, m) {
    $("of").textContent = text + m.n;
    if (m.p) $("of").appendChild(el("small", m.p));
  }

  function showItem(i) {
    var it = D.items[i], list = from(i), at = list.filter(function (x) { return x.m === view.at; })[0] || list[0];
    var m = at && D.monsters[at.m], out = $("say"), acts = $("do");
    heading(it.s, it.n, [it.t, D.bags[it.b][0] + " bag"].filter(Boolean).join(", "), it.h);
    out.textContent = acts.textContent = "";
    $("kills").hidden = !at || !open(at) || at.d.p >= 0.9995;
    if (!at) {
      $("n").textContent = "No drop";
      $("of").textContent = "";
      say(out, ["Nothing drops it."]);
    } else if (!open(at)) {
      $("n").textContent = "Not now";
      whose("from ", m);
      say(out, [why(at) + "."]);
    } else {
      var p = at.d.p;
      $("n").textContent = odds(p);
      whose(p >= 0.9995 ? "from " : p >= 0.5 ? "a kill, from " : "kills of ", m);
      if (p < 0.9995) {
        say(out, ["Kill it ", bold(times(kills(p, 0.5)).replace(" kills", " times").replace("1 kill", "once")), " for an even chance of one, and ",
          bold(whole(kills(p, 0.9))), " for a 90% chance."]);
        luck(p);
      }
      if (at.d.n > 1.05) say(out, ["About " + at.d.n.toFixed(1) + " come from a kill."]);
      if (at.d.box !== undefined) say(out, ["It comes out of " + the(D.items[at.d.box].n) + D.items[at.d.box].n + ", which gives one of " + D.boxes[at.d.box].length + " items."]);
      if (at.d.pools.length) say(out, ["It's one of the items a ", bold(D.pools[at.d.pools[0]].n), " drop can be."]);
      if (at.d.repeat !== undefined) say(out, ["Once you've had one this season, the next is about " + Math.round(1 / (at.d.repeat / firstChance(at.m, i))) + " times rarer."]);
      if (at.d.need > 0) say(out, ["You need more than ", bold(percent(at.d.need)), " of its health in damage, healing or buffs."]);
      if (m.a) say(out, ["You only meet it in the Arena, where bosses keep half their loot. That's counted."]);
      if (m.h) say(out, [link("How to find " + m.n, m.h)]);
    }
    var on = wishes.indexOf(i) >= 0;
    acts.appendChild(button(on ? "Take off wish list" : "Add to wish list", function () { wish(i, !on); }));
    if (at) acts.appendChild(button("Everything " + (m.n.length > 24 ? "it" : m.n) + " drops", function () { go({ from: at.m }); }));
    var few = all ? list.length : FEW;
    $("title").textContent = "Where it drops";
    $("about").textContent = list.length ? (list.length === 1 ? "One monster drops it." : list.length + " monsters drop it, the likeliest first. Pick one to see its odds.") : "";
    var ol = $("list"), top = list.length && open(list[0]) ? list[0].d.p : 1;
    ol.textContent = "";
    list.forEach(function (x, n) {
      if (n >= few && x !== at) return;
      ol.appendChild(row(D.monsters[x.m].s, D.monsters[x.m].n, D.monsters[x.m].p, open(x) ? odds(x.d.p) : why(x), open(x) ? percent(x.d.p) : "",
        open(x) ? x.d.p / top : 0, x === at, function () { view.at = x.m; changed(); }));
    });
    more(list.length, "monsters");
    setSim(at && open(at) ? at.m : undefined, i);
  }

  function firstChance(m, i) {  // the first one's own chance, for how much rarer the next is
    var best = 1;
    D.monsters[m].l.forEach(function (l) { D.tables[l[0]].forEach(function (r) { if (r[0] === i && r[3] && r[3].repeat) best = r[1]; }); });
    return best;
  }

  function luck(p) {
    var k = Math.floor(number("done")), out = $("luck"), none = Math.pow(1 - p, k);
    out.textContent = "";
    if (!k) { out.textContent = "Been at it a while? See how your luck compares."; return; }
    var text = (none < 0.001 ? "Nearly all" : percent(1 - none)) + " of players would have one by now. ";
    if (none < 0.02) text += "Without one, you're among the unluckiest " + percent(Math.max(none, 0.0001)) + ".";
    else if (none < 0.25) text += "Without one, that's bad luck.";
    else if (none < 0.5) text += "Without one, you're a little unlucky.";
    else text += "Without one, that's still normal.";
    out.textContent = text + " The next kill is still " + odds(p) + ".";
  }

  // a line of a list: a picture, a name, what it's worth
  function row(art, name, small, big, pct, share, on, act, cls) {
    var li = el("li"), b = button(null, act, cls), text = el("span", null, "dps-name"), bar = el("i", null, "dps-bar");
    b.setAttribute("aria-pressed", String(!!on));
    b.appendChild(sprite(art));
    text.appendChild(el("b", name));
    if (small) text.appendChild(el("small", small));
    b.appendChild(text);
    b.appendChild(el("span", big, "dps-num"));
    b.appendChild(el("span", pct, "dps-pct"));
    bar.style.width = Math.min(1, share) * 100 + "%";
    b.appendChild(bar);
    li.appendChild(b);
    return li;
  }
  function more(n, what) {
    $("all").hidden = n <= FEW;
    $("all").textContent = all ? "Show fewer" : "Show all " + n + " " + what;
  }

  function showMonster(at) {
    var m = D.monsters[at], d = table().of[at], out = $("say"), s = sources.s;
    var shut = m.mo && m.mo.indexOf(new Date(s.now).getUTCMonth() + 1) < 0;
    var list = Object.keys(d).map(function (i) { return d[i]; });
    heading(m.s, m.n, m.p, m.h);
    out.textContent = $("do").textContent = "";
    $("kills").hidden = true;
    var white = 1, n = 0;
    rolls(D, m, s).forEach(function (r) {
      if (r.off) return;
      var keep = r.keep === undefined ? 1 : r.keep, w = 0;
      r.of.forEach(function (o) { n += o[1] * keep * r.n; if (D.items[o[0]].b === 6) w += o[1] * keep; });
      white *= 1 - w;
    });
    if (1 - white > 0) {
      $("n").textContent = odds(1 - white);
      $("of").textContent = 1 - white >= 0.5 ? "for a white bag" : "kills gives a white bag";
    } else {
      $("n").textContent = n < 0.95 ? odds(n) : n.toFixed(1);
      $("of").textContent = n < 0.95 ? "kills drops something" : "items a kill";
    }
    if (shut) say(out, ["You only meet it in " + months(m.mo) + "."]);
    if (1 - white > 0) say(out, ["A kill gives you about ", bold(n < 1 ? n.toFixed(2) : n.toFixed(1)), n > 0.95 && n < 1.05 ? " item." : " items."]);
    // the rarest thing of its own, the tier pools aside: gear before keys and the like
    function gear(x) { return D.items[x.i].h.indexOf("equipment/") === 0 ? 0 : 1; }
    var rare = list.filter(function (x) { return !x.off && !x.pools.length && x.p < 0.5; }).sort(function (a, b) { return gear(a) - gear(b) || a.p - b.p; })[0];
    if (rare) say(out, ["Its rarest drop is ", the(D.items[rare.i].n), bold(D.items[rare.i].n), ": " + odds(rare.p) + ", so " + whole(kills(rare.p, 0.5)) + " kills for an even chance."]);
    var need = list.reduce(function (a, x) { return x.locked ? Math.max(a, x.need) : a; }, 0);
    if (need) say(out, ["Some of its loot needs more than ", bold(percent(need)), " of the damage, so you'd miss out on it."]);
    if (m.a) say(out, ["You only meet it in the Arena, where bosses keep half their loot. That's counted."]);
    $("do").appendChild(button("Open some bags", function () { simulate(10); document.getElementById("lc-sim").scrollIntoView({ block: "center" }); }));

    // the list: what it drops by name, the best bags first, then each tier pool as one line
    var named = list.filter(function (x) { return !x.pools.length; }), pools = [];
    rolls(D, m, s).forEach(function (r) {
      if (r.pool < 0) return;
      var p = r.of.reduce(function (a, o) { return a + o[1]; }, 0) * (r.keep === undefined ? 1 : r.keep), x = pools.filter(function (q) { return q.pool === r.pool; })[0];
      if (!x) pools.push({ pool: r.pool, none: 1 - (r.off ? 0 : p), off: r.off, need: r.need, months: r.season ? r.months : null });
      else if (!r.off) { x.none *= 1 - p; x.off = false; }
    });
    var rank = D.rules.bagRank;
    named.sort(function (a, b) { return (a.off - b.off) || rank[D.items[b.i].b] - rank[D.items[a.i].b] || b.p - a.p; });
    // what only drops at another time of the year, as one line when it's a lot
    var wait = named.filter(function (x) { return x.off && x.months; });
    if (wait.length > 3) named = named.filter(function (x) { return wait.indexOf(x) < 0; }); else wait = [];
    var ol = $("list"), total = named.length + pools.length + (wait.length ? 1 : 0), count = 0;
    $("title").textContent = "What it drops";
    $("about").textContent = "The best bags first. Pick an item to see where else it drops.";
    ol.textContent = "";
    named.forEach(function (x) {
      if (!all && count++ >= FEW) return;
      var it = D.items[x.i];
      ol.appendChild(row(it.s, it.n, D.bags[it.b][0] + " bag", x.off ? why({ m: at, d: x }) : odds(x.p), x.off ? "" : percent(x.p), x.p, false,
        function () { go({ item: x.i, at: at }); }));
    });
    pools.forEach(function (x) {
      if (!all && count++ >= FEW) return;
      var of = D.pools[x.pool].of, p = 1 - x.none;
      ol.appendChild(fold(D.items[of[of.length - 1][0]].s, D.pools[x.pool].n, "one of " + of.length, x.off ? why({ m: at, d: x }) : odds(p), x.off ? "" : percent(p),
        of.map(function (o) { return [o[0], x.off ? "" : odds(d[o[0]].p)]; }), at));
    });
    if (wait.length && (all || count++ < FEW)) ol.appendChild(fold(D.items[wait[0].i].s, "Seasonal drops", wait.length + " items", why({ m: at, d: wait[0] }), "",
      wait.map(function (x) { return [x.i, ""]; }), at));
    more(total, "drops");
    setSim(shut ? undefined : at);
  }

  // a line that opens to its items: [[item, its odds]]
  function fold(art, name, small, big, pct, items, at) {
    var li = el("li"), det = el("details", null, "lc-pool"), sum = el("summary"), text = el("span", null, "dps-name");
    sum.appendChild(sprite(art));
    text.appendChild(el("b", name));
    text.appendChild(el("small", small));
    sum.appendChild(text);
    sum.appendChild(el("span", big, "dps-num"));
    sum.appendChild(el("span", pct, "dps-pct"));
    det.appendChild(sum);
    det.addEventListener("toggle", function () {  // its items once it's opened
      if (!det.open || det.childNodes.length > 1) return;
      var tiles = el("div", null, "loots");
      items.forEach(function (o) { tiles.appendChild(tile(o[0], o[1], function () { go({ item: o[0], at: at }); })); });
      det.appendChild(tiles);
    });
    li.appendChild(det);
    return li;
  }

  function tile(i, note, act) {
    var b = button(null, act, "loot " + edge(i));
    b.appendChild(sprite(D.items[i].s));
    b.appendChild(el("span", D.items[i].n, "loot-name"));
    if (note) b.appendChild(el("span", note, "loot-c"));
    return b;
  }

  // what the options say while they're folded, and the events running
  function notes(s) {
    $("own").hidden = $("group").value !== "own";
    $("share-now").textContent = "Your share: " + percent(s.share);
    $("weekend-now").textContent = Math.round(D.rules.weekend * 100) + "% more loot on Saturdays and Sundays" + (isWeekend(s.now) ? ", like today" : "");
    var on = D.events.filter(function (e) { return s.now >= e.from && s.now < e.to; }), list = $("events");
    list.textContent = "";
    on.forEach(function (e) {
      var what = [];
      if (e.whiteChance) what.push("white bags drop " + e.whiteChance + " times as often");
      if (e.relicChance) what.push("Necromantic Relics " + e.relicChance + " times as often");
      if (e.potionChance) what.push("stat potions drop " + e.potionChance + " times as often");
      if (e.potionAmount) what.push(e.potionAmount + " stat potions at a time");
      if (e.crucibleWhiteChance) what.push("the Crucible's white bags " + e.crucibleWhiteChance + " times as often");
      var p = el("p", null, "lc-event"), last = new Date(e.to - 1);
      p.appendChild(bold(e.n));
      p.appendChild(document.createTextNode(" is on until " + last.getUTCDate() + " " + MONTHS[last.getUTCMonth()] + ": " + what.join(", ") + ". It's counted."));
      list.appendChild(p);
    });
    var set = [];
    if (s.guild) set.push("Guild Hall " + s.guild);
    if (s.champ) set.push("Champions +" + number("champ") + "%");
    if (s.glow) set.push($("glow").selectedOptions[0].textContent.replace(/ \(.*/, ""));
    if (s.legend) set.push("Legends");
    if (s.hard) set.push("Hard Mode");
    if (s.maxed) set.push("stats maxed");
    $("opt-now").textContent = set.length ? set.join(" \u00b7 ") : "guild, champions, Rare monsters, Hard Mode";
    $("glow-note").textContent = s.glow === "empowered" ? "Only counts for realm events. Their Realmforged item is three times as likely instead." :
      s.glow ? "Only counts for the bosses and heroes that can come that way." : "One in five bosses comes Rare, Epic or Legendary, and drops more.";
  }

  // --- the search ---
  var found = [], pick = -1;
  var texts = D.items.map(function (x) { return { t: x.n.toLowerCase(), k: "" }; }).concat(D.monsters.map(function (m) {
    return { t: m.n.toLowerCase(), k: (m.p + " " + (m.k || "")).toLowerCase() };
  }));
  var gives = {};
  D.monsters.forEach(function (m) {
    m.l.forEach(function (l) {
      D.tables[l[0]].forEach(function (r) { if (r[0] >= 0) gives[r[0]] = 1; else D.pools[-1 - r[0]].of.forEach(function (x) { gives[x[0]] = 1; }); });
    });
    if (m.w) D.winter.forEach(function (r) { gives[r[0]] = 1; });
    (m.x || []).forEach(function (x) { gives[x[0]] = 1; });
  });
  for (var b in D.boxes) if (gives[b]) D.boxes[b].forEach(function (i) { gives[i] = 1; });

  function search(q) {
    var words = q.toLowerCase().replace(/[^a-z0-9' ]+/g, " ").split(" ").filter(Boolean), out = [];
    if (!words.length) return [];
    texts.forEach(function (x, n) {
      var isItem = n < D.items.length;
      if (isItem && !gives[n]) return;
      if (!words.every(function (w) { return x.t.indexOf(w) >= 0 || x.k.indexOf(w) >= 0; })) return;
      var all = words.join(" "), score = x.t === all ? 0 : x.t.indexOf(all) === 0 ? 1 : (" " + x.t).indexOf(" " + all) >= 0 ? 2 : words.every(function (w) { return x.t.indexOf(w) >= 0; }) ? 3 : 4;
      // the dungeons' bosses before their minions
      out.push({ n: isItem ? n : n - D.items.length, item: isItem, s: score * 2 + (!isItem && !D.monsters[n - D.items.length].o ? 1 : 0), t: x.t });
    });
    return out.sort(function (a, b) { return a.s - b.s || a.t.length - b.t.length || (a.t < b.t ? -1 : 1); }).slice(0, 12);
  }
  function hits() {
    var ul = $("hits"), q = $("q");
    ul.textContent = "";
    found = search(q.value);
    pick = -1;
    found.forEach(function (x, n) {
      var li = el("li"), o = x.item ? D.items[x.n] : D.monsters[x.n], text = el("span", null, "dps-name");
      li.id = "lc-hit-" + n;
      li.setAttribute("role", "option");
      li.setAttribute("aria-selected", "false");
      li.appendChild(sprite(o.s));
      text.appendChild(el("b", o.n));
      text.appendChild(el("small", x.item ? [o.t, D.bags[o.b][0] + " bag"].filter(Boolean).join(", ") : o.p));
      li.appendChild(text);
      li.appendChild(el("span", x.item ? "Item" : o.o ? "Boss" : "Monster", "lc-kind"));
      li.addEventListener("mousedown", function (e) { e.preventDefault(); });
      li.addEventListener("click", function () { choose(n); });
      ul.appendChild(li);
    });
    if (!found.length && q.value.trim()) ul.appendChild(el("li", "Nothing that drops is called that.", "lc-no"));
    toggle(!!q.value.trim());
  }
  function toggle(on) {
    $("hits").hidden = !on;
    $("q").setAttribute("aria-expanded", String(on));
    if (!on) $("q").removeAttribute("aria-activedescendant");
  }
  function mark(n) {
    var li = $("hits").children;
    if (li[pick]) li[pick].setAttribute("aria-selected", "false");
    pick = n;
    li[n].setAttribute("aria-selected", "true");
    li[n].scrollIntoView({ block: "nearest" });
    $("q").setAttribute("aria-activedescendant", li[n].id);
  }
  function choose(n) {
    var x = found[n];
    if (!x) return;
    $("q").value = "";
    toggle(false);
    $("q").blur();
    go(x.item ? { item: x.n } : { from: x.n });
  }
  $("q").addEventListener("input", hits);
  $("q").addEventListener("focus", function () { if (this.value.trim()) hits(); });
  $("q").addEventListener("blur", function () { toggle(false); });
  $("q").addEventListener("keydown", function (e) {
    if (e.key === "Escape") { this.value = ""; toggle(false); }
    if ($("hits").hidden || !found.length) return;
    if (e.key === "ArrowDown" || e.key === "ArrowUp") {
      e.preventDefault();
      mark((pick + (e.key === "ArrowDown" ? 1 : pick < 0 ? 0 : -1) + found.length) % found.length);
    }
    if (e.key === "Enter") { e.preventDefault(); choose(Math.max(0, pick)); }
  });

  // --- the bags ---
  function setSim(m, i) {
    var key = m === undefined ? "" : m + "|" + JSON.stringify(sources.s, function (k, v) { return k === "now" ? undefined : v; });
    if (sim && sim.key === key && sim.want === i) return;
    sim = { key: key, m: m, want: i, kills: 0, got: {}, bags: {}, last: null };
    $("sim").hidden = false;
    var who = $("sim-who"), acts = $("sim-do");
    who.textContent = acts.textContent = $("sim-out").textContent = "";
    if (m === undefined) { who.textContent = "Pick something that drops now to open its bags."; return; }
    who.appendChild(document.createTextNode("Kill "));
    who.appendChild(bold(D.monsters[m].n));
    who.appendChild(document.createTextNode(" with the setup above and see what you'd get."));
    [1, 10, 100].forEach(function (n) { acts.appendChild(button(n === 1 ? "1 kill" : n + " kills", function () { simulate(n); })); });
    if (i !== undefined) acts.appendChild(button("Until it drops", function () { simulate(0); }, "lc-main"));
  }

  function simulate(n) {
    if (!sim || sim.m === undefined) return;
    var list = rolls(D, D.monsters[sim.m], sources.s), rank = D.rules.bagRank, had = sim.got[sim.want] || 0, took = 0, box;
    while (n ? took < n : took < MOST) {
      var got = kill(D, list, Math.random), bag = -1;
      took++;
      got.slice().forEach(function (i) {  // a box opened: one of its items
        if (D.boxes[i]) got.push(D.boxes[i][Math.floor(Math.random() * D.boxes[i].length)]);
      });
      got.forEach(function (i) {
        sim.got[i] = (sim.got[i] || 0) + 1;
        if (bag < 0 || rank[D.items[i].b] > rank[bag]) bag = D.items[i].b;
      });
      if (bag >= 0) sim.bags[bag] = (sim.bags[bag] || 0) + 1;
      sim.last = got;
      if (!n && (sim.got[sim.want] || 0) > had) break;
    }
    sim.kills += took;
    var out = $("sim-out"), p = el("p");
    out.textContent = "";
    if (!n) {
      var dropped = (sim.got[sim.want] || 0) > had, d = table().of[sim.m][sim.want];
      p.appendChild(document.createTextNode(dropped ? "It dropped on kill " : "Still nothing after "));
      p.appendChild(bold(whole(took)));
      p.appendChild(document.createTextNode(!dropped ? " kills." : d ? ". " + percent(Math.min(0.999, 1 - Math.pow(1 - d.p, took))) + " of players would have it by then." : "."));
      out.appendChild(p);
      p = el("p");
    }
    p.appendChild(document.createTextNode("In all, "));
    p.appendChild(bold(times(sim.kills)));
    var bags = Object.keys(sim.bags).sort(function (a, b) { return rank[b] - rank[a]; });
    p.appendChild(document.createTextNode(bags.length ? " and these bags:" : " and no bag at all."));
    out.appendChild(p);
    var pile = el("div", null, "lc-bags");
    bags.forEach(function (b) {
      var x = el("span", null, "lc-bag");
      x.appendChild(sprite(D.bags[b][1]));
      x.appendChild(document.createTextNode(whole(sim.bags[b]) + " " + D.bags[b][0].toLowerCase()));
      pile.appendChild(x);
    });
    out.appendChild(pile);
    var tiles = el("div", null, "loots");
    Object.keys(sim.got).sort(function (a, b) {
      return (+b === sim.want) - (+a === sim.want) || rank[D.items[b].b] - rank[D.items[a].b] || sim.got[a] - sim.got[b];
    }).slice(0, 60).forEach(function (i) {
      var t = tile(+i, "\u00d7" + whole(sim.got[i]), function () { go({ item: +i, at: sim.m }); });
      if (+i === sim.want) t.className += " want";
      tiles.appendChild(t);
    });
    out.appendChild(tiles);
    out.appendChild(button("Start again", function () { sim.key = null; setSim(sim.m, sim.want); }, "lc-again"));
  }

  // --- the wish list ---
  function wish(i, on) {
    wishes = wishes.filter(function (x) { return x !== i; });
    if (on) wishes.push(i);
    keep();
    show();
  }
  function keep() {
    try { localStorage.setItem(KEY, wishes.map(function (i) { return D.items[i].i; }).join(".")); } catch (e) { /* private window */ }
  }
  function remembered() {
    try { return localStorage.getItem(KEY) || ""; } catch (e) { return ""; }
  }
  function wanted(text) {
    return text.split(".").map(function (x) { return itemAt[x]; }).filter(function (x, n, l) { return x !== undefined && l.indexOf(x) === n; });
  }

  // which boss to go to for what: [{m, items: [{i, p}]}], and the items nothing gives now
  function plan(by) {
    var left = [], none = [], out = [];
    wishes.forEach(function (i) {
      var list = from(i).filter(open);
      if (list.length) left.push({ i: i, from: list }); else none.push(i);
    });
    function at(m) {
      var x = out.filter(function (o) { return o.m === m; })[0];
      if (!x) out.push(x = { m: m, items: [] });
      return x;
    }
    if (by === "best") left.forEach(function (w) { at(w.from[0].m).items.push({ i: w.i, p: w.from[0].d.p }); });
    else while (left.length) {
      // the monster with the most of what's left, the one that takes fewest kills when there are several
      var best = null, seen = {};
      left.forEach(function (w) { w.from.forEach(function (x) { (seen[x.m] = seen[x.m] || []).push({ i: w.i, p: x.d.p }); }); });
      Object.keys(seen).forEach(function (m) {
        var k = killsForAll(seen[m].map(function (x) { return x.p; }), 0.5);
        if (!best || seen[m].length > best.items.length || (seen[m].length === best.items.length && k < best.k)) best = { m: +m, items: seen[m], k: k };
      });
      out.push({ m: best.m, items: best.items });
      left = left.filter(function (w) { return !best.items.some(function (x) { return x.i === w.i; }); });
    }
    out.forEach(function (o) {
      var ps = o.items.map(function (x) { return x.p; });
      o.half = killsForAll(ps, 0.5);
      o.most = killsForAll(ps, 0.9);
    });
    out.sort(function (a, b) { return b.items.length - a.items.length || a.half - b.half; });
    return { go: out, none: none };
  }

  function showWishes() {
    var items = $("wish-items"), ol = $("plan");
    $("wish").hidden = false;
    $("wish-none").hidden = wishes.length > 0;
    $("wish-how").hidden = wishes.length < 2;
    $("wish-do").hidden = !wishes.length;
    items.textContent = ol.textContent = "";
    wishes.forEach(function (i) {
      var t = tile(i, "\u00d7", function () { wish(i, false); });
      t.setAttribute("aria-label", "Take " + the(D.items[i].n) + D.items[i].n + " off the list");
      items.appendChild(t);
    });
    if (!wishes.length) return;
    var p = plan($("wish-by").value);
    p.go.forEach(function (o) {
      var li = el("li"), m = D.monsters[o.m], head = el("p", null, "lc-stop"), text = el("span", null, "dps-name"), what = el("p");
      head.appendChild(sprite(m.s));
      text.appendChild(button(m.n, function () { go({ from: o.m }); box.scrollIntoView(); }, "lc-link"));
      text.appendChild(el("small", m.p));
      head.appendChild(text);
      li.appendChild(head);
      o.items.forEach(function (x, n) {
        if (n) what.appendChild(document.createTextNode(", "));
        what.appendChild(bold(D.items[x.i].n));
        what.appendChild(document.createTextNode(" (" + odds(x.p).toLowerCase() + ")"));
      });
      li.appendChild(what);
      li.appendChild(el("p", o.most === 1 ? "One kill is enough." : (o.items.length > 2 ? "For all " + o.items.length + ": " : o.items.length > 1 ? "For both: " : "") + times(o.half) +
        " for an even chance, " + whole(o.most) + " for 90%.", "muted"));
      ol.appendChild(li);
    });
    if (p.none.length) ol.appendChild(el("li", "Not dropping now, or not with your share of the damage: " + p.none.map(function (i) { return D.items[i].n; }).join(", ") + "."));
  }
  $("wish-by").addEventListener("change", showWishes);
  $("wish-clear").addEventListener("click", function () { wishes = []; keep(); show(); });
  var sets = D.sets.filter(function (s) { return s[1].filter(function (i) { return gives[i]; }).length > 1; });
  if (sets.length) {
    var label = el("label", null, "dps-f"), choice = el("select");
    label.appendChild(el("span", "Add a whole set"));
    choice.appendChild(el("option", "Pick a set\u2026"));
    choice.firstChild.value = "";
    sets.forEach(function (s, n) {
      var o = el("option", s[0]);
      o.value = n;
      choice.appendChild(o);
    });
    choice.id = "lc-set";
    choice.addEventListener("change", function () {
      if (!this.value) return;
      sets[+this.value][1].forEach(function (i) { if (gives[i] && wishes.indexOf(i) < 0) wishes.push(i); });
      this.value = "";
      keep();
      show();
    });
    label.appendChild(choice);
    $("wish").insertBefore(label, $("wish-items"));
  }

  // --- the setup in the address, after the #, so a link opens it ---
  D.items.forEach(function (x, n) { itemAt[x.i] = n; });
  D.monsters.forEach(function (x, n) { monsterAt[x.i] = n; });

  function address(withWishes) {
    var p = new URLSearchParams();
    if (view.item !== undefined) {
      p.set("item", D.items[view.item].i);
      if (view.at !== undefined) p.set("at", D.monsters[view.at].i);
    } else p.set("from", D.monsters[view.from].i);
    if (shareNow() !== 1) p.set("share", +(shareNow() * 100).toFixed(1));
    if ($("weekend").checked !== isWeekend(Date.now())) p.set("weekend", $("weekend").checked ? 1 : 0);
    var on = CHECKS.filter(function (c) { return c !== "weekend" && $(c).checked; });
    if (on.length) p.set("with", on.join("-"));
    if ($("guild").value !== "0") p.set("guild", $("guild").value);
    if (number("champ")) p.set("champ", number("champ"));
    if ($("glow").value) p.set("came", $("glow").value);
    if (number("done")) p.set("done", number("done"));
    if (withWishes) p.set("wish", wishes.map(function (i) { return D.items[i].i; }).join("."));
    return "#" + p;
  }

  // the setup of an address's part after the #; nothing in it is the page as it starts
  function read(hash) {
    var p = new URLSearchParams(hash), share = p.get("share") ? Math.min(1, Math.max(0.001, parseFloat(p.get("share")) / 100 || 1)) : 1;
    $("group").value = String(share);
    ownShare = null;
    if ($("group").value !== String(share)) {
      $("group").value = "own";
      ownShare = share;
    }
    $("share").value = unslide(share);
    var on = (p.get("with") || "").split("-");
    CHECKS.forEach(function (c) { $(c).checked = on.indexOf(c) >= 0; });
    $("weekend").checked = p.get("weekend") ? p.get("weekend") === "1" : isWeekend(Date.now());
    $("guild").value = p.get("guild") || "0";
    $("glow").value = p.get("came") || "";
    ["guild", "glow"].forEach(function (k) { if ($(k).selectedIndex < 0) $(k).selectedIndex = 0; });
    $("champ").value = p.get("champ") || 0;
    $("champ").value = number("champ");
    $("done").value = p.get("done") || "";
    if (p.get("done")) $("done").value = number("done");
    wishes = wanted(p.get("wish") || remembered());
    // (a part that's missing is null, and there's a boss called that)
    var i = itemAt[p.get("item") || ""], m = monsterAt[p.get("from") || ""];
    if (i === undefined && m === undefined) i = itemAt[box.dataset.start];
    view = i !== undefined ? { item: i, at: monsterAt[p.get("at") || ""] } : { from: m };
    all = false;
    show();
  }
  function changed() {
    history.replaceState(null, "", address());
    show();
  }
  // another item or monster: a step to come back from with the browser's Back
  function go(to) {
    view = to;
    all = false;
    $("done").value = "";
    history.pushState(null, "", address());
    show();
    if (box.getBoundingClientRect().top < -40) box.scrollIntoView();
  }

  box.querySelector("form").addEventListener("input", function (e) {
    if (e.target.id === "lc-share") ownShare = null;
    if (e.target.id === "lc-group" && e.target.value === "own") {  // from where it was
      ownShare = null;
      $("share").value = unslide(sources.s.share);
    }
    changed();
  });
  box.querySelector("form").addEventListener("change", function (e) { if (e.target.type === "number") e.target.value = number(e.target.id.slice(3)); });
  box.querySelector("form").addEventListener("submit", function (e) { e.preventDefault(); });
  $("done").addEventListener("input", changed);
  $("all").addEventListener("click", function () { all = !all; show(); });
  $("reset").addEventListener("click", function () {
    history.replaceState(null, "", location.pathname + location.search);
    $("opt").open = false;
    read("");
  });
  function copier(b, text, make) {
    b.addEventListener("click", function () {
      function said(t) {
        b.textContent = t;
        setTimeout(function () { b.textContent = text; }, 2000);
      }
      history.replaceState(null, "", make());
      if (navigator.clipboard) navigator.clipboard.writeText(location.href).then(function () { said("Copied"); }, function () { said("It's in the address bar"); });
      else said("It's in the address bar");
    });
  }
  copier($("copy"), "Copy link", function () { return address(); });
  copier($("wish-copy"), "Copy link to this list", function () { return address(true); });
  box.querySelector(".lc-try").addEventListener("click", function (e) {
    var b = e.target.closest("[data-go]"), kv = b && b.dataset.go.split("=");
    if (kv) go(kv[0] === "item" ? { item: itemAt[kv[1]] } : { from: monsterAt[kv[1]] });
  });
  // the page's own links to it (the table below), and Back
  function follow() { if (location.hash.indexOf("=") > 0) read(location.hash.slice(1)); }
  addEventListener("hashchange", function () { follow(); if (location.hash.indexOf("=") > 0) box.scrollIntoView(); });
  addEventListener("popstate", function () { read(location.hash.indexOf("=") > 0 ? location.hash.slice(1) : ""); });

  box.hidden = false;
  read(location.hash.indexOf("=") > 0 ? location.hash.slice(1) : "");
})();
