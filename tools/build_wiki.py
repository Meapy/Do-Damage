"""The wiki's data and Markdown, which tools/wiki_site.py builds the wiki with (this file's own build() made
the old wiki, and running it builds the new one). The old wiki: one page per guide, in the site's look,
with a sidebar, links between the pages and a search over all of them.

    python tools/build_wiki.py [--out build/site]      # tools/build_site.py runs it too

- The guides are Markdown, website/wiki/<page>.md, written by hand for players. A front matter
  block names the page: title, nav order, section, sprite, eyebrow, summary (the search engines'
  description), blurb (one plain line under the title and on its card), and image and image_alt
  (a screenshot beside the title, and on its card on the wiki home). The Markdown is the plain
  subset in `markdown()`: ## and ### headings, paragraphs, - and 1. lists, > notes, | tables,
  `code`, **bold**, *italics*, [links](page.html) and inline HTML such as <kbd>.
- A note starting **In short:**, **Tip:** or **Careful:** gets its own colour and title, and may
  hold a - list. A page's In short box stands in its head, under its title and beside its
  screenshot. Every guide starts with one: what a player most needs from the page, in a few lines.
- `![Title: what it shows](name)` on a line of its own is a screenshot from website/screenshots/
  (name.webp and name-small.webp), opening full size in the site's lightbox.
- The wiki home (index.md) is built from {{gen:wiki-hero}} (the big search box and HOME_TRIES),
  {{gen:wiki-start}} (the "Where do you want to start?" tiles, HOME_START) and {{gen:wiki-map}}.
- `{{gen:<name>}}` on a line of its own is replaced by a section built from the game's data
  (GENERATORS below: the dungeon list, the classes, the commands, the Oryx chain, the shops, the
  pets and more), and `{{v:<name>}}` in the text by a number read from the code (VALUES), so the
  pages stay true as the game changes. Run `python tools/wiki_data.py` to see what the data says.
- Every page names its `section:` in the front matter, and `nav:` orders the pages (a section
  comes where its first page does). The sidebar lists every page under its section, the
  breadcrumbs and the wiki home's page map ({{gen:wiki-map}}) follow the sections, and Previous
  and Next walk the pages in that order. A page with two or more ## headings lists them under its
  own entry in the sidebar ("On this page", the one being read marked).
- In the browser (wiki.js) each ## section folds into a panel showing what it holds and its first
  line; a long page starts with them all closed. Three or more ### (or ####) headings over tables
  or card lists become a list that opens one at a time, and a long table gets a filter, its first
  rows and sortable columns. Write pages as plain sections: the folding needs nothing in the
  Markdown, and without the script everything shows open.
- The search index is loaded only when someone searches (palette.js loads it, wiki.js uses it).
- The Gear statistics page (gear-statistics.md) takes its tables from tools/wiki_balance.py.
- The Loot Simulation page (loot-simulation.md) takes its bosses' drops from tools/wiki_loot.py, and
  wiki/loot.js shows and rolls them.
- The gear pages (wiki/gear/, one per kind of item, and wiki/classes/, one per class) are built
  whole from the game's data by tools/wiki_gear.py, with the item sprites (wiki/icons.css and
  wiki/sheets/).
- Other files in website/wiki/ (wiki.js) are copied as they are. The search index is written to
  wiki/search-index.js, from every page's sections and every item.
"""
import argparse
import hashlib
import html
import json
import os
import re
import shutil
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wiki_data as wd  # noqa: E402
import wiki_balance  # noqa: E402
import wiki_gear  # noqa: E402
import wiki_quests  # noqa: E402
import wiki_community  # noqa: E402
import wiki_pass  # noqa: E402
import wiki_loot  # noqa: E402

ROOT = wd.ROOT
SRC = os.path.join(ROOT, "website", "wiki")

# The words for each command a regular player can use: the list itself (and who can use what)
# comes from the code, so a new command shows up with "(no description yet)" until it's added here.
COMMAND_HELP = {
    "commands": "Lists every command you can use.",
    "wiki": "Sends you a link to the <a href=\"https://www.dodmg.com/wiki\">Do Damage wiki</a>.",
    "discord": "Shows the invite to the <a href=\"https://discord.gg/YTYWTFDRCD\">Do Damage Discord</a>, with a button that opens it so you can join.",
    "nexus": "Back to the Nexus from anywhere (the <kbd>R</kbd> key does the same).",
    "realm": "Into Realm 2, the one its Nexus portal leads to, from anywhere (as <code>/realm2</code>). See <a href=\"realm-2.html\">Realm 2</a>.",
    "realm2": "Into Realm 2, the one its Nexus portal leads to, from anywhere. See <a href=\"realm-2.html\">Realm 2</a>.",
    "godlands": "To the Godlands, the realm's richest and most dangerous part. Works from anywhere: outside a realm it takes you to Realm 2 first.",
    "vault": "To your vault.",
    "hardmode": "The Hard Mode week: this week's ten most active Hard Mode characters and what each place pays, last week's winners, your place and your vault space. <code>/hardmode dye &lt;metal&gt; [clothing|accessory|both]</code> dyes the character you're on in a metal your Hard Mode marks have reached (<code>/hardmode dye</code> lists them). See <a href=\"hard-mode.html\">Hard Mode</a>.",
    "guildhall": "To your guild's hall, from anywhere (or <code>/ghall</code>). See <a href=\"guilds.html\">Guilds</a>.",
    "guildinfo": "Your guild at a glance: its hall, guild fame, places on the guild boards, vault and the next hall (or <code>/ginfo</code>).",
    "guildvault": "The guild vault's log: who put in or took out what, the newest first: <code>/gvault [count]</code>.",
    "arena": "Into the Arena's next game, the one its Nexus portal leads to.",
    "crucible": "Into the Crucible, the boss-only tower over the Arena (round 50 of the Arena or a Gilded Realm Pass; one climb a day, two with the Pass). <code>/crucible status</code>: whether it's open to you, your climbs left today and the best climbs. See <a href=\"crucible.html\">The Crucible</a>.",
    "guide": "Your guide through the <a href=\"getting-started.html#your-first-steps\">First Steps</a>: <code>/guide talk</code>, <code>/guide go</code> (where your step is done), <code>/guide off</code> and <code>/guide on</code>.",
    "gear": "Free starter gear for your class, and a couple of boosters. See below for its limits.",
    "shop": "Opens a shop: weapons, abilities, armor, rings, consumables, keys and pets for fame, and the gold shops (elderkeys for the Elder dungeons' keys). With no name it lists the shops.",
    "sellfame": "Selling items for fame is now done at the Divine Forge in the Nexus; this points you to it.",
    "forge": "To the Divine Forge in the Nexus, from anywhere: you arrive in front of it, ready to forge or sell.",
    "quests": "Your quests, today's reward and your achievements in the chat (the <kbd>J</kbd> key opens the quest log, where you claim them).",
    "warcaller": "To the Warcaller on the Nexus's Arena island, from anywhere: you arrive in front of him, ready to see the <a href=\"community-goals.html\">community goals</a> and claim their rewards.",
    "pass": "Your <a href=\"realm-pass.html\">Realm Pass</a> in the chat: the season, your tier, the XP to the next and the time left (<kbd>Y</kbd> opens the pass itself). <code>/pass title off</code> hides a Gilded pass's [Gilded] chat title, <code>/pass title on</code> shows it again.",
    "goals": "This week's <a href=\"community-goals.html\">community goals</a> in the chat: how far the realm has come, and your part. The Warcaller on the Nexus's Arena island shows them and pays their rewards.",
    "champions": "The Hall of Champions in the chat: every board's top three and your own places and rewards. The Champions Monument in the Nexus's east ward shows it all.",
    "market": "To the Market Broker in the Nexus's market square, from anywhere: the <a href=\"marketplace.html\">Marketplace</a>, where players sell to each other for fame.",
    "sell": "Lists an item on the <a href=\"marketplace.html\">Marketplace</a> without opening it: <code>/sell &lt;slot&gt; &lt;price&gt; [days]</code>, the slot 1-8 (9-16 for the backpack), for 1 to 7 days (3 if not given).",
    "forgelist": "The recipes are in the Divine Forge's window, in the Nexus; this points you to it.",
    "shinies": "The best <a href=\"equipment.html#shiny-items\">Shiny items</a> ever found, and how many dropped for you.",
    "trade": "Asks a player to trade: <code>/trade &lt;name&gt;</code>. Needs 2 rank stars; clicking a player's name and choosing Trade doesn't.",
    "visit": "Asks a player to let you join them in their dungeon, the Arena or another instance: <code>/visit &lt;name&gt;</code> (<code>/visit cancel</code> takes it back). See <a href=\"#visiting-a-friend\">Visiting a friend</a>.",
    "summon": "Asks a player to come to your dungeon, the Arena or another instance: <code>/summon &lt;name&gt;</code> (<code>/summon cancel</code> takes it back). See <a href=\"#visiting-a-friend\">Visiting a friend</a>.",
    "back": "With a Gilded <a href=\"realm-pass.html\">Realm Pass</a>: takes you back into the last dungeon, Arena or other instance you left, once for each, apart from <code>/visit</code>'s and <code>/summon</code>'s trips. See <a href=\"#visiting-a-friend\">Visiting a friend</a>.",
    "help": "From a dungeon or instance, asks online players in the Nexus or a realm to join you, and calls some of the Lantern Company; in Realm 2 the Company comes to you. See <a href=\"#visiting-a-friend\">help calls</a>.",
    "dismiss": "Sends off the Lantern Company, the NPC adventurers <code>/help</code> brings.",
    "phelp": "Like <code>/help</code>, but asks online party members in the Nexus or a realm.",
    "ghelp": "Like <code>/help</code>, but asks online guild members in the Nexus or a realm.",
    "yes": "Says yes to the player asking to visit or summon you (the <b>Yes</b> of the box in the corner).",
    "no": "Says no to the player asking to visit or summon you (the <b>No</b> of the box in the corner).",
    "tell": "Whispers to a player: <code>/tell &lt;name&gt; &lt;message&gt;</code> (or press <kbd>Tab</kbd>).",
    "guild": "Says something in guild chat (or press <kbd>G</kbd>).",
    "party": "Says something in party chat (or press <kbd>P</kbd>).",
    "pinvite": "Invites a player to your party (and makes the party if you have none).",
    "paccept": "Joins a party you were invited to: <code>/paccept &lt;party id&gt;</code>.",
    "pleave": "Leaves your party.",
    "pclose": "Closes the party you lead.",
    "premove": "Removes a player from the party you lead.",
    "pinfo": "Shows your party.",
    "pinviteworld": "Invites your party to the dungeon you're in.",
    "pjoin": "Joins the dungeon your party leader invited you to.",
    "invite": "Invites a player to your guild (officers and up).",
    "guildkick": "Removes a player from your guild.",
    "guildwho": "Lists your guild's members who are online.",
    "who": "Lists the players in your world.",
    "swho": "Lists everyone online and the world each is in, on every world server (during an update, the old one's players too).",
    "where": "Says where a player is: <code>/where &lt;name&gt;</code>.",
    "online": "How many players are online.",
    "servers": "The world servers and how many players each has.",
    "world": "Which world you're in and how many players are there.",
    "teleport": "Teleports you to a player in the same world: <code>/tp &lt;name&gt;</code>.",
    "position": "Your position on the map.",
    "glass": "Whether the Scrying Glass in the Nexus may show you: <code>/glass off</code> keeps you out of it, <code>/glass on</code> lets it show you again; with neither it says which you chose.",
    "boosts": "Your loot and experience boosts and how long they last.",
    "getquest": "Says which monster your quest arrow points at.",
    "stats": "Your character's stats.",
    "rules": "The server's rules.",
    "ignore": "Hides a player's chat: <code>/ignore &lt;name&gt;</code>; <code>/unignore</code> shows it again.",
    "unignore": "Shows an ignored player's chat again.",
    "lock": "Locks a player (they show first in your lists); <code>/unlock</code> undoes it.",
    "unlock": "Unlocks a player.",
    "afk": "Pauses you while no monster is within 10 tiles (not in the Arena, and never in the Black Between). Again to unpause.",
    "pause": "The same as /afk.",
    "arenas": "Lists the Arena games running now.",
    "leaderboard": "The best Arena waves of the current season, solo runs and group runs apart; <code>/leaderboard 1</code> for Season 1.",
    "gleaderboard": "The guilds with the most fame.",
    "uptime": "How long the game has been up (server updates don't stop it), and how long ago the current server took over.",
    "restartwhen": "When the world server next restarts.",
    "removepet": "Sends your pet away.",
    "fixpots": "Repairs your potion storage if it shows nothing.",
    "checkid": "Shows your account and player ids (for bug reports).",
}
# commands players see in the list but that don't do anything useful for them
# besides those /commands leaves out (ListAsCommand => false)
COMMAND_HIDDEN = {"join"}


# --- Markdown ------------------------------------------------------------------------------------
def slugify(text):
    text = re.sub(r"<[^>]+>", "", text)
    text = html.unescape(text).lower()
    return re.sub(r"[^a-z0-9]+", "-", text).strip("-") or "section"


def inline(text):
    """Inline Markdown in a line of text, which may hold HTML already."""
    # escape what isn't HTML: a & that isn't an entity, a < that doesn't start a tag
    text = re.sub(r"&(?!#?\w+;)", "&amp;", text)
    text = re.sub(r"<(?![/a-zA-Z!])", "&lt;", text)
    codes = []

    def keep(m):
        codes.append("<code>%s</code>" % m.group(1).replace("<", "&lt;"))
        return "\x00%d\x00" % (len(codes) - 1)
    text = re.sub(r"`([^`]+)`", keep, text)
    text = re.sub(r"\*\*([^*]+)\*\*", r"<strong>\1</strong>", text)
    text = re.sub(r"(?<![*\w])\*([^*\s][^*]*)\*(?!\w)", r"<em>\1</em>", text)
    text = re.sub(r"\[([^\]]+)\]\(([^)\s]+)\)", r'<a href="\2">\1</a>', text)
    return re.sub(r"\x00(\d+)\x00", lambda m: codes[int(m.group(1))], text)


CALLOUTS = {"Tip": "tip", "Careful": "careful", "In short": "short"}
SHOTS = os.path.join(ROOT, "website", "screenshots")


def shot_src(name):
    """A screenshot's address from a page: website/screenshots/<name>.webp (and -small.webp), with
    @SITE@ for the site's root, which render() fills in for the page's folder."""
    if not os.path.isfile(os.path.join(SHOTS, name + ".webp")):
        raise SystemExit("wiki: no screenshot website/screenshots/%s.webp" % name)
    small = name + "-small.webp"
    return ("@SITE@screenshots/%s.webp?v={{BUILD}}" % name,
            "@SITE@screenshots/%s?v={{BUILD}}" % small if os.path.isfile(os.path.join(SHOTS, small)) else "")


def figure(caption, name, cls="shot"):
    """`![Title: what it shows](name)`: a screenshot from website/screenshots/ with its caption,
    opening full size in the site's lightbox (site.js)."""
    big, small = shot_src(name)
    title, _, text = caption.partition(": ")
    if not text:
        title, text = "", title
    srcset = ' srcset="%s 640w, %s 1600w" sizes="(max-width: 900px) 100vw, 860px"' % (small, big) if small else ""
    return ('<figure class="%s"><a href="%s"><img src="%s"%s width="1600" height="900" loading="lazy" decoding="async" alt="%s"></a>'
            '<figcaption class="cap">%s%s</figcaption></figure>' % (
                cls, big, big, srcset, esc(plain(inline(caption))),
                "<strong>%s</strong> " % inline(title) if title else "<strong></strong>", inline(text)))


