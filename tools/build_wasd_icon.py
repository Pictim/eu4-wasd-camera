"""Build the approved Cambria Bold EU4 / WASD application icon (.ico)."""
from __future__ import annotations
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "tools" / "wasd_camera.ico"
PREVIEW = ROOT / "docs" / "vanilla-rebalance" / "evidence" / "wasd_camera_icon_preview.png"
S = 1024
GOLD = (183, 153, 93, 255)
PALE = (232, 215, 165, 255)
FONT = r"C:\Windows\Fonts\cambriab.ttf"


def fit(text: str, max_w: int, max_h: int) -> ImageFont.FreeTypeFont:
    lo, hi, best = 10, 500, None
    while lo <= hi:
        mid = (lo + hi) // 2
        f = ImageFont.truetype(FONT, mid)
        box = f.getbbox(text)
        if box[2] - box[0] <= max_w and box[3] - box[1] <= max_h:
            best, lo = f, mid + 1
        else:
            hi = mid - 1
    assert best is not None
    return best


def tracked_center(draw, text, font, cx, cy, fill, tracking):
    widths = [draw.textlength(ch, font=font) for ch in text]
    total = sum(widths) + tracking * (len(text) - 1)
    box = font.getbbox(text)
    x = cx - total / 2
    y = cy - (box[3] - box[1]) / 2 - box[1]
    for ch, w in zip(text, widths):
        draw.text((x, y), ch, font=font, fill=fill)
        x += w + tracking


def main():
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle((8, 8, S - 9, S - 9), radius=132, fill=255)
    grad = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grad)
    for y in range(S):
        f = y / (S - 1)
        gd.line([(0, y), (S - 1, y)], fill=(int(38 - 16 * f), int(63 - 25 * f), int(95 - 35 * f), 255))
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    img.paste(grad, (0, 0), mask)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((8, 8, S - 9, S - 9), radius=132, outline=GOLD, width=16)
    d.rounded_rectangle((32, 32, S - 33, S - 33), radius=108, outline=(113, 94, 54, 190), width=4)

    f_eu = fit("EU4", 710, 310)   # 385 px in the approved draft
    f_wasd = fit("WASD", 570, 235)  # 201 px in the approved draft
    box = f_eu.getbbox("EU4")
    w, h = box[2] - box[0], box[3] - box[1]

    shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.text((S // 2 - w / 2 - box[0] + 5, 322 - h / 2 - box[1] + 5), "EU4",
            font=f_eu, fill=(4, 12, 22, 220))
    tracked_center(sd, "WASD", f_wasd, S // 2 + 5, 684, (4, 12, 22, 220), 20)
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(7)))
    d = ImageDraw.Draw(img)
    d.text((S // 2 - w / 2 - box[0], 322 - h / 2 - box[1]), "EU4", font=f_eu, fill=PALE)
    tracked_center(d, "WASD", f_wasd, S // 2, 680, PALE, 20)

    img.save(PREVIEW)
    # Compact release icon: only the sizes needed by the tray and shortcut.
    # The 1024 px master stays as a preview outside the executable.
    img.resize((48, 48), Image.Resampling.LANCZOS).save(OUT, format="ICO",
        sizes=[(48, 48), (32, 32), (24, 24), (16, 16)])
    print("font sizes", f_eu.size, f_wasd.size, "->", OUT)


if __name__ == "__main__":
    main()
