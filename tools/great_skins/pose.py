"""How the newer classes' great skins stand, walk and strike: the 16 by 16 ones the Armoire sells for
800 gold, one or two a class (sky.py, wild.py and dark.py draw them; each class's own
tools/draw_<class>.py puts them on its sheet).

They're made to be told apart at a glance, at the size the game draws them: each has a silhouette, a
weapon and a blow nobody else has, a large head with plain eyes (drawn in fixed colours: the shading
that gives cloth and plate their volume mottles skin), and few colours, in large pieces.
A blow is small, held in the hand and pointing the way it faces (`strike` in pass_skins/rig.py).

A figure is drawn once for each way it faces, standing, without its weapon or whatever hangs or flies
behind it, and every other frame is posed from that, as the Realm Pass's skins are
(tools/pass_skins/rig.py, whose Frame and legs these use). What's different here:
- the head is as tall as the skin needs (`head`: its rows), as are its arms (`arms`: how many columns
  each has when seen from the front, 0 for none that move);
- `loose` is what hangs or flies: a cape, a tail, wings, a scarf, drawn for each way and pose
  ("right-one"), else for the way ("right"), in the letters p q r s of its material's ramp and Y G O B
  of its trim's;
- `crowns` are the head's top rows in a pose, where they move by themselves;
- a skin takes dyes: `dyes` names the materials cloth and dyes colour, and `mask` makes the dye mask
  by drawing the same frames with marks for those materials' colours.
"""
from PIL import Image

from pass_skins import rig

CELL = rig.CELL
moved = rig.moved
# faces, never shaded: lit skin, skin, its shadow, an eye
FACE = {"1": (255, 226, 176), "2": (255, 201, 122), "3": (214, 152, 88), "4": (20, 14, 22)}
POSES = ("stand", "one", "two", "up", "cut")


class Frame(rig.Frame):
    def hang(self, name, way, pose, dx=0, dy=0, lean=0):
        """What hangs or flies, as it is in a pose."""
        pieces = self.skin.loose
        piece = pieces.get(f"{way}-{pose}") or pieces.get(way)
        if piece:
            self.skin.cloths = {name: piece}
            self.cloth(name, dx, dy, lean)
        return self


