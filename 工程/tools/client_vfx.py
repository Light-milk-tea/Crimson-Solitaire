"""从本机官方客户端提取战斗特效，写成游戏里播放用的 JSON 和贴图。

保留原特效的延迟、颜色渐变、大小曲线、序列图分格、发射方向和混合方式。
用法：
  python tools\\client_vfx.py index                 客户端更新后重建特效索引
  python tools\\client_vfx.py build                 按 effects.json 写出特效
  python tools\\client_vfx.py sheet 输出.png 名字…  离线预览，每行一个特效
"""

import hashlib
import json
import math
import random
import struct
import sys
from io import BytesIO
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(TOOLS))
import lz4ak
import UnityPy
import UnityPy.helpers.CompressionHelper as compression
from UnityPy.enums.BundleFile import CompressionFlags

compression.DECOMPRESSION_MAP[CompressionFlags.LZHAM] = lz4ak.decompress_lz4ak

CLIENT = Path(r"C:\downloadapps\Hypergryph Launcher\games\Arknights\Arknights_Data\StreamingAssets\AB\Windows")
EFFECT_DIR = CLIENT / "battle" / "prefabs" / "effects"
OUT = TOOLS.parent / "client_vfx"
MOD = "CrimsonSolitaire"
INDEX = TOOLS / "effect_index.json"
WANTED = TOOLS / "effects.json"
ADD_SHADER = 8628681890072029720
SAMPLES = 17
QUAD_MESH = 10210

CAB_MAP = json.loads((TOOLS / "cab_map.json").read_text(encoding="utf-8"))
_bundles: dict = {}
_cabs: dict = {}


def bundle(path: Path):
    if path not in _bundles:
        _bundles[path] = UnityPy.load(str(path))
    return _bundles[path]


def resolve(relative: str) -> Path | None:
    path = CLIENT / relative
    if path.exists():
        return path
    if not path.parent.exists():
        return None
    # 新客户端的文件名带哈希后缀。
    prefix = path.stem + "."
    return next((item for item in path.parent.iterdir() if item.name.startswith(prefix) and item.suffix == ".ab"), None)


def read_ptr(pointer):
    if pointer is None or pointer.path_id == 0:
        return None
    if not pointer.m_FileID:
        return pointer.deref().read()
    cab = str(pointer.assetsfile.externals[pointer.m_FileID - 1].path).replace("\\", "/").rsplit("/", 1)[-1]
    if cab not in _cabs:
        relative = CAB_MAP.get(cab)
        path = resolve(relative) if relative else None
        _cabs[cab] = {obj.path_id: obj for obj in bundle(path).objects} if path else {}
    obj = _cabs[cab].get(pointer.path_id)
    return obj.read() if obj else None


def component(game_object, kind):
    for pair in game_object.m_Component:
        reader = pair.component.deref()
        if reader.type.name == kind:
            return reader.read()
    return None


def quat_mul(a, b):
    ax, ay, az, aw = a
    bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)


def quat_rotate(q, v):
    x, y, z, w = q
    vx, vy, vz = v
    tx, ty, tz = 2 * (y * vz - z * vy), 2 * (z * vx - x * vz), 2 * (x * vy - y * vx)
    return (vx + w * tx + y * tz - z * ty, vy + w * ty + z * tx - x * tz, vz + w * tz + x * ty - y * tx)


def walk(game_object, pos=(0.0, 0.0, 0.0), rot=(0.0, 0.0, 0.0, 1.0), scale=(1.0, 1.0, 1.0), top=True):
    transform = component(game_object, "Transform")
    if transform is None or not game_object.m_IsActive:
        return
    if not top:
        p, r, s = transform.m_LocalPosition, transform.m_LocalRotation, transform.m_LocalScale
        moved = quat_rotate(rot, (p.x * scale[0], p.y * scale[1], p.z * scale[2]))
        pos = tuple(a + b for a, b in zip(pos, moved))
        rot = quat_mul(rot, (r.x, r.y, r.z, r.w))
        scale = (scale[0] * s.x, scale[1] * s.y, scale[2] * s.z)
    yield game_object, pos, rot, scale
    for child in transform.m_Children or []:
        yield from walk(child.deref().read().m_GameObject.deref().read(), pos, rot, scale, False)