def markdown(text, generate):
    """The wiki's Markdown to HTML; generate(name) gives a {{gen:name}} section's HTML."""
    out = []
    lines = text.split("\n")
    i = 0
    used = set()

    def heading(level, title):
        ident = slugify(title)
        n = 2
        base = ident
        while ident in used:
            ident = "%s-%d" % (base, n)
            n += 1
        used.add(ident)
        return '<h%d id="%s"><a class="anchor" href="#%s" aria-hidden="true">#</a>%s</h%d>' % (
            level, ident, ident, inline(title), level)

    while i < len(lines):
        line = lines[i]
        s = line.strip()
        if not s:
            i += 1
            continue
        m = re.match(r"\{\{gen:([\w-]+)\}\}$", s)
        if m:
            out.append(generate(m.group(1), used))
            i += 1
            continue
        m = re.match(r"(#{2,4})\s+(.*)$", s)
        if m:
            out.append(heading(len(m.group(1)), m.group(2)))
            i += 1
            continue
        m = re.match(r"!\[(.*)\]\(([^)\s]+)\)$", s)
        if m:
            out.append(figure(m.group(1), m.group(2)))
            i += 1
            continue
        if s.startswith(">"):
            block = []
            while i < len(lines) and lines[i].strip().startswith(">"):
                block.append(lines[i].strip()[1:].strip())
                i += 1
            # paragraphs (split by an empty > line) and - lists
            parts = []  # [("p", text) or ("li", text)]
            for b in block:
                if not b:
                    parts.append(("gap", ""))
                elif b.startswith("- "):
                    parts.append(("li", b[2:]))
                elif parts and parts[-1][0] in ("p", "li"):
                    parts[-1] = (parts[-1][0], parts[-1][1] + " " + b)
                else:
                    parts.append(("p", b))
            parts = [p for p in parts if p[0] != "gap"]
            # > **Tip:**, **Careful:** and **In short:** notes each have their own look and title
            kind = re.match(r"\*\*(Tip|Careful|In short)[:.]?\*\*\s*", parts[0][1]) if parts else None
            cls, title = "note", ""
            if kind:
                cls += " " + CALLOUTS[kind.group(1)]
                title = '<p class="callout-title">%s</p>' % kind.group(1)
                parts[0] = (parts[0][0], parts[0][1][kind.end():])
            html_parts = []
            for tag, text in parts:
                if not text.strip():
                    continue
                if tag == "li":
                    if html_parts and html_parts[-1].startswith("<ul>"):
                        html_parts[-1] = html_parts[-1][:-5] + "<li>%s</li></ul>" % inline(text)
                    else:
                        html_parts.append("<ul><li>%s</li></ul>" % inline(text))
                else:
                    html_parts.append("<p>%s</p>" % inline(text))
            out.append('<aside class="%s">%s%s</aside>' % (cls, title, "".join(html_parts)))
            continue
        if s.startswith("|"):
            rows = []
            while i < len(lines) and lines[i].strip().startswith("|"):
                rows.append([c.strip() for c in lines[i].strip().strip("|").split("|")])
                i += 1
            head, body = rows[0], [r for r in rows[1:] if not all(re.match(r"^:?-+:?$", c) for c in r)]
            out.append('<div class="table-wrap"><table><thead><tr>%s</tr></thead><tbody>%s</tbody></table></div>' % (
                "".join("<th>%s</th>" % inline(c) for c in head),
                "".join("<tr>%s</tr>" % "".join("<td>%s</td>" % inline(c) for c in r) for r in body)))
            continue
        m = re.match(r"(-|\d+\.)\s+", s)
        if m:
            ordered = m.group(1) != "-"
            items = []  # [text, then what's listed under it (indented by four)]
            while i < len(lines):
                t = lines[i]
                mm = re.match(r"\s*(-|\d+\.)\s+(.*)$", t)
                if mm and items and t.startswith("    "):
                    items[-1].append(mm.group(2))
                elif mm:
                    items.append([mm.group(2)])
                elif t.startswith("  ") and t.strip() and items:
                    items[-1][-1] += " " + t.strip()
                else:
                    break
                i += 1
            tag = "ol" if ordered else "ul"
            out.append("<%s>%s</%s>" % (tag, "".join("<li>%s%s</li>" % (
                inline(x[0]), "<ul>%s</ul>" % "".join("<li>%s</li>" % inline(y) for y in x[1:]) if x[1:] else "") for x in items), tag))
            continue
        para = [s]
        i += 1
        while i < len(lines) and lines[i].strip() and not re.match(r"(#{2,4}\s|>|\||-\s|\d+\.\s|\{\{gen:)", lines[i].strip()):
            para.append(lines[i].strip())
            i += 1
        out.append("<p>%s</p>" % inline(" ".join(para)))
    return "\n".join(out)


def front_matter(text):
    meta = {}
    if text.startswith("---"):
        head, _, text = text[3:].partition("\n---")
        for line in head.strip().splitlines():
            k, _, v = line.partition(":")
            meta[k.strip()] = v.strip()
        text = text.lstrip("\n")
    return meta, text


# --- Generated sections --------------------------------------------------------------------------
def esc(s):
    return html.escape(str(s), quote=True)


def pct(c):
    if c is None:
        return ""
    if c >= 1:
        return "always"
    v = c * 100
    return ("%.1f%%" % v).replace(".0%", "%") if v >= 1 else ("%.2g%%" % v)


def nice(ids, d, limit=None):
    names = []
    for i in ids:
        n = d.name(i)
        if n not in names:
            names.append(n)
    if limit and len(names) > limit:
        return ", ".join(names[:limit]) + " and %d more" % (len(names) - limit)
    return ", ".join(names)


# objects that drop a portal for an event, named for players by the event
WHO = {"Hermit portal maker": "Hermit God", "Encounter Altar": "The Statues", "Tomb Boss Anchor": "the Tomb's bosses"}


def who(d, m):
    """A monster's name for players; Oryx's stages that share a display name are numbered."""
    if m in WHO:
        return WHO[m]
    st = re.match(r"Oryx the Mad God (\d)$", m)
    if st and d.name(m) == "Oryx the Mad God":
        return "Oryx %s" % st.group(1)
    # an Elder boss shown with its regular version's name (the Elder Tomb's Bes, Nut and Geb)
    if m.startswith("Elder ") and not d.name(m).startswith("Elder ") and d.name(m) == d.name(m[len("Elder "):]):
        return "Elder " + d.name(m)
    return d.name(m)


def with_article(name):
    """"an Oryx's Castle Key", "an XP Booster", "a Loot Drop Potion"."""
    return ("an " if re.match(r"[AEIOU]|X[A-Z]", name) else "a ") + name


def unique(drops, d):
    """(monster, chance) pairs, likeliest first, one per name players see."""
    out, seen = [], set()
    for m, c in sorted(drops, key=lambda s: -(s[1] or 0)):
        if who(d, m) not in seen:
            seen.add(who(d, m))
            out.append((m, c))
    return out


def joined(parts):
    parts = [p for p in parts if p]
    if len(parts) <= 1:
        return "".join(parts)
    return ", ".join(parts[:-1]) + " and " + parts[-1]


HIDDEN_MONSTER = re.compile(r"Admin|Test(?!Chicken)|XP\b|Spawner|spawner|Controller|Event Hive Corpse|Loot Balloon|Loot Chest|Treasure Cache|Ivory Loot")
# bosses a script brings in, which the dungeon's map doesn't place
BOSS_OVERRIDE = {"Tomb of the Ancients": "Tomb Defender", "Elder Tomb of the Ancients": "Elder Tomb Defender",
                 "Ice Tomb": "Kaldrun, the Rime Warden", "Elder Ice Tomb": "Elder Kaldrun, the Rime Warden",
                 "Ice Cave": "ic Esben the Unwilling", "Elder Ice Cave": "Elder ic Esben the Unwilling",
                 "The Shatters": "shtrs The Forgotten King",
                 "The Elder Shatters": "Elder shtrs The Forgotten King",
                 "Haunted Cemetery": "Ghost of Skuld", "Elder Cemetery": "Elder Ghost of Skuld",
                 "Cultist Hideout": "LH Malus 2",
                 "Lost Halls": "LH Marble Colossus", "The Void": "LH Void Entity",
                 "Elder Lost Halls": "Elder LH Marble Colossus", "Elder Cultist Hideout": "Elder LH Malus 2",
                 "The Elder Void": "Elder LH Void Entity",
                 "Belladonna's Garden": "vlntns Botany Bella",
                 "Beachzone": "Masked Party God", "Elder Beach Zone": "Elder Masked Party God",
                 "Hidden Interregnum": "The Wanderer", "The Machine": "Null",
                 "Lair of Draconis": "LOD Ivory Wyvern", "The Ivory Wyvern": "LOD Ivory Wyvern", "The Elder Ivory Wyvern": "Elder Ivory Wyvern",
                 "Lair of Elder Draconis": "Elder Ivory Wyvern",
                 "Lair of Shaitan": "md1 Head of Shaitan",
                 "Woodland Labyrinth": "Murderous Megamoth", "Magic Woods": "MW Fountain Spirit",
                 "Cave of A Thousand Treasures": "Golden Oryx Effigy", "The Black Between": "The Mysterious One",
                 "The Duat": "Kheperu, the Many-Formed",
                 "Candyland Hunting Grounds": "Cupcake", "Secluded Thicket": "Xolotl the Lightning God"}
BOSS_PROPS = re.compile(r"Spawner|spawner|Wall|Sarcophagus|Present|Chest|Anchor|Gate|Tooky|Totem$")
EQUIP_SLOTS = set(wd.SLOT_NAMES)
ORYX_CHAIN = ["Oryx's Castle", "Oryx's Chamber", "Chicken Chamber", "Wine Cellar", "Oryx's Sanctuary",
              "Oryx's Inferno", "Oryx's Elysium"]
SKIP_WORLDS = {"Admin Room", "Admin Arena", "Shop", "?????", "Lair of Shaitan New Auru", "Arena"}
# difficulty from the boss's health: the upper bound of each of six steps
DIFFICULTY = [6000, 20000, 45000, 90000, 160000]
DIFFICULTY_WORDS = ["Beginner", "Easy", "Medium", "Hard", "Very hard", "Endgame"]


# how a world opens that no dropped portal or key leads to: from another dungeon's own work (the
# Elder Lost Halls' controller places the hideout's portal; the vial's ChangeObject works on the
# Elder mark there, Player.UseItem.cs ChangeObjectTarget)
OPENS_FROM = {
    "Elder Cultist Hideout": "One run in four the Elder Lost Halls' Colossus room opens it, in place of the Elder "
                             "Marble Colossus.",
    "The Elder Void": "Use a Vial of Pure Darkness in the Elder Lost Halls, where the Elder Marble Colossus fell, to "
                      "open it (it drops from Malus and the Elder Malus).",
    # RealmManager.OpenHive, not a drop
    "The Nest": "The realm's Killer Bee Nest opens it, beside the Hive's portal, when its last guardian bee falls.",
    "The Ivory Wyvern": "The Ivory Wyvern Key opens it: a reward for the week's community goals.",
}


MANOR_NOTE = ("Lord Ruthven wakes as you come near and throws four coffins out round his rug. He flies unseen "
              "from corner to corner of it, a ring of shots as he leaves each and bats in his wake, and can be "
              "hurt only once he has landed, between his volleys of daggers. At half health he flies to the "
              "middle: his coffins open and can be hurt while he can't, and with them broken he circles the "
              "middle, open to hurt again. Armor Guards turn as they shoot, and leave their Helmet Head to "
              "hunt on when they fall. The Manor is laid out anew each visit: a run of rooms north to his "
              "hall, with branches off it. In about a third of runs breakable shelves in a room's north wall "
              "hide a treasure room with a Coffin, which at three quarters of its health lets out Nosferatu "
              "and bats; closets of breakable shelves hide a Nosferatu or, now and then, a Coffin Deux.")
JUNGLE_NOTE = ("Mixcoatl sleeps among four Boss Totems until someone strikes him. He dances where he slept, unhurt, "
               "while each totem calls Totem Spirits, then fights for ten seconds before the next dance: a wheel of "
               "eight triple shots, one way after another, or six fireballs thrown at you. At half health he rallies, "
               "unhurt again, with rings of shots round him and walls of fire from all four totems, then comes after "
               "you with rings and wheels while the walls keep coming, further apart. The totems can't be hurt, and "
               "fall when he does. The jungle is laid out anew each visit: a winding trail of clearings to his, with "
               "five more off it. The Mask tribe dances round its fires, which throw fireballs and heal it, as the "
               "shamans do. A Jungle Totem keeps calling spirits until it's broken. Basilisks keep their distance "
               "and their babies stay by them. The bright plants can be cut down.")
THICKET_NOTE = ("Three bosses, one behind another, each behind a door that shuts while the fight is on. Tezcacoatl wakes "
                "as you come near. At nine tenths of his health he calls three Adult Basilisks and at three quarters "
                "three more, which can't be hurt and circle him or hunt you as his fight goes on. At a quarter they go "
                "to the six points of his web, and he can't be hurt until all six are dead. El Dorado, a golden idol, "
                "can't be hurt while one of his tribesmen fights for him: one comes at 80%, 60% and 40% of his health, "
                "in any order, and when it falls its masks in the walls start to shoot. Between them he marks the "
                "floor: be off the marked part when it goes off. Xolotl the Lightning God stands among four Lightning "
                "Totems. Lightning follows crosshairs on the ground; at a tenth of his health he can't be hurt until "
                "the totems are broken, and then not at all. Live through his storm for twenty seconds, close to him, "
                "and when he stops to catch his breath (huffing, flashing blue) lead a crosshair onto him: his own "
                "lightning is what kills him. The way out opens when he falls.")
LOCKER_NOTE = ("The ship is laid out anew each visit: wide halls with cabins off them behind coloured doors. "
               "The Purple Key lies in the cabin you start in; each key opens the doors of its colour, behind "
               "which lies the next, and Davy Jones waits behind the yellow ones. "
               "Davy Jones hides in his cabin until you come near, then chases the nearest player, slashing. He "
               "can be hurt only with all eight lanterns round his cabin lit: bring a dark lantern below a "
               "tenth of its health to light it (it mends itself), and a lit one goes dark again after 23 "
               "seconds while any other is still dark. While lanterns are lit he walks, and Ghost Pirate Srs "
               "rise out of the deck to fight for him. With all eight lit his pirates vanish, he breathes, and "
               "then he can be hurt for a quarter of his health or ten seconds before he puts the lanterns out, "
               "each with a ring of blasts. Lil' Ghost Pirates hide all over the ship and rise at random as you "
               "pass, Violent Spirits come back once where they fell has been quiet a while, and Zombie Pirate "
               "Srs stand armoured until you step close. Some rooms hold a Sunken Treasure, which spills lost "
               "souls when it's low.")


MEGAMOTH_NOTE = ("Seventeen to twenty-one clearings, joined in a new way each visit by dark passages that hide whoever "
                 "is in them; five clearings lie between the way in and hers. Goblins rush you, their mages' leaf magic "
                 "stops you using your ability for two seconds, and an Ultimate Squirrel's acorns stop you shooting. "
                 "Mama Megamoth trails stunning dust and charges, keeping Mini Megamoths about her; the minis "
                 "heal the others. At half health she turns untouchable and calls six more: kill them all and she "
                 "lets out a ring of stunning dust, then fights to the end with turning shotguns.")
DREADSTUMP_NOTE = ("Dreadstump sleeps, untouchable, until you come near. Below 35% he takes to his spot and calls "
                   "his cannons, which fire across his room from the walls until he dies; below 25% he is armoured "
                   "and trades insults with volleys.")
SEPTAVIUS_NOTE = ("Septavius' ghosts take their places round him: he can't be hurt until every ghost in his room is "
                  "dead. He rises, untouchable for a moment, at 70% and at 33%, the second time with his own ghosts, "
                  "whom you must kill before he fights on.")
STHENO_NOTE = ("Stheno fights in rounds: fanned daggers and bombs on you, bombs in a diamond and a square round "
               "her, then a turning ring of eyes. Between rounds she can't be hurt and throws out her swarm.")

NEST_NOTE = ("Laid out anew each visit: five rooms from where you arrive to the Killer Bee Queen's "
             "chamber, and three branches off them. Break the walls sealing the halls out of the first room. "
             "Soldier Bees call Killer Bees and, below 30%, fly to the nearest Mini Killer Bee Nest to heal; "
             "eggs break at the first hit into larvae. The Queen wakes when you come near. At 90% she floods "
             "her room: anyone outside it is brought in, the way in turns to venom and the ring of floor "
             "round her pool sinks; it all drains when she dies. At a quarter of her health three hives grow "
             "along the walls: break them below 90% before they hatch Adolescent Beehemoths, which heal her. "
             "At the end of one branch the Beekeeper's laboratory opens as you come up to it; his computer "
             "asks for a password once he's dead.")

DRACONIS_NOTE = ("The Altar of Draconis stands in the middle of the hall, a dragon's statue on each side. Break a statue "
                 "to choose that dragon, then step through the teleporter where it stood: the order is yours, and it "
                 "shapes everything after. The first dragon slain changes the next ones' rooms (Pyyr's fire, Nikao's "
                 "water, Limoz's poison, Feargus's dark), the second lends them his shots and the third turns on the "
                 "last one's shards. Each dragon sleeps, armored, until hit, then fights in phases by his health: "
                 "Pyyr charges round his room, Nikao dives under the flood and comes up elsewhere, Limoz hides behind "
                 "circling shields, Feargus vanishes in smoke and sends his shades. Slain, he turns to stone: go "
                 "through his Death Statue, and his soul brings his loot to the hall, for everyone who fought him. "
                 "With all four souls free the Ivory Wyvern takes the Altar's place, with the last dragon slain at its "
                 "side. At 80% and 40% the other three statues raise a barrier: break the statues to bring "
                 "it down. Mirror Wyverns copy its attacks. Below 5% it falls at the next blow.")
WYVERN_NOTE = ("The hall of the Lair of Draconis with the four dragons already slain, in an order picked at random "
               "each visit, which decides the dragon at its side and the shots of the orbs and mirrors. At 80% and 40% "
               "three dragon statues raise a barrier round it: break them to bring it down. Below 5% it falls at the "
               "next blow.")

CRAWLING_NOTE = ("Web-strewn tunnels down to the Son of Arachna's web. Eggs on the way hatch by colour: blue "
                 "into hatchlings, the others into grey, spotted, green or red spiders. The web gate before "
                 "her lair must be broken. She sleeps until you come near, then spins her web's nine spokes, "
                 "which fire along their lines all fight long, and fights in four rounds. Each round opens "
                 "with her shielded: break one of her four giant egg sacs to end it (once one is down to "
                 "half, the others heal and shield). While the yellow sac lives she is fast, the red her "
                 "shots hit harder, the silver she is armoured. Then she fights until 75, 50 and 25%: rings "
                 "and aimed shots, scattered pairs; from the third round she runs across her lair leaving "
                 "stars behind and spits where she stops; a Goliath, a Stalker and a Creeper spider join "
                 "her in turn. Her death opens a Realm Portal where she stood.")

