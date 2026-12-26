"""Pictures of the scenery's models as the Rust client draws them (view.rs draw_model with
`<ModelDepthSort/>`): the same projection, order, culling and light, fifty pixels a tile."""
import math

import numpy as np
from PIL import Image, ImageDraw

from .render import shade


def model(out, mesh, tex, ox, oy, scale=50, turn=0.0, angle=0.0, contrast=0.45):
    """Draws `mesh` onto `out` (an array, rows of RGB) with its foot at pixel (ox, oy)."""
    t = np.asarray(tex.convert("RGBA"))
    th, tw = t.shape[:2]
    drawn = 0
    for _, w, p, uv, mat in order(mesh, ox, oy, scale, turn, angle):
        drawn += 1
        a = [w[1][i] - w[0][i] for i in range(3)]
        b = [w[-1][i] - w[0][i] for i in range(3)]
        n = (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
        lit = 1.0 if mat and "Glow" in mat else shade(n, contrast)
        for k in range(1, len(p) - 1):
            for at, px, hit in tri(out.shape, t, tw, th, (p[0], p[k], p[k + 1]), (uv[0], uv[k], uv[k + 1])):
                out[at][hit] = (px[..., :3] * lit)[hit].astype(np.uint8)
    return drawn


def seen(mesh, tex, views=32, scale=30):
    """For each of `mesh`'s faces, the most of the model's picture it ever takes up, from `views`
    sides: 0 for one always hidden."""
    t = np.asarray(tex.convert("RGBA"))
    th, tw = t.shape[:2]
    r = max(math.hypot(v[0], v[1]) for v in mesh.vs) + 0.2
    shape = (int((2 * r + max(v[2] for v in mesh.vs)) * scale) + 1, int(2 * r * scale) + 1)
    most = np.zeros(len(mesh.faces))
    for q in range(views):
        top = np.full(shape, -1)
        for i, _, p, uv, _ in order(mesh, r * scale, shape[0] - r * scale, scale, 0.0, q / views * math.tau):
            for k in range(1, len(p) - 1):
                for at, _, hit in tri(shape, t, tw, th, (p[0], p[k], p[k + 1]), (uv[0], uv[k], uv[k + 1])):
                    top[at][hit] = i
        shown = np.bincount(top[top >= 0], minlength=len(mesh.faces))
        most = np.maximum(most, shown / max(1, shown.sum()))
    return most


def order(mesh, ox, oy, scale, turn, angle):
    """The faces turned our way as they're drawn, furthest first: (its number, its corners, where
    they are in the picture, its texture coordinates, its material)."""
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    ca, sa = math.cos(angle), math.sin(angle)
    faces = []
    for i, (f, mat) in enumerate(mesh.faces):
        w = [mesh.vs[i - 1] for i, _ in f]
        w = [(x * c - y * s, x * s + y * c, z) for x, y, z in w]
        near = sum(-p[0] * sa + p[1] * ca + p[2] for p in w) / len(w) + (0.6 if mat and mat.startswith("Decal") else 0)
        faces.append((near, i, w, [mesh.vts[k - 1] for _, k in f], mat))
    faces.sort(key=lambda k: k[0])
    for _, i, w, uv, mat in faces:
        p = [(ox + (x * ca + y * sa) * scale, oy + (-x * sa + y * ca - z) * scale) for x, y, z in w]
        if (p[1][0] - p[0][0]) * (p[-1][1] - p[0][1]) - (p[1][1] - p[0][1]) * (p[-1][0] - p[0][0]) < 0:
            continue
        yield i, w, p, uv, mat


def tri(shape, t, tw, th, p, uv):
    """The part of a picture of `shape` a triangle's box covers, the texture there, and which of
    those pixels it draws (nothing if it's off the picture)."""
    (x0, y0), (x1, y1), (x2, y2) = p
    den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
    if abs(den) < 1e-9:
        return
    h, w = shape[:2]
    ax, bx = max(0, int(min(x0, x1, x2))), min(w, int(max(x0, x1, x2)) + 1)
    ay, by = max(0, int(min(y0, y1, y2))), min(h, int(max(y0, y1, y2)) + 1)
    if ax >= bx or ay >= by:
        return
    yy, xx = np.mgrid[ay:by, ax:bx] + 0.5
    a = ((y1 - y2) * (xx - x2) + (x2 - x1) * (yy - y2)) / den
    b = ((y2 - y0) * (xx - x2) + (x0 - x2) * (yy - y2)) / den
    c = 1 - a - b
    u = np.clip((a * uv[0][0] + b * uv[1][0] + c * uv[2][0]) * tw, 0, tw - 1).astype(int)
    v = np.clip((a * uv[0][1] + b * uv[1][1] + c * uv[2][1]) * th, 0, th - 1).astype(int)
    px = t[v, u]
    hit = (a >= -1e-6) & (b >= -1e-6) & (c >= -1e-6) & (px[..., 3] > 0)
    yield (slice(ay, by), slice(ax, bx)), px, hit


def sheet(path, entries, names=(), cell=(230, 250), scale=50):
    """Every entry's meshes in a row: as placed, turned a quarter and a half, and with the camera
    turned an eighth. The faces each has, and how many of them are drawn, beside them."""
    rows = []
    for name, e in entries.items():
        if names and not any(n.lower() in name.lower() for n in names):
            continue
        for k, (mesh, *pics) in enumerate(e.meshes):
            rows.append((name, k, mesh, e.meshes[0][1:], e))
    cols = 4
    big = lambda mesh: max(1.0, max(max(math.hypot(v[0], v[1]) for v in mesh.vs) / 1.7, max(v[2] for v in mesh.vs) / 3.0))
    sizes = [int(cell[1] * big(r[2])) for r in rows]
    out = np.zeros((sum(sizes), cols * max(int(cell[0] * big(r[2])) for r in rows), 3), np.uint8)
    y = 0
    notes = []
    for (name, k, mesh, pics, e), tall in zip(rows, sizes):
        wide = int(cell[0] * big(mesh))
        out[y:y + tall] = (196, 208, 230) if name.startswith("NX") else (78, 116, 62)
        for i, (turn, angle) in enumerate(((0, 0), (100, 0), (200, 0), (45, math.pi / 4))):
            n = model(out, mesh, pics[i % len(pics)], wide * (i + 0.5), y + tall * 0.8, scale, turn + e.rotation, angle, e.contrast)
        notes.append((y, "%s %d: %d faces, %d drawn" % (name, k, len(mesh.faces), n)))
        y += tall
    img = Image.fromarray(out)
    d = ImageDraw.Draw(img)
    for y, text in notes:
        d.text((6, y + 4), text, fill=(20, 20, 30))
        print(text)
    # long sheets in columns side by side
    if len(rows) > 5:
        want = img.height / math.ceil(len(rows) / 5)
        cuts, at = [0], 0
        for tall in sizes:
            if at + tall - cuts[-1] > want + tall / 2:
                cuts.append(at)
            at += tall
        cuts.append(at)
        wide = Image.new("RGB", (img.width * (len(cuts) - 1), max(b - a for a, b in zip(cuts, cuts[1:]))))
        for k, (a, b) in enumerate(zip(cuts, cuts[1:])):
            wide.paste(img.crop((0, a, img.width, b)), (k * img.width, 0))
        img = wide
    img.save(path)
