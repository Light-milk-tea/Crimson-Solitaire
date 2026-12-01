"""Pack CrimsonSolitaire.pck from unpacked Reunion assets plus our localization."""

import hashlib
import json
import os
import re
import struct

SRC = r"C:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟整合运动\ArknightsActs.pck"
ROOT = r"C:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\傀影与猩红孤钻\工程"
OUT = r"C:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\傀影与猩红孤钻\mod\CrimsonSolitaire.pck"

ENEMY_IDS = [
    "enemy_1006_shield",
    "enemy_1007_slime_2",
    "enemy_1007_slime",
    "enemy_1001_bigbo",
    "enemy_1002_nsabr",
    "enemy_1028_mocock",
    "enemy_1029_shdsbr",
    "enemy_1078_sotisc",
    "enemy_1077_sotihd",
    "enemy_1079_sotisp",
    "enemy_1080_sotidp",
    "enemy_1081_sotisd",
    "enemy_1082_soticn",
    "enemy_1083_sotiab",
    "enemy_1084_sotidm",
    "enemy_1085_sotiwz",
    "enemy_1009_lurker",
    "enemy_1067_snslime",
    "enemy_1042_frostd",
    "enemy_1070_iced",
    "enemy_1069_icebrk",
    "enemy_1064_snsbr",
    "enemy_1065_snwolf",
    "enemy_1066_snbow",
    "enemy_1068_snmage",
    "enemy_1109_uabone",
    "enemy_1110_uamord",
    "enemy_1111_ucommd",
    "enemy_1038_lunmag",
    "enemy_1041_lazerd",
    "enemy_1502_crowns",
    "enemy_1504_cqbw",
]

SCENE_PATHS = {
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
}

UI_NAMES = [
    "c4.png",
    "riot_gear_power.png",
    "vanish_power.png",
    "second_reload_power.png",
    "concealed_power.png",
    "engage_power.png",
    "shield_screen_power.png",
    "originium_arts_power.png",
    "reunion_ice_burst_power.png",
    "reunion_icebreak_power.png",
    "reunion_patriot_armor_power.png",
    "armor_tear_power.png",
    "frozen.png",
    "big_bob_boss.png",
    "big_bob_boss_outline.png",
    "w_boss.png",
    "w_boss_outline.png",
    "big_bob_boss_icon.png",
    "big_bob_boss_icon_outline.png",
    "w_boss_icon.png",
    "w_boss_icon_outline.png",
    "originium_crystal.png",
    "vengeance_power.png",
]

SFX = [
    "b_enemy_dead_n",
    "e_imp_general_w",
    "e_skill_buff",
    "e_imp_sword_n",
    "e_imp_katar_n",
    "e_imp_magic_m",
    "e_imp_grenade_n",
    "e_imp_saw_n",
    "e_atk_saw_n_1",
    "e_skill_wcountdown",
    "e_skill_wc4explo",
    "e_atk_arrow_n",
    "e_imp_arrow_n",
    "e_imp_general_n",
    "e_atk_gopro_1",
    "e_imp_blunt_n",
    "e_atk_mortar_n",
    "e_imp_mortar_n",
    "e_char_paratrooper",
    "e_atk_magic_n",
    "e_skill_bslimeexplo_n",
    "e_imp_sword_h",
    "e_aoe_frost",
]

UNPACK_AUDIO = r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟解包\audio"

MUSIC = [  # 由 make_music.py 生成，都是“前奏 + 循环段”
    "m_sys_rglk1phantomcastle_loop",
    "m_sys_rglk1secretstage_loop",
    "m_sys_rglk1shop_loop",
    "m_sys_rglk0suspective_loop",
    "m_bat_rglk1normal1_loop",
    "m_bat_rglk1normal2_loop",
    "m_bat_rglk1phantomcastle_loop",
    "m_bat_rglk1csghost_loop",
    "m_bat_cswrtr_loop",
]


def read_pack(path):
    with open(path, "rb") as handle:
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
            handle.read(16)
            handle.read(4)
            entries.append((name, file_base + offset, size))
    return entries


def matches_enemy(path):
    for enemy_id in ENEMY_IDS:
        index = path.find(enemy_id)
        if index < 0:
            continue
        end = index + len(enemy_id)
        if end < len(path) and path[end] == "_" and end + 1 < len(path) and path[end + 1].isdigit():
            continue
        return True
    return False


def matches_ui(path):
    base = os.path.basename(path)
    return any(base.startswith(name) for name in UI_NAMES)


def matches_sfx(path):
    base = os.path.basename(path)
    return any(base.startswith(clip + ".ogg") for clip in SFX)


CLIENT_VFX = os.path.join(ROOT, "client_vfx", "pack")


def add_client_vfx(files):
    if not os.path.isdir(CLIENT_VFX):
        return
    have = {path for path, _ in files}
    for directory, _, names in os.walk(CLIENT_VFX):
        for name in names:
            full = os.path.join(directory, name)
            relative = os.path.relpath(full, CLIENT_VFX).replace("\\", "/")
            if relative in have:
                continue
            with open(full, "rb") as handle:
                files.append((relative, handle.read()))
            have.add(relative)


