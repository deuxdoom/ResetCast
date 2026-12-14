"""ResetCast brand asset generator.

Writes every SVG under brand/ from one source of truth (palette, 5x7 pixel font,
reset-arrow bitmap, TV geometry). The FONT table is also the glyph table the app
ports to C#, so screen text in mockups and in the app stays identical.

Usage:  python tools/brand/gen_brand.py            (SVG only)
        python tools/brand/gen_brand.py --png      (also PNG previews + app.ico, needs Edge + Pillow)
"""
import os, random, subprocess, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "brand")

# ---------------------------------------------------------------- palette
PAL = {
    "cast_blue":      "#4C8DDB",  # TV body base
    "cast_blue_hi":   "#7DB5F0",  # body highlight
    "cast_blue_lo":   "#3570C2",  # body shadow
    "ink_navy":       "#13233B",  # wordmark, grille, feet
    "bezel":          "#1B2433",
    "rim":            "#AFC0D3",  # silver bezel rim
    "screen":         "#0A1018",
    "phosphor":       "#5FE3FF",  # default screen text / frame
    "phosphor_deep":  "#22B8EA",  # bar fill
    "signal_white":   "#F2F7FF",  # big digits
    "power_orange":   "#F2642D",
    "studio_peach":   "#F7D9B5",  # marketing background
    "watch_amber":    "#FFB23E",
    "landed_mint":    "#45F0A2",
    "static_gray":    "#8A94A6",
    "alert_red":      "#FF5A5F",
}

# ---------------------------------------------------------------- 5x7 pixel font ("CastPixel")
_F = """
A .XXX. X...X X...X XXXXX X...X X...X X...X
B XXXX. X...X X...X XXXX. X...X X...X XXXX.
C .XXX. X...X X.... X.... X.... X...X .XXX.
D XXXX. X...X X...X X...X X...X X...X XXXX.
E XXXXX X.... X.... XXXX. X.... X.... XXXXX
F XXXXX X.... X.... XXXX. X.... X.... X....
G .XXX. X...X X.... X.XXX X...X X...X .XXXX
H X...X X...X X...X XXXXX X...X X...X X...X
I .XXX. ..X.. ..X.. ..X.. ..X.. ..X.. .XXX.
J ..XXX ...X. ...X. ...X. ...X. X..X. .XX..
K X...X X..X. X.X.. XX... X.X.. X..X. X...X
L X.... X.... X.... X.... X.... X.... XXXXX
M X...X XX.XX X.X.X X.X.X X...X X...X X...X
N X...X X...X XX..X X.X.X X..XX X...X X...X
O .XXX. X...X X...X X...X X...X X...X .XXX.
P XXXX. X...X X...X XXXX. X.... X.... X....
Q .XXX. X...X X...X X...X X.X.X X..X. .XX.X
R XXXX. X...X X...X XXXX. X.X.. X..X. X...X
S .XXXX X.... X.... .XXX. ....X ....X XXXX.
T XXXXX ..X.. ..X.. ..X.. ..X.. ..X.. ..X..
U X...X X...X X...X X...X X...X X...X .XXX.
V X...X X...X X...X X...X X...X .X.X. ..X..
W X...X X...X X...X X.X.X X.X.X X.X.X .X.X.
X X...X X...X .X.X. ..X.. .X.X. X...X X...X
Y X...X X...X .X.X. ..X.. ..X.. ..X.. ..X..
Z XXXXX ....X ...X. ..X.. .X... X.... XXXXX
0 .XXX. X...X X..XX X.X.X XX..X X...X .XXX.
1 ..X.. .XX.. ..X.. ..X.. ..X.. ..X.. .XXX.
2 .XXX. X...X ....X ...X. ..X.. .X... XXXXX
3 XXXXX ...X. ..X.. ...X. ....X X...X .XXX.
4 ...X. ..XX. .X.X. X..X. XXXXX ...X. ...X.
5 XXXXX X.... XXXX. ....X ....X X...X .XXX.
6 ..XX. .X... X.... XXXX. X...X X...X .XXX.
7 XXXXX ....X ...X. ..X.. .X... .X... .X...
8 .XXX. X...X X...X .XXX. X...X X...X .XXX.
9 .XXX. X...X X...X .XXXX ....X ...X. .XX..
% XX... XX..X ...X. ..X.. .X... X..XX ...XX
. ..... ..... ..... ..... ..... ..... ..X..
: ..... ..X.. ..... ..... ..... ..X.. .....
- ..... ..... ..... .XXX. ..... ..... .....
! ..X.. ..X.. ..X.. ..X.. ..X.. ..... ..X..
? .XXX. X...X ....X ...X. ..X.. ..... ..X..
/ ..... ....X ...X. ..X.. .X... X.... .....
+ ..... ..X.. ..X.. XXXXX ..X.. ..X.. .....
> .X... ..X.. ...X. ....X ...X. ..X.. .X...
< ...X. ..X.. .X... X.... .X... ..X.. ...X.
( ...X. ..X.. .X... .X... .X... ..X.. ...X.
) .X... ..X.. ...X. ...X. ...X. ..X.. .X...
' ..X.. ..X.. ..... ..... ..... ..... .....
* ..... X.X.X .XXX. XXXXX .XXX. X.X.X .....
"""
FONT = {" ": ["....."] * 7}
for line in _F.strip().splitlines():
    ch, *rows = line.split(" ")
    assert len(rows) == 7 and all(len(r) == 5 for r in rows), ch
    FONT[ch] = rows

