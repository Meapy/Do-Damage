"""Builds the website players land on (website/) into build/site: the home page with the server
status, the downloads and the newest changes, the full changelog page and the wiki.

    python tools/build_site.py [--name "Do Damage"] [--out build/site]

- {{NAME}}, {{VERSION}} and {{BUILD}} in the pages are filled in, and {{DUNGEONS}}, {{CLASSES}}
  and {{GEAR}} with the game's counts (from the wiki's build); {{CHANGELOG_LATEST}} and
  {{CHANGELOG_ALL}} come from client-rs/CHANGELOG.md (its Unreleased section is left out).
- {{DOWNLOADS}} lists the desktop client zips in dist/ (Do-Damage-<os>.zip, from
  tools/build_client_rs.py --package), which are copied into downloads/. Build them with the
  account server the site's players use (--account http://<public address>:8080).
- Everything else in website/ (style.css, site.js, scene.js, palette.js, vendor/, favicon.svg,
  and the gallery's screenshots/) is copied as it is. scene.js draws the home page's hero with
  Three.js (vendor/three.min.js, r149, kept here so no page loads a script from elsewhere; index.html
  asks for it with ?v=r149, to raise with it): Oryx
  the Ascended God's fight, his minions and a party of players built in cubes from their sprites
  ({{BOSS_6}} and {{HERO_HOST}}, see build_wiki.stage_bosses).
  palette.js is the Ctrl+K search over the wiki's index. The small pixel icons are drawn by
  site.js; the screenshots are WebP files taken with the Rust client's --shot on a test stack:
  <name>.webp at 1600x900 and <name>-small.webp at 640x360.
- website/wiki/ is the wiki's guides, which tools/wiki_site.py builds into wiki/ with the
  sections it generates from the game's data (see its docstring).
- For search engines: {{URL}} is the site's address (--url); every page gets a canonical link to its
  address there and the tags that make a link to it show a title, words and a picture where it's
  shared (from its <title> and description), and sitemap.xml (every page) and robots.txt are written
  beside them. Pages that moved are in website/moved.txt: deploy.py redirects them, and the build
  stops if one points nowhere.

On the VPS, Caddy serves the result at the site's root, with the browser client at /play/ and the
gateway's /api and /ws beside it (deploy/deploy.py writes the Caddyfile).
"""
import argparse
import hashlib
import html
import os
import re
import shutil

import wiki_site

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "website")
CHANGELOG = os.path.join(ROOT, "client-rs", "CHANGELOG.md")
DOWNLOADS = [("windows", "Windows"), ("linux", "Linux"), ("macos", "macOS")]
LATEST = 2


def releases():
    """[(version, date, [(group, [item, ...]), ...])] from the changelog, newest first, without
    Unreleased. A version's `### ` headings group its items; items before the first are in a
    group with no title ("")."""
    with open(CHANGELOG, encoding="utf-8") as f:
        text = f.read()
    out = []
    for block in re.split(r"^## ", text, flags=re.M)[1:]:
        head, _, body = block.partition("\n")
        m = re.match(r"([\d.]+)\s*(?:\((.*?)\))?", head.strip())
        if not m:
            continue  # Unreleased
        groups = [("", [])]
        for line in body.splitlines():
            items = groups[-1][1]
            if line.startswith("### "):
                groups.append((line[4:].strip(), []))
            elif line.startswith("- "):
                items.append(line[2:].strip())
            elif line.startswith("  ") and items:
                items[-1] += " " + line.strip()
        out.append((m.group(1), m.group(2) or "", [g for g in groups if g[1]]))
    return out


def inline(text):
    """The changelog's bits of markdown: `code` and **bold**."""
    text = html.escape(text, quote=False)
    text = re.sub(r"`([^`]+)`", r"<code>\1</code>", text)
    return re.sub(r"\*\*([^*]+)\*\*", r"<strong>\1</strong>", text)


