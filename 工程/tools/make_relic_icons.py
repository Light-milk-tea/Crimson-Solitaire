"""Pack the official Phantom relic sprites used by the event relics."""

import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageFilter

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(TOOLS))
import lz4ak
import UnityPy
import UnityPy.helpers.CompressionHelper as compression
from UnityPy.enums.BundleFile import CompressionFlags

from prepare_client_spines import write_ctex, write_png_import

compression.DECOMPRESSION_MAP[CompressionFlags.LZHAM] = lz4ak.decompress_lz4ak

SPRITEPACK = Path(
    r"C:\downloadapps\Hypergryph Launcher\games\Arknights\Arknights_Data\StreamingAssets\AB\Windows\spritepack"
)
# The client appends a content hash to the bundle name, so match by prefix.
BUNDLE = next(SPRITEPACK.glob("ui_roguelike_topic_item_h1_rogue_1_0*.ab"))
OUT = TOOLS.parent / "client_spines" / "pack" / "CrimsonSolitaire" / "images" / "relics"
IMPORTED = TOOLS.parent / "client_spines" / "pack" / "CrimsonSolitaire" / "_imported"

NAMES = {
    "rogue_1_relic_m01": "right_migratory_eye",
    "rogue_1_relic_m02": "left_migratory_eye",
    "rogue_1_relic_m16": "broken_doll",
    "rogue_1_relic_m18": "blank_will",
    "rogue_1_relic_n01": "dance_of_the_condemned",
    "rogue_1_relic_n02": "first_page",
    "rogue_1_relic_m13": "kand_flower",
    "rogue_1_relic_m07": "friendship_proof",
    "rogue_1_relic_m21": "epiphany",
    "rogue_1_relic_m15": "beauty_and_ugliness",
}


def fit(sprite: Image.Image) -> Image.Image:
    canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    scale = 220 / max(sprite.size)
    resized = sprite.resize(
        (max(1, int(sprite.width * scale)), max(1, int(sprite.height * scale))),
        Image.Resampling.LANCZOS,
    )
    canvas.paste(resized, ((256 - resized.width) // 2, (256 - resized.height) // 2), resized)
    return canvas


def halo(icon: Image.Image) -> Image.Image:
    alpha = icon.getchannel("A").filter(ImageFilter.MaxFilter(7))
    rim = Image.new("RGBA", icon.size, (244, 236, 214, 0))
    rim.putalpha(alpha)
    return rim


def publish(name: str, image: Image.Image) -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    png_path = OUT / f"{name}.png"
    image.save(png_path)
    digest = hashlib.md5(png_path.read_bytes()).hexdigest()
    ctex_name = f"{name}.png-{digest}.ctex"
    res_png = f"res://CrimsonSolitaire/images/relics/{name}.png"
    res_ctex = f"res://CrimsonSolitaire/_imported/{ctex_name}"
    write_ctex(png_path, IMPORTED / ctex_name)
    write_png_import(res_png, res_ctex, png_path.with_suffix(".png.import"))


def main() -> None:
    env = UnityPy.load(str(BUNDLE))
    found = {}
    for obj in env.objects:
        if obj.type.name != "Sprite":
            continue
        data = obj.read()
        if data.m_Name in NAMES and data.m_Name not in found and data.image is not None:
            found[data.m_Name] = data.image
    missing = set(NAMES) - set(found)
    if missing:
        raise SystemExit(f"missing sprites {missing}")
    for source, name in NAMES.items():
        icon = fit(found[source])
        publish(name, icon)
        publish(name + "_outline", halo(icon))
        print(name, found[source].size)


if __name__ == "__main__":
    main()