WOODS_NOTE = ("Laid out anew each visit: 12 to 14 glades joined by paths through the forest, four of them "
              "on the way from where you arrive to the Fountain Spirit's, each with its fairies. She sleeps "
              "under her fountain until you come near and greets you; the first blow wakes her, and from then "
              "on the four small fountains round her send out fairies while she lives. Behind her fountain, "
              "shielded and then armoured, she throws water four ways, straight and diagonal by turns. At seven "
              "eighths of her health she rises from it, growing and healing while she can't be hurt, then "
              "fights by turns, resting at her spot between them.")

LAB_NOTE = ("Laid out anew each visit: rooms of vats, cages and Tesla Coils from where you arrive to Dr "
            "Terrible's, more off the way, some walled off by breakable walls. He can't be hurt until you "
            "come near; then he fights in rounds: twenty seconds in the open, three of his four gas spawners "
            "flashing a warning and then firing rings, a Green Potion thrown at you every two seconds and two "
            "turrets, and twenty seconds in his bubble, out of reach, while his cages let out cyborgs, "
            "escaped experiments and mini bots. Standing in a green vat near a Hexxer hexes, quickens and "
            "stuns you for up to 30 seconds; a blue vat by a DeHexxer cures it. His death opens a Realm Portal "
            "and wakes the Horrific Creation behind a secret wall, which opens once every Tesla Coil in the "
            "lab is broken. It can't be hurt while it walks, fires waves and shock rings, leaps at you and "
            "charges up rings of energy; lure its leap into a green vat and it turns into a pet for a few "
            "seconds, open to hurt, before it runs to a blue vat to wash it off. Its death opens another "
            "Realm Portal. In the Arena, where there are no vats, it can be hurt except as it starts to charge up.")

LABYRINTH_NOTE = ("Laid out anew each visit: 20 to 26 autumn rooms, the Megamoth Larva's five or six away from "
                  "where you arrive, entered from the south. Its turrets can't be hurt: walk between their "
                  "bursts. Three fights in one, each form rising where the last fell, unhurt for three seconds "
                  "as it goes home. The Megamoth Larva wakes as you come near; at a third of its health it goes home "
                  "and pukes round itself, and the puke burns whoever stands in it until the Murderous Megamoth "
                  "dies. The Mammoth Megamoth flies from corner to corner, then in circles, leaving slow shots "
                  "that stun; at half health it goes home and fires four widening fans, the sides and the "
                  "corners by turns. The Murderous Megamoth charges you between turning fans, then circles; "
                  "somewhere between two thirds and a fifth of its health it goes home and sends out slow rings "
                  "of leaves, which fill the room for ten seconds. Mini Larvae killed near the last two come "
                  "back as Micro Megamoth Sentinels, and those killed near the Murderous Megamoth as Guardians. A dark "
                  "passage off one of the rooms leads to the Swarm Tree, harmless until struck: then green stars "
                  "grow round it, near or far, and burst a second later, while it throws bombs three ways. It has "
                  "loot of its own and a Realm Portal, and six Sentinels fly out as it falls.")

PARASITE_NOTE = ("Laid out anew each visit: five rooms from where you arrive to the Nightmare Colony's, "
                 "and three chains of rooms off them, one now and then ending in the treasure room with the "
                 "Infested Chest. Breakable blockades wall the halls. Barrels stand on their slots: walk into "
                 "one and it rolls away from you and bursts where it stops or hits a monster, for about 1,000 "
                 "damage, breaking armour round it, yours too. The colonies can't be hurt until a barrel "
                 "bursts on them, and shield themselves again at half health; each lights its room as it "
                 "dies. The Nightmare Colony sleeps in the north wall, shielded, until a barrel bursts on it, "
                 "then fights in phases to 90, 75, 65, 50, 40, 25 and 15%: fans of shots, shielded again at "
                 "the start of each until the next barrel; at 90% and 15% the maws beside it pour sweeping "
                 "rays and bombs fall in threes; at 65% and 40% the maws open and rows of shots march down "
                 "from the wall. From its first rays the Support below it throws quieting bombs, the faster "
                 "the fewer colonies are left. Walking up to an obstacle makes it burst. "
                 "In the Arena, where there are no barrels, it wakes by itself and is shielded only for a second between phases.")

THEATRE_NOTE = ("Laid out anew each visit: a run of seven rooms from where you arrive to the Puppet "
                "Master's stage, with a dozen more off it, joined by short halls blocked with breakable "
                "walls. Most visits a side room or two holds an Oryx Puppet, a boss of its own that "
                "can't be hurt below 40% and 25% until it has moved on, and calls four guardian elements "
                "round it. The Puppet Master's helpers go when he dies.")

DOCKS_NOTE = ("Laid out anew each visit: islands and ships joined by walkways over the sea, from where you "
              "arrive to Jon Bilgewater's ship, with a booty room and a wreck off to the side. Its chest stays "
              "shut until the Admirals, Captains and Lieutenants near it are dead. Explosive barrels blow up "
              "when broken (120 damage round them) and cannons fire along the walkways. The Calamity Crab "
              "walks from island to island and won't follow you onto a ship. Jon walls off the way back "
              "below 80% and his ship breaks up as the fight goes on: cracks in the deck fall into the sea, "
              "and below 60% his parrot Bartholomew must die before he can be hurt again.")

TOMB_NOTE = ("Laid out anew each visit. You arrive in the gods' hall, beside the three statues; from it the "
             "tomb branches out to five sarcophagi, each guarded by its priests: kill them to open it. Break "
             "three and the gods wake, Bes first, then Geb and Nut. Mind the bomb traps on the floor: a "
             "switch nearby disarms the ones round it five seconds after you step on it. One visit in two a "
             "treasure room takes a sarcophagus's place; hurt its coffin and it throws out canopic jars, a "
             "scarab in each, before giving up its treasure.")

LIBRARY_NOTE = ("Laid out anew each visit. Avalon the Archivist wakes when you come near and flies between "
                "the nine squares of her reading room, leaving a Book Bomb on each she leaves: it goes off in a "
                "blast that silences, then four walls of pages with a gap to slip through. Below 70% she stays "
                "in the middle throwing books at the squares round her, with fireballs; below 35% she calls "
                "the Soulless and hops square to square, her armour broken while she flies. Corrupted "
                "switches wait in the rooms at the ends of the library's branches: step on each. With Avalon dead and every "
                "switch pressed, the Realm Eye calls you back to the entrance, where a wall burns away and "
                "the Corruption Phantom rises. It curses and heals whoever is in its room and bombs whoever "
                "keeps back, calling waves of wisps (it can't be hurt while any is left) before its spiral "
                "of bolts, spinners and stars. Beat it to free the Eye.")

BEACH_NOTE = ("Three hosts wait on the island, each with a game, in any order. Captain Pinch: shots slide off his crabs, so "
              "shoot the giant beach ball into them; a crab it bowls over lies belly up for a few seconds and can be hurt. With the "
              "crew gone, do the same to him. The Tiki Barkeep: three rounds of guests, with a toast between them that heals "
              "everyone nearby, then the barkeep. The Big Kahuna: five sets of waves, each with gaps marked by circles to stand in, "
              "then he surfs at you and can be hurt while he's wiped out. Each win lights a torch; the third starts the Masked Party "
              "God's fight. On the dance floor, stand on the colour he calls before the rest burns; the second time he sometimes "
              "calls one and means another. Defeat the conga line to leave him dizzy. Beach balls bounce until popped. At a "
              "quarter health his last song plays for 25 seconds: finish him by then, or he goes back to a quarter for an encore.")

BELLA_NOTE = ("Belladonna sleeps as a bud until she's hurt, then heals and opens. She spins behind streams of spears and leaves, then "
              "stands still for slow rings. At 85% she throws a ring of seeds that sprout and circle her: the spears go outwards, so "
              "fight from inside the ring and step out of the marked berry bombs. At 70% nothing hurts her until every seed is dead, "
              "with four walls of spears between you. Then flowers grow all over the garden, each marked by a circle while it opens: "
              "red ones hurt, white ones quiet, yellow ones slow. At 36% four buds circle her, and at 26% they root in the four beds "
              "and sweep the garden with spears: walk round with the arms. At 16% she can't be hurt and they can: kill all four. Then "
              "she lunges at somebody again and again, to the circle on the ground, and can only be hurt between lunges. In her last "
              "5% the flowers come back, with rings of bombs.")

INTERREGNUM_NOTE = ("One round room and five bosses. Black Blade Ozuchi starts alone and can be hurt from about 19 seconds after he "
                    "appears. At 66% he calls Izel and can't be hurt until she is under 30%: step out of her yellow lightning marks. "
                    "When Ozuchi is under 33%, he, Izel and two gates circle the room behind crosses of shots, so walk round with "
                    "them, while Pirate Queen Ramm whirls in the middle throwing bombs and Nefret circles with flaming skulls. "
                    "Nefret comes first: Ramm can't be hurt until Nefret is under 30%. Then all four fight together: bring "
                    "Izel, Ramm and Nefret under 5% and Ozuchi opens for the last time. They leave their loot, and the Wanderer "
                    "steps out. He talks between four named attacks and can only be hurt during them. Dodge this!: spinners show "
                    "where the axes will fly three seconds later. Ram Through!: he charges somebody new each second while his "
                    "shadows dash in from the corners. Sword Flurry!: four gates circle and the middle fills with axes. Shadestep!: "
                    "he walks after the nearest player and his shadows fan swords in from the sides. Standing right on him silences "
                    "you. At his last point of health he heals fully for the finale: rings of gates close in, and swords land "
                    "on the red circles and go off four times.")

MACHINE_NOTE = ("One round room adrift in falling code, with Null in the middle and twenty-three servers asleep round the edge. He "
                "throws rings of stars from the middle, then blinks to a side of the room and closes two lines of spikes on you. At "
                "80%, 60%, 40% and 20% of his health he can't be hurt and wakes one group of The Servers, picked at random, so no two "
                "runs meet the same ones; he's back when the last of them falls. Some guard each other: kill the snake from its tail, "
                "the three rings from the outermost in. \"Enable the firewalls!\": the edge of the floor burns and walls sweep in "
                "from both sides, so stay inside and step out of his bombs. \"Prepare to feel the DISCONNECT\": a quarter of the "
                "floor flashes twice and is gone for a second and a half. Whoever stands on it loses 150 health, armour or not, and "
                "is thrown to the nearest floor. \"I hope you're ready to crash and burn!\" brings both together, and \"The system is "
                "crashing!\" five streams of shots that wind one way and then back. At 10% he's beaten: keep out of what comes "
                "through the four rifts for ten seconds until everything reboots. The way in is The Glitch: when an event falls in a "
                "realm it sometimes breaks in there, and its death always leaves the portal.")

# what's particular about a dungeon's fight (a row of its card on the Dungeons page)
DUNGEON_FIGHT_NOTES = {
    "Belladonna's Garden": BELLA_NOTE,
    "Beachzone": BEACH_NOTE,
    "Hidden Interregnum": INTERREGNUM_NOTE,
    "The Machine": MACHINE_NOTE,
    "Elder Beach Zone": BEACH_NOTE + " The Elder hosts and god have twice the health, hit harder and attack a third more often.",
    "Forest Maze": MEGAMOTH_NOTE,
    "Pirate Cave": DREADSTUMP_NOTE,
    "Undead Lair": SEPTAVIUS_NOTE,
    "Snake Pit": STHENO_NOTE,
    "Elder Pirate Cave": DREADSTUMP_NOTE,
    "Elder Snake Pit": STHENO_NOTE,
    "Manor of the Immortals": MANOR_NOTE,
    "Elder Manor": MANOR_NOTE,
    "Davy Jones' Locker": LOCKER_NOTE,
    "Forbidden Jungle": JUNGLE_NOTE,
    "Elder Jungle": JUNGLE_NOTE,
    "Secluded Thicket": THICKET_NOTE,
    "Cursed Library": LIBRARY_NOTE,
    "Tomb of the Ancients": TOMB_NOTE,
    "Deadwater Docks": DOCKS_NOTE,
    "Puppet Master's Theatre": THEATRE_NOTE,
    "The Nest": NEST_NOTE,
    "Parasite Chambers": PARASITE_NOTE,
    "The Crawling Depths": CRAWLING_NOTE,
    "Lair of Draconis": DRACONIS_NOTE,
    "The Ivory Wyvern": WYVERN_NOTE,
    "Lair of Elder Draconis": DRACONIS_NOTE + " The Elder dragons and the Elder Wyvern have twice the health, hit harder "
                              "and attack a third more often.",
    "The Elder Ivory Wyvern": WYVERN_NOTE.replace("The hall of the Lair of Draconis", "The hall of the Lair of Elder Draconis")
                              + " The Elder Wyvern has twice the health, hits harder and attacks a third more often.",
    "Magic Woods": WOODS_NOTE,
    "Mad Lab": LAB_NOTE,
    "Woodland Labyrinth": LABYRINTH_NOTE,
    "Elder Davy Jones' Locker": LOCKER_NOTE,
    "Elder Lost Halls": "Late in his second life, below two fifths of it, the Elder Marble Colossus goes back to "
                        "the heart of his hall for his Reckoning: wheels of marble turning one way round him, "
                        "spikes the other, slow bullets rolling out between them. Walk with the wheels, between "
                        "their arms. One run in four his room opens the Elder Cultist Hideout instead, and a Vial "
                        "of Pure Darkness used where he fell opens the Elder Void.",
    "Elder Cultist Hideout": "Once Malus has taken his cultists' powers, he goes back to the centre of the star "
                             "after his own fire each time round and draws the Pentagram: Molek's flames land on its "
                             "five points and the five between them, and two five-armed spirals turn through them.",
    "The Elder Void": "At a tenth of its health the Elder Void Entity becomes a Singularity: back at the centre, "
                      "it throws its projections onto the four marks a third time and turns two spirals against "
                      "each other until it falls.",
    "The Elder Shatters": "Each of its three bosses has a phase the regular Shatters doesn't. Below 45% the Bridge "
                          "Sentinel turns armoured and spins two spirals round itself, slowing blades one way and "
                          "heavy bolts the other, throwing Blobombs between its swarms. The Twilight Archmage "
                          "throws fire portals as well as ice ones, and after his last blast casts an Eclipse of "
                          "piercing bolts, confusing blades and firebombs before going round his generators "
                          "again. The Forgotten King doesn't die at a tenth of his health: he comes out of "
                          "hiding for a last stand, fire and ice turning round him, with his guardians back at "
                          "his side.",
    "Elder Cemetery": "Each of its three bosses has a phase the regular Cemetery doesn't. Below 30% the Ghost "
                      "Bride dances her Last Waltz: her ghosts at her side, two pairs of bolts wheeling round her "
                      "and rings between, with a veil of light now and then. Below 40% the Grave Caretaker holds "
                      "a Last Burial, six blue flames thrown round him and two spirals turning. At a tenth of his "
                      "health the Ghost of Skuld doesn't die: he sings his Requiem from the centre of his crypt, "
                      "flaming skulls and the risen dead round him, until he is truly beaten.",
    "Elder Ice Cave": "Kill every Elder Big Yeti and Snow Bat Mama to open the Elder Inner Sanctum, where the "
                      "Elder Esben waits. While his crosses stand, icicles are thrown down on every player "
                      "(Frostfall, slowing); while he can be hurt he fights back as himself, fans of icicles and "
                      "a turning ring of ice (Unbound Rend). At a tenth of his health the cornus tears free: he "
                      "fades into mist, comes back at the heart of the sanctum, armoured, and turns two arms of "
                      "ice against each other with rings of piercing bolts, icicles raining and two shielded "
                      "kings at his side, for 16 seconds or until he falls.",
    "Elder Ice Tomb": "The Frozen Court fights as in the Ice Tomb, all three at once round the Heart of Winter, with "
                      "twice the health, harder hits and a third more attacks, and each has a phase the regular "
                      "Court doesn't, at 30% of its health. In Kaldrun's Avalanche Siege he can't be hurt while ice "
                      "closes in on the middle ring after ring: break the four pillars round it, or hold out for 25 "
                      "seconds. In Ysolde's Stolen Dawn the whole floor goes dark but for turning "
                      "slices of light: walk with them, and keep off the edge that glows, as the dark takes it "
                      "next. In Hrimgar's Great Hunt he marks a player as HUNTED and the ice breaks open wherever "
                      "they've trodden, so keep running and don't cross your own path. The last of the three left "
                      "calls the Long Night: its own last stand and the two fallen ones' by turns, until it falls "
                      "too.",
    "Elder Mad Lab": "Laid out anew each visit like the Mad Lab, and fought the same way, with twice the health, "
                     "harder hits and a third more attacks: Dr Terrible's rounds in the open and in his bubble, then, "
                     "once every Tesla Coil in the lab is broken, the Horrific Creation behind the secret wall. Each has "
                     "a phase the regular one doesn't, at 30% of its health. In Dr Terrible's Meltdown he never goes back "
                     "into his bubble, and gas floods three quarters of his room at a time: the floor glows red for about "
                     "two and a half seconds before it runs with gas, which burns for up to 90 at a time. One quarter is always left "
                     "clear, never the same one twice running, so be on your way to it while the floor glows. Below 30% the Creation is "
                     "Overcharged: it leaps twice as often, and a green vat no longer makes a pet of it. Lure its leap into "
                     "a blue vat instead: the water shorts it out, and for seven seconds it stands still, open to hurt.",
    "The Black Between": "Every shot here goes on through whoever it hits, so nobody can take the hits for the "
                         "rest of the group: each player has to dodge them. Once the fight starts the bridge falls "
                         "away into the void, all but the landing where players arrive (anyone on it is moved onto "
                         "the platform first): whoever comes late, through /help or the Rift, waits there safely "
                         "but can't cross until the Mysterious One falls. When he fades, his Rift on the north rim "
                         "opens onto the Duat.",
    "The Duat": "The Black Between: Part II. Kheperu, the Many-Formed, fights from his dais in rounds of boss "
                "phases (the Two Lights, the Narrow Way, one of his older shapes at random, the Many Forms), and "
                "between them calls one of his five keepers, in a random order. Each keeper is a trial on its "
                "own platform against the clock: the Weigher of Stars, the Starwright, the Hour Keeper, the "
                "Mirror of the Ka and the Warden of the Seal. Each failed trial leaves everyone Unmade, 20% off "
                "every stat for the rest of the run, and a third failure ends the run. Pets do a tenth of their "
                "work here. After the last keeper comes his Rebirth. One player faces 60% of the health shown, "
                "and each player after adds 45%. Each keeper beaten gives everyone there a chance at an "
                "Infernal Potion and at its own white; Kheperu leaves Infernal and Greater Potions, five "
                "Unstable Essence beside a Cosmic Anvil, the first time an Essence Stabilizer, and a chance at "
                "his bow and dagger.",
}