def releases_html(rel):
    parts = []
    for version, date, groups in rel:
        when = '<time datetime="%s">%s</time>' % (date, date) if date else ""
        body = []
        for title, items in groups:
            if title:
                body.append("  <h4>%s</h4>" % inline(title))
            body.append("  <ul>\n%s\n  </ul>" % "\n".join("      <li>%s</li>" % inline(i) for i in items))
        parts.append('<article class="release" id="v%s">\n  <h3>%s %s</h3>\n%s\n</article>'
                     % (version, version, when, "\n".join(body)))
    return "\n".join(parts)


def downloads(out):
    found = []
    for key, label in DOWNLOADS:
        src = os.path.join(ROOT, "dist", "Do-Damage-%s.zip" % key)
        if not os.path.isfile(src):
            continue
        os.makedirs(os.path.join(out, "downloads"), exist_ok=True)
        shutil.copy2(src, os.path.join(out, "downloads", os.path.basename(src)))
        size = os.path.getsize(src) / 1e6
        found.append('<a class="dl" data-os="%s" data-label="%s" href="downloads/%s" download>'
                     '<span><span class="dl-os">%s</span><br><span class="dl-meta">%.1f MB · zip</span></span>'
                     '<span class="dl-arrow">Download ↓</span></a>'
                     % (key, label, os.path.basename(src), label, size))
    if not found:
        return '<p class="muted">Desktop downloads are coming soon. Until then, play in your browser.</p>'
    return "\n".join(found)


def moved():
    """[(old address, new address)] from website/moved.txt."""
    with open(os.path.join(SRC, "moved.txt"), encoding="utf-8") as f:
        return [tuple(line.split()) for line in f if line.strip() and not line.startswith("#")]


def check_moved(out):
    """Every page in moved.txt is gone from its old address, and the one it points to is there."""
    def file(address):
        return os.path.join(out, (address + "index.html" if address.endswith("/") else address).lstrip("/"))
    wrong = []
    for old, new in moved():
        page, _, anchor = new.partition("#")
        # (/index.html is the same page as /, under its long name)
        if not old.endswith("/index.html") and os.path.exists(file(old)):
            wrong.append("%s is still a page" % old)
        if not os.path.isfile(file(page)):
            wrong.append("%s goes to %s, which isn't there" % (old, page))
        elif anchor:
            with open(file(page), encoding="utf-8") as f:
                if 'id="%s"' % anchor not in f.read():
                    wrong.append("%s goes to #%s, which isn't on %s" % (old, anchor, page))
    if wrong:
        raise SystemExit("website/moved.txt: " + "; ".join(wrong))


def share_tags(text, address, url, name):
    """The head tags a page doesn't have yet: its public address, and how a link to it looks where
    it's shared (Discord, social media) and in search results."""
    def find(rx):
        m = re.search(rx, text, re.S)
        return m.group(1).strip() if m else ""
    title = find(r"<title>(.*?)</title>")
    tags = [('rel="canonical"', '<link rel="canonical" href="%s">' % address)]
    for prop, value in (("og:url", address), ("og:type", "website"), ("og:site_name", name), ("og:title", title),
                        ("og:description", find(r'<meta name="description" content="(.*?)">')),
                        ("og:image", html.escape(url) + "screenshots/oryx.webp"),
                        ("og:image:width", "1600"), ("og:image:height", "900")):
        # (a page with a picture of its own says how big it is, or leaves it)
        if prop.startswith("og:image:") and 'property="og:image"' in text:
            continue
        tags.append(('property="%s"' % prop, '<meta property="%s" content="%s">' % (prop, value.replace('"', "&quot;"))))
    tags.append(('name="twitter:card"', '<meta name="twitter:card" content="summary_large_image">'))
    tags.append(('name="robots"', '<meta name="robots" content="max-image-preview:large">'))
    return "".join("  %s\n" % tag for has, tag in tags if has not in text)


