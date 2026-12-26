from pathlib import Path
from random import Random

from PIL import Image, ImageDraw

WIDTH, HEIGHT = 256, 144
STATES = ("Intact", "Used", "TornEdge", "TornField", "TornNumber")
SCRAP = {
    "TornEdge": [(206, 0), (217, 16), (229, 18), (235, 31), (255, 25), (255, 0)],
    "TornField": [(255, 46), (221, 52), (218, 66), (188, 74), (196, 81),
                  (177, 88), (219, 94), (229, 102), (255, 94)],
    "TornNumber": [(255, 102), (225, 105), (229, 113), (201, 115),
                   (216, 125), (211, 131), (234, 143), (255, 143)],
}
INK = "#263841"
CREAM = "#ead3a5"
BLUE = "#346b73"
GOLD = "#dcae65"


def lozenge(draw, x, y, radius, color):
    draw.polygon([(x, y - radius), (x + radius, y), (x, y + radius), (x - radius, y)], fill=color)


def title(draw):
    for index, letter in enumerate("LOTO"):
        x = 25 + index * 22
        if letter == "L":
            draw.line([(x, 23), (x, 40), (x + 14, 40)], fill=CREAM, width=4)
        elif letter == "O":
            draw.rounded_rectangle((x, 22, x + 14, 42), radius=3, outline=CREAM, width=4)
        else:
            draw.line([(x, 24), (x + 15, 24)], fill=CREAM, width=4)
            draw.line([(x + 7, 24), (x + 7, 42)], fill=CREAM, width=4)


def card(state, back):
    face = Image.new("RGBA", (WIDTH, HEIGHT), CREAM)
    draw = ImageDraw.Draw(face)
    draw.rounded_rectangle((4, 4, 251, 139), radius=6, outline=BLUE, width=2)
    if back:
        for index in range(7):
            y = 25 + index * 11
            draw.line((22, y, 147 - (index % 3) * 13, y), fill=BLUE, width=2)
        for radius in (36, 27, 16, 5):
            lozenge(draw, 192, 65, radius, BLUE if radius in (36, 16) else CREAM)
        for x in range(24, 156, 3):
            draw.rectangle((x, 108, x + (x % 5 == 0), 122), fill=INK)
    else:
        draw.rounded_rectangle((10, 10, 245, 50), radius=4, fill=BLUE)
        title(draw)
        for x, r in ((155, 6), (176, 12), (200, 8), (225, 14)):
            lozenge(draw, x, 30, r, GOLD)
        draw.rounded_rectangle((13, 54, 242, 105), radius=3, outline=INK, width=2)
        if state == "Used":
            draw.rectangle((16, 57, 239, 102), fill="#e1c28a")
            draw.line((25, 73, 38, 88), fill=INK, width=3)
            draw.line((38, 73, 25, 88), fill=INK, width=3)
            draw.arc((60, 68, 87, 94), 0, 360, fill=INK, width=3)
            lozenge(draw, 113, 81, 11, BLUE)
            draw.polygon(((149, 70), (137, 92), (161, 92)), outline=INK, width=3)
            draw.arc((180, 68, 207, 94), 0, 360, fill=INK, width=3)
            rng = Random(31)
            for _ in range(40):
                x, y = rng.randint(18, 230), rng.choice((59, 63, 96, 100))
                draw.line((x, y, x + rng.randint(2, 8), y - 1), fill="#9a9791")
        else:
            draw.rounded_rectangle((16, 57, 239, 102), radius=2, fill="#a5a9a9")
            for x in range(16, 217, 7):
                draw.line((x, 101, x + 20, 58), fill="#c6c7bd")
            draw.line((20, 62, 235, 62), fill="#ece7d4", width=2)
            draw.line((20, 98, 235, 98), fill="#777b7a")
            for x in (90, 165):
                draw.line((x, 57, x, 102), fill="#777b7a")
        for x in range(18, 148, 8):
            lozenge(draw, x, 120, 2, BLUE)
        draw.rounded_rectangle((168, 109, 239, 132), radius=2, fill="#f2dfa9", outline=BLUE)
        draw.line((174, 128, 233, 128), fill=GOLD)

    mask = Image.new("L", (WIDTH, HEIGHT))
    shape = ImageDraw.Draw(mask)
    shape.rounded_rectangle((1, 1, 254, 142), radius=7, fill=255)
    if state in SCRAP:
        shape.polygon(SCRAP[state], fill=0)
    face.putalpha(mask)
    return face


def scratch_symbols(atlas):
    draw = ImageDraw.Draw(atlas)
    for symbol in range(6):
        left = 512 + 8 + 80 * (symbol % 3)
        top = 144 + 12 + 62 * (symbol // 3)
        x, y = left + 40, top + 25
        draw.rectangle((left, top, left + 79, top + 49), fill="#e1c28a")
        draw.rectangle((left, top, left + 79, top + 49), outline="#b18b5d")
        if symbol == 0:
            draw.ellipse((x - 12, y - 12, x + 12, y + 12), outline=INK, width=4)
        elif symbol == 1:
            draw.line(((x, y - 13), (x + 13, y + 10), (x - 13, y + 10), (x, y - 13)),
                      fill=INK, width=4, joint="curve")
        elif symbol == 2:
            lozenge(draw, x, y, 13, BLUE)
        elif symbol == 3:
            draw.rectangle((x - 10, y - 10, x + 10, y + 10), outline=INK, width=4)
        elif symbol == 4:
            draw.line((x - 10, y, x + 10, y), fill=BLUE, width=4)
            draw.line((x, y - 10, x, y + 10), fill=BLUE, width=4)
        else:
            for offset in (-6, 6):
                draw.line((x - 11, y + offset, x + 11, y + offset), fill=INK, width=4)


def main():
    atlas = Image.new("RGBA", (WIDTH * 3, HEIGHT * 4))
    for index, state in enumerate(STATES):
        for back in (False, True):
            tile = index + 6 * int(back)
            atlas.paste(card(state, back), (tile % 3 * WIDTH, tile // 3 * HEIGHT))
    scratch_symbols(atlas)
    target = Path(__file__).resolve().parents[2] / "Assets/TrashHunter/Resources/LotteryTicket/TicketPrint.png"
    target.parent.mkdir(exist_ok=True)
    atlas.save(target)


if __name__ == "__main__":
    main()
