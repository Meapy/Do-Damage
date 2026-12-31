"""Draws the vault's Hard Mode chests: the vault chest in iron over blood-red boards (WorldServer
HardVault, `Hard Mode Vault Chest`), and the gift chest, open and closed, in the same red (HardGiftChest,
`Hard Mode Reward Chest`).

    python tools/draw_hard_vault.py

Writes HardVault8x8.png (`hardVault8x8`, three cells) into the client's custom/images, listed in assets/manifest.json. Needs Pillow.
"""
import os

from PIL import Image

ASSETS = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "assets")
VAULT_CHEST = 0x0E          # their cells in lofiObj2
GIFT_OPEN, GIFT_CLOSED = 0x7F, 0x7E
CELL = 8
COLOURS = {
    0xA46E22: 0xA3A9B8,     # the frame's lit edge
    0x844416: 0x666C7C,     # the frame
    0x1A100D: 0x14090C,     # inside the lid
    0x502D19: 0x8E1F2B,     # the boards, lit
    0x38180D: 0x5C141D,     # the boards
    0xC8A43B: 0xD2D7E2,     # the lid's band
    0xFFF761: 0xFFC84A,     # the lock
}
# the gift chest keeps its gold
GIFT_COLOURS = {
    0xEDD017: 0xEDD017, 0xDF9109: 0xDF9109, 0xFFFFA9: 0xFFFFA9,
    0x1C1743: 0x2E0A10,     # inside the lid
    0x5446C2: 0xC22B38,     # the boards, lit
    0x34288B: 0x7E1A25,     # the boards
    0xFF74A1: 0xFFF3D0,     # the lock
}


def main():
    sheet = Image.open(os.path.join(ASSETS, "prod", "images", "lofiObj2.png")).convert("RGBA")
    across = sheet.width // CELL
    cells = [(VAULT_CHEST, COLOURS), (GIFT_OPEN, GIFT_COLOURS), (GIFT_CLOSED, GIFT_COLOURS)]
    out = Image.new("RGBA", (CELL * len(cells), CELL))
    for i, (cell, colours) in enumerate(cells):
        x0, y0 = cell % across * CELL, cell // across * CELL
        for y in range(CELL):
            for x in range(CELL):
                r, g, b, a = sheet.getpixel((x0 + x, y0 + y))
                if a:
                    c = colours[r << 16 | g << 8 | b]
                    out.putpixel((i * CELL + x, y), (c >> 16, c >> 8 & 255, c & 255, 255))
    out.save(os.path.join(ASSETS, "custom", "images", "HardVault8x8.png"))


if __name__ == "__main__":
    main()