def add_client_sfx(files):
    index = {}
    for directory, _, names in os.walk(UNPACK_AUDIO):
        for name in names:
            if name.endswith(".wav") and name[:-4] in SFX and name[:-4] not in index:
                index[name[:-4]] = os.path.join(directory, name)
    have = {path for path, _ in files}
    for clip in SFX:
        source = index.get(clip)
        if source is None:
            print("missing client sfx", clip)
            continue
        target = f"CrimsonSolitaire/ak/sfx/{clip}.wav"
        if target in have:
            continue
        with open(source, "rb") as handle:
            files.append((target, handle.read()))
        have.add(target)


def add_client_music(files):
    index = {}
    for directory, _, names in os.walk(UNPACK_AUDIO):
        for name in names:
            if name.endswith(".wav") and name[:-4] in MUSIC and name[:-4] not in index:
                index[name[:-4]] = os.path.join(directory, name)
    have = {path for path, _ in files}
    for clip in MUSIC:
        source = index.get(clip)
        if source is None:
            print("missing client music", clip)
            continue
        target = f"CrimsonSolitaire/ak/music/{clip}.wav"
        if target in have:
            continue
        with open(source, "rb") as handle:
            files.append((target, handle.read()))
        have.add(target)


def want(path):
    if path in SCENE_PATHS:
        return True
    if path.startswith("ArknightsActs/") and (matches_enemy(path) or matches_ui(path)):
        return True
    if path.startswith(".godot/imported/") and (matches_enemy(path) or matches_ui(path) or matches_sfx(path)):
        return True
    if path.startswith("ArknightsActs/ak/sfx/") and matches_sfx(path):
        return True
    return False


def retarget(path):
    if path.startswith(".godot/imported/"):
        return "CrimsonSolitaire/_imported/" + os.path.basename(path)
    if path.startswith("ArknightsActs/"):
        return "CrimsonSolitaire/" + path[len("ArknightsActs/") :]
    raise ValueError(path)


def rewrite(data):
    text_markers = (b"res://", b"[remap]", b"[gd_scene", b"[gd_resource", b"source_path")
    if not any(marker in data for marker in text_markers):
        return data
    try:
        text = data.decode("utf-8")
    except UnicodeDecodeError:
        return data
    text = text.replace("res://ArknightsActs/", "res://CrimsonSolitaire/")
    text = text.replace("res://.godot/imported/", "res://CrimsonSolitaire/_imported/")
    # Keep resource ids local to this mod. The source pack shares these with another mod.
    lines = [line for line in text.splitlines(keepends=True) if not line.startswith('uid="uid://')]
    return "".join(lines).encode("utf-8")


PRESENTATION_PREFIXES = (
    "ArknightsActs/dark_age/scenes/backgrounds/dark_age_act/",
    "ArknightsActs/dark_age/scenes/backgrounds/big_bob_boss/",
    "ArknightsActs/dark_age/scenes/backgrounds/w_boss/",
    "ArknightsActs/chernobog/scenes/backgrounds/reunion_frost_nova_boss/",
    "ArknightsActs/chernobog/scenes/backgrounds/reunion_mudrock_boss/",
    "ArknightsActs/chernobog/scenes/backgrounds/reunion_patriot_boss/",
    "ArknightsActs/roaring_flare/scenes/backgrounds/mephisto_boss/",
    "ArknightsActs/roaring_flare/scenes/backgrounds/talulah_boss/",
    "ArknightsActs/roaring_flare/scenes/backgrounds/emperors_blade_boss/",
    "ArknightsActs/dark_age/scenes/rest_site/",
    "ArknightsActs/dark_age/images/act/",
    "ArknightsActs/dark_age/images/boss/",
    "ArknightsActs/dark_age/images/map/",
    "ArknightsActs/dark_age/images/rest_site/",
    "ArknightsActs/chernobog/scenes/backgrounds/chernobog_act/",
    "ArknightsActs/chernobog/scenes/rest_site/",
    "ArknightsActs/chernobog/images/rooms/chernobog_act/",
    "ArknightsActs/chernobog/images/map/",
    "ArknightsActs/chernobog/images/rest_site/",
)


def add_presentation(entries, handle, files):
    """Copy the Reunion act scenes that match the enemies we already ship."""
    by_path = {path: (offset, size) for path, offset, size in entries}
    have = {path for path, _ in files}
    queue = [path for path in by_path if path.startswith(PRESENTATION_PREFIXES)]
    seen = set()
    while queue:
        path = queue.pop()
        if path in seen:
            continue
        seen.add(path)
        found = by_path.get(path)
        if found is None:
            if path.endswith(".png") and (path + ".import") in by_path:
                queue.append(path + ".import")
            else:
                print("missing presentation", path)
            continue
        offset, size = found
        handle.seek(offset)
        data = handle.read(size)
        target = retarget(path)
        if target not in have:
            files.append((target, rewrite(data)))
            have.add(target)
        if not any(path.endswith(suffix) for suffix in (".tscn", ".tres", ".import", ".json")):
            continue
        try:
            text = data.decode("utf-8")
        except UnicodeDecodeError:
            continue
        for ref in re.findall(r"res://([^\"\]\s]+)", text):
            ref = ref.split("::", 1)[0]
            if ref.startswith("ArknightsActs/") or ref.startswith(".godot/imported/"):
                queue.append(ref)
            if ref.endswith(".png"):
                queue.append(ref + ".import")


