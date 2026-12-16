"""Add the newly pooled enemy spines and recolor the act-2 map. Does not wipe existing spines."""

import hashlib
import json
import struct
from io import BytesIO
from pathlib import Path

from PIL import Image

import prepare_client_spines as spines
from make_boss_icons import crop, fit, halo, publish

ROOT = spines.ROOT
OUT = spines.OUT
MOD = spines.MOD
PACK = Path(r"C:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟整合运动\ArknightsActs.pck")

ROSTER = [
    "winter_hound",
    "mortar_gunner",
    "ghost_leader",
    "fistblade",
    "prisoner",
    "archer_prisoner",
    "phalanx",
    "gravestone",
    "colossus",
    "jet",
    "rat_king",
    "jesselton",
    "mouthpiece",
    "playwright",
]

MAP_CTEX = [
    "map_top_chernobog_act.png-ea02044b51b31ff5fc2550c38ac8b0e9.ctex",
    "map_middle_chernobog_act.png-5120899b4705a5bd19347f25e1023308.ctex",
    "map_bottom_chernobog_act.png-02e2fcd58c480ae59babb50922d852fc.ctex",
]


def export_one(scene_name: str, enemy_id: str) -> dict:
    skel, atlas = spines.find_source(enemy_id)
    folder = skel.parent
    spine_dir = OUT / "pack" / MOD / "spines" / enemy_id
    pages = spines.page_names(atlas.read_text(encoding="utf-8"))
    for page in pages:
        png_path = spine_dir / page
        spines.merge_texture(folder, page, png_path)
        res_png = f"res://{MOD}/spines/{enemy_id}/{page}"
        digest = hashlib.md5(res_png.encode("utf-8")).hexdigest()
        ctex_name = f"{Path(page).name}-{digest}.ctex"
        res_ctex = f"res://{MOD}/_imported/{ctex_name}"
        spines.write_ctex(png_path, OUT / "pack" / MOD / "_imported" / ctex_name)
        spines.write_png_import(res_png, res_ctex, png_path.with_suffix(png_path.suffix + ".import"))
    spines.convert_skel(skel, spine_dir / f"{enemy_id}.skel.spskel")
    atlas_text = atlas.read_text(encoding="utf-8")
    atlas_res = f"res://{MOD}/spines/{enemy_id}/{enemy_id}.atlas"
    spatlas = {
        "atlas_data": atlas_text,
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
    scale, preview, half_width = spines.layout_for(scene_name) if hasattr(spines, "layout_for") else (0.6, "Idle", 100)
    scene_out = f"{MOD}/dark_age/scenes/creature_visuals/{scene_name}.tscn"
    scene_file = OUT / "pack" / scene_out
    scene_file.parent.mkdir(parents=True, exist_ok=True)
    scene_file.write_text(spines.default_scene(scene_name, res_tres, scale, preview, half_width), encoding="utf-8")
    print(f"ok {enemy_id} {scene_out}")
    return {"scene": scene_out, "enemy": enemy_id, "pages": pages, "atlas": atlas_text}


def layout_of(scene_name: str) -> tuple[float, str, int]:
    text = Path(spines.__file__).read_text(encoding="utf-8")
    # layout dict is local to main; duplicate the values we just wrote by importing via exec of the dict is brittle.
    known = {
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
    return known[scene_name]


def read_pack_entries():
    data = PACK.read_bytes()
    file_base = struct.unpack_from("<Q", data, 24)[0]
    directory = struct.unpack_from("<Q", data, 32)[0]
    count = struct.unpack_from("<I", data, directory)[0]
    pos = directory + 4
    entries = []
    for _ in range(count):
        length = struct.unpack_from("<I", data, pos)[0]
        pos += 4
        raw = data[pos : pos + length]
        pos += length
        name = raw.split(b"\x00", 1)[0].decode("utf-8")
        offset, size = struct.unpack_from("<QQ", data, pos)
        pos += 16
        pos += 20
        entries.append((name, file_base + offset, size))
    return data, entries


def recolor(image: Image.Image) -> Image.Image:
    image = image.convert("RGBA")
    pixels = image.load()
    width, height = image.size
    paper = (214, 206, 192)
    ink = (78, 68, 58)
    for y in range(height):
        for x in range(width):
            red, green, blue, alpha = pixels[x, y]
            if alpha == 0:
                continue
            lum = (0.299 * red + 0.587 * green + 0.114 * blue) / 255
            lum = max(0.0, min(1.0, (lum - 0.48) * 1.55 + 0.55))
            pixels[x, y] = (
                int(ink[0] * (1 - lum) + paper[0] * lum),
                int(ink[1] * (1 - lum) + paper[1] * lum),
                int(ink[2] * (1 - lum) + paper[2] * lum),
                alpha,
            )
    return image


def recolor_maps() -> None:
    data, entries = read_pack_entries()
    by_name = {Path(path).name: (offset, size) for path, offset, size in entries}
    dest_dir = OUT / "pack" / MOD / "_imported"
    dest_dir.mkdir(parents=True, exist_ok=True)
    for name in MAP_CTEX:
        offset, size = by_name[name]
        blob = data[offset : offset + size]
        start = blob.find(b"RIFF")
        webp_size = struct.unpack_from("<I", blob, start + 4)[0]
        image = Image.open(BytesIO(blob[start : start + 8 + webp_size])).convert("RGBA")
        graded = recolor(image)
        spines.write_ctex(graded if False else _save_temp(graded, name), dest_dir / name)
        print("recolored", name, image.size)


def _save_temp(image: Image.Image, name: str) -> Path:
    folder = ROOT / "_map_preview"
    folder.mkdir(exist_ok=True)
    path = folder / (name.split(".png")[0] + ".png")
    image.save(path)
    return path


def regions(atlas_text: str):
    current = None
    xy = None
    size = None
    rotated = False
    found = []
    for line in atlas_text.splitlines():
        stripped = line.strip()
        if not stripped or stripped.endswith(".png"):
            if current and xy and size:
                found.append((current, xy, size, rotated))
            current = None
            continue
        if not line.startswith(" ") and not line.startswith("\t"):
            if current and xy and size:
                found.append((current, xy, size, rotated))
            current = stripped
            xy = None
            size = None
            rotated = False
        elif stripped.startswith("xy:"):
            left, top = stripped.split(":", 1)[1].split(",")
            xy = (int(left), int(top))
        elif stripped.startswith("size:"):
            width, height = stripped.split(":", 1)[1].split(",")
            size = (int(width), int(height))
        elif stripped.startswith("rotate:"):
            rotated = "true" in stripped
    if current and xy and size:
        found.append((current, xy, size, rotated))
    return found


def icon_for(enemy_id: str, atlas_text: str, icon_name: str) -> None:
    choices = []
    for name, xy, size, rotated in regions(atlas_text):
        area = size[0] * size[1]
        if area < 800 or area > 80000:
            continue
        score = area
        if any(token in name.lower() for token in ("head", "face", "hair")):
            score += 100000
        choices.append((score, name, xy, size, rotated))
    if not choices:
        print("no icon region", enemy_id)
        return
    _, name, xy, size, rotated = max(choices)
    piece = crop(enemy_id, xy[0], xy[1], size[0], size[1], rotated, False)
    icon = fit(piece)
    publish(icon_name, icon)
    publish(icon_name.replace("_icon", "_icon_outline"), halo(icon))
    print("icon", icon_name, name, size)


def merge_manifest(added: list[dict]) -> None:
    path = OUT / "replaced.json"
    current = json.loads(path.read_text(encoding="utf-8")) if path.exists() else {"enemies": [], "missing": []}
    by_enemy = {item["enemy"]: item for item in current.get("enemies", [])}
    for item in added:
        by_enemy[item["enemy"]] = {key: item[key] for key in ("scene", "enemy", "pages")}
    current["enemies"] = list(by_enemy.values())
    path.write_text(json.dumps(current, ensure_ascii=False, indent=2), encoding="utf-8")


def main() -> None:
    pairs = []
    source = Path(spines.__file__).read_text(encoding="utf-8")
    # Pair scene names with enemy ids from the extras list in prepare_client_spines.py.
    for scene_name in ROSTER:
        marker = f'("{scene_name}", "'
        start = source.find(marker)
        if start < 0:
            raise SystemExit(f"missing extras entry {scene_name}")
        enemy_id = source[start + len(marker) :].split('"', 1)[0]
        pairs.append((scene_name, enemy_id))
    added = []
    atlases = {}
    for scene_name, enemy_id in pairs:
        scale, preview, half_width = layout_of(scene_name)
        skel, atlas = spines.find_source(enemy_id)
        folder = skel.parent
        spine_dir = OUT / "pack" / MOD / "spines" / enemy_id
        pages = spines.page_names(atlas.read_text(encoding="utf-8"))
        for page in pages:
            png_path = spine_dir / page
            spines.merge_texture(folder, page, png_path)
            res_png = f"res://{MOD}/spines/{enemy_id}/{page}"
            digest = hashlib.md5(res_png.encode("utf-8")).hexdigest()
            ctex_name = f"{Path(page).name}-{digest}.ctex"
            res_ctex = f"res://{MOD}/_imported/{ctex_name}"
            spines.write_ctex(png_path, OUT / "pack" / MOD / "_imported" / ctex_name)
            spines.write_png_import(res_png, res_ctex, png_path.with_suffix(png_path.suffix + ".import"))
        spines.convert_skel(skel, spine_dir / f"{enemy_id}.skel.spskel")
        atlas_text = atlas.read_text(encoding="utf-8")
        spatlas = {
            "atlas_data": atlas_text,
            "normal_texture_prefix": "n",
            "source_path": f"res://{MOD}/spines/{enemy_id}/{enemy_id}.atlas",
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
        scene_file.write_text(spines.default_scene(scene_name, res_tres, scale, preview, half_width), encoding="utf-8")
        added.append({"scene": scene_out, "enemy": enemy_id, "pages": pages})
        atlases[scene_name] = (enemy_id, atlas_text)
        print(f"ok {enemy_id} {scene_out}")
    host_tres = f"res://{MOD}/spines/trap_054_dancdol/trap_054_dancdol_skel_data.tres"
    announcer = OUT / "pack" / MOD / "dark_age" / "scenes" / "creature_visuals" / "announcer.tscn"
    announcer.parent.mkdir(parents=True, exist_ok=True)
    announcer.write_text(spines.default_scene("announcer", host_tres, 0.5, "Idle", 90), encoding="utf-8")
    print("ok announcer")
    merge_manifest(added)
    for scene_name, icon_name in (
        ("colossus", "colossus_boss_icon"),
        ("jet", "jet_boss_icon"),
        ("mouthpiece", "mouthpiece_boss_icon"),
    ):
        enemy_id, atlas_text = atlases[scene_name]
        icon_for(enemy_id, atlas_text, icon_name)
    recolor_maps()


if __name__ == "__main__":
    main()
