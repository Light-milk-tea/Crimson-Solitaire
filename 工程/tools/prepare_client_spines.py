"""Turn unpacked Arknights spines into Godot resources for the current roster.

Reads scene layout from the existing pack, then writes merged textures,
Spine 4.2 binaries, and scene files that point at those resources.
"""

import hashlib
import json
import re
import struct
import subprocess
from pathlib import Path

from PIL import Image

ROOT = Path(r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\傀影与猩红孤钻\工程")
UNPACK = Path(r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟解包\refs\arts")
PACK = Path(r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟整合运动\ArknightsActs.pck")
CONVERTER = ROOT / "tools" / "spine" / "SpineSkeletonDataConverter.exe"
OUT = ROOT / "client_spines"
MOD = "CrimsonSolitaire"

SCENE_PATHS = [
    "ArknightsActs/dark_age/scenes/creature_visuals/heavy_defender.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/originium_slug.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/originium_slug_alpha.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/reunion_soldier.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/cocktail_thrower.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/shielded_soldier.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/crownslayer.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/big_bob.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/w_mercenary.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_fighter.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_hound.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_sniper.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_herald.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_mortar_gunner.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_shield_guard.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_assaulter.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_sarkaz_warrior.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_guerrilla_sarkaz_caster.tscn",
    "ArknightsActs/dark_age/scenes/creature_visuals/lurker.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_ice_slug.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_yeti_icecleaver.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_frost_drone.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_phantom_drone.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_yeti_caster.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_yeti_operative.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_yeti_sniper.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_frostfang.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_spec_ops_caster.tscn",
    "ArknightsActs/chernobog/scenes/creature_visuals/reunion_arts_master.tscn",
    "ArknightsActs/roaring_flare/scenes/creature_visuals/ursus_crossbowman.tscn",
    "ArknightsActs/roaring_flare/scenes/creature_visuals/ursus_armored_caster.tscn",
    "ArknightsActs/roaring_flare/scenes/creature_visuals/ursus_commando.tscn",
]


def read_pack_text(paths: set[str]) -> dict[str, str]:
    found: dict[str, str] = {}
    with PACK.open("rb") as handle:
        handle.seek(24)
        file_base = struct.unpack("<Q", handle.read(8))[0]
        handle.seek(32)
        directory = struct.unpack("<Q", handle.read(8))[0]
        handle.seek(directory)
        count = struct.unpack("<I", handle.read(4))[0]
        entries = []
        for _ in range(count):
            length = struct.unpack("<I", handle.read(4))[0]
            raw = handle.read(length)
            name = raw.split(b"\x00", 1)[0].decode("utf-8")
            offset, size = struct.unpack("<QQ", handle.read(16))
            handle.read(20)
            if name in paths:
                entries.append((name, file_base + offset, size))
        for name, offset, size in entries:
            handle.seek(offset)
            found[name] = handle.read(size).decode("utf-8")
    return found


def find_source(enemy_id: str) -> tuple[Path, Path]:
    skels = sorted(UNPACK.rglob(f"{enemy_id}.skel"))
    if not skels:
        raise FileNotFoundError(enemy_id)
    for skel in skels:
        atlas = skel.with_suffix(".atlas")
        if atlas.exists():
            return skel, atlas
    raise FileNotFoundError(f"{enemy_id} atlas")


def page_names(atlas_text: str) -> list[str]:
    names = []
    for line in atlas_text.splitlines():
        if line.endswith(".png") and not line.startswith(" "):
            names.append(line.strip())
    return names


def merge_texture(folder: Path, page: str, destination: Path) -> None:
    color_path = folder / page
    image = Image.open(color_path).convert("RGBA")
    stem = Path(page).stem
    alpha_path = folder / f"{stem}[alpha].png"
    if alpha_path.exists():
        mask = Image.open(alpha_path).convert("RGBA")
        if mask.size != image.size:
            mask = mask.resize(image.size, Image.Resampling.BILINEAR)
        alpha_values = image.getchannel("A").getextrema()
        if alpha_values == (255, 255):
            image.putalpha(mask.getchannel("R"))
    destination.parent.mkdir(parents=True, exist_ok=True)
    image.save(destination, "PNG")


def write_ctex(png_path: Path, ctex_path: Path) -> None:
    image = Image.open(png_path).convert("RGBA")
    width, height = image.size
    from io import BytesIO

    buffer = BytesIO()
    image.save(buffer, "WEBP", lossless=True, quality=100)
    payload = buffer.getvalue()
    header = struct.pack("<4sIIIIIII", b"GST2", 1, width, height, 0x0D000000, 0xFFFFFFFF, 0, 0)
    header += struct.pack("<I", 0)
    body = struct.pack("<IHHII", 2, width, height, 0, 5)
    body += struct.pack("<I", len(payload)) + payload
    ctex_path.parent.mkdir(parents=True, exist_ok=True)
    ctex_path.write_bytes(header + body)


def write_png_import(res_png: str, res_ctex: str, import_path: Path) -> None:
    text = f"""[remap]

importer="texture"
type="CompressedTexture2D"
path="{res_ctex}"
metadata={{
"vram_texture": false
}}

[deps]

source_file="{res_png}"
dest_files=["{res_ctex}"]

[params]

compress/mode=0
compress/high_quality=false
compress/lossy_quality=0.7
compress/uastc_level=0
compress/rdo_quality_loss=0.0
compress/hdr_compression=1
compress/normal_map=0
compress/channel_pack=0
mipmaps/generate=false
mipmaps/limit=-1
roughness/mode=0
roughness/src_normal=""
process/fix_alpha_border=true
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=1
"""
    import_path.write_text(text, encoding="utf-8")


def convert_skel(source: Path, destination: Path) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)
    temporary = destination.with_suffix(".skel")
    subprocess.run(
        [str(CONVERTER), str(source), str(temporary), "-v", "4.2.43"],
        check=True,
        capture_output=True,
        text=True,
    )
    temporary.replace(destination)


def default_scene(scene_name: str, res_tres: str, scale: float = 0.72, preview: str = "Idle", half_width: int = 100) -> str:
    title = "".join(part.capitalize() for part in scene_name.split("_"))
    return f"""[gd_scene load_steps=3 format=3]

[ext_resource type="Script" path="res://src/Core/Nodes/Combat/NCreatureVisuals.cs" id="1_script"]
[ext_resource type="SpineSkeletonDataResource" path="{res_tres}" id="2_skel_data"]

[node name="{title}CreatureVisuals" type="Node2D"]
script = ExtResource("1_script")

[node name="Visuals" type="SpineSprite" parent="." owner="."]
unique_name_in_owner = true
skeleton_data_res = ExtResource("2_skel_data")
preview_skin = "default"
preview_animation = "{preview}"
position = Vector2(0, 0)
scale = Vector2(-{scale}, {scale})

[node name="Bounds" type="Control" parent="." owner="."]
unique_name_in_owner = true
position = Vector2(-{half_width}, -280)
size = Vector2({half_width * 2}, 280)

[node name="IntentPos" type="Marker2D" parent="." owner="."]
unique_name_in_owner = true
position = Vector2(0, -320)

[node name="CenterPos" type="Marker2D" parent="." owner="."]
unique_name_in_owner = true
position = Vector2(0, -140)

[node name="OrbPos" type="Marker2D" parent="." owner="."]
unique_name_in_owner = true
position = Vector2(0, -180)

[node name="TalkPos" type="Marker2D" parent="." owner="."]
unique_name_in_owner = true
position = Vector2(48, -220)
"""


def retarget_scene(text: str, res_tres: str) -> str:
    text = re.sub(r'path="res://[^"]+_skel_data\.tres"', f'path="{res_tres}"', text, count=1)
    text = text.replace("res://ArknightsActs/", f"res://{MOD}/")
    lines = [line for line in text.splitlines(keepends=True) if not line.startswith('uid="uid://')]
    return "".join(lines)


def main() -> None:
    if OUT.exists():
        for child in OUT.rglob("*"):
            if child.is_file():
                child.unlink()
    scenes = read_pack_text(set(SCENE_PATHS))
    replaced = []
    missing = []
    for scene_path in SCENE_PATHS:
        text = scenes[scene_path]
        match = re.search(r"(enemy_[A-Za-z0-9_]+)_skel_data\.tres", text)
        if not match:
            missing.append((scene_path, "no skeleton"))
            continue
        enemy_id = match.group(1)
        try:
            skel, atlas = find_source(enemy_id)
        except FileNotFoundError:
            missing.append((scene_path, enemy_id))
            continue
        folder = skel.parent
        spine_dir = OUT / "pack" / MOD / "spines" / enemy_id
        pages = page_names(atlas.read_text(encoding="utf-8"))
        for page in pages:
            png_path = spine_dir / page
            merge_texture(folder, page, png_path)
            res_png = f"res://{MOD}/spines/{enemy_id}/{page}"
            digest = hashlib.md5(res_png.encode("utf-8")).hexdigest()
            ctex_name = f"{Path(page).name}-{digest}.ctex"
            res_ctex = f"res://{MOD}/_imported/{ctex_name}"
            write_ctex(png_path, OUT / "pack" / MOD / "_imported" / ctex_name)
            write_png_import(res_png, res_ctex, png_path.with_suffix(png_path.suffix + ".import"))
        binary = spine_dir / f"{enemy_id}.skel.spskel"
        convert_skel(skel, binary)
        atlas_res = f"res://{MOD}/spines/{enemy_id}/{enemy_id}.atlas"
        spatlas = {
            "atlas_data": atlas.read_text(encoding="utf-8"),
            "normal_texture_prefix": "n",
            "source_path": atlas_res,
            "specular_texture_prefix": "s",
        }
        (spine_dir / f"{enemy_id}.atlas.spatlas").write_text(json.dumps(spatlas, ensure_ascii=False), encoding="utf-8")
        res_tres = f"res://{MOD}/spines/{enemy_id}/{enemy_id}_skel_data.tres"
        tres = f"""[gd_resource type="SpineSkeletonDataResource" load_steps=3 format=3]

[ext_resource type="SpineAtlasResource" path="res://{MOD}/spines/{enemy_id}/{enemy_id}.atlas.spatlas" id="1_atlas"]
[ext_resource type="SpineSkeletonFileResource" path="res://{MOD}/spines/{enemy_id}/{enemy_id}.skel.spskel" id="2_skel"]

[resource]
atlas_res = ExtResource("1_atlas")
skeleton_file_res = ExtResource("2_skel")
default_mix = 0.1
"""
        (spine_dir / f"{enemy_id}_skel_data.tres").write_text(tres, encoding="utf-8")
        scene_out = scene_path.replace("ArknightsActs/", f"{MOD}/", 1)
        scene_file = OUT / "pack" / scene_out
        scene_file.parent.mkdir(parents=True, exist_ok=True)
        scene_file.write_text(retarget_scene(text, res_tres), encoding="utf-8")
        replaced.append({"scene": scene_out, "enemy": enemy_id, "pages": pages})
        print(f"ok {enemy_id} {scene_out}")
    extras = [
        ("nameless_knight", "enemy_1099_nbkght"),
        ("training_pincerbeast", "enemy_1100_scorpn"),
        ("howling_apprentice", "enemy_1101_plkght"),
        ("bloodboil_apprentice", "enemy_1103_wdkght"),
        ("bloodboil_elite", "enemy_1103_wdkght_2"),
        ("snow_doe", "enemy_2014_csicer"),
        ("frost_stag", "enemy_2015_csicem"),
        ("wandering_puppet", "enemy_2013_csbot"),
        ("the_abandoned", "enemy_2005_axetro"),
        ("lucien", "enemy_2016_csphtm"),
        ("ominous_shade", "enemy_2017_csphts"),
        ("sad_lock", "enemy_2018_csdoll"),
        ("laughing_audience", "enemy_2009_csaudc"),
        ("crimson_singer", "enemy_2010_csdcr"),
        ("theater_assembly", "enemy_2011_csppt"),
        ("little_surprise", "enemy_2012_csbln"),
        ("ghost", "enemy_1008_ghost"),
        ("bully", "enemy_1058_traink"),
        ("sicilian", "enemy_1055_ganman"),
        ("bruiser", "enemy_1056_ganwar"),
        ("veteran_bruiser", "enemy_1056_ganwar_2"),
        ("winter_hound", "enemy_1087_ltwolf"),
        ("mortar_gunner", "enemy_1024_mortar"),
        ("ghost_leader", "enemy_1026_aghost"),
        ("fistblade", "enemy_1032_katar"),
        ("prisoner", "enemy_1116_liprr"),
        ("archer_prisoner", "enemy_1117_liiprr"),
        ("phalanx", "enemy_1169_duphx"),
        ("gravestone", "enemy_1172_dugago"),
        ("colossus", "enemy_2003_rockman"),
        ("jet", "enemy_2004_balloon"),
        ("rat_king", "enemy_1509_mousek"),
        ("jesselton", "enemy_1516_jakill"),
        ("mouthpiece", "enemy_2019_cshost"),
        ("playwright", "enemy_2020_cswrtr"),
    ]
    layout = {
        "snow_doe": (0.42, "Idle01", 170),
        "frost_stag": (0.55, "Idle", 110),
        "wandering_puppet": (0.48, "Idle_1", 100),
        "the_abandoned": (0.62, "Idle", 110),
        "lucien": (0.55, "Idle", 100),
        "ominous_shade": (0.5, "Idle", 80),
        "sad_lock": (0.5, "Idle", 140),
        "laughing_audience": (0.58, "Idle", 110),
        "crimson_singer": (0.55, "Idle", 100),
        "theater_assembly": (0.46, "Idle", 150),
        "little_surprise": (0.42, "Idle", 70),
        "ghost": (0.62, "Idle", 90),
        "bully": (0.5, "Idle", 150),
        "sicilian": (0.62, "Idle", 100),
        "bruiser": (0.62, "Idle", 100),
        "veteran_bruiser": (0.64, "Idle", 110),
        "winter_hound": (0.62, "Idle", 90),
        "mortar_gunner": (0.58, "Idle_1", 110),
        "ghost_leader": (0.6, "Idle", 100),
        "fistblade": (0.62, "Idle", 100),
        "prisoner": (0.6, "Idle", 90),
        "archer_prisoner": (0.6, "Idle", 90),
        "phalanx": (0.56, "Idle", 110),
        "gravestone": (0.48, "Idle", 140),
        "colossus": (0.38, "Idle", 180),
        "jet": (0.58, "Idle", 100),
        "rat_king": (0.46, "Idle", 140),
        "jesselton": (0.52, "C1_Idle", 110),
        "mouthpiece": (0.48, "Idle", 130),
        "playwright": (0.48, "Idle", 120),
    }
    for scene_name, enemy_id in extras:
        try:
            skel, atlas = find_source(enemy_id)
        except FileNotFoundError:
            missing.append((scene_name, enemy_id))
            print("missing", enemy_id)
            continue
        folder = skel.parent
        spine_dir = OUT / "pack" / MOD / "spines" / enemy_id
        pages = page_names(atlas.read_text(encoding="utf-8"))
        for page in pages:
            png_path = spine_dir / page
            merge_texture(folder, page, png_path)
            res_png = f"res://{MOD}/spines/{enemy_id}/{page}"
            digest = hashlib.md5(res_png.encode("utf-8")).hexdigest()
            ctex_name = f"{Path(page).name}-{digest}.ctex"
            res_ctex = f"res://{MOD}/_imported/{ctex_name}"
            write_ctex(png_path, OUT / "pack" / MOD / "_imported" / ctex_name)
            write_png_import(res_png, res_ctex, png_path.with_suffix(png_path.suffix + ".import"))
        convert_skel(skel, spine_dir / f"{enemy_id}.skel.spskel")
        atlas_res = f"res://{MOD}/spines/{enemy_id}/{enemy_id}.atlas"
        spatlas = {
            "atlas_data": atlas.read_text(encoding="utf-8"),
            "normal_texture_prefix": "n",
            "source_path": atlas_res,
            "specular_texture_prefix": "s",
        }
        (spine_dir / f"{enemy_id}.atlas.spatlas").write_text(json.dumps(spatlas, ensure_ascii=False), encoding="utf-8")
        res_tres = f"res://{MOD}/spines/{enemy_id}/{enemy_id}_skel_data.tres"
        (spine_dir / f"{enemy_id}_skel_data.tres").write_text(
            f"""[gd_resource type="SpineSkeletonDataResource" load_steps=3 format=3]

[ext_resource type="SpineAtlasResource" path="res://{MOD}/spines/{enemy_id}/{enemy_id}.atlas.spatlas" id="1_atlas"]
[ext_resource type="SpineSkeletonFileResource" path="res://{MOD}/spines/{enemy_id}/{enemy_id}.skel.spskel" id="2_skel"]

[resource]
atlas_res = ExtResource("1_atlas")
skeleton_file_res = ExtResource("2_skel")
default_mix = 0.1
""",
            encoding="utf-8",
        )
        scene_out = f"{MOD}/dark_age/scenes/creature_visuals/{scene_name}.tscn"
        scene_file = OUT / "pack" / scene_out
        scene_file.parent.mkdir(parents=True, exist_ok=True)
        scale, preview, half_width = layout.get(scene_name, (0.72, "Idle", 100))
        scene_file.write_text(default_scene(scene_name, res_tres, scale, preview, half_width), encoding="utf-8")
        replaced.append({"scene": scene_out, "enemy": enemy_id, "pages": pages})
        print(f"ok {enemy_id} {scene_out}")
    host_tres = f"res://{MOD}/spines/trap_054_dancdol/trap_054_dancdol_skel_data.tres"
    announcer_out = OUT / "pack" / MOD / "dark_age" / "scenes" / "creature_visuals" / "announcer.tscn"
    announcer_out.parent.mkdir(parents=True, exist_ok=True)
    announcer_out.write_text(default_scene("announcer", host_tres, 0.5, "Idle", 90), encoding="utf-8")
    (OUT / "replaced.json").write_text(json.dumps({"enemies": replaced, "missing": missing}, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"replaced {len(replaced)} missing {len(missing)}")
    for item in missing:
        print(" missing", item)


if __name__ == "__main__":
    main()
