"""Pull single enemies straight from the installed client and turn them into scenes.

Does not need the full unpack and does not touch existing spines.

    python add_client_monsters.py            write everything in ROSTER
    python add_client_monsters.py w_mercenary_boss   only write the named scenes
    python add_client_monsters.py --inspect  only print animations and attack timing
"""

import hashlib
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import UnityPy

import extract_client as client
import prepare_client_spines as spines

# scene name: (enemy id, scale, idle animation, half width of the hit box)
ROSTER = {
    "sarkaz_greatsword": ("enemy_1010_demon", 0.6, "Idle", 130),
    "sarkaz_grudge": ("enemy_1074_dbskar", 0.6, "Idle", 100),
    "sarkaz_hexblade": ("enemy_1075_dmgswd", 0.6, "Idle", 110),
    "sarkaz_lancer": ("enemy_1072_dlancer_2", 0.6, "Idle", 130),
    "avenger": ("enemy_1025_reveng_2", 0.62, "Idle", 100),
    "sarkaz_centurion": ("enemy_1501_demonk", 0.56, "Idle", 130),
    "w_mercenary_boss": ("enemy_1504_cqbw", 0.7, "Idle", 110),
    "tiacauh_champion": ("enemy_1098_cchmpn", 0.6, "Idle", 130),
    "icefield_caster": ("enemy_1191_krgrg", 0.6, "Idle", 100),
    "icefield_berserker": ("enemy_1193_krgbsk_2", 0.6, "Idle", 120),
    "imperial_forerunner": ("enemy_1112_emppnt_2", 0.6, "Idle", 110),
    "riftbeast_matriarch": ("enemy_1108_uterer_2", 0.6, "Idle", 150),
    "winterwisp_shaman": ("enemy_1089_ltlntc_2", 0.6, "Idle", 100),
    "sarkaz_sentry": ("enemy_1073_dscout", 0.6, "Idle", 100),
    "smasher": ("enemy_1045_hammer_2", 0.66, "Idle", 150),
    "dublinn_hound": ("enemy_1165_duhond", 0.6, "Idle", 120),
    "boxer_prisoner": ("enemy_1118_lidbox", 0.62, "Idle_grey", 100),
    "strong_prisoner": ("enemy_1119_vofsd", 0.62, "Idle", 140),
    "wizard_prisoner": ("enemy_1120_vofwiz", 0.56, "Idle", 100),
    "dublinn_guard": ("enemy_1170_dushld", 0.62, "Idle", 120),
    "dublinn_evocator": ("enemy_1176_dusocr", 0.58, "Idle", 100),
    "dublinn_flyer": ("enemy_1171_durokt", 0.6, "Idle01", 110),
}


def extract(wanted: set[str], folder: Path) -> None:
    left = set(wanted)
    for bundle in client.bundles_under("refs", "arts"):
        if not left:
            break
        env = UnityPy.load(str(bundle))
        objects = list(env.objects)
        names = {o.peek_name() for o in objects if o.type.name == "TextAsset"}
        here = {enemy for enemy in left if f"{enemy}.skel" in names}
        if not here:
            continue
        for obj in objects:
            if obj.type.name not in ("TextAsset", "Texture2D"):
                continue
            name = obj.peek_name()
            stem = name.split("[")[0].removesuffix(".skel").removesuffix(".atlas")
            if stem not in here:
                continue
            data = obj.read()
            target = folder / stem
            target.mkdir(parents=True, exist_ok=True)
            if obj.type.name == "Texture2D":
                data.image.save(target / f"{name}.png")
            else:
                (target / name).write_bytes(data.m_Script.encode("utf-8", "surrogateescape"))
        left -= here
    if left:
        raise SystemExit(f"not in client: {sorted(left)}")


def animations(skel: Path) -> dict:
    out = skel.with_suffix(".json")
    subprocess.run([str(spines.CONVERTER), str(skel), str(out), "-v", "4.2.43"], check=True, capture_output=True)
    return json.loads(out.read_text(encoding="utf-8"))["animations"]


def length(node) -> float:
    if isinstance(node, dict):
        return max([float(node.get("time", 0) or 0) if not isinstance(node.get("time"), (dict, list)) else 0]
                   + [length(value) for value in node.values()])
    if isinstance(node, list):
        return max([length(value) for value in node] or [0])
    return 0


def publish(scene: str, enemy: str, scale: float, idle: str, half_width: int, source: Path) -> None:
    root = spines.OUT / "pack" / spines.MOD
    base = f"res://{spines.MOD}/spines/{enemy}"
    folder = root / "spines" / enemy
    atlas_text = (source / f"{enemy}.atlas").read_text(encoding="utf-8")
    for page in spines.page_names(atlas_text):
        png = folder / page
        spines.merge_texture(source, page, png)
        ctex = f"{page}-{hashlib.md5(f'{base}/{page}'.encode()).hexdigest()}.ctex"
        spines.write_ctex(png, root / "_imported" / ctex)
        spines.write_png_import(f"{base}/{page}", f"res://{spines.MOD}/_imported/{ctex}", png.with_suffix(".png.import"))
    spines.convert_skel(source / f"{enemy}.skel", folder / f"{enemy}.skel.spskel")
    (folder / f"{enemy}.atlas.spatlas").write_text(json.dumps({
        "atlas_data": atlas_text,
        "normal_texture_prefix": "n",
        "source_path": f"{base}/{enemy}.atlas",
        "specular_texture_prefix": "s",
    }, ensure_ascii=False), encoding="utf-8")
    (folder / f"{enemy}_skel_data.tres").write_text(f"""[gd_resource type="SpineSkeletonDataResource" load_steps=3 format=3]

[ext_resource type="SpineAtlasResource" path="{base}/{enemy}.atlas.spatlas" id="1_atlas"]
[ext_resource type="SpineSkeletonFileResource" path="{base}/{enemy}.skel.spskel" id="2_skel"]

[resource]
atlas_res = ExtResource("1_atlas")
skeleton_file_res = ExtResource("2_skel")
default_mix = 0.1
""", encoding="utf-8")
    target = root / "dark_age" / "scenes" / "creature_visuals" / f"{scene}.tscn"
    target.write_text(spines.default_scene(scene, f"{base}/{enemy}_skel_data.tres", scale, idle, half_width), encoding="utf-8")


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    with tempfile.TemporaryDirectory() as temp:
        folder = Path(temp)
        picked = {scene: row for scene, row in ROSTER.items() if scene in sys.argv[1:]} or ROSTER
        extract({row[0] for row in picked.values()}, folder)
        for scene, (enemy, scale, idle, half_width) in picked.items():
            source = folder / enemy
            found = animations(source / f"{enemy}.skel")
            print(scene, enemy, sorted(p.name for p in source.iterdir()))
            for name, body in found.items():
                events = [(event["name"], round(event.get("time", 0), 2)) for event in body.get("events", [])]
                print(f"    {name:16} {length(body):.2f}s {events}")
            if idle not in found:
                raise SystemExit(f"{scene}: no animation {idle}")
            if "--inspect" not in sys.argv:
                publish(scene, enemy, scale, idle, half_width, source)


if __name__ == "__main__":
    main()
