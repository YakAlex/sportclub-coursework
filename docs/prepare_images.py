"""Готує зображення для пояснювальної записки: обрізає скріншоти застосунку до робочої області.

Сторінки зі списками — без бічного меню, заголовка вікна й рядка стану;
звіти — лише панель параметрів і результату (без списку запитів).
Результат: docs/build/img/*.png. Запуск: python prepare_images.py
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).parent
SRC = ROOT / "screens"
OUT = ROOT / "build" / "img"
OUT.mkdir(parents=True, exist_ok=True)


def squeeze_blank(im, keep=16, min_run=40):
    """Стискає порожню частину таблиці (коли записів мало), щоб скріншот був читабельнішим."""
    g = im.convert("L")
    w, h = g.size
    px = g.load()
    blank = []
    for y in range(h):
        row = [px[x, y] for x in range(12, w - 40, 3)]
        blank.append(min(row) > 235 and max(row) - min(row) < 15)
    keep_rows, y = [], 0
    while y < h:
        if blank[y]:
            end = y
            while end < h and blank[end]:
                end += 1
            run = range(y, end)
            keep_rows += list(run)[:keep] if end - y >= min_run else list(run)
            y = end
        else:
            keep_rows.append(y)
            y += 1
    if len(keep_rows) == h:
        return im
    out = Image.new(im.mode, (w, len(keep_rows)))
    for i, yy in enumerate(keep_rows):
        out.paste(im.crop((0, yy, w, yy + 1)), (0, i))
    return out

for f in sorted(SRC.glob("*.png")):
    im = Image.open(f)
    w, h = im.size
    name = f.stem.split("_", 1)[1]
    if w > 1200 and name.startswith("report_"):
        im = im.crop((505, 140, w - 8, h - 28))          # параметри + результат запиту
    elif w > 1200 and name != "dashboard":
        im = im.crop((221, 101, w - 8, h - 28))          # сторінка без меню й рядка стану
        im = squeeze_blank(im)
    im.save(OUT / f"{name}.png")
print("готово:", len(list(OUT.glob("*.png"))), "файлів у", OUT)
