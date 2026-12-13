"""Build map-node and run-history icons from spine atlas regions we already ship."""

import hashlib
import json
import sys
from pathlib import Path

from PIL import Image, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
from prepare_client_spines import write_ctex, write_png_import

ROOT = Path(__file__).resolve().parents[1]
SPINES = ROOT / "client_spines" / "pack" / "CrimsonSolitaire" / "spines"
OUT = ROOT / "client_spines" / "pack" / "CrimsonSolitaire" / "dark_age" / "images" / "map_nodes"
IMPORTED = ROOT / "client_spines" / "pack" / "CrimsonSolitaire" / "_imported"
MOD = "CrimsonSolitaire"

# Atlas xy is top-left, except the doll head crop which was checked by eye.
CROPS = {
    "snow_pair_boss_icon": ("enemy_2014_csicer", 163, 268, 61, 59, False, False),
    "wandering_puppet_boss_icon": ("enemy_2013_csbot", 2, 84, 84, 87, False, False),
    "the_abandoned_boss_icon": ("enemy_2005_axetro", 2, 382, 115, 124, False, False),
    "lucien_boss_icon": ("enemy_2016_csphtm", 2, 787, 260, 235, False, False),
    "sad_lock_boss_icon": ("enemy_2018_csdoll", 2, 922, 285, 228, False, True),
    "fallen_knights_boss_icon": ("enemy_1103_wdkght_2", 2, 60, 63, 56, True, False),
}


def crop(enemy: str, x: int, y: int, w: int, h: int, rotated: bool, from_bottom: bool) -> Image.Image:
    image = Image.open(SPINES / enemy / f"{enemy}.png").convert("RGBA")
    top = image.height - (y + h) if from_bottom else y
    piece = image.crop((x, top, x + w, top + h))
    if rotated:
        piece = piece.transpose(Image.Transpose.ROTATE_270)
    return piece


def fit(piece: Image.Image) -> Image.Image:
    canvas = Image.new("RGBA", (352, 352), (0, 0, 0, 0))
    scale = 250 / max(piece.size)
    resized = piece.resize(
        (max(1, int(piece.width * scale)), max(1, int(piece.height * scale))),
        Image.Resampling.LANCZOS,
    )
    canvas.paste(resized, ((352 - resized.width) // 2, (352 - resized.height) // 2), resized)
    return canvas


def halo(icon: Image.Image) -> Image.Image:
    alpha = icon.getchannel("A").filter(ImageFilter.MaxFilter(11))
    rim = Image.new("RGBA", icon.size, (236, 224, 196, 0))
    rim.putalpha(alpha)
    return rim


def publish(name: str, image: Image.Image) -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    png_path = OUT / f"{name}.png"
    image.save(png_path)
    digest = hashlib.md5(png_path.read_bytes()).hexdigest()
    ctex_name = f"{name}.png-{digest}.ctex"
    res_png = f"res://{MOD}/dark_age/images/map_nodes/{name}.png"
    res_ctex = f"res://{MOD}/_imported/{ctex_name}"
    write_ctex(png_path, IMPORTED / ctex_name)
    write_png_import(res_png, res_ctex, png_path.with_suffix(".png.import"))


def main() -> None:
    posed = {
        "colossus_boss_icon": "enemy_2003_rockman",
        "jet_boss_icon": "enemy_2004_balloon",
        "fallen_knights_boss_icon": "enemy_1101_plkght",
        "snow_pair_boss_icon": "enemy_2014_csicer",
        "wandering_puppet_boss_icon": "enemy_2013_csbot",
        "the_abandoned_boss_icon": "enemy_2005_axetro",
        "lucien_boss_icon": "enemy_2016_csphtm",
        "sad_lock_boss_icon": "enemy_2018_csdoll",
        "mouthpiece_boss_icon": "enemy_2019_cshost",
        "playwright_boss_icon": "enemy_2020_cswrtr",
    }
    from spine_pose import keep_character, render_setup
    import prepare_client_spines as spines

    packed = SPINES
    for name, enemy in posed.items():
        skel, _atlas = spines.find_source(enemy)
        atlas_text = json.loads((packed / enemy / f"{enemy}.atlas.spatlas").read_text(encoding="utf-8"))["atlas_data"]
        pose = keep_character(render_setup(skel, atlas_text, packed / enemy / f"{enemy}.png"))
        icon = fit(pose)
        publish(name, icon)
        publish(name.replace("_icon", "_icon_outline"), halo(icon))
        print(name, pose.size)
    for name, crop_args in CROPS.items():
        if name in posed:
            continue
        icon = fit(crop(*crop_args))
        publish(name, icon)
        publish(name.replace("_icon", "_icon_outline"), halo(icon))
        print(name)


if __name__ == "__main__":
    main()