# ---------------------------------------------------------------- reset arrow (clockwise, 16x14)
ARROW = [
    ".....####.......",
    "...########.....",
    "..###....###....",
    ".##........##...",
    ".##.......######",
    "##.........####.",
    "##..........##..",
    "##..............",
    "##..............",
    ".##........##...",
    ".##........##...",
    "..###....###....",
    "...########.....",
    ".....####.......",
]


def text_w(s, scale):
    return (len(s) * 6 - 1) * scale


def pixels(rows, x, y, cell, fill, extra=""):
    """Bitmap rows -> horizontal-run rects (compact SVG)."""
    out = []
    for j, row in enumerate(rows):
        i = 0
        while i < len(row):
            if row[i] in "X#":
                k = i
                while k < len(row) and row[k] in "X#":
                    k += 1
                out.append(f'<rect x="{x + i * cell:g}" y="{y + j * cell:g}" width="{(k - i) * cell:g}" height="{cell:g}"/>')
                i = k
            else:
                i += 1
    return f'<g fill="{fill}" {extra}>' + "".join(out) + "</g>"


def text(s, x, y, scale, fill, center=False, extra=""):
    if center:
        x -= text_w(s, scale) / 2
    rows = [""] * 7
    for ch in s.upper():
        g = FONT.get(ch, FONT["?"])
        for r in range(7):
            rows[r] += g[r] + "."
    return pixels(rows, x, y, scale, fill, extra)


DEFS = f"""<defs>
<linearGradient id="body" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{PAL['cast_blue_hi']}"/><stop offset=".45" stop-color="{PAL['cast_blue']}"/><stop offset="1" stop-color="{PAL['cast_blue_lo']}"/></linearGradient>
<linearGradient id="rim" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#DCE6F0"/><stop offset="1" stop-color="#7F93AA"/></linearGradient>
<radialGradient id="glass" cx=".5" cy=".45" r=".7"><stop offset="0" stop-color="#132634"/><stop offset="1" stop-color="{PAL['screen']}"/></radialGradient>
<radialGradient id="power" cx=".4" cy=".35" r=".7"><stop offset="0" stop-color="#FF9A66"/><stop offset="1" stop-color="#D9481A"/></radialGradient>
<radialGradient id="shadow" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#7A4A20" stop-opacity=".35"/><stop offset="1" stop-color="#7A4A20" stop-opacity="0"/></radialGradient>
<linearGradient id="peach" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FBE6CB"/><stop offset="1" stop-color="#F3C99A"/></linearGradient>
<pattern id="scan" width="4" height="3" patternUnits="userSpaceOnUse"><rect width="4" height="1" fill="#000" opacity=".28"/></pattern>
<filter id="glow" x="-20%" y="-40%" width="140%" height="180%"><feGaussianBlur stdDeviation="1.8" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>
</defs>"""

