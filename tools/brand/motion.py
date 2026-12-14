"""README 첫머리에 쓰는 애니메이션 로고를 밝은·어두운 테마용 SVG로 생성합니다.

python -I -B tools/brand/motion.py  ->  brand/readme-logo-light.svg, brand/readme-logo-dark.svg

애니메이션은 CSS로만 만듭니다. 애니메이션을 지원하지 않는 뷰어에서는 완성된 로고가 그대로 보입니다.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cast_pixel import FONT, pixels
from gen_brand import ARROW, DEFS, OUT, PAL

W, H = 848, 196
CELL, TAG = 12, 4                      # 워드마크·슬로건의 픽셀 한 칸 크기
WX, WY, TX, TY = 192, 36, 194, 148      # 워드마크와 슬로건 위치. 워드마크는 12px 격자에 맞춥니다.
SLOGAN = "RESET FORECASTS, ON AIR."
GLYPHS = dict(FONT, **{",": [".....", ".....", ".....", ".....", "..##.", "...#.", "..#.."]})
# 단어별 파스텔 면(위·아래)과 옆면 색. RESET은 따뜻한 피치, CAST는 하늘색으로 브랜드 워드마크의 구분을 따릅니다.
WORDS = [("RESET", "#FFE6C9", "#FFAE85", "#E07F5C"), ("CAST", "#DDF0FF", "#8CC4F5", "#4F86CC")]
THEMES = {
    "light": {"shadow": PAL["ink_navy"], "shadow_alpha": 1, "tagline": "#3D4C63"},
    "dark": {"shadow": "#2A3956", "shadow_alpha": 1, "tagline": "#C5D2E2"},
}

STYLE = """<style>
.pop{animation:pop .7s cubic-bezier(.3,1.5,.5,1) both;transform-box:fill-box;transform-origin:50% 100%}
.flash{animation:flash .5s .45s ease-out both}
.spin-in,.spin{transform-box:fill-box;transform-origin:center}
.spin-in{animation:spin-in 1.3s .4s cubic-bezier(.2,.7,.3,1) both}
.spin{animation:spin 7s 3.2s ease-in-out infinite}
.drop{animation:drop .65s cubic-bezier(.3,1.4,.5,1) both}
.hop{animation:hop 7s ease-in-out infinite}
.shine{animation:shine 7s 2.4s ease-in-out infinite}
.key{animation:key .01s steps(1) both}
.show{animation:key .01s 2.6s steps(1) both}
.blink{animation:blink 1.1s 2.6s steps(1) infinite}
.twinkle{animation:twinkle 2.8s ease-in-out infinite;transform-box:fill-box;transform-origin:center}
@keyframes pop{0%{opacity:0;transform:translateY(14px) scale(.45)}100%{opacity:1;transform:none}}
@keyframes flash{0%{opacity:0}30%{opacity:.75}100%{opacity:0}}
@keyframes spin-in{0%{transform:rotate(-540deg)}100%{transform:rotate(0)}}
@keyframes spin{0%{transform:rotate(0)}14%,100%{transform:rotate(360deg)}}
@keyframes drop{0%{opacity:0;transform:translateY(-70px)}55%{opacity:1;transform:translateY(7px)}78%{transform:translateY(-3px)}100%{opacity:1;transform:none}}
@keyframes hop{0%,6%,100%{transform:none}3%{transform:translateY(-9px)}}
@keyframes shine{0%{transform:none}22%,100%{transform:translateX(1100px)}}
@keyframes key{0%{opacity:0}100%{opacity:1}}
@keyframes blink{0%{opacity:1}50%{opacity:0}}
@keyframes twinkle{0%,100%{opacity:0;transform:scale(.4)}50%{opacity:1;transform:scale(1)}}
@media (prefers-reduced-motion:reduce){*{animation:none!important}}
</style>"""


def glyph_rows(text):
    rows = [""] * 7
    for ch in text:
        g = GLYPHS.get(ch, GLYPHS["?"])
        for r in range(7):
            rows[r] += g[r] + "."
    return rows


def tv_mark(x, y, s):
    """브랜드 마크(gen_brand.mark)와 같은 형태이며, 화면 속 리셋 화살표만 따로 회전합니다."""
    arrow = pixels(ARROW, 128 - 8 * 6, 110 - 7 * 6, 6, PAL["phosphor"], 'filter="url(#glow)"')
    return (f'<g transform="translate({x},{y}) scale({s})"><g class="pop">'
            f'<rect x="58" y="196" width="40" height="26" rx="6" fill="{PAL["ink_navy"]}"/>'
            f'<rect x="158" y="196" width="40" height="26" rx="6" fill="{PAL["ink_navy"]}"/>'
            '<rect x="16" y="30" width="224" height="178" rx="44" fill="url(#body)"/>'
            '<rect x="18" y="32" width="220" height="174" rx="42" fill="none" stroke="#fff" stroke-opacity=".35" stroke-width="3"/>'
            f'<rect x="36" y="48" width="184" height="124" rx="26" fill="{PAL["bezel"]}"/>'
            '<rect x="44" y="56" width="168" height="108" rx="19" fill="url(#glass)"/>'
            f'<g class="spin-in"><g class="spin">{arrow}</g></g>'
            '<rect x="44" y="56" width="168" height="108" rx="19" fill="url(#scan)"/>'
            '<rect class="flash" opacity="0" x="44" y="56" width="168" height="108" rx="19" fill="#fff"/>'
            '<circle cx="206" cy="188" r="9" fill="#F4F1EC"/><circle cx="206" cy="188" r="6.5" fill="url(#power)"/>'
            f'<g fill="{PAL["ink_navy"]}"><rect x="46" y="182" width="5" height="13" rx="2.5"/>'
            '<rect x="56" y="182" width="5" height="13" rx="2.5"/><rect x="66" y="182" width="5" height="13" rx="2.5"/></g>'
            '</g></g>')


def wordmark(theme):
    """글자마다 그림자·옆면·파스텔 면·광택을 겹쳐 블록처럼 보이게 합니다."""
    defs, letters, faces, x, i = [], [], [], WX, 0
    for word, top, bottom, side in WORDS:
        defs.append(f'<linearGradient id="g{word}" x1="0" y1="0" x2="0" y2="1">'
                    f'<stop offset="0" stop-color="{top}"/><stop offset="1" stop-color="{bottom}"/></linearGradient>')
        for ch in word:
            rows = GLYPHS[ch]
            face = pixels(rows, x, WY, CELL, f"url(#g{word})")
            # clipPath 안에는 <g>를 둘 수 없으므로 사각형만 꺼냅니다.
            faces.append(pixels(rows, x, WY, CELL, "#000").split(">", 1)[1][:-len("</g>")])
            layers = (pixels(rows, x + 5, WY + 5, CELL, theme["shadow"], f'opacity="{theme["shadow_alpha"]}"')
                      + pixels(rows, x + 2.5, WY + 2.5, CELL, side) + face
                      + pixels(rows, x, WY, CELL, "url(#gloss)"))
            letters.append(f'<g class="drop" style="animation-delay:{.45 + i * .08:.2f}s">'
                           f'<g class="hop" style="animation-delay:{2.6 + i * .07:.2f}s">{layers}</g></g>')
            x += 6 * CELL
            i += 1
    gloss = (f'<pattern id="gloss" width="{CELL}" height="{CELL}" patternUnits="userSpaceOnUse">'
             f'<rect width="{CELL}" height="3" fill="#fff" opacity=".55"/>'
             f'<rect y="{CELL - 2}" width="{CELL}" height="2" fill="#000" opacity=".08"/>'
             f'<rect x="{CELL - 1}" width="1" height="{CELL}" fill="#000" opacity=".05"/></pattern>'
             '<linearGradient id="band" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#fff" stop-opacity="0"/>'
             '<stop offset=".5" stop-color="#fff" stop-opacity=".75"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>'
             f'<clipPath id="faces">{"".join(faces)}</clipPath>')
    shine = (f'<g clip-path="url(#faces)"><rect class="shine" x="{WX - 260}" y="{WY - 10}" width="90" '
             f'height="{7 * CELL + 20}" fill="url(#band)" transform="skewX(-20)"/></g>')
    return "<defs>" + "".join(defs) + gloss + "</defs>" + "".join(letters) + shine


def slogan(theme):
    out, x = [], TX
    for i, ch in enumerate(SLOGAN):
        if ch != " ":
            out.append(f'<g class="key" style="animation-delay:{1.35 + i * .045:.3f}s">'
                       + pixels(GLYPHS.get(ch, GLYPHS["?"]), x, TY, TAG, theme["tagline"]) + "</g>")
        x += 6 * TAG
    cursor = f'<rect x="{x + 2}" y="{TY}" width="{5 * TAG}" height="{7 * TAG}" fill="{PAL["power_orange"]}"/>'
    return "".join(out) + f'<g class="show"><g class="blink">{cursor}</g></g>'


def sparkles():
    spark = ["..#..", "..#..", "##.##", "..#..", "..#.."]
    spots = [(WX + 6 * CELL * 5 - 16, WY - 24, 3, PAL["power_orange"], 0), (WX - 6, WY - 26, 3, PAL["landed_mint"], .9),
             (WX + 53 * CELL - 30, WY + 7 * CELL + 16, 2.4, PAL["phosphor"], 1.7)]
    return "".join(f'<g class="show"><g class="twinkle" style="animation-delay:{d}s">{pixels(spark, x, y, c, color)}</g></g>'
                   for x, y, c, color, d in spots)


def logo(name):
    theme = THEMES[name]
    body = STYLE + tv_mark(8, 14, .66) + wordmark(theme) + slogan(theme) + sparkles()
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" role="img" '
            f'aria-label="ResetCast">{DEFS}{body}</svg>\n')


if __name__ == "__main__":
    for name in THEMES:
        path = os.path.join(OUT, f"readme-logo-{name}.svg")
        content = logo(name)
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(content)
        print(f"  brand/readme-logo-{name}.svg  {len(content.encode()):>7} B")