# what's particular about raising some Elder bosses (the Raising part of the Dungeons page)
RAISE_DUNGEON_NOTES = {
    "Elder Lost Halls": "The Elder Marble Colossus leaves his remains at the heart of his hall, beside the tear "
                        "into the Void. Raised, he fights his whole fight again.",
    "Elder Cultist Hideout": "It is Malus with his cultists' powers who leaves remains, and who rises: the "
                             "cultists, Molek and Balaam stay dead.",
    "The Elder Shatters": "The Bridge Sentinel, the Twilight Archmage and the Forgotten King each leave their own "
                          "remains where they fall, and each needs a relic of its own. Raised, a boss drops what "
                          "its loot balloon held as well: there is no second balloon.",
    "Elder Cemetery": "The Ghost Bride, the Grave Caretaker and the Ghost of Skuld each leave their own remains, "
                      "in their own arena, and each needs a relic of its own.",
    "The Elder Inner Sanctum": "Esben leaves his remains in the Elder Inner Sanctum. Raised, there are no crosses left to "
                      "hold the cornus: he circles the heart of the sanctum fighting as one with it, round and "
                      "round three turns (his own fans and rings of ice, then armoured with icicle crosses and "
                      "Frostfall, then rings of piercing bolts), and the Cornus Unbound still comes at a tenth.",
    "Elder Ice Tomb": "Kaldrun, Ysolde and Hrimgar each leave their own remains in the Court's hall, and each needs a "
                      "relic of its own. Raise one alone or all three together: they fight in the same hall, with no "
                      "Heart of Winter to share, and each has two attacks of its own on top of its whole fight.",
    "Elder Mad Lab": "Dr Terrible and the Horrific Creation each leave their own remains where they fall, and each needs a "
                     "relic of its own. Raised, Dr Terrible fights his rounds and his Meltdown again in his room; the "
                     "Creation needs no vats any more, and can be hurt except as it starts to charge up.",
    "Lair of Elder Draconis": "Each of the four Elder dragons leaves its own remains in its room, near its Death Statue, "
                              "and the Elder Ivory Wyvern leaves its own in the hall, so it takes a relic for each. A "
                              "raised dragon fights in its Empowered form, with attacks of its own.",
    "Elder Tomb of the Ancients": "Bes, Nut and Geb each leave their own remains where they fall, and each needs a relic of "
                                  "its own. Raised, a god won't fight in the tomb: the first tears the boss room's wall open "
                                  "and a walled causeway lined with braziers builds itself across the dark to the Hall of "
                                  "Judgement, a great round hall with six pillars and a sun blazing on its floor that rises at "
                                  "its end. The god walks there, untouchable until it stands in the hall, and every god raised "
                                  "after follows it, so the ones still in the tomb are fought as before. In the hall the gods "
                                  "circle the sun together, all three at once if you raise them all, their artifacts with them.",
}
RAISE_NOTES = {
}