def hermite(keys, t):
    if not keys:
        return 1.0
    if t <= keys[0].time:
        return keys[0].value
    for a, b in zip(keys, keys[1:]):
        if t <= b.time:
            span = b.time - a.time
            if span <= 0:
                return b.value
            u = (t - a.time) / span
            out, into = a.outSlope, b.inSlope
            if not (math.isfinite(out) and math.isfinite(into)):
                return a.value
            return ((2 * u**3 - 3 * u**2 + 1) * a.value + (u**3 - 2 * u**2 + u) * span * out
                    + (-2 * u**3 + 3 * u**2) * b.value + (u**3 - u**2) * span * into)
    return keys[-1].value


def span_of(curve):
    """随机区间；曲线只取起点。"""
    state = curve.minMaxState
    if state == 3:
        return sorted((float(curve.minScalar), float(curve.scalar)))
    if state in (1, 2):
        value = hermite(curve.maxCurve.m_Curve, 0.0) * curve.scalar
        return [value, value]
    return [float(curve.scalar)] * 2


def samples_of(curve):
    if curve.minMaxState in (1, 2):
        return [round(hermite(curve.maxCurve.m_Curve, i / (SAMPLES - 1)) * curve.scalar, 4) for i in range(SAMPLES)]
    return [round(float(curve.scalar), 4)] * SAMPLES


def gradient_at(gradient, t):
    colors = [(getattr(gradient, f"ctime{i}") / 65535, getattr(gradient, f"key{i}")) for i in range(gradient.m_NumColorKeys)]
    alphas = [(getattr(gradient, f"atime{i}") / 65535, getattr(gradient, f"key{i}")) for i in range(gradient.m_NumAlphaKeys)]

    def lerp(keys, channel):
        if not keys:
            return 1.0
        if t <= keys[0][0]:
            return getattr(keys[0][1], channel)
        for (ta, ka), (tb, kb) in zip(keys, keys[1:]):
            if t <= tb:
                u = 0 if tb <= ta else (t - ta) / (tb - ta)
                return getattr(ka, channel) * (1 - u) + getattr(kb, channel) * u
        return getattr(keys[-1][1], channel)

    return [round(lerp(colors, c), 3) for c in "rgb"] + [round(lerp(alphas, "a"), 3)]


def rgba(color):
    return [round(float(getattr(color, c)), 3) for c in "rgba"]


def start_colors(color):
    state = color.minMaxState
    if state == 1:
        return [gradient_at(color.maxGradient, 0)] * 2
    if state == 3:
        return [gradient_at(color.minGradient, 0), gradient_at(color.maxGradient, 0)]
    if state == 4:
        return [gradient_at(color.maxGradient, i / 7) for i in range(8)]
    return [rgba(color.minColor) if state == 2 else rgba(color.maxColor), rgba(color.maxColor)]


def write_ctex(image: Image.Image, path: Path) -> None:
    width, height = image.size
    buffer = BytesIO()
    image.save(buffer, "WEBP", lossless=True, quality=100)
    payload = buffer.getvalue()
    header = struct.pack("<4sIIIIIII", b"GST2", 1, width, height, 0x0D000000, 0xFFFFFFFF, 0, 0) + struct.pack("<I", 0)
    body = struct.pack("<IHHII", 2, width, height, 0, 5) + struct.pack("<I", len(payload)) + payload
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(header + body)


IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"
path="{ctex}"

[deps]

source_file="{png}"
dest_files=["{ctex}"]

[params]

