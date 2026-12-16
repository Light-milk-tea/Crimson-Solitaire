"""Replace Reunion combat layers with empty castle plates from the event CGs.

pic_rogue_1_2 is the ruined hall with no characters. pic_rogue_1_30 is the candle hall.
Foreground and extra parallax layers stay empty so they do not cover the plate.
"""

import hashlib
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import prepare_client_spines as spines

ROOT = Path(__file__).resolve().parents[1]
PACK = ROOT / "client_spines" / "pack" / "CrimsonSolitaire"
IMAGES = Path(r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟解包\avg\images")
REUNION = Path(r"C:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟整合运动\ArknightsActs.pck")

PLATES = {
    "court": IMAGES / "pic_rogue_1_2.png",
    "chapel": IMAGES / "pic_rogue_1_30.png",
}


def publish_plate(name: str, source: Path) -> str:
    folder = PACK / "images" / "backgrounds"
    folder.mkdir(parents=True, exist_ok=True)
    png_path = folder / f"{name}.png"
    png_path.write_bytes(source.read_bytes())
    digest = hashlib.md5(png_path.read_bytes()).hexdigest()
    ctex_name = f"{name}.png-{digest}.ctex"
    res_png = f"res://CrimsonSolitaire/images/backgrounds/{name}.png"
    res_ctex = f"res://CrimsonSolitaire/_imported/{ctex_name}"
    spines.write_ctex(png_path, PACK / "_imported" / ctex_name)
    spines.write_png_import(res_png, res_ctex, png_path.with_suffix(".png.import"))
    return res_png


def painted(res_png: str) -> str:
    return f"""[gd_scene load_steps=2 format=3]

[ext_resource type="Texture2D" path="{res_png}" id="tex_0"]

[node name="A" type="TextureRect"]
anchors_preset = 8
anchor_left = 0.5
anchor_top = 0.5
anchor_right = 0.5
anchor_bottom = 0.5
offset_left = -1382.40
offset_top = -648.00
offset_right = 1382.40
offset_bottom = 648.00
grow_horizontal = 2
grow_vertical = 2
mouse_filter = 2
texture = ExtResource("tex_0")
expand_mode = 1
stretch_mode = 6
"""


def empty() -> str:
    return """[gd_scene load_steps=1 format=3]

[node name="A" type="TextureRect"]
mouse_filter = 2
offset_right = 0.0
offset_bottom = 0.0
"""


def reunion_layers() -> list[str]:
    data = REUNION.read_bytes()
    file_base = struct.unpack_from("<Q", data, 24)[0]
    directory = struct.unpack_from("<Q", data, 32)[0]
    count = struct.unpack_from("<I", data, directory)[0]
    pos = directory + 4
    names = []
    for _ in range(count):
        length = struct.unpack_from("<I", data, pos)[0]
        pos += 4
        raw = data[pos:pos + length]
        pos += length
        name = raw.split(b"\x00", 1)[0].decode("utf-8")
        pos += 16 + 16 + 4
        if "/scenes/backgrounds/" in name and "/layers/" in name and name.endswith(".tscn"):
            names.append(name[len("ArknightsActs/"):])
    return names


def plate_for(relative: str) -> str:
    if relative.startswith("dark_age/scenes/backgrounds/dark_age_act/"):
        return "court"
    if relative.startswith("chernobog/scenes/backgrounds/chernobog_act/"):
        return "chapel"
    return "court"


def write_layer(relative: str, res_png: str) -> None:
    show = "_bg_00_" in Path(relative).name
    text = painted(res_png) if show else empty()
    path = PACK / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


def main() -> None:
    resources = {name: publish_plate(name, source) for name, source in PLATES.items()}
    layers = reunion_layers()
    for relative in layers:
        write_layer(relative, resources[plate_for(relative)])
    blood = "scenes/backgrounds/blood_moon/layers"
    write_layer(f"{blood}/blood_moon_bg_00_a.tscn", resources["chapel"])
    write_layer(f"{blood}/blood_moon_fg_a.tscn", resources["chapel"])
    print("layers", len(layers) + 2)


if __name__ == "__main__":
    main()
