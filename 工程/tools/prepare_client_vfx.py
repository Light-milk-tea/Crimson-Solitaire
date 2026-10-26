"""Build combat effect JSON and textures from the official client prefabs."""

import hashlib
import json
import struct
import sys
from pathlib import Path

from PIL import Image

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(TOOLS))
import lz4ak
import UnityPy
import UnityPy.helpers.CompressionHelper as compression
from UnityPy.enums.BundleFile import CompressionFlags

compression.DECOMPRESSION_MAP[CompressionFlags.LZHAM] = lz4ak.decompress_lz4ak

CLIENT = Path(r"C:\downloadapps\Hypergryph Launcher\games\Arknights\Arknights_Data\StreamingAssets\AB\Windows")
UNPACK = Path(r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟解包\battle\prefabs\effects")
OUT = Path(r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\傀影与猩红孤钻\工程\client_vfx")
MOD = "CrimsonSolitaire"

# Code name -> client prefab name. The bundle is resolved from the unpacked manifests.
ALIASES = {
    "enemy_cqbw_attack_01_hit": "cqbw_attack_01_hit_01",
    "enemy_cqbw_attack_01_trail": "cqbw_attack_01_trail_01",
}

EFFECTS = [
    "frostd_buff_01_range",
    "iced_attack_01_range",
    "iced_attack_01_trail",
    "common_hit_01",
    "lunmag_attack_01_hit",
    "lunmag_attack_01_trail",
    "lazerd_attack_01_hit",
    "lazerd_attack_01_trail",
    "enemy_uabone_attack_01_hit",
    "enemy_uabone_attack_01_trail",
    "enemy_uamord_attack_01_hit",
    "enemy_uamord_attack_01_start",
    "enemy_uamord_attack_01_trail",
    "enemy_ucommd_attack_01_hit",
    "enemy_ucommd_attack_01_start",
    "common_enemy_hit_01",
    "snslime_die_01_start",
    "icebrk_attack_01_hit",
    "icebrk_attack_01_start",
    "snmage_attack_01_hit",
    "snmage_attack_01_trail",
    "snmage_attack_01_start",
    "sotisp_attack_01_hit",
    "sotisp_attack_01_trail",
    "sotidm_attack_01_hit",
    "sotidm_skill_01_start",
    "common_magic_hit_01_m",
    "sotiwz_attack_01_start",
    "sotiwz_attack_02_start",
    "mocock_attack_01_hit",
    "mocock_attack_01_start",
    "mocock_attack_01_trail",
    "crowns_attack_01_hit",
    "bigbo_attack_01_hit",
    "bigbo_attack_01_start",
    "enemy_cqbw_attack_01_hit",
    "enemy_cqbw_attack_01_trail",
    "mortar_attack_01_hit",
    "mortar_attack_01_start",
    "mortar_attack_01_trail",
    "sotiab_birth_02_start",
]


def prefab_index() -> dict[str, Path]:
    found: dict[str, Path] = {}
    for manifest in UNPACK.rglob("_containers.txt"):
        bundle = CLIENT / "battle" / "prefabs" / "effects" / f"{manifest.parent.name}.ab"
        for line in manifest.read_text(encoding="utf-8").splitlines():
            name = line.rsplit("/", 1)[-1].removesuffix(".prefab")
            if "epoque" in name:
                continue
            found.setdefault(name, bundle)
    return found


def curve_json(curve) -> dict:
    state = int(getattr(curve, "minMaxState", 0) or 0)
    scalar = float(getattr(curve, "scalar", 0) or 0)
    minimum = float(getattr(curve, "minScalar", scalar) or 0)
    if state == 3:
        return {"m": 2, "a": minimum, "b": scalar, "s": scalar}
    return {"m": 0, "a": scalar, "s": scalar}


CAB_MAP = json.loads((TOOLS / "cab_map.json").read_text(encoding="utf-8"))


def read_ptr(pointer, cache: dict):
    if pointer is None or pointer.path_id == 0:
        return None
    file_id = pointer.m_FileID or 0
    if file_id:
        external = pointer.assetsfile.externals[file_id - 1]
        cab = str(external.path).replace("\\", "/").rsplit("/", 1)[-1]
        relative = CAB_MAP.get(cab)
        if relative is None:
            return None
        path = CLIENT / relative
        if path not in cache:
            cache[path] = UnityPy.load(str(path))
        for obj in cache[path].objects:
            if obj.path_id == pointer.path_id:
                return obj.read()
        return None
    return pointer.deref().read()


def component(game_object, type_name):
    for pair in game_object.m_Component:
        reader = pair.component.deref()
        if reader.type.name == type_name:
            return reader.read()
    return None


def walk(game_object):
    yield game_object
    transform = component(game_object, "Transform")
    if transform is None:
        return
    for child in transform.m_Children or []:
        child_transform = child.deref().read()
        yield from walk(child_transform.m_GameObject.deref().read())


def texture_env(material):
    saved = material.m_SavedProperties
    envs = getattr(saved, "m_TexEnvs", None) or []
    for item in envs:
        if isinstance(item, tuple):
            name, env = item
        else:
            name, env = item
        if name == "_MainTex":
            return env
    return envs[0][1] if envs else None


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


def save_texture(texture, textures: dict[str, Path]) -> str | None:
    name = texture.m_Name or f"tex_{texture.object_reader.path_id}"
    safe = name.replace("/", "_").replace(":", "_")
    if safe in textures:
        return safe
    image = texture.image
    if image is None:
        return None
    folder = OUT / "pack" / MOD / "ak" / "vfx" / "tex"
    folder.mkdir(parents=True, exist_ok=True)
    png_path = folder / f"{safe}.png"
    image.save(png_path)
    res_png = f"res://{MOD}/ak/vfx/tex/{safe}.png"
    digest = hashlib.md5(res_png.encode("utf-8")).hexdigest()
    ctex_name = f"{safe}.png-{digest}.ctex"
    res_ctex = f"res://{MOD}/_imported/{ctex_name}"
    write_ctex(png_path, OUT / "pack" / MOD / "_imported" / ctex_name)
    import_text = f"""[remap]

importer="texture"
type="CompressedTexture2D"
path="{res_ctex}"

[deps]

source_file="{res_png}"
dest_files=["{res_ctex}"]

[params]

compress/mode=0
mipmaps/generate=false
process/fix_alpha_border=true
"""
    png_path.with_suffix(".png.import").write_text(import_text, encoding="utf-8")
    textures[safe] = png_path
    return safe


def particle_node(game_object, textures: dict[str, Path], cache: dict) -> dict | None:
    particle = component(game_object, "ParticleSystem")
    renderer = component(game_object, "ParticleSystemRenderer")
    if particle is None or renderer is None or not renderer.m_Enabled:
        return None
    materials = renderer.m_Materials or []
    if not materials:
        return None
    material = read_ptr(materials[0], cache)
    if material is None:
        return None
    env = texture_env(material)
    if env is None or env.m_Texture is None or env.m_Texture.path_id == 0:
        return None
    texture = read_ptr(env.m_Texture, cache)
    texture_name = save_texture(texture, textures) if texture is not None else None
    if texture_name is None:
        return None
    bursts = []
    emission = particle.EmissionModule
    if emission.enabled:
        for burst in (emission.m_Bursts or [])[: emission.m_BurstCount or 0]:
            count = curve_json(burst.countCurve)
            if count["a"] > 0 or count.get("b", 0) > 0:
                bursts.append({"n": count})
    scale = env.m_Scale
    offset = env.m_Offset
    node = {
        "name": game_object.m_Name,
        "ps": {
            "duration": float(particle.lengthInSec or 0.2),
            "life": curve_json(particle.InitialModule.startLifetime),
            "speed": curve_json(particle.InitialModule.startSpeed),
            "size": curve_json(particle.InitialModule.startSize),
            "bursts": bursts,
            "rate": curve_json(emission.rateOverTime) if emission.enabled else {"a": 0},
            "render": {
                "enabled": True,
                "mode": int(renderer.m_RenderMode or 0),
                "mat": {
                    "tex": texture_name,
                    "blend": "add" if "add" in (material.m_Name or "") else "alpha",
                    "st": [float(scale.x), float(scale.y), float(offset.x), float(offset.y)],
                    "tint": [
                        float(particle.InitialModule.startColor.maxColor.r),
                        float(particle.InitialModule.startColor.maxColor.g),
                        float(particle.InitialModule.startColor.maxColor.b),
                        float(particle.InitialModule.startColor.maxColor.a),
                    ],
                },
            },
        },
    }
    return node


def build_effect(code_name: str, bundle: Path, prefab_name: str, cache: dict, textures: dict[str, Path]) -> int:
    if bundle not in cache:
        cache[bundle] = UnityPy.load(str(bundle))
    env = cache[bundle]
    root = None
    for path, pointer in env.container.items():
        if path.endswith("/" + prefab_name + ".prefab"):
            root = pointer.deref().read()
            break
    if root is None:
        raise FileNotFoundError(prefab_name)
    nodes = []
    for game_object in walk(root):
        node = particle_node(game_object, textures, cache)
        if node is not None:
            nodes.append(node)
    document = {"name": code_name, "nodes": nodes}
    destination = OUT / "pack" / MOD / "ak" / "vfx" / f"{code_name}.json"
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(json.dumps(document, ensure_ascii=False), encoding="utf-8")
    return len(nodes)


def main() -> None:
    if OUT.exists():
        for child in OUT.rglob("*"):
            if child.is_file():
                child.unlink()
    index = prefab_index()
    cache: dict = {}
    textures: dict[str, Path] = {}
    missing = []
    for code_name in EFFECTS:
        prefab_name = ALIASES.get(code_name, code_name)
        bundle = index.get(prefab_name)
        if bundle is None or not bundle.exists():
            missing.append(code_name)
            print("missing", code_name)
            continue
        count = build_effect(code_name, bundle, prefab_name, cache, textures)
        print(f"ok {code_name} particles {count}")
    print(f"effects {len(EFFECTS) - len(missing)} missing {len(missing)} textures {len(textures)}")


if __name__ == "__main__":
    main()