class Gen:
    """The generated sections, built once from the game's data."""

    def __init__(self):
        self.d = wd.Data()
        self.idx = self.d.drops_index()
        self.bazaar = self.d.bazaar()
        self.key_shop = self.d.key_shop()
        self.elder_keys = self.d.elder_keys()
        self.portals = self.d.portals()
        self.keys = self.d.keys()
        self.incant = self.d.incantations(dropped=self.idx)
        self.sealed = wd.sealed_dungeons()
        self.bot = wd.support_bot()
        self.realm = wd.realm()
        self.account = wd.account()
        self.gear = wd.gear_rules()
        self.stars = wd.star_fames()
        self._dungeons = None
        self._equip = None

    @property
    def equip(self):
        """The gear pages and their items (tools/wiki_gear.py)."""
        if self._equip is None:
            self._equip = wiki_gear.Gear(self, sys.modules[__name__])
        return self._equip

    def gen_gear(self, used):
        return self.equip.overview(used)

    # --- the Divine Forge (wiki_data.forge_recipes, as ForgeRecipes.cs builds them) -----------
    @property
    def forge(self):
        if getattr(self, "_forge", None) is None:
            self._forge = self.d.forge_recipes()
        return self._forge

    def forge_item(self, oid, count=1):
        """An item's icon and name, linked to its gear page entry, with "2 ×" for a pair."""
        eq = self.equip
        it = next((i for i in eq.items if i["id"] == oid), None)
        ico = eq.icon(it) if it else eq.sprite(self.d.texture(oid), wiki_gear.SPECIAL_EDGE)
        name = esc(self.d.name(oid))
        href = eq.href.get(oid)
        if href:
            name = '<a href="%s">%s</a>' % (href, name)
        n = '<span class="fr-n">%d &times;</span>' % count if count > 1 else ""
        return '<span class="fr-item">%s%s<span class="fr-name">%s</span></span>' % (n, ico, name)

    # --- the Loot Simulation page (tools/wiki_loot.py; wiki/loot.js draws it) ------------------
    def gen_loot_sim(self, used):
        data = json.dumps(wiki_loot.page_data(self), ensure_ascii=False, separators=(",", ":"))
        return ('<div class="loot-sim" id="loot-sim"><p class="note">The simulator needs JavaScript.</p></div>'
                '<script type="application/json" id="loot-data">%s</script>'
                '<script src="loot.js?v={{BUILD}}"></script>' % data.replace("</", r"<\/"))

    def gen_forge_example(self, used):
        r = next((r for r in self.forge if r["result"] == "Skysplitter Sword" and r["chain"]), None) or \
            next(r for r in self.forge if r["chain"])
        return '<p class="fr-recipe">%s<span class="fr-arrow">&rarr;</span>%s<span class="fr-fame">%s fame</span></p>' % (
            self.forge_item(r["items"][0], 2), self.forge_item(r["result"]), "{:,}".format(r["fame"]))

    def gen_forge_tiers(self, used):
        """The two-for-one upgrades' fame by tier, a row for each set of kinds that share a price list."""
        eq = self.equip
        ladders = {}
        for r in self.forge:
            if r["chain"]:
                o = self.d.objects[r["result"]]
                ladders.setdefault(o["slot"], {})[o["tier"]] = r["fame"]
        order = [s for cat in ("weapons", "armor", "abilities", "rings") for s in eq.kinds.get(cat, [])]
        order += sorted(s for s in ladders if s not in order)
        rows = []
        for slot in order:
            if slot not in ladders:
                continue
            ladder = ladders[slot]
            row = next((r for r in rows if r[1] == ladder), None)
            if row:
                row[0].append(slot)
            else:
                rows.append(([slot], ladder))
        top = max(t for _, lad in rows for t in lad)
        head = "<th>Kind</th>" + "".join("<th>T%d</th>" % t for t in range(1, top + 1))
        body = []
        for slots, lad in rows:
            names = ", ".join('<a href="gear/%s">%s</a>' % (eq.kind_file(s), esc(wiki_gear.plural(eq.kind_name(s))))
                              for s in slots)
            cells = "".join("<td>%s</td>" % ("{:,}".format(lad[t]) if t in lad else "&ndash;")
                            for t in range(1, top + 1))
            body.append('<tr><th scope="row">%s</th>%s</tr>' % (names, cells))
        return ('<div class="table-wrap wide fr-tiers"><table><thead><tr>%s</tr></thead><tbody>%s</tbody></table></div>'
                % (head, "".join(body)))

    def gen_forge_special(self, used):
        """The other recipes, by what they make: the special recipes."""
        eq = self.equip
        cat_of = {i["id"]: i["category"] for i in eq.items}
        groups = [("weapons", "Weapons"), ("abilities", "Abilities"), ("armor", "Armor"), ("rings", "Rings"),
                  (None, "Potions and the rest")]
        slot_order = [s for cat, _ in groups if cat for s in eq.kinds.get(cat, [])]
        out = []
        for cat, title in groups:
            rs = [r for r in self.forge if not r["chain"] and not r.get("ascended") and cat_of.get(r["result"]) == cat]
            if not rs:
                continue
            o = self.d.objects
            rs.sort(key=lambda r: (slot_order.index(o[r["result"]]["slot"]) if o[r["result"]]["slot"] in slot_order
                                   else 99, r["fame"], r["result"]))
            rows = []
            for r in rs:
                counts = {}
                for i in r["items"]:
                    counts[i] = counts.get(i, 0) + 1
                ing = "".join(self.forge_item(i, n) for i, n in counts.items())
                if r.get("storage"):
                    potion, n = r["storage"]
                    ing += self.forge_item(potion, n) + '<span class="fr-name"> from your potion storage</span>'
                note = ' <span class="tag" style="--c:%s">Forge Amulet</span>' % wiki_gear.SPECIAL_EDGE if r["advanced"] else ""
                rows.append('<tr><td>%s%s</td><td class="fr-ing">%s</td><td class="fr-fame">%s</td></tr>' % (
                    self.forge_item(r["result"]), note, ing, "{:,}".format(r["fame"])))
            out.append('<h3 id="%s">%s</h3><div class="table-wrap fr-list"><table><thead><tr><th>Makes</th>'
                       '<th>From</th><th>Fame</th></tr></thead><tbody>%s</tbody></table></div>' % (
                           "forge-" + slugify(title), esc(title), "".join(rows)))
            used.add("forge-" + slugify(title))
        return "\n".join(out)

    def gen_imprints(self, used):
        """The imprints the Enchanter puts on gear (Shared/resources/Imprints.cs), a table for each
        colour: name, what it does, what it fits, its price in shards."""
        imps = wd.imprints()
        out = []
        for kind, colour in (("Offensive", "#d6283a"), ("Defensive", "#2fb44f"), ("Misc", "#f7941d"),
                             ("Apotheosis", "#5ec8f2")):
            rows = "".join('<tr><td><b style="color:%s">%s</b></td><td>%s</td><td>%s</td><td>%d</td></tr>' % (
                colour, esc(i["name"]), esc(i["description"]), esc(i["fits"]), i["cost"]) for i in imps if i["kind"] == kind)
            out.append('<h3 id="imprints-%s">%s</h3><div class="table-wrap"><table><thead><tr><th>Imprint</th>'
                       '<th>What it does</th><th>Fits</th><th>Shards</th></tr></thead><tbody>%s</tbody></table></div>' % (
                           kind.lower(), kind, rows))
            used.add("imprints-" + kind.lower())
        return "\n".join(out)

    def gen_forge_ascended(self, used):
        """The Ascended items, a row each: an item of his top tier (its slot's, or any of its kind) and
        an Ascended shard, or the items it's made from (the Ring of Grace: both his gems and three
        shards)."""
        rows, seen = [], set()
        for r in self.forge:
            a = r.get("ascended")
            if not a or r["result"] in seen:
                continue
            seen.add(r["result"])
            if a["any"]:
                kind, tier = a["any"]
                frm = '<span class="fr-item"><span class="fr-name">any %s%s</span></span>' % (
                    "" if tier is None else "tier %d " % tier,
                    esc({"Ability": "ability", "Ring": "ring", "Armor": "armor"}.get(kind, kind.lower())))
            else:
                frm = self.forge_item(r["items"][0])
            rows.append('<tr><td>%s</td><td class="fr-ing">%s%s</td><td class="fr-fame">%s</td></tr>' % (
                self.forge_item(r["result"]), frm, "".join(self.forge_item(i) for i in r["items"][1:]),
                "{:,}".format(r["fame"])))
        return ('<div class="table-wrap fr-list"><table><thead><tr><th>Makes</th><th>From</th><th>Fame</th></tr>'
                '</thead><tbody>%s</tbody></table></div>' % "".join(rows))

    # --- the Realmforge (Shared/resources/RealmLines.cs; the items by tools/build_realm_lines.py) --
    def realm_prices(self):
        """The Realmforge's prices as RealmLines.cs fixes them: (cores, Realmstone, fame) for a UT, a
        Realmforged item and a re-forming, and each temper rank's (Realmstone, cores, fame)."""
        src = open(os.path.join(wd.SRC, "Shared", "resources", "RealmLines.cs"), encoding="utf-8-sig").read()

        def consts(*names):
            return tuple(int(re.search(r"\b%s = (\d+)" % n, src).group(1)) for n in names)

        temper = re.search(r"TemperCosts =\s*\{(.*?)\};", src, re.S).group(1)
        ranks = [tuple(int(x) for x in t) for t in re.findall(r"\((\d+), (\d+), (\d+)\)", temper)][1:]
        return {"ut": consts("UtCores", "UtStone", "UtFame"), "forged": consts("ForgedCores", "ForgedStone", "ForgedFame"),
                "reform": consts("ReformCores", "ReformStone") + (0,), "temper": ranks}

    def gen_realm_lines(self, used):
        """The realm's signature lines, an event a row: its core, its UT and its Realmforged item with
        the two forms (what each does, and what awakening at rank III adds)."""
        lines = []
        for oid, el in self.d.elements.items():
            line = el.find("RealmLine")
            if line is None or el.find("Realmforged") is None:
                continue
            forms = [(f.get("name", ""), (f.text or "").strip(), f.get("awakened", "")) for f in el.findall("RealmForm")]
            lines.append((self.d.objects[oid]["type"], line.get("event"), line.get("core"), line.get("ut"), oid, forms))
        rows = []
        for _, event, core, ut, forged, forms in sorted(lines):
            fs = "".join('<p><b>%s</b>: %s <i>At rank III: %s</i></p>' % (esc(n), esc(t), esc(a)) for n, t, a in forms)
            rows.append('<tr><td>%s<br>%s</td><td>%s</td><td>%s%s</td></tr>' % (
                esc(event), self.forge_item(core), self.forge_item(ut), self.forge_item(forged), fs))
        return ('<div class="table-wrap wide fr-list"><table><thead><tr><th>Event and its core</th><th>UT</th>'
                '<th>Realmforged item and its two forms</th></tr></thead><tbody>%s</tbody></table></div>' % "".join(rows))

    def gen_realm_prices(self, used):
        """What the Realmforge takes for each thing it does."""
        p = self.realm_prices()
        ranks = ["I", "II", "III", "IV", "V"]
        rows = [("Forge an event's UT", p["ut"][0], p["ut"][1], p["ut"][2], ""),
                ("Forge a UT into its Realmforged item", p["forged"][0], p["forged"][1], p["forged"][2], "the UT"),
                ("Re-form it into its other form", p["reform"][0], p["reform"][1], 0, "")]
        for k, (stone, cores, fame) in enumerate(p["temper"]):
            more = "an Infernal shard" if k == 3 else "an Ascended shard" if k == 4 else ""
            rows.append(("Temper it to rank %s" % ranks[k], cores, stone, fame, more))
        body = "".join('<tr><td>%s</td><td>%d</td><td>%d</td><td>%s</td><td>%s</td></tr>' % (
            esc(what), cores, stone, "{:,}".format(fame) if fame else "&ndash;", esc(more) or "&ndash;")
            for what, cores, stone, fame, more in rows)
        return ('<div class="table-wrap fr-list"><table><thead><tr><th>What</th><th>Cores</th><th>Realmstone</th>'
                '<th>Fame</th><th>Also</th></tr></thead><tbody>%s</tbody></table></div>' % body)

    # --- the Gear statistics page (tools/wiki_balance.py) ------------------------------------
    @property
    def balance(self):
        if getattr(self, "_balance", None) is None:
            self._balance = wiki_balance.Balance(self)
        return self._balance

    # --- quests, daily rewards and achievements (tools/wiki_quests.py) ---------------------------
    @property
    def quests(self):
        if getattr(self, "_quests", None) is None:
            self._quests = wiki_quests.Quests(self)
        return self._quests

    def gen_quests_daily(self, used):
        return self.quests.pool("daily")

    def gen_quests_weekly(self, used):
        return self.quests.pool("weekly")

    def gen_quests_monthly(self, used):
        return self.quests.pool("monthly")

    def gen_quests_newcomer(self, used):
        return self.quests.newcomer()

    def gen_quests_bonuses(self, used):
        return self.quests.bonuses()

    def gen_quests_login(self, used):
        return self.quests.login()

    def gen_quests_achievements(self, used):
        return self.quests.achievements()

    def gen_quests_tiers(self, used):
        return self.quests.tiers()

    def gen_quests_ranks(self, used):
        return self.quests.ranks()

    # --- community goals (tools/wiki_community.py) ------------------------------------------------
    @property
    def community(self):
        if getattr(self, "_community", None) is None:
            self._community = wiki_community.Community(self)
        return self._community

    def gen_community_goals(self, used):
        return self.community.goals()

    def gen_community_tiers(self, used):
        return self.community.tiers()

    def gen_community_loot(self, used):
        return self.community.loot()

    # --- the Realm Pass (tools/wiki_pass.py) ---------------------------------------------------------
    @property
    def realm_pass(self):
        if getattr(self, "_realm_pass", None) is None:
            self._realm_pass = wiki_pass.Pass(self)
        return self._realm_pass

    def gen_pass_seasons(self, used):
        return self.realm_pass.seasons()

    def gen_pass_prizes(self, used):
        return self.realm_pass.prizes()

    def gen_pass_tracks(self, used):
        return self.realm_pass.tracks()

    def gen_pass_xp(self, used):
        return self.realm_pass.xp()

    def gen_pass_cache(self, used):
        return self.realm_pass.cache()

    def gen_pass_looks(self, used):
        return self.realm_pass.looks()

    def gen_tier_tables(self, used):
        return self.balance.tier_tables(used)

    def gen_class_dps(self, used):
        return self.balance.class_dps(used)

    def gen_class_ehp(self, used):
        return self.balance.class_ehp(used)

    def gen_class_totals(self, used):
        return self.balance.class_totals(used)

    def item_links(self, ids, up="", limit=None):
        """Item names, each a link to its entry on the gear pages."""
        out, seen = [], set()
        for i in ids:
            n = self.d.name(i)
            if n in seen:
                continue
            seen.add(n)
            href = self.equip.href.get(i)
            out.append('<a href="%s%s">%s</a>' % (up, href, esc(n)) if href else esc(n))
        if limit and len(out) > limit:
            return ", ".join(out[:limit]) + " and %d more" % (len(out) - limit)
        return ", ".join(out)

    # values for {{v:name}} in the guides
    def values(self):
        a, b, g = self.account, self.bot, self.gear
        gift = self.d.objects.get("XP Gift", {})
        crate = wd.mystery_crate()
        return {
            **self.quests.values(),
            **self.community.values(),
            **self.realm_pass.values(),
            "forge_recipes": "{:,}".format(len(self.forge)), "forge_chains": "{:,}".format(sum(r["chain"] for r in self.forge)),
            "forge_cap": "{:,}".format(wd.Data.FORGE_TIERED_CAP), "name_change": "{:,}".format(wd.name_change_fame()),
            "nexus_afk": "%g" % wd.nexus_afk_minutes(),
            "char_slots": a["char_slots"], "vault_chests": a["vault_chests"],
            "slot_cost": "%d %s" % (a["slot_cost"], a["slot_currency"]),
            "vault_chest_price": a["vault_chest_price"], "potion_stack": a["potion_stack"],
            "unlock_doubles": a["unlock_doubles"], "slot_gold": a["slot_gold"], "vault_gold": a["vault_gold"],
            "keypet_base": a["keypet_base"], "keypet_fame": a["keypet_fame"], "keypet_gold": a["keypet_gold"],
            "storage_base": a["storage_base"], "storage_step": a["storage_step"], "storage_cost": a["storage_cost"],
            "gear_level": g["max_level"], "gear_max_tier": g["max_tier"],
            "gear_boosters": joined([with_article(self.d.name(b))
                                     for b in g["boosters"]]) or "nothing else",
            "xp_boost": "%d%%" % round((wd.xp_boost() - 1) * 100) if wd.xp_boost() else "more",
            "bot_gifts": b["gifts"], "bot_minutes": "%g" % b["gift_minutes"], "bot_talk": "%g" % b["talk_seconds"],
            "bot_portal_offset": "%g" % (b["gift_minutes"] / 2), "bot_cleared": "%g" % b["cleared_seconds"],
            "gift_xp": int(gift.get("hp", 0) / 10),
            "realm_close": self.realm["close_after"],
            "level20_xp": "{:,}".format(wd.level_exp(20)),
            "stars": ", ".join(str(s) for s in self.stars),
            "star_count": len(self.stars),
            "class_count": len(self.d.classes()),
            "max_stars": len(self.d.classes()) * len(self.stars),
            "pet_price": self.d.pet_generator_price,
            **{"market_" + k: "{:,}".format(v) for k, v in wd.market_rules().items()},
            "crate_items": len(crate),
            "dungeon_count": len(self.dungeons()),
            **self.resurrection_values(),
            # the pets players can get (the Pets page leaves out the rest)
            "pet_count": len([p for p in self.d.pets() if self.idx.get(p["item"]) or p["item"] in self.d.bazaar_pets()
                              or self.realm_pass.pet_source(p["item"])]),
            "pet_bazaar": len(self.d.bazaar_pets() & {p["item"] for p in self.d.pets()}),
            "summon_count": len([s for s in self.d.summons() if "Test" not in self.d.objects[s["item"]]["file"]]),
        }

    def resurrection_values(self):
        res = self.d.resurrection()
        uts = [c for b in res["bosses"] for i, c in b["loot"] if i == b.get("item")]
        return {"raise_bosses": len(res["bosses"]), "raise_seconds": res.get("corpseSeconds", 0),
                "relic_chance": pct(res.get("relicChance")), "relic_threshold": pct(res.get("relicThreshold")),
                "raise_item_chance": pct(max(uts)) if uts else "",
                "raise_item_min": "%g" % min((b.get("itemStrength", 1) for b in res["bosses"]), default=1),
                "raise_item_max": "%g" % max((b.get("itemStrength", 1) for b in res["bosses"]), default=1),
                "raise_health_small": "%g" % self.d.empowered_scale(1),
                "raise_health_200k": "%g" % self.d.empowered_scale(200000),
                "raise_health_big": "%g" % self.d.empowered_scale(10 ** 9),
                "raise_defense": "%d" % res.get("empowered", {}).get("DefenseBonusMax", 10),
                "raise_souls": "%d" % res.get("empowered", {}).get("MaxSouls", 6)}

    def __call__(self, name, used):
        fn = getattr(self, "gen_" + name.replace("-", "_"), None)
        if fn is None:
            raise SystemExit("wiki: no generator for {{gen:%s}}" % name)
        return fn(used)

    # --- Shiny items, {{gen:shiny}} --------------------------------------------------------------

    def gen_shiny(self, used):
        """What a Shiny item is (Shared/resources/ShinyRolls.cs); nothing until they drop."""
        chance = wd.shiny_chance()
        if chance <= 0:
            return ""
        r = wd.shiny_rolls()

        def span(good, bad):
            return "+%g to +%g%%" % r[good], "&minus;%g to &minus;%g%%" % (-r[bad][1], -r[bad][0])

        rows = [("Weapon", "Damage") + span("DamageRange", "DamageFlaw"),
                ("", "Rate of fire") + span("RateRange", "RateFlaw"),
                ("", "Range") + span("RangeRange", "RangeFlaw"),
                ("Ability", "Power: its damage, heals and shields") + span("PowerRange", "PowerFlaw"),
                ("", "Mana cost", "&minus;%g to &minus;%g%%" % r["ManaRange"], "+%g to +%g%%" % (-r["ManaFlaw"][1], -r["ManaFlaw"][0])),
                ("Armor, ring", "Each stat it gives", "+%g to +%g%%" % (r["OwnMin"], r["OwnMax"]), "&minus;%g to &minus;%g%%" % (r["OwnFlawMin"], r["OwnFlawMax"]))]
        table = "".join("<tr><td><b>%s</b></td><td>%s</td><td>%s</td><td>%s</td></tr>" % row for row in rows)
        return ('<h2 id="shiny-items">Shiny items</h2>'
                "<p>About 1 in %d untiered items a monster drops for you comes out <b>Shiny</b>: always better than the plain item, "
                "by numbers rolled for that one alone, so two the same are very rare. It comes in a white bag or better.</p>"
                "<p>Not every roll is a gain. One of them may be a little worse than on the plain item, and a stat may drop by a few "
                "points, but the item as a whole never is: a Shiny weapon does at least %g%% more damage a second.</p>"
                '<div class="table-wrap"><table><thead><tr><th>Item</th><th>Roll</th><th>Usually</th><th>When it\'s the worse one</th></tr></thead>'
                "<tbody>%s</tbody></table></div>"
                "<p>Each also gives %d to %d points of bonus stats over two stats, or %d to %d over three on armor, rings and abilities that "
                "do no damage or healing (a point is 1 of a stat, or about 10 HP or MP). Its tooltip lists every roll, its <b>quality</b> (how "
                "close it came to the best rolls there are), and which one it is and who found it.</p>"
                "<p>Shinies can be traded and sold: the <a href=\"marketplace.html\">Marketplace</a> has a <b>Shiny</b> filter while any are for sale. "
                "They don't fill buy orders, and the Divine Forge won't melt or break them down. A Realmforged item made from a Shiny one keeps its "
                "rolls. <b>A Shiny never comes back when its character dies</b>, Realmforged or not. <code>/shinies</code> lists the best ever found.</p>"
                % ((round(1 / chance), r["LeastDps"], table) + tuple(map(int, r["FewPoints"] + r["ManyPoints"]))))

    # --- commands ----------------------------------------------------------------------------
    def gen_commands(self, used):
        rows = []
        missing = []
        staff = 0
        for name, alias, rank, path, listed in wd.commands():
            if rank != "Regular":
                staff += 1
                continue
            if name in COMMAND_HIDDEN or not listed or name == "shinies" and wd.shiny_chance() <= 0:
                continue
            words = COMMAND_HELP.get(name)
            if not words:
                missing.append(name)
                words = "(no description yet)"
            al = ' <span class="dim">or /%s</span>' % esc(alias) if alias else ""
            rows.append('<tr id="cmd-%s"><td><code>/%s</code>%s</td><td>%s</td></tr>' % (esc(name), esc(name), al, words))
        if missing:
            print("wiki: commands without a description in COMMAND_HELP: " + ", ".join(missing))
        return ('<div class="table-wrap"><table class="cmds"><thead><tr><th>Command</th><th>What it does</th></tr></thead>'
                '<tbody>%s</tbody></table></div><p class="dim">%d more commands are for supporters and staff.</p>'
                % ("".join(rows), staff))

    def gen_fame_bonuses(self, used):
        """The death bonuses (FameStats.cs), in the order they're added: what each asks and adds,
        and the dungeons each of the Tunnel Rat-like ones asks to clear."""
        rows = []
        for b in wd.fame_bonuses():
            asks = esc(b["asks"])
            if b["dungeons"]:
                asks += '<br><span class="dim">%s</span>' % esc(", ".join(self.d.worlds[x]["name"] if x in self.d.worlds else x
                                                                          for x in b["dungeons"]))
            rows.append("<tr><td><b>%s</b></td><td>%s</td><td>+%s%%</td></tr>" % (esc(b["name"]), asks, "%g" % (b["share"] * 100)))
        return ('<div class="table-wrap wide"><table><thead><tr><th>Bonus</th><th>What it asks</th><th>Adds</th></tr></thead>'
                '<tbody>%s</tbody></table></div>' % "".join(rows))

    def gen_bot_tips(self, used):
        return "<ol class=\"tips\">%s</ol>" % "".join("<li>%s</li>" % esc(t) for t in self.bot["tips"])

    # --- the realm ---------------------------------------------------------------------------
    def gen_godlands(self, used):
        return '<ul class="chips">%s</ul>' % "".join("<li>%s</li>" % esc(self.d.name(g)) for g in self.realm["gods"])

    def gen_realm_events(self, used):
        names = {"shtrs Defense System": "Avatar of the Forgotten King", "EH Event Hive": "Killer Bee Nest",
                 "Garnet Statue": "The Statues"}
        items = []
        for e in self.realm["events"]:
            n = names.get(e) or self.d.name(e)
            ps = [p for p, lst in self.idx.items() if any(m == e for m, _ in lst)
                  and self.d.objects.get(p, {}).get("class") == "Portal" and p not in ("Realm Portal",)]
            # what the event leads to: the dungeon portals it (or its boss) drops
            dungeons = sorted({self.d.objects[p]["dungeon"] for p in ps if self.d.objects[p].get("dungeon")})
            tail = " (can open: %s)" % ", ".join(esc(x) for x in dungeons) if dungeons else ""
            # what it unleashes when it comes Empowered
            phase = self.realm.get("empowered", {}).get(e)
            if phase:
                tail += ' <span class="dim">Empowered: %s</span>' % esc(phase)
            items.append("<li><strong>%s</strong>%s</li>" % (esc(n), tail))
        return '<ul class="cols">%s</ul>' % "".join(items)

    # --- dungeons ----------------------------------------------------------------------------
    def dungeons(self):
        if self._dungeons is not None:
            return self._dungeons
        d = self.d
        bot = set(self.bot["portals"])
        out = []
        # the bosses that drop a locked portal (the shared one, or a stage's own)
        locked_by = [mc for oid in d.objects if oid.startswith("Locked ") for mc in self.idx.get(oid, [])]
        # the monsters of the closed dungeons, whose portals nobody finds for now
        closed = {m for wid in self.sealed if wid in d.worlds for m in d.map_objects(d.worlds[wid]) + self.bosses_of(wid)}
        closed |= {s for m in list(closed) for b in d.inits.get(m, []) + [d.doomed.get(m) or ""]
                   for s in re.findall(r'(?:Spawn|SpawnMinionImmediate\.Instance)\(\s*(?:T\()?"([^"]+)"', b)}
        for wid, w in d.worlds.items():
            if wid in SKIP_WORLDS:
                continue
            portals = self.portals.get(wid, [])
            sources = []
            for p in portals:
                for m, c in self.idx.get(p, []):
                    if HIDDEN_MONSTER.search(m) or c == 0 or m in closed:
                        continue
                    if not any(x == m for x, _ in sources):
                        sources.append((m, c))
            keys = []
            for p in portals:
                for k in self.keys.get(p, []):
                    if re.search(r"Guild|PermaKey|Enchanted|^icpk|^pdpk|Halloween", k):
                        continue
                    kd = [(m, c) for m, c in self.idx.get(k, []) if not HIDDEN_MONSTER.search(m) and c]
                    price = self.bazaar.get(k)
                    shop = self.key_shop.get(k)
                    gold = self.elder_keys.get(k)
                    if kd or price or shop or gold:
                        keys.append((k, kd, price, shop, gold))
            special = []
            unlock = []
            for p in portals:
                for item, areas in self.incant.get(p, []):
                    if "Incantation" not in d.name(item):
                        continue
                    bosses = [m for m, _ in locked_by if any(m in d.map_objects(d.worlds[a]) or m in self.bosses_of(a)
                                                             for a in areas if a in d.worlds)]
                    unlock.append((item, areas, bosses))
            # an item that turns a mark on a map into this world's portal, where it works (the Vial of
            # Pure Darkness, from Malus, beside the fallen Marble Colossus: the Void)
            for p in portals:
                for item, o in d.objects.items():
                    for a in o["activate_attrs"]:
                        if (a["effect"] != "ChangeObject" or a.get("newId") != p
                                or (a.get("targetId") or "").startswith("Locked ")):
                            continue
                        areas = [x.strip() for x in a.get("onlyInArea", "").split(",") if x.strip()]
                        froms = [who(d, m) for m, c in unique(self.idx.get(item, []), d) if c and not HIDDEN_MONSTER.search(m)]
                        bosses = [who(d, self.boss(x)[0]) for x in areas if x in d.worlds and self.boss(x)[0]]
                        places = joined(["the " + x if x == "Lost Halls" else x for x in areas])
                        special.append("Use %s in %s%s to open it%s." % (
                            with_article(d.name(item)), places,
                            ", where the %s fell," % joined(bosses) if bosses else "",
                            " (it drops from %s)" % joined(froms[:3]) if froms else ""))
            if wid in OPENS_FROM:
                special.append(OPENS_FROM[wid])
            if wid in self.sealed:
                special.append(self.sealed[wid][2])
            # the Black Between opens from a behaviour (OpenTheBetween), not from a dropped portal
            if wid == "The Black Between":
                special.append("Opens in Oryx's Elysium half the time when Oryx the Ascended God falls (every "
                               "time during an event): the Mysterious One steps out of his Rift, and it stays open "
                               "behind him.")
            if wid == "Oryx's Castle":
                special.append("Opens for everyone in a realm when it closes, once enough of its events are defeated: %s."
                               % self.realm["close_after"])
            on_bot = any(p in bot for p in portals)
            if not (sources or keys or special or unlock):
                continue
            boss, hp = self.boss(wid)
            loot = self.notable_loot(wid)
            maxes = self.max_potions(wid)
            group = ("oryx" if wid in ORYX_CHAIN else "elder" if wid.startswith("Elder") or "Elder" in wid
                     else "doomed" if "DoomedRealms" in w["file"] else "realm")
            out.append({
                "id": wid, "name": w["name"], "group": group, "sources": sources, "keys": keys,
                "special": special, "unlock": unlock, "bot": on_bot,
                "boss": boss, "hp": hp, "loot": loot, "max": maxes, "random": w["random"],
                "level": self.level(hp),
            })
        out.sort(key=lambda x: (x["level"] or 99, x["hp"], x["name"]))
        self._dungeons = out
        return out

    def bosses_of(self, wid):
        w = self.d.worlds.get(wid)
        if not w:
            return []
        objs = self.d.map_objects(w)
        found = [o for o in objs if self.d.objects.get(o, {}).get("quest")]
        for g in w["goals"]:
            if g not in found:
                found.append(g)
        # the Duat's script brings in Kheperu and his keepers, none of them on its map, and its own
        # code gives their loot (DuatLoot)
        if wid == "The Duat":
            found += [m for m in self.d.duat_spoils() if m not in found]
        return found

    def boss(self, wid):
        """The dungeon's boss: the toughest quest monster on its map with a loot table, else the
        toughest monster with one. Props that can't be hurt (a million health) don't count."""
        def real(o):
            obj = self.d.objects.get(o, {})
            hp = self.d.boss_health(o)
            return obj.get("enemy") and 0 < hp < 500000 and not BOSS_PROPS.search(o)

        def loots(o):
            return any(k in ("item", "tier") for k, _, _ in self.d.drops(o))
        if BOSS_OVERRIDE.get(wid) in self.d.objects:
            return BOSS_OVERRIDE[wid], self.d.boss_health(BOSS_OVERRIDE[wid])
        quests = [o for o in self.bosses_of(wid) if real(o)]
        placed = [o for o in self.d.map_objects(self.d.worlds[wid]) if real(o)]
        for cands in ([o for o in quests if loots(o)], [o for o in placed if loots(o)], quests):
            if cands:
                best = max(cands, key=self.d.boss_health)
                return best, self.d.boss_health(best)
        return None, 0

    def level(self, hp):
        if not hp:
            return 0
        for i, top in enumerate(DIFFICULTY):
            if hp < top:
                return i + 1
        return len(DIFFICULTY) + 1

    def notable_loot(self, wid):
        items = []
        boss = self.boss(wid)[0]
        for b in ([boss] if boss else []) + self.bosses_of(wid):
            for kind, oid, chance in self.d.drops(b):
                if kind != "item":
                    continue
                o = self.d.objects.get(oid)
                if not o or not o["item"]:
                    continue
                notable = (o["tier"] < 0 and o["slot"] in EQUIP_SLOTS) or "Incantation" in oid
                if notable and oid not in [i for i, _ in items]:
                    items.append((oid, chance))
        items.sort(key=lambda x: -(x[1] or 0))
        return items

    def max_potions(self, wid):
        """[(Potion of Max, chance)] the dungeon's bosses drop (the Elder dungeons')."""
        out = []
        boss = self.boss(wid)[0]
        for b in ([boss] if boss else []) + self.bosses_of(wid):
            for kind, oid, chance in self.d.drops(b):
                if (kind == "item" and oid.startswith("Potion of Max ") and "Level" not in oid
                        and oid not in [i for i, _ in out]):
                    out.append((oid, chance))
        return out

    def gen_dungeons(self, used):
        groups = [("realm", "Realm dungeons", "Opened by monsters in the realm, by keys, or by the Support Bot in the Nexus."),
                  ("elder", "Elder dungeons", "Darker, harder versions of the regular dungeons, with Elder monsters worth twice the experience. Their bosses drop the regular loot and Elder drops."),
                  ("doomed", "Minigames and more dungeons", "Most open with a key from the Nexus Bazaar."),
                  ("oryx", "The Oryx chain", "Oryx's own dungeons, one after the other. See <a href=\"endgame.html\">the endgame</a>.")]
        parts = ['<div class="filter"><label for="dg-filter">Filter</label><input id="dg-filter" type="search" '
                 'placeholder="Name, boss, key or item" data-filter=".dg" autocomplete="off"></div>',
                 '<p class="legend"><span class="danger" style="--d:1"></span> difficulty, from the boss\'s health: '
                 + ", ".join("%d %s" % (i + 1, w) for i, w in enumerate(DIFFICULTY_WORDS)) + ".</p>"]
        for key, title, blurb in groups:
            ds = [x for x in self.dungeons() if x["group"] == key]
            if not ds:
                continue
            gid = slugify(title)
            used.add(gid)
            parts.append('<h2 id="%s"><a class="anchor" href="#%s" aria-hidden="true">#</a>%s</h2><p>%s</p>'
                         % (gid, gid, esc(title), blurb))
            if key == "oryx":
                ds.sort(key=lambda x: ORYX_CHAIN.index(x["id"]))
            parts.append('<div class="dgs">')
            for x in ds:
                parts.append(self.dungeon_card(x, used))
            parts.append("</div>")
        return "\n".join(parts)

    def dungeon_card(self, x, used):
        d = self.d
        ident = "d-" + slugify(x["id"])
        used.add(ident)
        rows = []
        src = []
        sources = unique(x["sources"], d)
        for m, c in sources[:5]:
            src.append("%s%s" % (esc(who(d, m)), " (%s)" % pct(c) if c and c < 1 else ""))
        more = len(sources) - 5
        if more > 0:
            src.append("%d more" % more)
        if x["special"]:
            rows.append(("Opens", " ".join(esc(s) for s in x["special"])))
        for item, areas, bosses in x["unlock"]:
            beaten = " or ".join(esc(who(d, b)) for b in bosses) or "The boss"
            name = d.name(item)
            rows.append(("Opens", "%s leaves a locked portal behind (%s). Use %s<strong>%s</strong> beside it." % (
                beaten, joined([esc(a) for a in areas]), with_article(name)[:-len(name)], esc(name))))
        if src:
            rows.append(("Portal from", ", ".join(src)))
        if x["bot"]:
            rows.append(("Nexus", "The Support Bot opens it sometimes"))
        for k, kd, price, shop, gold in x["keys"]:
            bits = []
            if gold:
                bits.append("Nexus Bazaar or <code>/shop elderkeys</code>, %d gold" % gold)
            if price and shop == price[0]:
                bits.append("Nexus Bazaar or <code>/shop keys</code>, %d fame" % shop)
            else:
                if price:
                    bits.append("Nexus Bazaar, %d fame" % price[0])
                if shop:
                    bits.append("<code>/shop keys</code>, %d fame" % shop)
            if kd:
                kd = unique(kd, d)
                names = ["%s (%s)" % (esc(who(d, m)), pct(c)) for m, c in kd[:3]]
                if len(kd) > 3:
                    names.append("%d more" % (len(kd) - 3))
                bits.append("drops from " + ", ".join(names))
            rows.append(("Key", "<strong>%s</strong>: %s" % (esc(d.name(k)), "; ".join(bits))))
        if x["boss"]:
            rows.append(("Boss", "%s, %s health" % (esc(who(d, x["boss"])), "{:,}".format(x["hp"]))))
        if x["id"] in DUNGEON_FIGHT_NOTES:
            rows.append(("Fight", esc(DUNGEON_FIGHT_NOTES[x["id"]])))
        if x["loot"]:
            rows.append(("Notable loot", self.item_links([i for i, _ in x["loot"]], limit=8)))
        if x["max"]:
            rows.append(("Potion of Max", ", ".join("%s%s" % (self.item_links([i]), " (%s)" % pct(c) if c else "")
                                                    for i, c in x["max"])))
        if x["random"]:
            rows.append(("Layout", "New every run"))
        lvl = x["level"]
        pips = ('<span class="danger" style="--d:%d" role="img" aria-label="Difficulty %d of 6: %s" title="%s"></span>'
                % (lvl, lvl, DIFFICULTY_WORDS[lvl - 1], DIFFICULTY_WORDS[lvl - 1]) if lvl else "")
        search = " ".join([x["name"], d.name(x["boss"] or "")] + [d.name(m) for m, _ in x["sources"]]
                          + [d.name(k) for k, *_ in x["keys"]] + [d.name(i) for i, _ in x["loot"] + x["max"]])
        return ('<article class="dg" id="%s" data-search="%s"><header><h3>%s</h3>%s</header>'
                '<dl>%s</dl></article>' % (ident, esc(search.lower()), esc(x["name"]), pips,
                                         "".join("<div><dt>%s</dt><dd>%s</dd></div>" % r for r in rows)))

    # --- raising an Elder boss (tools/build_resurrection.py, resources/data/resurrection.json) ----
    def gen_resurrection(self, used):
        """One part per boss a Necromantic Relic raises: its Empowered form's health and soul
        attacks, what's particular about raising it, its own item and what it drops."""
        d = self.d
        res = d.resurrection()
        items = {it["id"]: it for it in self.equip.items}
        cards = {x["id"]: x for x in self.dungeons()}
        parts = []
        for b in res["bosses"]:
            dg = cards.get(b["dungeon"])
            dname = dg["name"] if dg else b["dungeon"]
            elder = who(d, b["boss"])
            hp = d.boss_health(b["boss"])
            emp = d.empowered_health(hp)
            o = d.objects.get(b["boss"])
            bonus = d.empowered_defense_bonus(o["defense"] if o else 0)
            soul_hp = max(400, int(emp * 0.012))
            rows = []
            if dg:
                rows.append(("Dungeon", '<a href="dungeons.html#d-%s">%s</a>' % (slugify(dg["id"]), esc(dname))))
            rows.append(("Health", "<strong>%s</strong> (the Elder boss has %s), %+d defense; more in a group, as for the Elder boss"
                         % ("{:,}".format(emp), "{:,}".format(d.boss_health(b.get("fallen", b["boss"]))), bonus)))
            rows.append(("Soul attacks", "Soul Nova bolts hit for <strong>%d</strong>, the Soul Storm's for %d and slow you 2 s; "
                         "Wailing Souls have %s health" % (b["soulDamage"], round(b["soulDamage"] * 0.7), "{:,}".format(soul_hp))))
            # a raid boss's (and the Trench's) phases of its own (EmpoweredSignatures.cs)
            own = res.get("signature_phases", {}).get(b["boss"])
            if own:
                rows.append(("Its own phases", "; ".join(
                    "<strong>%s</strong> (below %d%%): %s" % (esc(n), round(below * 100), esc(what))
                    for n, below, what in own)))
            for note in (RAISE_DUNGEON_NOTES.get(b["dungeon"]), RAISE_NOTES.get(b["boss"])):
                if note:
                    rows.append(("Raising it", note))
            ut = items.get(b.get("item"))
            if ut:
                bits = ['<a href="%s">%s</a>' % (self.equip.href[ut["id"]], esc(ut["name"]))]
                kind = self.equip.tag(ut)
                if b.get("itemBase"):
                    bits.append("%s, built on the %s at %s times its strength"
                                % (esc(kind), self.item_links([b["itemBase"]]), ("%.2f" % b["itemStrength"]).rstrip("0").rstrip(".")))
                eq = self.equip.on_equip(ut)
                rows.append(("Its item", ": ".join([bits[0], ", ".join(bits[1:])]) if len(bits) > 1 else bits[0]))
                if eq:
                    rows.append(("On equip", esc(eq)))
                if ut["el"].find("RelicPower") is not None:
                    for trigger, when, what in wiki_gear.tooltip_rows(ut["el"])["powers"]:
                        rows.append(("Power", "<strong>%s</strong>: %s" % (esc(wiki_gear.power_head(trigger, when)), esc(what))))
            own = [(i, c) for i, c in b["loot"] if i != b.get("item")]
            ut_chance = next((c for i, c in b["loot"] if i == b.get("item")), None)
            # (a cloth's name is a client string, {textiles.Large_Rainbow_Cloth}: its id reads better)
            # and a pet's generator is named for its pet: "the Bes pet"
            drops = ["%s%s (%s)" % (esc(i) if d.name(i).startswith("{") else self.item_links([i]),
                                    " pet" if i.endswith(" Generator") else "", pct(c))
                     for i, c in sorted(own, key=lambda x: -x[1])]
            rows.append(("Drops", "Everything %s drops, then a second roll: %s%s" % (
                esc(elder), ", ".join(drops) or "nothing more",
                "; and its item, %s" % pct(ut_chance) if ut_chance else "")))
            # a heading of its own for each boss, its facts in a card under it
            ident = "raise-" + slugify(b["name"])
            used.add(ident)
            parts.append('<h3 id="%s"><a class="anchor" href="#%s" aria-hidden="true">#</a>Empowered %s</h3>'
                         '<div class="dg raise"><dl>%s</dl></div>' % (
                             ident, ident, esc(b["name"]), "".join("<div><dt>%s</dt><dd>%s</dd></div>" % r for r in rows)))
        return "\n".join(parts)

    # --- the Necromantic items, {{gen:raise-items}} ---------------------------------------------
    def gen_relic_event(self, used):
        """A note on the Necromantic Relic page while a timed event in wServer.json makes the relic
        drop more often (relicChance), or is still to come: nothing once it's over."""
        import datetime
        now = datetime.datetime.now(datetime.timezone.utc)
        base = self.d.resurrection().get("relicChance")
        notes = []
        for e in wd.server_events():
            x = float(e.get("relicChance", 1) or 1)
            if x <= 1 or e["end"] <= now:
                continue
            last = e["end"] - datetime.timedelta(seconds=1)
            until = ("until the end of %d %s (UTC)" % (last.day, last.strftime("%B")) if e["end"].time() == datetime.time(0)
                     else "until %d %s, %s UTC" % (e["end"].day, e["end"].strftime("%B"), e["end"].strftime("%H:%M")))
            since = "" if e["start"] <= now else " from %d %s" % (e["start"].day, e["start"].strftime("%B"))
            times = {2: "twice", 3: "three times"}.get(x, "%g times" % x)
            notes.append('<div class="note"><p><strong>Event: %s.</strong> Necromantic Relics drop %s as often from '
                         'every Elder boss%s %s: %s of the time instead of %s, for the same %s of the damage. '
                         '<code>/boosts</code> in the game shows it while it runs.</p></div>'
                         % (esc(e.get("name", "")), times, since, until, pct(min(1, base * x)), pct(base),
                            pct(self.d.resurrection().get("relicThreshold"))))
        return "".join(notes)

    def gen_white_event(self, used):
        """A note under the loot bags while a timed event in wServer.json makes every white bag drop
        more often (whiteChance), or is still to come: nothing once it's over."""
        import datetime
        now = datetime.datetime.now(datetime.timezone.utc)
        notes = []
        for e in wd.server_events():
            x = float(e.get("whiteChance", 1) or 1)
            if x <= 1 or e["end"] <= now:
                continue
            last = e["end"] - datetime.timedelta(seconds=1)
            until = ("until the end of %d %s (UTC)" % (last.day, last.strftime("%B")) if e["end"].time() == datetime.time(0)
                     else "until %d %s, %s UTC" % (e["end"].day, e["end"].strftime("%B"), e["end"].strftime("%H:%M")))
            since = "" if e["start"] <= now else " from %d %s" % (e["start"].day, e["start"].strftime("%B"))
            times = {2: "twice", 3: "three times"}.get(x, "%g times" % x)
            notes.append('<div class="note"><p><strong>Event: %s.</strong> Everything that drops in a white bag drops %s '
                         'as often%s %s, before your loot boosts. The chances on the wiki are the usual ones. '
                         '<code>/boosts</code> in the game shows it while it runs.</p></div>'
                         % (esc(e.get("name", "")), times, since, until))
        return "".join(notes)

    def gen_crucible_event(self, used):
        """A note on the Crucible page while a timed event in wServer.json multiplies its climbs a
        day (crucibleClimbs) or its champions' white bags (crucibleWhiteChance, or whiteChance for
        every white bag), or is still to come: nothing once it's over."""
        import datetime
        now = datetime.datetime.now(datetime.timezone.utc)
        notes = []
        for e in wd.server_events():
            x = int(e.get("crucibleClimbs", 1) or 1)
            w = float(e.get("crucibleWhiteChance", 1) or 1) * float(e.get("whiteChance", 1) or 1)
            if (x <= 1 and w <= 1) or e["end"] <= now:
                continue
            last = e["end"] - datetime.timedelta(seconds=1)
            until = ("until the end of %d %s (UTC)" % (last.day, last.strftime("%B")) if e["end"].time() == datetime.time(0)
                     else "until %d %s, %s UTC" % (e["end"].day, e["end"].strftime("%B"), e["end"].strftime("%H:%M")))
            since = "" if e["start"] <= now else " from %d %s" % (e["start"].day, e["start"].strftime("%B"))
            def times(n):
                return {2: "twice", 3: "three times"}.get(n, "%g times" % n)
            parts = []
            if x > 1:
                parts.append("you may climb the Crucible %s as often (%d climbs a day, or %d with a Gilded Realm Pass; "
                             "<code>/crucible status</code> counts them)" % (times(x), x, 2 * x))
            if w > 1:
                parts.append("each champion's white bag drops %s as often (%s instead of 0.5%%, before your loot boosts)"
                             % (times(w), pct(min(1, 0.005 * w))))
            text = " and ".join(parts)
            notes.append('<div class="note"><p><strong>Event: %s.</strong> %s%s %s. <code>/boosts</code> in the game '
                         'shows it while it runs.</p></div>'
                         % (esc(e.get("name", "")), text[0].upper() + text[1:], since, until))
        return "".join(notes)

    def gen_raise_items(self, used):
        """A showcase of every Empowered boss's own item: its sprite, kind, power and base, and the
        boss, dungeon and chance it drops from, with chips to show one kind of gear."""
        d = self.d
        eq = self.equip
        res = d.resurrection()
        items = {it["id"]: it for it in eq.items}
        cards_by_id = {x["id"]: x for x in self.dungeons()}
        cats = dict((c[0], c[1]) for c in wiki_gear.CATEGORIES)
        cards, kinds, dungeons = [], {}, []
        for b in res["bosses"]:
            it = items.get(b.get("item"))
            if not it:
                continue
            chance = next((c for i, c in b["loot"] if i == b.get("item")), None)
            dg = cards_by_id.get(b["dungeon"])
            dname = dg["name"] if dg else b["dungeon"]
            if dname not in dungeons:
                dungeons.append(dname)
            cat = it["category"]
            kinds[cat] = kinds.get(cat, 0) + 1
            kind = wd.SLOT_NAMES.get(it["slot"], it["kind"])
            power = []
            if it["el"].find("RelicPower") is not None:
                for trigger, when, what in wiki_gear.tooltip_rows(it["el"])["powers"]:
                    power.append('<p class="nx-power"><span>%s</span>%s</p>' % (esc(wiki_gear.power_head(trigger, when)), esc(what)))
            base = ""
            if b.get("itemBase"):
                base = '<p class="nx-base">Built on %s at <b>%s&times;</b> its strength</p>' % (
                    self.item_links([b["itemBase"]]), ("%.2f" % b["itemStrength"]).rstrip("0").rstrip("."))
            boss_id = "raise-" + slugify(b["name"])
            where = '<a href="dungeons.html#d-%s">%s</a>' % (slugify(dg["id"]), esc(dname)) if dg else esc(dname)
            src = ('<p class="nx-src"><span>Drops from</span><a href="#%s">Empowered %s</a>, raised in %s</p>'
                   % (boss_id, esc(b["name"]), where))
            search = " ".join([it["name"], kind, b["name"], dname] +
                              [re.sub(r"<[^>]+>", "", x) for x in power]).lower()
            cards.append(
                '<article class="nx-card" id="nx-%s" data-cat="%s" data-search="%s" style="--c:%s">'
                '<div class="nx-art">%s%s</div>'
                '<div class="nx-body"><h3><a href="%s">%s</a></h3>'
                '<p class="nx-kind"><span class="tag" style="--c:%s">%s</span><span>%s</span>%s</p>'
                '%s%s%s</div></article>' % (
                    slugify(it["id"]), cat, esc(search), eq.edge(it), eq.icon(it),
                    '<span class="nx-chance" title="The chance for each player, before loot boosts">%s</span>' % pct(chance) if chance else "",
                    eq.href[it["id"]], esc(it["name"]), eq.edge(it), esc(eq.tag(it)), esc(kind),
                    '<span class="nx-sb">Soulbound</span>' if it["soulbound"] else "",
                    "".join(power), base, src))
        used.add("nx-items")
        # the chips set the section's data-cat, and style.css hides the other kinds
        chips = ['<button type="button" class="nx-chip" data-cat="all" data-cat-for="nx-items" aria-pressed="true">All <b>%d</b></button>' % len(cards)]
        for c, title, _, _ in wiki_gear.CATEGORIES:
            if kinds.get(c):
                chips.append('<button type="button" class="nx-chip" data-cat="%s" data-cat-for="nx-items" aria-pressed="false">%s <b>%d</b></button>'
                             % (c, esc(title), kinds[c]))
        stats = ('<div class="nx-stats"><div><b>%d</b><span>items</span></div><div><b>%d</b><span>Elder dungeons</span></div>'
                 '<div><b>%s</b><span>each, per player</span></div><div><b>%s&ndash;%s&times;</b><span>their base</span></div></div>' % (
                     len(cards), len(dungeons), self.resurrection_values()["raise_item_chance"],
                     self.resurrection_values()["raise_item_min"], self.resurrection_values()["raise_item_max"]))
        return ('<section class="nx" id="nx-items" data-cat="all">%s'
                '<div class="nx-tools"><div class="nx-chips" role="group" aria-label="Kind of gear">%s</div>'
                '<div class="filter"><label for="nx-filter">Filter</label><input id="nx-filter" type="search" '
                'placeholder="Name, boss, dungeon or power" data-filter=".nx-card" autocomplete="off"></div></div>'
                '<div class="nx-grid">%s</div></section>' % (stats, "".join(chips), "".join(cards)))

    # --- the Oryx chain ----------------------------------------------------------------------
    def gen_oryx_chain(self, used):
        d = self.d
        rows = []
        for i, wid in enumerate(ORYX_CHAIN):
            x = next((y for y in self.dungeons() if y["id"] == wid), None)
            if not x:
                continue
            how = []
            if x["id"] in self.sealed:
                how.append("Special events only")
            elif x["special"]:
                how.append("A realm closes")
            for item, areas, bosses in x["unlock"]:
                how.append("%s, in %s" % (esc(d.name(item)), joined([esc(a) for a in areas])))
            if not how and x["sources"]:
                how.append("Portal from " + joined([esc(who(d, m)) for m, _ in x["sources"]]))
            for k, kd, price, shop, gold in x["keys"]:
                bits = []
                if kd:
                    bits.append("from " + joined(["%s (%s)" % (esc(who(d, m)), pct(c)) for m, c in kd[:3]]))
                if gold:
                    bits.append("%d gold in the Bazaar or /shop elderkeys" % gold)
                if price and shop == price[0]:
                    bits.append("%d fame in the Bazaar or /shop keys" % shop)
                else:
                    if price:
                        bits.append("%d fame in the Bazaar" % price[0])
                    if shop:
                        bits.append("%d fame in /shop keys" % shop)
                how.append("%s (%s)" % (esc(with_article(d.name(k))), ", ".join(bits)))
            how = how[:1] + ["or " + h for h in how[1:]]
            if how:
                how[0] = how[0][0].upper() + how[0][1:]
            rows.append("<tr><td>%s</td><td><a href=\"dungeons.html#d-%s\">%s</a></td><td>%s</td><td>%s</td><td>%s</td></tr>" % (
                "" if wid == "Chicken Chamber" else "", slugify(wid), esc(x["name"]), esc(who(d, x["boss"]) if x["boss"] else ""),
                "{:,}".format(x["hp"]), ", ".join(how)))
        # stage numbers, with the Chicken Chamber as a side door of stage 2
        out, n = [], 0
        for wid, r in zip([w for w in ORYX_CHAIN if any(y["id"] == w for y in self.dungeons())], rows):
            if wid == "Chicken Chamber":
                r = r.replace("<td></td>", "<td>%d, side door</td>" % n, 1)
            else:
                n += 1
                r = r.replace("<td></td>", "<td>%d</td>" % n, 1)
            out.append(r)
        return ('<div class="table-wrap"><table class="chain"><thead><tr><th>Stage</th><th>Dungeon</th><th>Boss</th>'
                '<th>Health (solo)</th><th>How to get in</th></tr></thead><tbody>%s</tbody></table></div>' % "".join(out))

    def gen_incantations(self, used):
        d = self.d
        rows = []
        def stage(portal):
            world = d.objects.get(portal, {}).get("dungeon")
            return ORYX_CHAIN.index(world) if world in ORYX_CHAIN else 99
        for portal, lst in sorted(self.incant.items(), key=lambda kv: stage(kv[0])):
            for item, areas in lst:
                if "Incantation" not in d.name(item):
                    continue  # an old key that works like an incantation
                src = sorted([(m, c) for m, c in self.idx.get(item, []) if not HIDDEN_MONSTER.search(m) and c],
                             key=lambda s: -(s[1] or 0))
                price = self.bazaar.get(item)
                where = ["%s (%s)" % (esc(who(d, m)), pct(c)) for m, c in src[:6]]
                if len(src) > 6:
                    where.append("%d more" % (len(src) - 6))
                if price:
                    where.append("the Nexus Bazaar (%d fame)" % price[0])
                rows.append("<tr><td><strong>%s</strong></td><td>%s</td><td>%s</td><td>%s</td></tr>" % (
                    esc(d.name(item)), joined([esc(a) for a in areas]), esc(d.name(d.objects[portal]["dungeon"])
                                                                          if portal in d.objects else portal),
                    ", ".join(where)))
        return ('<div class="table-wrap"><table><thead><tr><th>Incantation</th><th>Use it in</th><th>Opens</th>'
                '<th>Where to get it</th></tr></thead><tbody>%s</tbody></table></div>' % "".join(rows))

    # --- items -------------------------------------------------------------------------------
    def gen_tiers(self, used):
        return '<ul class="swatches">%s</ul>' % "".join(
            '<li><span class="swatch" style="--c:%s"></span>%s</li>' % (c, esc(label)) for label, c in wd.tier_colours())

    def gen_stat_potions(self, used):
        rows = []
        for oid, o in self.d.objects.items():
            if not oid.startswith("Potion of ") or not o["item"] or re.search(r"Max |\(SB\)", oid):
                continue
            inc = [a for a in o["activate_attrs"] if a["effect"] == "IncrementStat"]
            if len(inc) != 1:
                continue
            stat = wd.STATS.get(wd._int(inc[0].get("stat")), "?")
            price = self.bazaar.get(oid)
            rows.append((stat, "<tr><td>%s</td><td>%s %s</td><td>%s</td></tr>" % (
                esc(o["name"]), "%+d" % wd._int(inc[0].get("amount")), esc(stat),
                "%d fame" % price[0] if price else "")))
        order = list(wd.STATS.values())
        rows.sort(key=lambda r: order.index(r[0]) if r[0] in order else 99)
        seen, body = set(), []
        for stat, r in rows:
            if r not in seen:
                seen.add(r)
                body.append(r)
        return ('<div class="table-wrap"><table><thead><tr><th>Potion</th><th>Raises</th><th>Nexus Bazaar</th></tr></thead>'
                '<tbody>%s</tbody></table></div>' % "".join(body))

    def gen_shop(self, used):
        groups = {}
        for item, (price, shop) in self.bazaar.items():
            groups.setdefault(shop, []).append((item, price))
        out = []
        for shop in ("Specials", "Consumables"):
            out.append("<h4>%s</h4><ul class=\"price-list\">%s</ul>" % (esc(shop), "".join(
                "<li><span>%s</span><span>%d fame</span></li>" % (esc(self.d.name(i)), p) for i, p in groups.get(shop, []))))
        return '<div class="shops">%s</div>' % "".join(out)

    def gen_crate(self, used):
        crate = wd.mystery_crate()
        total = sum(w for _, w in crate) or 1
        merged = {}
        sets = [i for i, _ in crate if re.search(r"ST\d$", i)]
        for i, w in crate:
            key = "A set piece (one of %d)" % len(sets) if i in sets else self.d.name(i)
            merged[key] = merged.get(key, 0) + w
        return '<ul class="price-list">%s</ul>' % "".join(
            "<li><span>%s</span><span>%s</span></li>" % (esc(n), ("%.1f%%" % (100 * w / total)).replace(".0%", "%"))
            for n, w in sorted(merged.items(), key=lambda x: -x[1]))

    def gen_mystery_keys(self, used):
        out = []
        for key, portals in wd.mystery_keys():
            names = sorted({self.d.objects[p]["dungeon"] or self.d.name(p) for p in portals if p in self.d.objects},
                           key=str.lower)
            out.append("<li><strong>%s</strong>: %s</li>" % (esc(self.d.name(key)), esc(", ".join(names))))
        return "<ul>%s</ul>" % "".join(out)

    # the pets: their cards have sprites, so they're built with the gear pages (tools/wiki_gear.py)
    def gen_pets(self, used):
        return self.equip.pet_generators(used)

    def gen_pet_summons(self, used):
        return self.equip.pet_summons(used)


    # --- classes -----------------------------------------------------------------------------
    def gen_classes(self, used):
        d = self.d
        cards = []
        labels = [("MaxHitPoints", "HP"), ("MaxMagicPoints", "MP"), ("Attack", "Att"), ("Defense", "Def"),
                  ("Speed", "Spd"), ("Dexterity", "Dex"), ("HpRegen", "Vit"), ("MpRegen", "Wis")]
        for doomed in (False, True):
            ident = "the-newer-classes" if doomed else "the-classic-classes"
            used.add(ident)
            cards.append('<h2 id="%s"><a class="anchor" href="#%s" aria-hidden="true">#</a>%s</h2>' % (
                ident, ident, "The newer classes" if doomed else "The classic classes"))
            cards.append('<div class="classes">')
            for c in d.classes():
                if c["doomed"] != doomed:
                    continue
                cid = "c-" + slugify(c["name"])
                used.add(cid)
                gear = []
                for t in c["slots"]:
                    g = d.gear_items(t)
                    gear.append(esc(g["name"]) if g else "&mdash;")
                start = nice([s for s in c["start"] if s], d)
                maxes = "".join("<li><span>%s</span>%s</li>" % (l, c["stats"][k][1]) for k, l in labels if k in c["stats"])
                desc = esc(c["desc"].split("\n")[0]) if len(c["desc"].strip(" .")) > 2 else ""
                cards.append(
                    '<article class="cls" id="%s"><h3>%s</h3><p class="cls-desc">%s</p>'
                    '<dl><div><dt>Weapon</dt><dd>%s</dd></div><div><dt>Ability</dt><dd>%s</dd></div>'
                    '<div><dt>Armor</dt><dd>%s</dd></div><div><dt>Starts with</dt><dd>%s</dd></div>'
                    '<div><dt>/gear gives</dt><dd>%s</dd></div></dl>'
                    '<p class="maxes-head">Highest stats</p><ul class="maxes">%s</ul>'
                    '<p class="cls-more"><a href="classes/%s">Every weapon, ability, armor and ring it can use</a></p></article>' % (
                        cid, esc(c["name"]), desc, esc(c["weapon"]), esc(c["ability"]), esc(c["armor"]),
                        start or "&mdash;", ", ".join(gear), maxes, self.equip.class_file(c)))
            cards.append("</div>")
        return "\n".join(cards)


