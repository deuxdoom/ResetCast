"""GitHub Pages 소개 페이지(docs/)에 쓰는 이미지를 생성합니다.

python -I -B tools/brand/social.py   # 소셜 카드를 먼저 생성합니다.
python -I -B tools/brand/site.py     # docs/img/
"""
import os
import shutil
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_brand import OUT as BRAND, ROOT, STATES, mark, svg, tv, wordmark

DST = os.path.join(ROOT, "docs", "img")


def write(name, content):
    with open(os.path.join(DST, name), "w", encoding="utf-8", newline="\n") as f:
        f.write(content)
    print(f"  docs/img/{name}  {len(content.encode()):>7} B")


if __name__ == "__main__":
    os.makedirs(DST, exist_ok=True)
    for state in STATES:
        write(f"tv-{state}.svg", svg(240, 200, tv(state)))
    write("mark.svg", svg(256, 256, mark()))
    write("wordmark.svg", svg(330, 52, wordmark(6, 5, 6)))
    # Pages는 docs/ 밖의 파일을 제공하지 않으므로 아이콘과 소셜 카드를 복사합니다.
    for src, name in [(os.path.join(BRAND, "icon-32.png"), "icon-32.png"),
                      (os.path.join(BRAND, "logo-mark.png"), "icon-256.png"),
                      (os.path.join(ROOT, "assets", "social-preview.png"), "social-preview.png")]:
        shutil.copyfile(src, os.path.join(DST, name))
        print(f"  docs/img/{name}  {os.path.getsize(src):>7} B")
