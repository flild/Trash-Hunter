"""Original print and stock icon for the folded 17-Б form."""
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[2] / "Assets/TrashHunter/Resources"
folder = root / "ShiftSheet"
folder.mkdir(exist_ok=True)
rng = Random(17)
sheet = Image.new("RGB", (512, 320), "#e8dcb9")
d = ImageDraw.Draw(sheet)
ink, red, blue = "#394842", "#a23b28", "#183c82"


def label(x, y, text, size, color=ink, face="courbd"):
    font = ImageFont.truetype("C:/Windows/Fonts/" + face + ".ttf", size)
    d.text((x, y), text, color, font=font, anchor="lt")


d.rectangle((0, 0, 511, 10), red)
label(29, 26, "СМЕННЫЙ ЛИСТ", 33)
label(30, 60, "УЧАСТОК ПЕРЕРАБОТКИ", 20)
d.rectangle((350, 21, 484, 77), outline=red, width=4)
label(369, 32, "17-Б", 41, red)
for y in (90, 116, 145, 174):
    d.line((27, y, 484, y), ink, 2)
for x in (27, 249, 352, 484):
    d.line((x, 90, x, 174), ink, 2)
for y, row in zip((95, 122, 151), (("СЫРЬЁ", "ПРИНЯТО", "В РАБОТУ"), ("СТЕКЛОБОЙ", "///", ""), ("КАРТОН", "//", "//"))):
    for x, text in zip((39, 263, 370), row):
        label(x, y, text, 18)
for i, line in enumerate(("Стекло отмыть и пустить в дело.", "В отчёт — только то,", "что переработали.")):
    label(26, 186 + 39 * i, line, 24, blue, "segoeprb")
d.line([(34, 300), (182, 297), (286, 298)], blue, 3)
for y in range(44, 320, 77):
    d.ellipse((6, y, 13, y+7), "#8f7357")
for y in range(320):
    for x in range(512):
        edge = min(x, y, 511-x, 319-y)
        noise = rng.randint(-7, 7) - max(0, 9-edge)*4
        noise += max(0, 6-abs(x-255))*3 - max(0, 10-abs(x-264))*2
        sheet.putpixel((x, y), tuple(max(0, min(255, v+noise)) for v in sheet.getpixel((x, y))))
sheet.save(folder / "ShiftSheet.png")
icon = Image.new("RGBA", (128, 128))
icon.paste(sheet.resize((120, 75), Image.Resampling.LANCZOS), (4, 26))
icon.save(root / "LootIcons/shift-sheet.png")