# --- Pages ---------------------------------------------------------------------------------------
TEMPLATE = """<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>{head_title}</title>
  <meta name="description" content="{summary}">
  <meta name="theme-color" content="#0c0915">
  <link rel="icon" href="{site}favicon.svg" type="image/svg+xml">
  <link rel="preconnect" href="https://fonts.googleapis.com">
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
  <link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Silkscreen:wght@400;700&family=Inter:wght@400;500;600;700&display=swap">
  <link rel="stylesheet" href="{site}style.css?v={{{{BUILD}}}}">
  <link rel="stylesheet" href="{wiki}icons.css?v=@INDEX@">
</head>
<body class="sub-page wiki{page_cls}" data-wiki="{wiki}">
  <header class="bar">
    <a class="logo" href="{site}"><i class="sprite" data-sprite="crown" data-px="2"></i><span>{{{{NAME}}}}</span></a>
    <nav class="links">
      <a href="{site}#descent">The descent</a>
      <a href="{site}#get">Get the game</a>
      <a href="{home}" aria-current="page">Wiki</a>
      <a href="{site}gold.html">Gold</a>
      <a href="{site}changelog.html">Changelog</a>
      <a href="https://discord.gg/YTYWTFDRCD">Discord</a>
    </nav>
    <a class="bar-link" href="{home}" aria-current="page">Wiki</a>
    <a class="pill-play" href="{site}play/">Play now</a>
  </header>

  <div class="wiki-layout{layout}">
    <aside class="wiki-side">
      <div class="wiki-search" role="search">
        <label class="sr-only" for="wiki-q">Search the wiki</label>
        <input id="wiki-q" type="search" placeholder="Search the wiki" autocomplete="off" spellcheck="false">
        <kbd class="wiki-key" aria-hidden="true">/</kbd>
        <ol class="wiki-results" id="wiki-results" hidden></ol>
      </div>
      <details class="wiki-nav" open>
        <summary>All wiki pages <span>{section_now}</span></summary>
        <nav aria-label="Wiki pages">{nav}</nav>
      </details>
    </aside>

    <main class="wiki-main">
      <nav class="crumbs" aria-label="You are here"><ol>{crumbs}</ol></nav>
      <header class="wiki-head{head_cls}">
        <div class="wiki-head-text">
          <p class="eyebrow">{eyebrow}</p>
          <h1>{title}</h1>
          <p class="sub">{blurb}</p>
          {lead}
        </div>{banner}
      </header>
      <article class="prose">
{body}
      </article>
      <nav class="wiki-pager" aria-label="Previous and next page">{pager}</nav>
    </main>
  </div>

  <footer class="foot">
    <p><span class="mono">{{{{NAME}}}} {{{{VERSION}}}}</span> · <a href="{site}play/">Play</a> · <a href="{home}">Wiki</a> · <a href="{site}changelog.html">Changelog</a> · <a href="https://github.com/Meapy/Do-Damage">Source code</a></p>
    <p class="dim">Built from the game's own data on every update. Found a mistake? <a href="https://github.com/Meapy/Do-Damage/issues">Tell us on GitHub</a>.</p>
    <p class="dim">A fan-made private server, not affiliated with DECA Games or Kabam. Realm of the Mad God is a trademark of its owners.</p>
  </footer>

  <script src="{site}site.js?v={{{{BUILD}}}}"></script>
  <script src="{site}palette.js?v={{{{BUILD}}}}" data-index="{wiki}search-index.js?v=@INDEX@"></script>
  <script src="{wiki}wiki.js?v={{{{BUILD}}}}"></script>
</body>
</html>
"""


