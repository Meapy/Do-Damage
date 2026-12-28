// Compares the loot calculator's maths (website/wiki/loot.js) with the game server's own numbers, for
// every drop of every monster in it and a few kinds of player, and its simulator with its odds:
//
//   $env:BSK_LOOT_CHECK = "<scratch>\loot.tsv"; dotnet test source/Tests --filter LootTables
//   python tools/build_wiki.py --out <scratch>\wiki
//   node tools/check_loot.js <scratch>\wiki\loot-data.js <scratch>\loot.tsv
//
// The players are the setups of WriteTheChancesToCheck (source/Tests/LootTablesTests.cs).
"use strict";
const fs = require("fs"), path = require("path");
const D = require(path.resolve(process.argv[2])), L = require("../website/wiki/loot.js");
const tables = JSON.parse(fs.readFileSync(path.join(__dirname, "loot_tables.json"), "utf8"));
const now = Date.UTC(2026, 11, 28);
const event = [{ from: 0, to: 1e15, whiteChance: 1.5, relicChance: 1.5, potionChance: 2, crucibleWhiteChance: 2 }];
const none = { drop: false, weekend: false, legend: false, hard: false, maxed: false, guild: 0, champ: 0, glow: "", now };
const setups = [
  [{ ...none, share: 1 }, []],
  [{ ...none, share: 0.2, drop: true, legend: true, weekend: true, champ: 0.04, guild: 4, maxed: true }, []],
  [{ ...none, share: 0.03, weekend: true, champ: 0.02, guild: 2, glow: "legendary", hard: true }, event],
  [{ ...none, share: 0.0049, drop: true, guild: 1, glow: "rare", hard: true, maxed: true }, event],
];

const server = {};
for (const line of fs.readFileSync(process.argv[3], "utf8").split(/\r?\n/)) {
  if (!line) continue;
  const [monster, what, ...n] = line.split("\t");
  const m = (server[monster] = server[monster] || { own: [], winter: [] });
  m[what === "winter" ? "winter" : "own"].push({ what, n: n.map(Number) });
}

// the calculator's monsters by the server's names, through the same slugs
const slug = s => s.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "");
const names = {};
for (const id in tables.monsters) (names[slug(id)] = names[slug(id)] || []).push(id);

const events = D.events;
let rows = 0, wrong = 0, skipped = [];
for (const m of D.monsters) {
  const ids = names[m.i] || [];
  if (ids.length !== 1 || m.l.length > 1) { if (m.l.length) skipped.push(m.i); continue; }
  const of = server[ids[0]];
  // as the server's list has it: no season, no item for one player only, nothing its own code adds, and
  // able to come Rare; the Arena's halving isn't in the drop's own chance
  const plain = { ...m, q: 1, x: null, a: 0 };
  setups.forEach(([s, running], n) => {
    D.events = running;
    const strip = D.tables;
    D.tables = strip.map(t => t.map(r => (r[3] ? [r[0], r[1], r[2]] : r)));
    const list = L.rolls(D, plain, s);
    D.tables = strip;
    const want = of.own.concat(m.w ? of.winter : []);
    if (list.length !== want.length) { wrong++; console.log(ids[0], "has", list.length, "drops, the server", want.length); return; }
    list.forEach((r, i) => {
      const got = r.locked ? 0 : r.of.reduce((a, x) => a + x[1], 0);
      rows++;
      // loot_tables.json rounds a chance to 6 figures
      if (Math.abs(got - want[i].n[n]) > 2e-6 * want[i].n[n] + 1e-12 && ++wrong <= 20)
        console.log(`${ids[0]}: ${want[i].what}, player ${n + 1}: ${got}, the server ${want[i].n[n]}`);
    });
  });
}

// the simulator against the odds, with random numbers that are the same every time
let seed = 12345;
const random = () => {
  seed = (seed + 0x6d2b79f5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
};
D.events = events;
let far = 0, tried = 0;
const KILLS = 40000, busy = D.monsters.filter(m => m.o || m.a || m.x).slice(0, 90);
for (const m of busy) {
  const s = { ...none, share: 0.5 }, odds = L.drops(D, m, s), list = L.rolls(D, m, s), got = {};
  for (let k = 0; k < KILLS; k++) for (const i of new Set(L.kill(D, list, random))) got[i] = (got[i] || 0) + 1;
  for (const i in odds) {
    const p = odds[i].p;
    if (odds[i].box !== undefined || !(p > 0)) continue;
    tried++;
    // an Arena boss's odds are close rather than exact for an item with two rolls of its own
    const by = Math.abs((got[i] || 0) / KILLS - p), sigma = Math.sqrt(p * (1 - p) / KILLS);
    if (by > 5 * sigma + (m.a ? 0.01 * p : 0) + 1 / KILLS && ++far <= 10) console.log(`${m.i}: ${D.items[i].n} rolled ${(got[i] || 0) / KILLS}, the odds say ${p}`);
  }
}
console.log(`${rows} chances compared with the server's, ${wrong} wrong; ${tried} odds compared with ${KILLS} simulated kills, ${far} too far off`);
if (skipped.length) console.log("not compared:", skipped.join(", "));
process.exit(wrong || far || !rows ? 1 : 0);