compress/mode=0
mipmaps/generate=false
process/fix_alpha_border=true
"""


def save_texture(name: str, image: Image.Image) -> None:
    folder = OUT / "pack" / MOD / "ak" / "vfx" / "tex"
    folder.mkdir(parents=True, exist_ok=True)
    image.save(folder / f"{name}.png")
    res_png = f"res://{MOD}/ak/vfx/tex/{name}.png"
    ctex = f"{name}.png-{hashlib.md5(res_png.encode()).hexdigest()}.ctex"
    write_ctex(image, OUT / "pack" / MOD / "_imported" / ctex)
    (folder / f"{name}.png.import").write_text(IMPORT.format(ctex=f"res://{MOD}/_imported/{ctex}", png=res_png), encoding="utf-8")


def layer(game_object, pos, rot, scale, textures) -> dict | None:
    particle = component(game_object, "ParticleSystem")
    renderer = component(game_object, "ParticleSystemRenderer")
    if particle is None or renderer is None or not renderer.m_Enabled or not renderer.m_Materials:
        return None
    mode = int(renderer.m_RenderMode)
    if mode == 5 or (mode == 4 and renderer.m_Mesh and renderer.m_Mesh.path_id != QUAD_MESH):
        return None
    material = read_ptr(renderer.m_Materials[0])
    if material is None:
        return None
    saved = material.m_SavedProperties
    env = dict(saved.m_TexEnvs).get("_MainTex")
    if env is None or env.m_Texture.path_id == 0:
        return None
    texture = read_ptr(env.m_Texture)
    if texture is None:
        return None
    emission = particle.EmissionModule
    if not emission.enabled:
        return None
    bursts = [{"t": round(float(burst.time), 3), "n": span_of(burst.countCurve)} for burst in (emission.m_Bursts or [])[: emission.m_BurstCount or 0]]
    rate = span_of(emission.rateOverTime)[1]
    if not bursts and rate <= 0:
        return None
    name = texture.m_Name.replace("/", "_").replace(":", "_").replace("#", "_")
    textures[name] = texture
    initial, shape, uv, clamp = particle.InitialModule, particle.ShapeModule, particle.UVModule, particle.ClampVelocityModule
    size = (abs(scale[0]) + abs(scale[1])) / 2 if particle.scalingMode == 0 else 1.0
    if particle.scalingMode == 1:
        local = component(game_object, "Transform").m_LocalScale
        size = (abs(local.x) + abs(local.y)) / 2
    axis = quat_rotate(rot, (0, 0, 1))
    tint = rgba(dict(saved.m_Colors).get("_TintColor")) if "_TintColor" in dict(saved.m_Colors) else [1, 1, 1, 1]
    result = {
        "name": game_object.m_Name,
        "order": int(renderer.m_SortingOrder),
        "tex": name,
        # star_08 是带光边的黑圆，按普通混合会盖住角色，只取光边。
        "add": material.m_Shader.path_id == ADD_SHADER or name == "star_08",
        "st": [round(float(v), 4) for v in (env.m_Scale.x, env.m_Scale.y, env.m_Offset.x, env.m_Offset.y)],
        "tint": tint,
        "pos": [round(pos[0], 3), round(pos[1], 3)],
        "axis": [round(v, 3) for v in axis],
        "stretch": round(abs(float(renderer.m_LengthScale)), 3) if mode == 1 else 0,
        "delay": span_of(particle.startDelay),
        "duration": round(float(particle.lengthInSec), 3),
        "life": span_of(initial.startLifetime),
        "speed": [round(v * size, 3) for v in span_of(initial.startSpeed)],
        "size": [round(v * size, 3) for v in span_of(initial.startSize)],
        "rot": [round(v, 3) for v in span_of(initial.startRotation)],
        "color": start_colors(initial.startColor),
        "bursts": bursts,
        "rate": round(rate, 2),
        "shape": {"type": int(shape.type) if shape.enabled else -1, "radius": round(float(shape.radius.value) * size, 3), "angle": round(float(shape.angle), 1)},
    }
    if particle.ColorModule.enabled:
        gradient = particle.ColorModule.gradient
        if gradient.minMaxState in (1, 3):
            result["fade"] = [gradient_at(gradient.maxGradient, i / (SAMPLES - 1)) for i in range(SAMPLES)]
    if particle.SizeModule.enabled:
        result["grow"] = samples_of(particle.SizeModule.curve)
    if particle.RotationModule.enabled:
        result["spin"] = [round(v, 3) for v in span_of(particle.RotationModule.curve)]
    if clamp.enabled and clamp.dampen > 0:
        result["drag"] = [round(float(clamp.magnitude.scalar), 3), round(float(clamp.dampen), 3)]
    if uv.enabled and (uv.tilesX > 1 or uv.tilesY > 1):
        cells = uv.tilesX * uv.tilesY if uv.animationType == 0 else uv.tilesX
        result["sheet"] = {"x": uv.tilesX, "y": uv.tilesY, "row": -1 if uv.animationType == 0 else (int(uv.rowIndex) if uv.rowMode == 0 else -2),
                           "start": span_of(uv.startFrame), "frames": samples_of(uv.frameOverTime), "range": uv.frameOverTime.minMaxState, "cycles": float(uv.cycles), "cells": cells}
        if uv.frameOverTime.minMaxState == 3:
            result["sheet"]["pick"] = span_of(uv.frameOverTime)
    return result


def extract(prefab: str, textures: dict, trim: float = 0.0, scale: float = 1.0) -> dict:
    index = json.loads(INDEX.read_text(encoding="utf-8"))
    env = bundle(EFFECT_DIR / index[prefab])
    root = next(p.deref().read() for key, p in env.container.items() if key.endswith("/" + prefab + ".prefab"))
    layers = [item for args in walk(root) if (item := layer(*args, textures)) is not None]
    layers.sort(key=lambda item: item["order"])
    if trim:
        # 有的命中特效前面留了弹道时间，只保留真正炸开的部分。
        layers = [item for item in layers if max(item["delay"]) + max([b["t"] for b in item["bursts"]] or [0]) + max(item["life"]) > trim + 0.05]
        for item in layers:
            item["delay"] = [round(max(0.0, value - trim), 3) for value in item["delay"]]
    if scale != 1:
        for item in layers:
            for key in ("size", "speed", "pos"):
                item[key] = [round(value * scale, 3) for value in item[key]]
            item["shape"]["radius"] = round(item["shape"]["radius"] * scale, 3)
    return {"name": prefab, "layers": layers}


# ---- 预览（与 Vfx/SolitaireFx.cs 的算法一致） ----

def at(table, t):
    x = min(max(t, 0), 1) * (len(table) - 1)
    i = min(int(x), len(table) - 2)
    u = x - i
    a, b = table[i], table[i + 1]
    return [p * (1 - u) + q * u for p, q in zip(a, b)] if isinstance(a, list) else a * (1 - u) + b * u


def births(item, rng):
    found = []
    delay = rng.uniform(*item["delay"])
    for burst in item["bursts"]:
        found += [delay + burst["t"]] * min(24, round(rng.uniform(*burst["n"])))
    window = min(item["duration"], 0.5)
    count = min(16, round(item["rate"] * window))
    return found + [delay + window * i / max(1, count) for i in range(count)]


def particles(document, rng):
    for item in document["layers"]:
        for born in births(item, rng):
            shape = item["shape"]
            spread = math.pi if shape["type"] in (0, 1, 2, 3) else math.radians(min(90, shape["angle"])) if shape["type"] in (4, 7, 8, 9) else 0
            theta, phi = spread * math.sqrt(rng.random()), rng.uniform(0, math.tau)
            axis = item["axis"]
            side = (-axis[1], axis[0], 0.0) if abs(axis[2]) < 0.99 else (1.0, 0.0, 0.0)
            norm = math.sqrt(sum(v * v for v in side)) or 1
            side = [v / norm for v in side]
            up = (axis[1] * side[2] - axis[2] * side[1], axis[2] * side[0] - axis[0] * side[2], axis[0] * side[1] - axis[1] * side[0])
            d = [axis[i] * math.cos(theta) + (side[i] * math.cos(phi) + up[i] * math.sin(phi)) * math.sin(theta) for i in range(3)]
            r = shape["radius"] * math.sqrt(rng.random())
            start = [item["pos"][i] + (side[i] * math.cos(phi) + up[i] * math.sin(phi)) * r for i in range(2)] if shape["type"] >= 0 else list(item["pos"])
            mix = rng.random()
            colors = item["color"]
            color = [a * (1 - mix) + b * mix for a, b in zip(colors[0], colors[1])] if len(colors) == 2 else colors[int(mix * len(colors)) % len(colors)]
            yield {"item": item, "born": born, "life": max(0.02, rng.uniform(*item["life"])), "size": rng.uniform(*item["size"]), "rot": rng.uniform(*item["rot"]),
                   "spin": rng.uniform(*item["spin"]) if "spin" in item else 0, "speed": rng.uniform(*item["speed"]), "dir": d, "start": start, "color": color, "pick": rng.random()}


def travel(p, age):
    speed = p["speed"]
    drag = p["item"].get("drag")
    if not drag or abs(speed) <= drag[0]:
        return speed * age
    limit = math.copysign(drag[0], speed)
    k = -30 * math.log(max(0.001, 1 - min(0.99, drag[1])))
    return limit * age + (speed - limit) * (1 - math.exp(-k * age)) / k


def cell(item, p, u):
    sheet = item.get("sheet")
    if not sheet:
        return None
    base = sheet["start"][0] + (sheet["start"][1] - sheet["start"][0]) * p["pick"]
    frame = sheet["pick"][0] + (sheet["pick"][1] - sheet["pick"][0]) * p["pick"] if "pick" in sheet else at(sheet["frames"], u)
    n = int((base + frame * sheet["cycles"]) * sheet["cells"] % sheet["cells"])
    if sheet["row"] == -1:
        return n % sheet["x"], n // sheet["x"]
    return n, (int(p["pick"] * sheet["y"]) % sheet["y"] if sheet["row"] == -2 else sheet["row"])


def render(document, textures, seconds, size=230, unit=80, seed=3):
    canvas = np.zeros((size, size, 3), np.float32)
    canvas[:] = (0.16, 0.14, 0.2)
    for p in particles(document, random.Random(seed)):
        age = seconds - p["born"]
        if age < 0 or age > p["life"]:
            continue
        item, u = p["item"], age / p["life"]
        pixels = p["size"] * unit * (at(item["grow"], u) if "grow" in item else 1)
        if pixels < 1:
            continue
        pixels = min(pixels, unit * 5)
        color = [a * b for a, b in zip(p["color"], item["tint"])]
        if "fade" in item:
            color = [a * b for a, b in zip(color, at(item["fade"], u))]
        image = textures[item["tex"]]
        where = cell(item, p, u)
        if where:
            w, h = image.width / item["sheet"]["x"], image.height / item["sheet"]["y"]
            image = image.crop((int(where[0] * w), int(where[1] * h), int((where[0] + 1) * w), int((where[1] + 1) * h)))
        length = pixels * (item["stretch"] or 1)
        image = image.resize((max(1, int(length)), max(1, int(pixels))))
        angle = math.atan2(-p["dir"][1], p["dir"][0]) if item["stretch"] else p["rot"] + p["spin"] * age
        image = image.rotate(-math.degrees(angle), expand=True)
        distance = travel(p, age)
        x = size / 2 + (p["start"][0] + p["dir"][0] * distance) * unit - image.width / 2
        y = size / 2 - (p["start"][1] + p["dir"][1] * distance) * unit - image.height / 2
        layer_image = Image.new("RGBA", (size, size))
        layer_image.paste(image, (int(x), int(y)))
        data = np.asarray(layer_image, np.float32) / 255
        alpha = np.clip(data[..., 3:] * color[3], 0, 1)
        rgb = data[..., :3] * np.array(color[:3], np.float32)
        canvas = canvas + rgb * alpha if item["add"] else canvas * (1 - alpha) + rgb * alpha
    return Image.fromarray((np.clip(canvas, 0, 1) * 255).astype(np.uint8))


TIMES = (0.04, 0.1, 0.18, 0.3, 0.5, 0.8)


def sheet(path, names):
    size = 170
    board = Image.new("RGB", (size * len(TIMES) * 2, size * math.ceil(len(names) / 2)))
    pen = ImageDraw.Draw(board)
    for row, name in enumerate(names):
        found: dict = {}
        try:
            document = extract(name, found)
        except Exception as error:
            print("失败", name, repr(error))
            continue
        images = {key: value.image.convert("RGBA") for key, value in found.items()}
        x0, y0 = (row % 2) * size * len(TIMES), row // 2 * size
        for column, seconds in enumerate(TIMES):
            board.paste(render(document, images, seconds, size, 60), (x0 + column * size, y0))
        pen.text((x0 + 4, y0 + 4), f"{name} [{len(document['layers'])}]", fill="yellow")
    board.save(path)


def build():
    names = json.loads(WANTED.read_text(encoding="utf-8"))
    if (OUT / "pack").exists():
        for child in (OUT / "pack").rglob("*"):
            if child.is_file():
                child.unlink()
    textures: dict = {}
    folder = OUT / "pack" / MOD / "ak" / "vfx"
    folder.mkdir(parents=True, exist_ok=True)
    for name, options in names.items():
        document = extract(name, textures, **options)
        if not document["layers"]:
            raise SystemExit(f"{name} 没有可用的粒子层")
        (folder / f"{name}.json").write_text(json.dumps(document, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    for key, texture in textures.items():
        save_texture(key, texture.image.convert("RGBA"))
    print(f"特效 {len(names)}，贴图 {len(textures)}")


def rebuild_index():
    found: dict = {}
    for path in sorted(EFFECT_DIR.glob("*.ab")):
        for key in UnityPy.load(str(path)).container.keys():
            if key.endswith(".prefab"):
                found.setdefault(key.rsplit("/", 1)[-1][:-7], path.name)
    INDEX.write_text(json.dumps(found, indent=0, sort_keys=True), encoding="utf-8")
    print(len(found))


if __name__ == "__main__":
    command = sys.argv[1]
    if command == "build":
        build()
    elif command == "index":
        rebuild_index()
    else:
        sheet(sys.argv[2], sys.argv[3:])