def plain(fragment):
    text = re.sub(r"<(script|style)[^>]*>.*?</\1>", " ", fragment, flags=re.S)
    text = re.sub(r"<[^>]+>", " ", text)
    return re.sub(r"\s+", " ", html.unescape(text)).strip()


def sections(page_title, url, body):
    """Search entries: one per h2 and h3, with its text."""
    out = []
    parts = re.split(r'(<h[23] id="[^"]+">.*?</h[23]>)', body, flags=re.S)
    head, anchor = page_title, ""
    out.append({"p": page_title, "h": page_title, "u": url, "t": plain(parts[0])[:900]})
    for part in parts[1:]:
        m = re.match(r'<h[23] id="([^"]+)">(.*?)</h[23]>', part, re.S)
        if m:
            anchor, head = m.group(1), plain(m.group(2)).lstrip("#").strip()
            continue
        # a dungeon card or a class card makes its own entry
        cards = re.findall(r'<article class="(?:dg|cls|it)" id="([^"]+)".*?<h3>(.*?)</h3>(.*?)</article>', part, re.S)
        for cid, name, rest in cards:
            out.append({"p": page_title, "h": plain(name), "u": url + "#" + cid, "t": plain(rest)[:500]})
        if cards:
            part = re.sub(r'<article class="(?:dg|cls|it)".*?</article>', " ", part, flags=re.S)
        out.append({"p": page_title, "h": head, "u": url + "#" + anchor, "t": plain(part)[:900]})
    return [e for e in out if e["t"] or e["h"]]


