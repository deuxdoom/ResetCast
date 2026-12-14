"""GitHub 저장소용 1280x640 소셜 미리보기 이미지를 생성합니다.

python -I -B tools/brand/social.py  ->  assets/social-preview.svg, assets/social-preview.png
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cast_pixel import pixels, text_w
from gen_brand import PAL, ROOT, svg, text, tv, wordmark
from raster import render_png

OUT = os.path.join(ROOT, "assets")
W, H = 1280, 640  # GitHub 권장 크기. 중요한 내용은 사방 80px(40pt) 안쪽에 둡니다.
FACE = "Segoe UI, sans-serif"
GRAY = "#5A6B82"
SPARK = ["..#..", "..#..", "##.##", "..#..", "..#.."]


def words(s, x, y, size, fill, weight=400, anchor="start"):
    return (f'<text x="{x}" y="{y}" font-family="{FACE}" font-size="{size}" font-weight="{weight}" '
            f'fill="{fill}" text-anchor="{anchor}">{s}</text>')


def stages(x, y):
    """예보 -> 예고 -> 확정 3단계를 위젯과 같은 픽셀 글꼴로 보여 줍니다."""
    out = []
    steps = [("FORECAST", "phosphor", "24h odds"), ("WATCH", "watch_amber", "heads-up"),
             ("LANDED", "landed_mint", "confirmed")]
    for i, (name, color, note) in enumerate(steps):
        w = text_w(name, 2) + 28
        out.append(f'<rect x="{x}" y="{y}" width="{w}" height="36" rx="8" fill="{PAL["ink_navy"]}"/>'
                   + text(name, x + 14, y + 11, 2, PAL[color], extra='filter="url(#glow)"')
                   + words(note, x + w / 2, y + 60, 16, GRAY, 600, "middle"))
        x += w
        if i < len(steps) - 1:
            out.append(text(">", x + 13, y + 11, 2, PAL["ink_navy"], extra='opacity=".55"'))
            x += 40
    return "".join(out)


def card():
    o = ['<defs><radialGradient id="spot" cx=".5" cy=".5" r=".5">'
         '<stop offset="0" stop-color="#FFFFFF" stop-opacity=".7"/>'
         '<stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></radialGradient></defs>',
         '<ellipse cx="336" cy="300" rx="330" ry="280" fill="url(#spot)"/>']
    for x, y, cell, color, alpha in [(62, 176, 3, "power_orange", .8), (588, 120, 2.4, "signal_white", 1),
                                     (596, 452, 3, "cast_blue", .55), (82, 470, 2.2, "signal_white", 1)]:
        o.append(pixels(SPARK, x, y, cell, PAL[color], f'opacity="{alpha}"'))
    o.append(f'<g transform="translate(96,120) scale(2)">{tv("landed")}</g>')

    x = 628
    o.append(wordmark(x, 140, 9))
    o.append(words("Reset forecasts, on air.", x - 2, 270, 40, PAL["ink_navy"], 700))
    o.append(words("Know when your Codex usage limits reset,", x, 316, 24, GRAY))
    o.append(words("from a tiny retro TV on your desktop.", x, 348, 24, GRAY))
    o.append(stages(x, 382))
    o.append(words("Windows 10/11 · ~174 KiB single exe · Zero dependencies", x, 498, 19, PAL["ink_navy"], 600))
    o.append(words("Unofficial · Not affiliated with OpenAI", x, 528, 15, GRAY))
    return svg(W, H, "".join(o), "url(#peach)")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, "social-preview.svg"), "w", encoding="utf-8", newline="\n") as f:
        f.write(card())
    render_png(OUT, "social-preview.svg", "social-preview.png", W, H)
    print(f"  assets/social-preview.png  {os.path.getsize(os.path.join(OUT, 'social-preview.png')):>7} B")
