"""生成 Glutton 原型的占位美术（纯色 + 文字）。不依赖 Godot，输出直接进 mod 的资源目录。"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

RES = Path(r"G:\DeepSeek Harness\STS2_ModMake\src\The_Silver_Famine_Glotton\The_Silver_Famine_Glotton")

CARDS = {
    "taste": ("TASTE", (196, 76, 62)),
    "appetizer": ("APPETIZER", (124, 82, 160)),
    "side_dish": ("SIDE DISH", (176, 120, 60)),
    "gnaw": ("GNAW", (150, 60, 60)),
    "after_taste": ("AFTERTASTE", (200, 162, 74)),
    "final_course": ("FINAL COURSE", (90, 90, 150)),
    "silver_knife": ("SILVER KNIFE", (170, 180, 190)),
    "silver_musket": ("SILVER MUSKET", (150, 160, 175)),
    "silver_droplet": ("SILVER DROPLET", (120, 170, 190)),
}
POWERS = {
    "sated_power": ("SATED", (120, 170, 90)),
    "famished_power": ("FAMISHED", (140, 90, 170)),
}


def font(size: int):
    for name in ("arialbd.ttf", "arial.ttf", "seguisb.ttf", "segoeui.ttf"):
        p = Path(r"C:\Windows\Fonts") / name
        if p.exists():
            try:
                return ImageFont.truetype(str(p), size)
            except OSError:
                pass
    return ImageFont.load_default()


def centered(draw, box, text, f, fill=(255, 255, 255)):
    x0, y0, x1, y1 = box
    l, t, r, b = draw.textbbox((0, 0), text, font=f)
    draw.text((x0 + (x1 - x0 - (r - l)) / 2 - l, y0 + (y1 - y0 - (b - t)) / 2 - t), text, font=f, fill=fill)


def make(path: Path, size, text, color, sub=None, border=True):
    img = Image.new("RGB", size, color)
    d = ImageDraw.Draw(img)
    if border:
        d.rectangle([2, 2, size[0] - 3, size[1] - 3], outline=(20, 20, 20), width=4)
    f = font(max(14, size[0] // 9))
    centered(d, (0, 0, size[0], size[1] if not sub else size[1] - size[1] // 4), text, f)
    if sub:
        fs = font(max(10, size[0] // 16))
        centered(d, (0, size[1] - size[1] // 4, size[0], size[1]), sub, fs, (235, 235, 235))
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)
    return path


if __name__ == "__main__":
    out = []
    for slug, (label, color) in CARDS.items():
        out.append(make(RES / "images" / "cards" / "glutton" / f"{slug}.png", (500, 380), label, color))
    for slug, (label, color) in POWERS.items():
        out.append(make(RES / "images" / "powers" / f"{slug}.png", (64, 64), label, color))
    relic_color = (186, 192, 200)
    out.append(make(RES / "images" / "relics" / "silver_fork_knife.png", (128, 128), "FORK", relic_color))
    out.append(make(RES / "images" / "relics" / "silver_fork_knife_outline.png", (128, 128), "FORK", (40, 40, 40), border=False))
    out.append(make(RES / "images" / "relics" / "silver_fork_knife_big.png", (256, 256), "FORK KNIFE", relic_color))
    for p in out:
        print(p)
