"""Edge로 PNG를 렌더링하고 Pillow로 Windows 아이콘을 묶습니다."""
import os
import subprocess


def render_png(out, svg_name, png_name, w, h):
    edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
    src = "file:///" + os.path.join(out, svg_name).replace("\\", "/")
    dst = os.path.join(out, png_name)
    subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                    "--default-background-color=00000000", f"--window-size={w},{h}", f"--screenshot={dst}", src],
                   check=True, capture_output=True, timeout=60)
    print(f"  {os.path.basename(out)}/{png_name}  (png)")


def render_previews(out):
    render_png(out, "brand-sheet.svg", "brand-sheet.png", 1000, 1290)
    render_png(out, "screens.svg", "screens.png", 900, 580)
    render_png(out, "hero.svg", "hero.png", 480, 340)
    for n, px in [("logo-mark", 256), ("icon-32", 32), ("icon-16", 16)]:
        render_png(out, f"{n}.svg", f"{n}.png", px, px)


def write_icon(out):
    from PIL import Image

    def load(name):
        with Image.open(os.path.join(out, name)) as image:
            return image.convert("RGBA")

    big = load("logo-mark.png")
    small = load("icon-32.png")
    frames = [load("icon-16.png"), small.resize((24, 24), Image.Resampling.LANCZOS), small]
    # 큰 이미지의 그라데이션만 팔레트로 압축합니다. 소형 픽셀 아이콘은 원색을 유지합니다.
    for size in (48, 64, 256):
        frames.append(big.resize((size, size), Image.Resampling.LANCZOS).quantize(128))
    path = os.path.join(out, "app.ico")
    frames[-1].save(path, sizes=[frame.size for frame in frames], append_images=frames[:-1])
    print(f"  brand/app.ico  {os.path.getsize(path):>7} B")
