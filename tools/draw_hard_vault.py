"""Draws the vault's Hard Mode chest (WorldServer HardVault, `Hard Mode Vault Chest`): the vault chest
in iron over blood-red boards.

    python tools/draw_hard_vault.py

Writes HardVault8x8.png (`hardVault8x8`, one cell) into the client's custom/images, which
tools/gen_rs_manifest.py registers for the Rust client. Needs Pillow.
"""
import os

from PIL import Image

ASSETS = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "client", "src", "kabam", "rotmg", "assets")
VAULT_CHEST = 0x0E          # its cell in lofiObj2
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


def main():
    sheet = Image.open(os.path.join(ASSETS, "prod", "images", "lofiObj2.png")).convert("RGBA")
    across = sheet.width // CELL
    x0, y0 = VAULT_CHEST % across * CELL, VAULT_CHEST // across * CELL
    out = Image.new("RGBA", (CELL, CELL))
    for y in range(CELL):
        for x in range(CELL):
            r, g, b, a = sheet.getpixel((x0 + x, y0 + y))
            if a:
                c = COLOURS[r << 16 | g << 8 | b]
                out.putpixel((x, y), (c >> 16, c >> 8 & 255, c & 255, 255))
    out.save(os.path.join(ASSETS, "custom", "images", "HardVault8x8.png"))


if __name__ == "__main__":
    main()