def add_localization(files):
    loc_root = os.path.join(ROOT, "localization")
    for language in os.listdir(loc_root):
        folder = os.path.join(loc_root, language)
        if not os.path.isdir(folder):
            continue
        for name in os.listdir(folder):
            if not name.endswith(".json"):
                continue
            with open(os.path.join(folder, name), "rb") as handle:
                files.append((f"CrimsonSolitaire/localization/{language}/{name}", handle.read()))


def pack(files, out_path):
    alignment = 32
    header_len = 104
    file_base = (header_len + alignment - 1) // alignment * alignment
    blob = bytearray(file_base)
    records = []
    for path, data in files:
        while len(blob) % alignment:
            blob.append(0)
        offset = len(blob) - file_base
        blob.extend(data)
        records.append((path, offset, len(data), hashlib.md5(data).digest()))
    while len(blob) % alignment:
        blob.append(0)
    directory_offset = len(blob)
    directory = bytearray(struct.pack("<I", len(records)))
    for path, offset, size, digest in records:
        raw = path.encode("utf-8")
        pad = (4 - (len(raw) % 4)) % 4
        raw += b"\x00" * pad
        directory += struct.pack("<I", len(raw))
        directory += raw
        directory += struct.pack("<QQ", offset, size)
        directory += digest
        directory += struct.pack("<I", 0)
    blob.extend(directory)
    blob[0:4] = b"GDPC"
    struct.pack_into("<IIII", blob, 4, 3, 4, 5, 1)
    struct.pack_into("<I", blob, 20, 2)
    struct.pack_into("<Q", blob, 24, file_base)
    struct.pack_into("<Q", blob, 32, directory_offset)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "wb") as handle:
        handle.write(blob)
    return len(records), len(blob)


def replaced_enemy_asset(path, enemy_ids):
    base = os.path.basename(path)
    for enemy_id in enemy_ids:
        if not base.startswith(enemy_id):
            continue
        rest = base[len(enemy_id) :]
        if rest.startswith(".") or rest.startswith("_skel") or rest.startswith("_atlas"):
            return True
    return False


def add_client_spines(files):
    pack_root = os.path.join(ROOT, "client_spines", "pack")
    if not os.path.isdir(pack_root):
        return
    index = {path: i for i, (path, _) in enumerate(files)}
    for directory, _, names in os.walk(pack_root):
        for name in names:
            full = os.path.join(directory, name)
            relative = os.path.relpath(full, pack_root).replace("\\", "/")
            with open(full, "rb") as handle:
                data = handle.read()
            if relative in index:
                files[index[relative]] = (relative, data)
            else:
                index[relative] = len(files)
                files.append((relative, data))


def main():
    entries = read_pack(SRC)
    files = []
    needed_imported = set()
    manifest_path = os.path.join(ROOT, "client_spines", "replaced.json")
    enemy_ids = set()
    if os.path.exists(manifest_path):
        with open(manifest_path, encoding="utf-8") as handle:
            enemy_ids = {item["enemy"] for item in json.load(handle)["enemies"]}
    with open(SRC, "rb") as handle:
        for path, offset, size in entries:
            if not want(path) or replaced_enemy_asset(path, enemy_ids) or matches_sfx(path):
                continue
            if path.startswith("ArknightsActs/"):
                override = os.path.join(ROOT, "client_spines", "pack", retarget(path).replace("/", os.sep))
                if os.path.exists(override):
                    continue
            handle.seek(offset)
            data = handle.read(size)
            if path.endswith(".import") or path.endswith(".tres") or path.endswith(".tscn"):
                text = data.decode("utf-8", "replace")
                needed_imported.update(re.findall(r"res://\.godot/imported/([^\"\]]+)", text))
            files.append((retarget(path), rewrite(data)))
        have = {path for path, _ in files}
        by_name = {os.path.basename(path): (path, offset, size) for path, offset, size in entries if path.startswith(".godot/imported/")}
        for name in sorted(needed_imported):
            found = by_name.get(name)
            if found is None:
                continue
            source, offset, size = found
            target = retarget(source)
            if target in have:
                continue
            handle.seek(offset)
            files.append((target, handle.read(size)))
            have.add(target)
        add_presentation(entries, handle, files)
    add_client_spines(files)
    add_client_sfx(files)
    add_client_music(files)
    add_client_vfx(files)
    add_localization(files)
    names = sorted(path for path, _ in files)
    print(f"files {len(names)}")
    for path in names:
        if path.endswith(".tscn") or path.endswith(".json") or "sfx" in path and path.endswith(".ogg"):
            print(" ", path)
    count, size = pack(files, OUT)
    print("packed", count, size, OUT)


if __name__ == "__main__":
    main()