# state -> (accent, header, big, bar 0..1, footer, big colour)
STATES = {
    "onair":    ("phosphor", "LOADING...", "27%", .27, "RESET IN 4D 23H", "signal_white"),
    "forecast": ("phosphor", "FORECAST 24H", "62%", .62, "DATA: CODEX-RESET.COM", "signal_white"),
    "watch":    ("watch_amber", "! RESET WATCH", "02:14", .55, "WINDOW 13-15 KST", "#FFE3B0"),
    "landed":   ("landed_mint", "RESET LANDED!", "100%", 1.0, "DATA: CODEX-RESET.COM", "#F0FFF8"),
    "refill":   ("landed_mint", "5H REFILLED", "100%", 1.0, "NEXT RESET 18:42", "#F0FFF8"),
    "nosignal": ("static_gray", "NO SIGNAL", "", 0, "RETRY IN 60S", "signal_white"),
}


def col(c):
    return PAL.get(c, c)


def screen(state, sx=28, sy=24, sw=184, sh=112):
    acc, head, big, bar, foot, bigc = STATES[state]
    a, cx = col(acc), sx + sw / 2
    g = [f'<rect x="{sx}" y="{sy}" width="{sw}" height="{sh}" rx="13" fill="url(#glass)"/>']
    if state == "nosignal":
        rnd = random.Random(7)
        dots = "".join(f'<rect x="{sx + 4 + i * 4}" y="{sy + 4 + j * 4}" width="3" height="3" opacity="{rnd.choice([.15, .3, .5, .8])}"/>'
                       for j in range((sh - 8) // 4) for i in range((sw - 8) // 4) if rnd.random() < .55)
        g.append(f'<g fill="{PAL["static_gray"]}">{dots}</g>')
        g.append(f'<rect x="{cx - 66}" y="{sy + 38}" width="132" height="30" rx="3" fill="{PAL["screen"]}"/>')
        g.append(text(head, cx, sy + 46, 2, PAL["signal_white"], True))
        g.append(f'<rect x="{cx - 70}" y="{sy + 89}" width="140" height="13" rx="2" fill="{PAL["screen"]}"/>')
        g.append(text(foot, cx, sy + 92, 1, a, True))
    else:
        g.append(f'<g filter="url(#glow)">')
        g.append(text(head, cx, sy + 10, 2, a, True))
        g.append(text(big, cx, sy + 30, 5, col(bigc), True))
        g.append(text(foot, cx, sy + 92, 1, a, True, 'opacity=".85"'))
        bx, by, bw = sx + 12, sy + 73, sw - 24
        g.append(f'<rect x="{bx}" y="{by}" width="{bw}" height="11" rx="2" fill="none" stroke="{a}" stroke-width="1.2"/>')
        n, pitch = 26, (bw - 4) / 26
        on = round(bar * n)
        segs = "".join(f'<rect x="{bx + 2 + k * pitch:.2f}" y="{by + 2}" width="{pitch - 1:.2f}" height="7" fill="{a if k < on else "#0F2A3A"}" opacity="{1 if k < on else .9}"/>' for k in range(n))
        g.append(segs + "</g>")
        if state == "watch":
            g.append(f'<rect x="{sx + 2}" y="{sy + 2}" width="{sw - 4}" height="{sh - 4}" rx="11" fill="none" stroke="{a}" stroke-width="2" opacity=".9"/>')
        if state == "landed":
            for (px, py) in [(sx + 14, sy + 30), (sx + sw - 20, sy + 36), (sx + 22, sy + 62), (sx + sw - 28, sy + 64)]:
                g.append(pixels(["..#..", "..#..", "##.##", "..#..", "..#.."], px, py, 1.4, a))
    g.append(f'<rect x="{sx}" y="{sy}" width="{sw}" height="{sh}" rx="13" fill="url(#scan)"/>')
    g.append(f'<path d="M{sx + 10} {sy + 4} h{sw * .55} l-{sw * .25} {sh * .35} h-{sw * .32} z" fill="#fff" opacity=".045"/>')
    return "".join(g)


def tv(state, x=0, y=0, wordmark=True):
    """Full widget, design size 240x200 at 100% DPI."""
    g = [f'<g transform="translate({x},{y})">',
         '<ellipse cx="120" cy="192" rx="104" ry="8" fill="url(#shadow)"/>',
         f'<rect x="38" y="166" width="42" height="22" rx="5" fill="{PAL["ink_navy"]}"/>',
         f'<rect x="160" y="166" width="42" height="22" rx="5" fill="{PAL["ink_navy"]}"/>',
         '<rect x="6" y="4" width="228" height="172" rx="30" fill="url(#body)"/>',
         '<rect x="7.5" y="5.5" width="225" height="169" rx="28.5" fill="none" stroke="#fff" stroke-opacity=".35" stroke-width="1.5"/>',
         '<rect x="18" y="14" width="204" height="132" rx="21" fill="url(#rim)"/>',
         f'<rect x="21" y="17" width="198" height="126" rx="19" fill="{PAL["bezel"]}"/>',
         screen(state)]
    g.append(f'<g fill="{PAL["ink_navy"]}">' + "".join(f'<rect x="{34 + i * 6}" y="152" width="3" height="16" rx="1.5"/>' for i in range(7)) + "</g>")
    if wordmark:
        g.append(text("RESETCAST", 120, 155.5, 1.4, PAL["signal_white"], True, 'opacity=".95"'))
    g.append(f'<g fill="{PAL["ink_navy"]}"><circle cx="168" cy="160" r="2.2"/><circle cx="176" cy="160" r="2.2"/><circle cx="184" cy="160" r="2.2"/></g>')
    g.append('<circle cx="206" cy="160" r="11.5" fill="#F4F1EC"/><circle cx="206" cy="160" r="8.5" fill="url(#power)"/>')
    g.append("</g>")
    return "".join(g)


def svg(w, h, body, bg=None):
    b = f'<rect width="{w}" height="{h}" fill="{bg}"/>' if bg else ""
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{DEFS}{b}{body}</svg>\n'


def label(s, x, y, size=14, fill="#13233B", weight=400, anchor="start"):
    return f'<text x="{x}" y="{y}" font-family="Segoe UI, Malgun Gothic, sans-serif" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{s}</text>'


def mark(x=0, y=0, s=1.0):
    """App mark, 256x256 design box."""
    return (f'<g transform="translate({x},{y}) scale({s})">'
            f'<rect x="58" y="196" width="40" height="26" rx="6" fill="{PAL["ink_navy"]}"/><rect x="158" y="196" width="40" height="26" rx="6" fill="{PAL["ink_navy"]}"/>'
            '<rect x="16" y="30" width="224" height="178" rx="44" fill="url(#body)"/>'
            '<rect x="18" y="32" width="220" height="174" rx="42" fill="none" stroke="#fff" stroke-opacity=".35" stroke-width="3"/>'
            f'<rect x="36" y="48" width="184" height="124" rx="26" fill="{PAL["bezel"]}"/>'
            '<rect x="44" y="56" width="168" height="108" rx="19" fill="url(#glass)"/>'
            + pixels(ARROW, 128 - 8 * 6, 110 - 7 * 6, 6, PAL["phosphor"], 'filter="url(#glow)"')
            + '<rect x="44" y="56" width="168" height="108" rx="19" fill="url(#scan)"/>'
            f'<circle cx="206" cy="188" r="9" fill="#F4F1EC"/><circle cx="206" cy="188" r="6.5" fill="url(#power)"/>'
            f'<g fill="{PAL["ink_navy"]}"><rect x="46" y="182" width="5" height="13" rx="2.5"/><rect x="56" y="182" width="5" height="13" rx="2.5"/><rect x="66" y="182" width="5" height="13" rx="2.5"/></g>'
            "</g>")


def icon_small(px):
    """Pixel-aligned mark for 16/24/32 px (crispEdges, no arrow detail below 24)."""
    if px == 16:
        body = (f'<rect x="3" y="13" width="3" height="2" fill="{PAL["ink_navy"]}"/><rect x="10" y="13" width="3" height="2" fill="{PAL["ink_navy"]}"/>'
                f'<rect x="0" y="2" width="16" height="12" rx="3" fill="{PAL["cast_blue"]}"/>'
                f'<rect x="2" y="4" width="12" height="7" rx="1" fill="{PAL["screen"]}"/>'
                f'<rect x="4" y="7" width="5" height="2" fill="{PAL["phosphor"]}"/><rect x="9" y="7" width="3" height="2" fill="#1E4A60"/>'
                f'<rect x="12" y="12" width="2" height="1" fill="{PAL["power_orange"]}"/>')
    else:
        u = px / 32
        body = (f'<g transform="scale({u})">'
                f'<rect x="6" y="26" width="6" height="4" rx="1" fill="{PAL["ink_navy"]}"/><rect x="20" y="26" width="6" height="4" rx="1" fill="{PAL["ink_navy"]}"/>'
                f'<rect x="1" y="4" width="30" height="24" rx="6" fill="{PAL["cast_blue"]}"/>'
                f'<rect x="4" y="7" width="24" height="16" rx="3" fill="{PAL["screen"]}"/>'
                + pixels(ARROW, 8, 8, 1, PAL["phosphor"])
                + f'<rect x="25" y="24" width="3" height="2" fill="{PAL["power_orange"]}"/></g>')
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{px}" height="{px}" viewBox="0 0 {px} {px}" shape-rendering="crispEdges">{body}</svg>\n'


def wordmark(x, y, cell, on_dark=False):
    reset_c = PAL["signal_white"] if on_dark else PAL["ink_navy"]
    return text("RESET", x, y, cell, reset_c) + text("CAST", x + 30 * cell, y, cell, PAL["phosphor"] if on_dark else PAL["cast_blue"])


def palette_svg():
    groups = [("Brand", ["cast_blue", "cast_blue_hi", "cast_blue_lo", "ink_navy", "studio_peach", "power_orange"]),
              ("Screen", ["screen", "bezel", "rim", "phosphor", "phosphor_deep", "signal_white"]),
              ("State", ["phosphor", "watch_amber", "landed_mint", "static_gray", "alert_red"])]
    out, y = [], 20
    for name, keys in groups:
        out.append(label(name.upper(), 20, y + 14, 13, "#5A6B82", 700))
        for i, k in enumerate(keys):
            x = 20 + i * 150
            out.append(f'<rect x="{x}" y="{y + 24}" width="136" height="64" rx="10" fill="{PAL[k]}" stroke="#13233B" stroke-opacity=".12"/>')
            out.append(label(k, x, y + 106, 13, "#13233B", 600) + label(PAL[k], x, y + 122, 12, "#5A6B82"))
        y += 140
    return svg(940, y, "".join(out), "#FFFFFF")


CAPTIONS = {
    "onair": ("ON AIR", "평상시: 내 다음 리셋까지 로딩"),
    "forecast": ("FORECAST", "리셋 예보: 24시간 확률"),
    "watch": ("WATCH", "리셋 예고: 공식 신호 감지"),
    "landed": ("LANDED", "리셋 확정: 전체 리셋 발생"),
    "refill": ("REFILL", "내 5시간/주간 한도 충전"),
    "nosignal": ("NO SIGNAL", "데이터 오류·오프라인"),
}


def screens_svg():
    out = []
    for i, st in enumerate(STATES):
        x, y = 30 + (i % 3) * 290, 30 + (i // 3) * 270
        out.append(tv(st, x, y))
        en, ko = CAPTIONS[st]
        out.append(label(en, x + 120, y + 222, 15, "#13233B", 700, "middle") + label(ko, x + 120, y + 242, 13, "#5A6B82", 400, "middle"))
    return svg(900, 580, "".join(out), "url(#peach)")


def sheet_svg():
    o = [label("ResetCast", 60, 92, 54, "#13233B", 800), label("리셋 예보를 방송하는 작은 데스크톱 TV · Reset forecasts, on air.", 62, 128, 20, "#5A6B82"),
         mark(60, 160, 1.0), tv("onair", 360, 176), wordmark(640, 236, 6)]
    o.append(wordmark(640, 310, 4, on_dark=False))
    o.append(f'<rect x="636" y="352" width="300" height="56" rx="10" fill="{PAL["ink_navy"]}"/>' + wordmark(652, 366, 4, on_dark=True))
    o.append(label("Logo mark · TV widget · Pixel wordmark (light / dark)", 60, 450, 14, "#5A6B82"))
    o.append(label("PALETTE", 60, 500, 13, "#5A6B82", 700))
    for i, k in enumerate(["cast_blue", "ink_navy", "screen", "phosphor", "signal_white", "power_orange", "studio_peach", "watch_amber", "landed_mint", "alert_red"]):
        x = 60 + i * 88
        o.append(f'<rect x="{x}" y="512" width="76" height="48" rx="8" fill="{PAL[k]}" stroke="#13233B" stroke-opacity=".15"/>' + label(PAL[k], x, 576, 11, "#5A6B82"))
    o.append(label("SCREEN STATES", 60, 620, 13, "#5A6B82", 700))
    for i, st in enumerate(STATES):
        x, y = 60 + (i % 3) * 290, 636 + (i // 3) * 262
        en, ko = CAPTIONS[st]
        o.append(tv(st, x, y) + label(f"{en} · {ko}", x + 120, y + 224, 13, "#13233B", 600, "middle"))
    o.append(label("CASTPIXEL 5x7", 60, 1180, 13, "#5A6B82", 700))
    o.append(f'<rect x="60" y="1192" width="880" height="64" rx="10" fill="{PAL["screen"]}"/>')
    o.append(text("ABCDEFGHIJKLMNOPQRSTUVWXYZ", 76, 1202, 2.4, PAL["phosphor"]) + text("0123456789 %.:-!?/+<>()'*", 76, 1228, 2.4, PAL["signal_white"]))
    return svg(1000, 1290, "".join(o), "url(#peach)")


def write(name, content):
    with open(os.path.join(OUT, name), "w", encoding="utf-8", newline="\n") as f:
        f.write(content)
    print(f"  brand/{name}  {len(content.encode()):>7} B")


def render_png(svg_name, png_name, w, h):
    edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
    src = "file:///" + os.path.join(OUT, svg_name).replace("\\", "/")
    dst = os.path.join(OUT, png_name)
    subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                    "--default-background-color=00000000", f"--window-size={w},{h}", f"--screenshot={dst}", src],
                   check=True, capture_output=True, timeout=60)
    print(f"  brand/{png_name}  (png)")


def main():
    os.makedirs(OUT, exist_ok=True)
    write("logo-mark.svg", svg(256, 256, mark()))
    write("icon-16.svg", icon_small(16))
    write("icon-32.svg", icon_small(32))
    write("wordmark.svg", svg(300, 52, wordmark(6, 5, 6)))
    write("wordmark-dark.svg", svg(300, 52, wordmark(6, 5, 6, on_dark=True), PAL["ink_navy"]))
    write("hero.svg", svg(480, 340, tv("onair", 120, 60), "url(#peach)"))
    write("palette.svg", palette_svg())
    write("screens.svg", screens_svg())
    write("brand-sheet.svg", sheet_svg())
    if "--png" in sys.argv:
        render_png("brand-sheet.svg", "brand-sheet.png", 1000, 1290)
        render_png("screens.svg", "screens.png", 900, 580)
        render_png("hero.svg", "hero.png", 480, 340)
        for n, px in [("logo-mark", 256), ("icon-32", 32), ("icon-16", 16)]:
            render_png(f"{n}.svg", f"{n}.png", px, px)
        from PIL import Image
        big = Image.open(os.path.join(OUT, "logo-mark.png")).convert("RGBA")
        i32 = Image.open(os.path.join(OUT, "icon-32.png")).convert("RGBA")
        i16 = Image.open(os.path.join(OUT, "icon-16.png")).convert("RGBA")
        frames = {16: i16, 24: i32.resize((24, 24), Image.LANCZOS), 32: i32, 48: big.resize((48, 48), Image.LANCZOS),
                  64: big.resize((64, 64), Image.LANCZOS), 256: big}
        frames[256].save(os.path.join(OUT, "app.ico"), sizes=[(s, s) for s in frames], append_images=[frames[s] for s in (16, 24, 32, 48, 64)])
        print(f"  brand/app.ico  {os.path.getsize(os.path.join(OUT, 'app.ico')):>7} B")


if __name__ == "__main__":
    main()
