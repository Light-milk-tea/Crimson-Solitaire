"""把 power_icons_svg.py 里的矢量底稿渲染成能力图标，并写成 Godot 能直接读的贴图。

    python tools/make_power_icons.py preview 输出.png   只出总览图
    python tools/make_power_icons.py                    写进 client_spines/pack
需要 pip install resvg-py pillow numpy scipy
"""
from __future__ import annotations

import hashlib
import io
import sys
from pathlib import Path

import numpy as np
import resvg_py
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, str(Path(__file__).resolve().parent))
from power_icons_svg import ICONS

ROOT = Path(__file__).resolve().parents[1]
FOLDER = ROOT / "client_spines/pack/CrimsonSolitaire/images/powers"
SIZE, EDGE = 256, 11.0


def render(name: str) -> Image.Image:
    """符号缩到留边的范围内，加手绘抖动和深色外圈。"""
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-32 -32 320 320" width="640" height="640">{ICONS[name]()}</svg>'
    raw = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg)))).convert("RGBA")
    raw = raw.crop(raw.getbbox())
    room = SIZE * 2 - 2 * int(EDGE * 2 + 6)
    scale = min(room / raw.width, room / raw.height)
    raw = raw.resize((round(raw.width * scale), round(raw.height * scale)), Image.LANCZOS)
    big = Image.new("RGBA", (SIZE * 2, SIZE * 2))
    big.paste(raw, ((SIZE * 2 - raw.width) // 2, (SIZE * 2 - raw.height) // 2))

    pixels = np.asarray(big).astype(np.float32) / 255
    pixels[..., :3] *= pixels[..., 3:]
    rng = np.random.default_rng(sum(map(ord, name)))
    noise = [ndimage.gaussian_filter(rng.standard_normal((SIZE * 2, SIZE * 2)), 7) for _ in range(2)]
    noise = [n / n.std() * 1.5 for n in noise]
    grid = np.mgrid[0:SIZE * 2, 0:SIZE * 2].astype(np.float32)
    where = [grid[0] + noise[0], grid[1] + noise[1]]
    pixels = np.stack([ndimage.map_coordinates(pixels[..., c], where, order=1) for c in range(4)], -1)

    distance = ndimage.distance_transform_edt(pixels[..., 3] < .5)
    ring = np.clip(EDGE * 2 + 1 - distance, 0, 1)
    out = np.empty_like(pixels)
    out[..., 3] = np.maximum(ring, pixels[..., 3])
    dark = np.array([20, 20, 22], np.float32) / 255
    out[..., :3] = pixels[..., :3] + dark * (out[..., 3:] - pixels[..., 3:])
    out[..., :3] /= np.maximum(out[..., 3:], 1e-4)
    return Image.fromarray((np.clip(out, 0, 1) * 255).round().astype(np.uint8), "RGBA").resize((SIZE, SIZE), Image.LANCZOS)


def preview(path: str) -> None:
    columns, cell = 10, 128
    rows = -(-len(ICONS) // columns)
    sheet = Image.new("RGB", (columns * cell, rows * (cell + 16)), (34, 35, 40))
    draw = ImageDraw.Draw(sheet)
    for i, name in enumerate(sorted(ICONS)):
        x, y = i % columns * cell, i // columns * (cell + 16)
        art = render(name)
        big, small = art.resize((92, 92), Image.LANCZOS), art.resize((30, 30), Image.LANCZOS)
        sheet.paste(big, (x + 2, y + 4), big)
        sheet.paste(small, (x + 95, y + 62), small)
        draw.text((x + 4, y + 100), name, fill=(210, 200, 120))
    sheet.save(path)


def publish() -> None:
    from prepare_client_spines import write_ctex, write_png_import

    imported = ROOT / "client_spines/pack/CrimsonSolitaire/_imported"
    FOLDER.mkdir(parents=True, exist_ok=True)
    imported.mkdir(parents=True, exist_ok=True)
    for old in [*FOLDER.glob("*"), *imported.glob("*_power.png-*.ctex")]:
        old.unlink()
    for name in sorted(ICONS):
        path = FOLDER / f"{name}_power.png"
        render(name).save(path, optimize=True)
        res = f"res://CrimsonSolitaire/images/powers/{path.name}"
        ctex = f"{path.name}-{hashlib.md5(res.encode()).hexdigest()}.ctex"
        write_ctex(path, imported / ctex)
        write_png_import(res, f"res://CrimsonSolitaire/_imported/{ctex}", path.with_suffix(".png.import"))
    print("icons", len(ICONS))


if __name__ == "__main__":
    preview(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[1] == "preview" else publish()