class Great(rig.Skin):
    frame = Frame

    def __init__(self, figures, weapon, arm, materials, glows, light, dyes, loose=None, fabric=None, more=None, legs=None,
                 boot="d", steps=None, crowns=None, head=7, arms=4, side=3, bob=0):
        super().__init__(None, figures, weapon, arm, materials, {**FACE, **glows}, light, legs=legs, boot=boot, steps=steps)
        self.loose, self.fabric, self.more = loose or {}, fabric, more or {}
        self.head, self.arms, self.side, self.bob = head, arms, side, bob
        self.tops, self.dyes = crowns or {}, dyes
        self.weave()
        for way, rows in figures.items():
            assert len(rows) == CELL and all(len(r) == CELL for r in rows), (way, [(i, len(r)) for i, r in enumerate(rows)])

    def weave(self):
        """The colours of what hangs, from its material's ramp and its trim's."""
        if self.fabric:
            main, trim = self.fabric
            self.colors = rig.cloth(self.materials[main], self.materials[trim], **self.more)

    def body(self, way, pose="stand"):
        rows = list(self.figures[way])
        top = self.tops.get(way, {}).get(pose)
        if top:
            assert all(len(r) == CELL for r in top), (way, pose, [len(r) for r in top])
            rows[:len(top)] = top
        return self.shade([list(r) for r in rows])

    def boxes(self, way):
        """The head, the trunk and the two arms."""
        h, a = self.head, self.arms
        if way == "right":
            return (0, 0, CELL, h), (self.side, h, CELL, 13), None, None
        return (0, 0, CELL, h), (a, h, CELL - a, 13), (0, h, a, 13) if a else None, (CELL - a, h, CELL, 13) if a else None

    def feet(self, f, way, pose, body):
        if way == "right" and pose == "two" and self.legs:
            a = self.legs[0]
            f.draw([(5, 13, a * 5 + a.upper())])
        return super().feet(f, way, pose, body)

    def raised(self, x, way, low=9):
        """An arm held straight up at columns x, x+1 from its hand at row 2, in to the shoulder."""
        s, g, h = self.arm
        up = [(x, 2, h * 2), (x, 3, h * 2)] + [(x, y, s + s.upper()) for y in range(4, low - 1)]
        return up + [(x - 1 if way > 0 else x, low - 1, s * 2 + s.upper()), (x - 1 if way > 0 else x + 1, low, s + s.upper())]

    def figure(self, f, way, pose, dx=0, dy=0, left=0, right=0, lean=0, arm=True):
        """The whole figure but its feet, moved by (dx, dy): from the front its arms by `left` and
        `right`, without the one that strikes unless `arm`; what hangs leans `lean`."""
        img = self.body(way, pose)
        head, trunk, arm_l, arm_r = self.boxes(way)
        behind = way != "up"
        if behind:
            f.hang("loose", way, pose, dx, dy, lean)
        if arm_l:
            if arm or way == "down":
                f.lay(img, dx, dy + left, arm_l)
            if arm or way == "up":
                f.lay(img, dx, dy + right, arm_r)
        f.lay(img, dx, dy, trunk)
        if not behind:
            f.hang("loose", way, pose, dx, dy, lean)
        return f.lay(img, dx, dy, head)

    def braced(self, f, way, name, step=0, dx=0, dy=0):
        """Feet apart, sunk by `dy` and forward by `dx`, without the arm that strikes. `name` "up"
        winding up, "cut" striking."""
        legs = Frame(self)
        self.feet(legs, way, "wide", self.body(way))
        f.lay(legs.img, dx=dx)
        return self.figure(f, way, name, dx, dy, lean=-1 if name == "cut" else 0, arm=False)

    def walk(self, way):
        hold, body, out = self.weapon.hold(way), self.body(way), []
        for pose in ("stand", "one", "two"):
            f = Frame(self)
            swing = 0 if pose == "stand" or way == "right" else -1 if pose == "one" else 1
            sink = {"stand": 0, "one": 1, "two": 0 if self.legs else -1}[pose] if way == "right" else 0
            sink += {"stand": 0, "one": self.bob, "two": 0}[pose] if way != "right" else 0
            if pose == "stand":
                legs = Frame(self).lay(body, box=(0, 13, CELL, CELL))
            else:
                legs = self.feet(Frame(self), way, pose, body)
            f.lay(legs.img)
            if sink < 0:
                # risen off its feet: no gap at the waist
                f.lay(body, box=self.boxes(way)[1][:1] + (12, CELL, 13))
            self.figure(f, way, pose, dy=sink, left=swing, right=-swing, lean=swing)
            f.draw(moved(hold, 0, sink if way == "right" else sink + (-swing if way == "down" else swing)))
            if pose == "stand" and self.loose and way != "up":
                f.lay(legs.img)
            out.append(f)
        return out

    def mask(self, dye):
        """The dye mask's block: every frame drawn with marks in place of the dyed materials'
        colours, the marks turned into `dye(which, how lit)`, everything else left out."""
        marks, was = {}, (self.materials, self.colors)
        self.materials = dict(self.materials)
        for m, which in self.dyes.items():
            ramp = [(1, 1 + (which == "main"), i) for i in range(4)]
            self.materials[m] = ramp
            marks.update({c: dye(which, i) for i, c in enumerate(ramp)})
        self.weave()
        try:
            block = self.block()
        finally:
            self.materials, self.colors = was
        out = Image.new("RGBA", block.size, (0, 0, 0, 0))
        for y in range(block.height):
            for x in range(block.width):
                c = block.getpixel((x, y))
                if c[3] and c[:3] in marks:
                    out.putpixel((x, y), tuple(marks[c[:3]]) + (255,))
        return out


def turned(parts):
    """Pieces drawn for the right hand, as they are seen from behind: on the other side."""
    return [(CELL - x - len(t), y, t[::-1]) for x, y, t in parts]


def sheet(skins, dye=None):
    """The skins' blocks one under another; with `dye` their mask."""
    out = Image.new("RGBA", (CELL * 7, CELL * 3 * len(skins)), (0, 0, 0, 0))
    for i, skin in enumerate(skins):
        out.paste(skin.mask(dye) if dye else skin.block(), (0, i * CELL * 3))
    return out