# The wiki home's "Where do you want to start?" tiles: (the question, the page, why go there).
HOME_START = [
    ("I'm new", "getting-started", "Make a character, learn the controls and get free gear."),
    ("I want to get stronger", "progression", "Levels, stat potions and maxing, step by step."),
    ("I want loot", "dungeons", "Find a dungeon for your level and see what it drops."),
    ("I want a better item", "forge", "Forge two items into one of the next tier."),
    ("I want to pick a class", "classes", "Compare every class's weapon, ability and stats."),
    ("I have a few minutes", "quests", "Today's quests and the login reward."),
]
# searches the wiki home offers to try
HOME_TRIES = ["stat potions", "Oryx", "pets", "Lost Halls", "/gear", "Realm Pass"]


# The home page's "Six stages down": the boss of each stage, as the game draws it.
STAGE_BOSSES = [["Oryx Stone Guardian Left", "Oryx Stone Guardian Right"], ["Oryx the Mad God 1"],
                ["Oryx the Mad God 2"], ["Oryx the Mad God 3"], ["Oryx the Mad God 4"], ["Oryx the Ascended God"]]
STAGE_LABELS = ["Oryx's two Stone Guardians", "Oryx the Mad God 1", "Oryx the Mad God 2", "Oryx the Mad God 3",
                "Oryx the Mad God 4", "Oryx the Ascended God"]


# The home page's hero (website/scene.js): Oryx the Ascended God's fight in his Elysium, with those
# who fight beside him: his Wardens, his Host (called at 80%), the Noble and Cardinal who rise under
# him in the Hunt once he has transcended, and the Ichor Sprites his splats hatch; and a party of
# players fighting him (HERO_PARTY, their sprites facing right).
HERO_PARTY = ["Wizard", "Archer", "Priest", "Knight", "Warrior", "Rogue"]
HERO_HOST = ["Ascended Warden", "Ascended Officer", "Ascended Cleric", "Ascended Aristocrat", "Ascended Sergeant",
             "Ascended Noble", "Ascended Cardinal", "Ichor Sprite", "Divine Ichor"]


def _sprite(d, sets, name, out_root):
    """The first frame of a monster's sprite: (sheet url, x, y, w, h, animated), its sheet copied to
    <out_root>/oryx/. An animated one (a character sheet) has its walk and attack frames beside it."""
    tex = d.texture(name)
    if not tex or tex[0] not in sets:
        raise SystemExit("site: no sprite for %s" % name)
    path, tw, th, bw, bh = sets[tex[0]]
    full = os.path.join(ROOT, "client", "src", path.replace("/", os.sep))
    sw, _ = wiki_gear.png_size(full)
    with open(full, "rb") as f:
        stamp = hashlib.sha1(f.read()).hexdigest()[:8]
    shutil.copy2(full, os.path.join(out_root, "oryx", tex[0] + ".png"))
    cols = max(1, sw // bw)
    x, y = (tex[1] % cols) * bw, (tex[1] // cols) * bh
    return "oryx/%s.png?v=%s" % (tex[0], stamp), x, y, tw, th, bw > tw


def _size(d, name):
    el = d.elements.get(name)
    try:
        return int(el.findtext("Size")) if el is not None and el.findtext("Size") else 100
    except ValueError:
        return 100


def stage_bosses(d, out_root):
    """Copies the bosses' sprite sheets to <out_root>/oryx/ and gives {{BOSS_1}}..{{BOSS_6}}: each
    stage's boss, its first frame cut from its sheet with CSS, each part with
    data-boss="<sheet url> x y w h" so scene.js builds the same pixels in 3D; and {{HERO_HOST}},
    the hero's minions and players (HERO_HOST, HERO_PARTY) for scene.js alone: data-host (the name), data-boss, data-size
    (the game's Size, in %) and data-anim (walk and attack frames beside the first)."""
    sets = wd.image_sets()
    os.makedirs(os.path.join(out_root, "oryx"), exist_ok=True)
    out = {}
    for n, names in enumerate(STAGE_BOSSES):
        parts, big = [], False
        for name in names:
            url, x, y, tw, th, _ = _sprite(d, sets, name, out_root)
            big = big or th > 16
            parts.append('<i style="background-image:url(%s);background-position:-%dpx -%dpx;width:%dpx;height:%dpx"'
                         ' data-boss="%s %d %d %d %d"></i>' % (url, x, y, tw, th, url, x, y, tw, th))
        out["BOSS_%d" % (n + 1)] = '<span class="boss%s%s" role="img" aria-label="%s">%s</span>' % (
            " big" if big else "", " pair" if len(parts) > 1 else "", esc(STAGE_LABELS[n]), "".join(parts))
    host = []
    for name in HERO_HOST + HERO_PARTY + ["Oryx the Ascended God"]:
        url, x, y, tw, th, anim = _sprite(d, sets, name, out_root)
        host.append('<i data-host="%s" data-boss="%s %d %d %d %d" data-size="%d"%s></i>' % (
            esc(name), url, x, y, tw, th, _size(d, name), ' data-anim="1"' if anim else ""))
    out["HERO_HOST"] = '<span class="host" hidden>%s</span>' % "".join(host)
    return out


def build(out_root, values=None):
    """Writes <out_root>/wiki. `values` fills {{NAME}} and the like as build_site.py does. Returns
    the game's counts for the home page: DUNGEONS, CLASSES and GEAR (as text): the dungeons the
    wiki lists, the classes, and the gear players can get; INDEX, the search index's ?v=; and
    BOSS_1..BOSS_6, the six stages' bosses, and HERO_HOST, the hero's minions and players (stage_bosses)."""
    values = values or {}
    out = os.path.join(out_root, "wiki")
    os.makedirs(out, exist_ok=True)
    gen = Gen()
    v = {k: str(x) for k, x in gen.values().items()}

    pages = []
    for name in sorted(os.listdir(SRC)):
        path = os.path.join(SRC, name)
        if name.endswith(".md"):
            with open(path, encoding="utf-8") as f:
                meta, text = front_matter(f.read())
            slug = name[:-3]
            pages.append((int(meta.get("nav", 99)), slug, meta, text))
        elif os.path.isfile(path):
            shutil.copy2(path, os.path.join(out, name))
    pages.sort()
    # the sections, in the order their first pages come
    section_of, sec_order = {}, []
    for _, slug, meta, _ in pages:
        sec = meta.get("section")
        if not sec:
            raise SystemExit("wiki: %s.md names no section: in its front matter" % slug)
        section_of[slug] = sec
        if sec not in sec_order:
            sec_order.append(sec)
        elif sec_order[-1] != sec:
            raise SystemExit("wiki: %s.md's nav: puts it apart from the rest of %s" % (slug, sec))
    by_slug = {slug: meta for _, slug, meta, _ in pages}

    def page_href(slug, up=""):
        return up + ("./" if slug == "index" else slug + ".html")

    def card_img(m):
        """A page's picture for a card: its screenshot (image:) or, without one, its sprite."""
        if m.get("image"):
            big, small = shot_src(m["image"])
            return ('<span class="wcard-img"><img src="%s" width="640" height="360" loading="lazy" decoding="async" '
                    'alt=""></span>' % (small or big))
        return '<span class="wcard-img no-img"><i class="sprite" data-sprite="%s" data-px="5"></i></span>' % esc(
            m.get("sprite", "portal"))

    def wiki_map(used):
        """{{gen:wiki-map}}: every page as a card with its picture, under its section."""
        out = ['<div class="wmap">']
        for sec in sec_order:
            ident = slugify(sec)
            used.add(ident)
            cards = "".join(
                '<a class="wcard" href="%s">%s<span class="wcard-text"><b>%s</b><span>%s</span></span></a>' % (
                    page_href(s), card_img(m), esc(fill(m.get("title", s))),
                    esc(fill(m.get("blurb", m.get("summary", "")))))
                for _, s, m, _ in pages if section_of[s] == sec and s != "index")
            out.append('<section class="wmap-sec"><h3 id="%s">%s</h3><div class="wmap-cards">%s</div></section>' % (
                ident, esc(sec), cards))
        out.append("</div>")
        return "".join(out)

    def wiki_hero(used):
        """{{gen:wiki-hero}}: the home page's big search box, with a few searches to try."""
        tries = "".join('<button type="button" class="chip" data-try="%s">%s</button>' % (esc(q), esc(q))
                        for q in HOME_TRIES)
        return ('<div class="home-search wiki-search" role="search"><label class="sr-only" for="wiki-home-q">'
                'Search the wiki</label><input id="wiki-home-q" type="search" placeholder="Search for a dungeon, '
                'item, pet, class or command" autocomplete="off" spellcheck="false">'
                '<ol class="wiki-results" id="wiki-home-results" hidden></ol></div>'
                '<p class="home-tries"><span>Try:</span> %s</p>' % tries)

    def wiki_start(used):
        """{{gen:wiki-start}}: "I want to..." tiles, each a picture and a page (HOME_START)."""
        tiles = []
        for ask, slug, why in HOME_START:
            m = by_slug[slug]
            tiles.append('<a class="start-tile" href="%s">%s<span class="start-text"><small>%s</small><b>%s</b>'
                         '<span>%s</span></span></a>' % (page_href(slug), card_img(m), esc(ask),
                                                         esc(fill(m.get("title", slug))), esc(why)))
        return '<div class="start-tiles">%s</div>' % "".join(tiles)

    def generate(name, used):
        own = {"wiki-map": wiki_map, "wiki-hero": wiki_hero, "wiki-start": wiki_start}
        return own[name](used) if name in own else gen(name, used)

    def fill(text):
        def val(m):
            if m.group(1) not in v:
                raise SystemExit("wiki: no value for {{v:%s}}" % m.group(1))
            return v[m.group(1)]
        return re.sub(r"\{\{v:(\w+)\}\}", val, text)

    def render(url, current, title, summary, body, pager, eyebrow, toc=()):
        """A page at wiki/<url>; `current` is the guide it's marked under in the page list (the
        page itself, or the guide a generated gear page belongs to)."""
        up = "../" * url.count("/")
        own = url == page_href(current).replace("./", "index.html")

        def item(s2, m2):
            cur = (' aria-current="page"' if own else ' aria-current="location"') if s2 == current else ""
            parts = ""
            if own and s2 == current and toc:
                parts = '<ul class="nav-toc" aria-label="On this page">%s</ul>' % "".join(
                    '<li><a href="#%s">%s</a></li>' % (h, t) for h, t in toc)
            return '<li><a href="%s"%s><i class="sprite" data-sprite="%s" data-px="2"></i>%s</a>%s</li>' % (
                page_href(s2, up), cur, esc(m2.get("sprite", "portal")), esc(fill(m2.get("title", s2))), parts)

        # each section folds; the one this page is in starts open (wiki.js remembers others opened)
        nav = []
        for sec in sec_order:
            here = section_of[current] == sec
            nav.append('<details class="nav-sec%s" data-sec="%s"%s><summary>%s</summary><ul>%s</ul></details>' % (
                " here" if here else "", slugify(sec), " open" if here else "", esc(sec),
                "".join(item(s2, m2) for _, s2, m2, _ in pages if section_of[s2] == sec)))
        meta_here = by_slug[current] if own else {}
        banner = ""
        if meta_here.get("image") and current != "index":
            big, small = shot_src(meta_here["image"])
            banner = ('\n        <figure class="wiki-banner shot"><a href="%s"><img src="%s"%s width="1600" height="900" '
                      'decoding="async" fetchpriority="high" alt="%s"></a><figcaption class="cap"><strong></strong>%s</figcaption></figure>') % (
                big, small or big, ' srcset="%s 640w, %s 1600w" sizes="(max-width: 900px) 100vw, 520px"' % (small, big) if small else "",
                esc(meta_here.get("image_alt", html.unescape(title))), esc(meta_here.get("image_alt", "")))

        # Wiki > section > (the guide, for a gear page) > this page
        crumbs = ['<li><a href="%s">Wiki</a></li>' % (up or "./")]
        if current != "index":
            crumbs.append('<li><a href="%s#%s">%s</a></li>' % (up or "./", slugify(section_of[current]), esc(section_of[current])))
            if not own:
                crumbs.append('<li><a href="%s">%s</a></li>' % (page_href(current, up), esc(fill(by_slug[current].get("title", current)))))
            crumbs.append('<li aria-current="page">%s</li>' % title)

        head_title = "{{NAME}} wiki: a RotMG private server guide" if url == "index.html" else title + ": {{NAME}} wiki"
        # a page's "In short" box stands in its head, beside its banner
        lead = ""
        m = re.match(r'\s*(<aside class="note short">.*?</aside>)', body, re.S)
        if m:
            lead, body = '<div class="prose wiki-lead">%s</div>\n      ' % m.group(1), body[m.end():]
        page = TEMPLATE.format(lead=lead, head_title=head_title, title=title, summary=esc(summary), nav="".join(nav),
                               body=body, pager=pager, eyebrow=eyebrow, site=up + "../", wiki=up, home=up or "./",
                               layout="", crumbs="".join(crumbs),
                               section_now=esc(section_of[current]), banner=banner,
                               head_cls=" has-banner" if banner else "",
                               blurb=esc(fill(meta_here.get("blurb", summary))),
                               page_cls=" wiki-home" if url == "index.html" else "")
        page = page.replace("@SITE@", up + "../")
        return re.sub(r"\{\{(\w+)\}\}", lambda m: values.get(m.group(1), m.group(0)), page)

    index = []
    written = []
    for n, (order, slug, meta, text) in enumerate(pages):
        url = "index.html" if slug == "index" else slug + ".html"
        body = markdown(fill(text), generate)
        title = fill(meta.get("title", slug))
        summary = fill(meta.get("summary", ""))
        heads = re.findall(r'<h2 id="([^"]+)"><a[^>]*>#</a>(.*?)</h2>', body)
        toc = heads if len(heads) > 1 and slug != "index" else ()
        pager = ""
        for cls, word, k in (("prev", "Previous", n - 1), ("next", "Next", n + 1)):
            if 0 <= k < len(pages):
                other = pages[k]
                where = "" if section_of[other[1]] == section_of[slug] else " &middot; " + esc(section_of[other[1]])
                pager += '<a class="%s" href="%s"><span>%s%s</span>%s</a>' % (
                    cls, page_href(other[1]), word, where, esc(fill(other[2].get("title", ""))))
        written.append((url, render(url, slug, esc(title), summary, body, pager, esc(meta.get("eyebrow", "Wiki")), toc)))
        index.extend(sections(title, url, body))

    # the gear pages: one per kind of item and one per class (tools/wiki_gear.py)
    for url, current, title, eyebrow, summary, body, pager, entries in gen.equip.pages():
        os.makedirs(os.path.dirname(os.path.join(out, url)), exist_ok=True)
        written.append((url, render(url, current, esc(title), summary, body, pager, eyebrow)))
        index.extend(entries)
    icons = gen.equip.write_assets(out)

    # the index changes with the game's data even when website/ doesn't, so it has its own ?v=
    data = json.dumps(index, ensure_ascii=False, separators=(",", ":"))
    stamp = hashlib.sha1((data + icons).encode("utf-8")).hexdigest()[:10]
    with open(os.path.join(out, "search-index.js"), "w", encoding="utf-8", newline="\n") as f:
        f.write("// The wiki's search index, written by tools/build_wiki.py\nwindow.WIKI_INDEX = %s;\n" % data)
    for url, page in written:
        with open(os.path.join(out, url.replace("/", os.sep)), "w", encoding="utf-8", newline="\n") as f:
            f.write(page.replace("@INDEX@", stamp))
    print("wiki: %d pages, %d dungeons, %d gear items on %d gear pages, %d search entries" % (
        len(pages), len(gen.dungeons()), len(gen.equip.items), len(written) - len(pages), len(index)))
    return {"DUNGEONS": str(len(gen.dungeons())), "CLASSES": str(len(gen.d.classes())), "INDEX": stamp,
            # gear players can get: not the future, reward, admin or retired items
            "GEAR": "{:,}".format(sum(1 for it in gen.equip.items if it["group"] in
                                      ("tiered", "untiered", "set", "legendary", "ascended", "ethereal"))),
            **stage_bosses(gen.d, out_root)}


def main():
    # the wiki is built by tools/wiki_site.py now, from this file's data (Gen) and Markdown
    import wiki_site
    wiki_site.main()


if __name__ == "__main__":
    main()