def for_search(out, url, name, released):
    """Gives every page its share_tags, and writes sitemap.xml and robots.txt. A folder's index.html
    is listed as the folder ("wiki/"), as it is linked. The home page and the changelog change with
    each release, so they say when that was."""
    addresses = []
    for folder, dirs, files in os.walk(out):
        dirs.sort()
        for file in sorted(files):
            if not file.endswith(".html"):
                continue
            path = os.path.join(folder, file)
            rel = os.path.relpath(path, out).replace(os.sep, "/")
            rel = rel[:-len("index.html")] if rel == "index.html" or rel.endswith("/index.html") else rel
            address = html.escape(url + rel)
            with open(path, encoding="utf-8") as f:
                text = f.read()
            if 'name="robots" content="noindex"' in text:
                continue  # not for search engines (storage-handover.html)
            text = text.replace("</head>", share_tags(text, address, url, name) + "</head>", 1)
            with open(path, "w", encoding="utf-8", newline="\n") as f:
                f.write(text)
            addresses.append((rel.count("/"), rel, address))
    addresses.sort()
    with open(os.path.join(out, "sitemap.xml"), "w", encoding="utf-8", newline="\n") as f:
        f.write('<?xml version="1.0" encoding="UTF-8"?>\n'
                '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n%s</urlset>\n'
                % "".join("  <url><loc>%s</loc>%s</url>\n" % (
                    a, "<lastmod>%s</lastmod>" % released if released and rel in ("", "changelog.html") else "")
                    for _, rel, a in addresses))
    with open(os.path.join(out, "robots.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("User-agent: *\nDisallow: /api/\nDisallow: /downloads/\n\nSitemap: %ssitemap.xml\n" % url)
    return len(addresses)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--name", default="Do Damage", help="the game's name on the site")
    ap.add_argument("--out", default=os.path.join(ROOT, "build", "site"))
    ap.add_argument("--url", default="https://dodmg.com/", help="the site's public address, for search engines")
    args = ap.parse_args()
    url = args.url.rstrip("/") + "/"

    out = os.path.abspath(args.out)
    if os.path.isdir(out):
        shutil.rmtree(out)
    os.makedirs(out)

    rel = releases()
    version = rel[0][0] if rel else ""
    dl = downloads(out)

    # ?v= on the stylesheet, script and screenshots: a new build is never mixed with cached files
    h = hashlib.sha1()
    for folder, dirs, files in sorted(os.walk(SRC)):
        dirs.sort()
        for name in sorted(files):
            path = os.path.join(folder, name)
            h.update(os.path.relpath(path, SRC).replace(os.sep, "/").encode())
            with open(path, "rb") as f:
                h.update(f.read())
    h.update(version.encode())
    values = {
        "NAME": html.escape(args.name),
        "URL": html.escape(url),
        "VERSION": version,
        "BUILD": h.hexdigest()[:10],
        "DOWNLOADS": dl,
        "CHANGELOG_LATEST": releases_html(rel[:LATEST]),
        "CHANGELOG_ALL": releases_html(rel),
    }
    # the wiki first: it reads the game's data, and gives the home page its counts
    values.update(wiki_site.build(out, values))
    for name in os.listdir(SRC):
        src = os.path.join(SRC, name)
        if name in ("wiki", "moved.txt"):
            continue  # wiki_site above; deploy.py's redirects
        if os.path.isdir(src):
            shutil.copytree(src, os.path.join(out, name))
        elif name.endswith(".html"):
            with open(src, encoding="utf-8") as f:
                text = f.read()
            text = re.sub(r"\{\{(\w+)\}\}", lambda m: values[m.group(1)], text)
            with open(os.path.join(out, name), "w", encoding="utf-8", newline="\n") as f:
                f.write(text)
        else:
            shutil.copy2(src, os.path.join(out, name))
    check_moved(out)
    pages = for_search(out, url, html.escape(args.name), rel[0][1] if rel else "")
    print("seo: %d pages in sitemap.xml" % pages)
    print("site: %s (version %s, %d releases)" % (os.path.relpath(out, ROOT), version, len(rel)))


if __name__ == "__main__":
    main()
