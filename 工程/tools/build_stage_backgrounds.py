"""Turn the painted plates in art/backgrounds into combat background scenes.

Every act owns two rooms, <act>_hall for normal fights and <act>_boss for bosses.
Output goes to client_spines/pack, tools/repack_pck.py puts it into the pck.
"""

import hashlib
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import prepare_client_spines as spines
from publish_combat_backgrounds import empty, painted

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "art" / "backgrounds"
PACK = ROOT / "client_spines" / "pack"
STAGE = "CrimsonSolitaire/stage"

# The layer is 2764.8x1296 centred on a 1920x1080 screen, the plate is stored at 3072x1440.
LAYER_W, LAYER_H = 2764.8, 1296.0
PLATE_W, PLATE_H = 3072, 1440
SCALE = PLATE_W / LAYER_W
FEET = (LAYER_H - 1080) / 2 + 0.68 * 1080

# name: painted width in layer px, share of the image height under the feet, gamma, dust colour, dust amount
ROOMS = {
    "act1_hall": (2080, 0.710, 1.10, (0.90, 0.52, 0.22), 14),
    "act1_boss": (2080, 0.715, 1.12, (0.85, 0.72, 0.42), 18),
    "act2_hall": (2060, 0.670, 1.05, (0.72, 0.80, 0.90), 26),
    "act2_boss": (2060, 0.670, 1.15, (0.75, 0.84, 0.98), 34),
    "act3_hall": (2010, 0.655, 1.00, (0.95, 0.45, 0.48), 14),
    "act3_boss": (2040, 0.745, 1.18, (0.95, 0.22, 0.15), 18),
    "act4_hall": (2040, 0.740, 1.18, (0.95, 0.68, 0.32), 14),
    "act4_boss": (2040, 0.755, 1.04, (0.95, 0.35, 0.30), 18),
}


def mirrored(length: int, offset: int, size: int):
    index = np.arange(length) - offset
    outside = np.maximum(np.maximum(-index, index - size + 1), 0)
    index = np.where(index < 0, -index, index)
    index = np.where(index >= size, 2 * size - 2 - index, index)
    return np.clip(index, 0, size - 1), outside


def plate(source: Path, width: float, feet_share: float, gamma: float) -> Image.Image:
    image = Image.open(source).convert("RGB")
    w = round(width * SCALE)
    h = round(w * image.height / image.width)
    image = image.resize((w, h), Image.Resampling.LANCZOS).filter(ImageFilter.UnsharpMask(2.2, 60, 2))
    pixels = np.asarray(image).astype(np.float32)

    feet_y = FEET * SCALE
    feet_src = feet_share * h
    rows = np.arange(PLATE_H, dtype=np.float32)
    below = np.clip(rows - feet_y, 0, None)
    have, need = h - 1 - feet_src, PLATE_H - 1 - feet_y
    # The floor under the feet is stretched smoothly to the plate's edge, so there is no mirror seam.
    curve = max(need - have, 0) / need**2
    src = np.where(rows <= feet_y, feet_src + rows - feet_y, feet_src + below - curve * below**2)
    fade_top = np.clip(1 + np.minimum(src, 0) / 420, 0.15, 1)
    src = np.clip(np.abs(src), 0, h - 1.001)
    low = src.astype(int)
    part = (src - low)[:, None, None]
    pixels = pixels[low] * (1 - part) + pixels[low + 1] * part

    columns, outside = mirrored(PLATE_W, (PLATE_W - w) // 2, w)
    pixels = pixels[:, columns]
    pixels *= (np.clip(1 - outside / 420, 0.15, 1)[None, :] * fade_top[:, None])[..., None]
    pixels = 255 * (np.clip(pixels, 0, 255) / 255) ** (1 / gamma)
    pixels += np.random.default_rng(7).normal(0, 1.6, pixels.shape[:2])[..., None]
    return Image.fromarray(np.clip(pixels, 0, 255).astype("uint8"))


def background(name: str, colour, amount: int) -> str:
    red, green, blue = colour
    return f"""[gd_scene load_steps=2 format=3]

[ext_resource type="PackedScene" path="res://scenes/backgrounds/overgrowth/overgrowth_background.tscn" id="1_base"]

[node name="{name.title().replace("_", "")}Background" instance=ExtResource("1_base")]

[node name="fireflies" parent="."]
color = Color({red}, {green}, {blue}, 1)
amount = {amount}
"""


def write(relative: str, text: str) -> None:
    path = PACK / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def main() -> None:
    for name, (width, feet, gamma, colour, amount) in ROOMS.items():
        folder = PACK / STAGE / "images"
        folder.mkdir(parents=True, exist_ok=True)
        png = folder / f"{name}.png"
        plate(ART / f"{name}.jpg", width, feet, gamma).save(png)
        digest = hashlib.md5(png.read_bytes()).hexdigest()
        for old in (PACK / STAGE / "_imported").glob(f"{name}.png-*.ctex"):
            old.unlink()
        ctex = f"{STAGE}/_imported/{name}.png-{digest}.ctex"
        spines.write_ctex(png, PACK / ctex)
        res = f"res://{STAGE}/images/{name}.png"
        spines.write_png_import(res, f"res://{ctex}", png.with_suffix(".png.import"))
        write(f"{STAGE}/{name}/{name}_background.tscn", background(name, colour, amount))
        write(f"{STAGE}/{name}/layers/{name}_bg_00_a.tscn", painted(res))
        write(f"{STAGE}/{name}/layers/{name}_fg_a.tscn", empty())
        print(name, png.stat().st_size, (PACK / ctex).stat().st_size)


if __name__ == "__main__":
    main()
