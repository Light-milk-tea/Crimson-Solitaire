"""Draw a Spine 3.8 skeleton's setup pose from the unpacked atlas.

Map icons need a whole character. Atlas regions are fragments, and stretching
one fragment to 352 pixels is what made the boss portraits look soft.
"""

import math
import struct
from pathlib import Path

import numpy as np
from PIL import Image

DEG = math.pi / 180


class Reader:
    def __init__(self, data: bytes) -> None:
        self.data = data
        self.pos = 0
        self.strings: list[str | None] = []

    def u8(self) -> int:
        value = self.data[self.pos]
        self.pos += 1
        return value

    def boolean(self) -> bool:
        return self.u8() != 0

    def byte(self) -> int:
        value = self.u8()
        return value - 256 if value > 127 else value

    def int32(self) -> int:
        value = struct.unpack_from(">i", self.data, self.pos)[0]
        self.pos += 4
        return value

    def float(self) -> float:
        value = struct.unpack_from(">f", self.data, self.pos)[0]
        self.pos += 4
        return value

    def short(self) -> int:
        value = struct.unpack_from(">h", self.data, self.pos)[0]
        self.pos += 2
        return value

    def varint(self, positive: bool = True) -> int:
        b = self.u8()
        result = b & 0x7F
        if b & 0x80:
            b = self.u8()
            result |= (b & 0x7F) << 7
            if b & 0x80:
                b = self.u8()
                result |= (b & 0x7F) << 14
                if b & 0x80:
                    b = self.u8()
                    result |= (b & 0x7F) << 21
                    if b & 0x80:
                        b = self.u8()
                        result |= (b & 0x7F) << 28
        if positive:
            return result
        return (result >> 1) ^ -(result & 1)

    def string(self) -> str | None:
        count = self.varint()
        if count == 0:
            return None
        if count == 1:
            return ""
        raw = self.data[self.pos : self.pos + count - 1]
        self.pos += count - 1
        return raw.decode("utf-8")

    def ref(self) -> str | None:
        index = self.varint()
        return None if index == 0 else self.strings[index - 1]


def _skip_constraints(reader: Reader) -> None:
    for _ in range(reader.varint()):
        reader.string()
        reader.varint()
        reader.boolean()
        for _bone in range(reader.varint()):
            reader.varint()
        reader.varint()
        reader.float()
        reader.float()
        reader.byte()
        reader.boolean()
        reader.boolean()
        reader.boolean()
    for _ in range(reader.varint()):
        reader.string()
        reader.varint()
        reader.boolean()
        for _bone in range(reader.varint()):
            reader.varint()
        reader.varint()
        reader.boolean()
        reader.boolean()
        for _value in range(10):
            reader.float()
    for _ in range(reader.varint()):
        reader.string()
        reader.varint()
        reader.boolean()
        for _bone in range(reader.varint()):
            reader.varint()
        reader.varint()
        reader.varint()
        reader.varint()
        reader.varint()
        reader.float()
        reader.float()
        reader.float()
        reader.float()
        reader.float()


def _vertices(reader: Reader, vertex_count: int):
    if not reader.boolean():
        return None, [reader.float() for _ in range(vertex_count * 2)]
    bones: list[int] = []
    weights: list[float] = []
    for _ in range(vertex_count):
        bone_count = reader.varint()
        bones.append(bone_count)
        for _bone in range(bone_count):
            bones.append(reader.varint())
            weights.extend((reader.float(), reader.float(), reader.float()))
    return bones, weights


def _attachment(reader: Reader, nonessential: bool, attachment_name: str | None) -> dict | None:
    name = reader.ref() or attachment_name
    kind = reader.u8()
    if kind == 0:
        path = reader.ref()
        rotation, x, y = reader.float(), reader.float(), reader.float()
        scale_x, scale_y = reader.float(), reader.float()
        width, height = reader.float(), reader.float()
        reader.int32()
        return {
            "kind": "region",
            "name": name,
            "path": path or name,
            "rotation": rotation,
            "x": x,
            "y": y,
            "sx": scale_x,
            "sy": scale_y,
            "w": width,
            "h": height,
        }
    if kind == 1:
        count = reader.varint()
        _vertices(reader, count)
        if nonessential:
            reader.int32()
        return None
    if kind == 2:
        path = reader.ref()
        reader.int32()
        count = reader.varint()
        uvs = [reader.float() for _ in range(count * 2)]
        triangles = [reader.short() for _ in range(reader.varint())]
        bones, weights = _vertices(reader, count)
        reader.varint()
        if nonessential:
            _ = [reader.short() for _edge in range(reader.varint())]
            reader.float()
            reader.float()
        return {
            "kind": "mesh",
            "name": name,
            "path": path or name,
            "uvs": uvs,
            "triangles": triangles,
            "bones": bones,
            "weights": weights,
        }
    if kind == 3:
        reader.ref()
        reader.int32()
        reader.ref()
        reader.ref()
        reader.boolean()
        if nonessential:
            reader.float()
            reader.float()
        return None
    if kind == 4:
        reader.boolean()
        reader.boolean()
        count = reader.varint()
        _vertices(reader, count)
        for _length in range(count // 3):
            reader.float()
        if nonessential:
            reader.int32()
        return None
    if kind == 5:
        reader.float()
        reader.float()
        reader.float()
        if nonessential:
            reader.int32()
        return None
    if kind == 6:
        reader.varint()
        count = reader.varint()
        _vertices(reader, count)
        if nonessential:
            reader.int32()
        return None
    raise ValueError(f"unknown attachment {kind} at {reader.pos}")


def load_setup(skel_path: Path) -> dict:
    reader = Reader(skel_path.read_bytes())
    reader.string()
    version = reader.string()
    if not version or not version.startswith("3.8"):
        raise ValueError(f"{skel_path.name} is {version}, expected 3.8")
    for _ in range(4):
        reader.float()
    nonessential = reader.boolean()
    if nonessential:
        reader.float()
        reader.string()
        reader.string()
    reader.strings = [reader.string() for _ in range(reader.varint())]
    bones = []
    for index in range(reader.varint()):
        name = reader.string()
        parent = None if index == 0 else reader.varint()
        rotation = reader.float()
        x, y = reader.float(), reader.float()
        scale_x, scale_y = reader.float(), reader.float()
        shear_x, shear_y = reader.float(), reader.float()
        reader.float()
        mode = reader.varint()
        reader.boolean()
        if nonessential:
            reader.int32()
        bones.append(
            {
                "name": name,
                "parent": parent,
                "rotation": rotation,
                "x": x,
                "y": y,
                "sx": scale_x,
                "sy": scale_y,
                "shx": shear_x,
                "shy": shear_y,
                "mode": mode,
            }
        )
    slots = []
    for _ in range(reader.varint()):
        name = reader.string()
        bone = reader.varint()
        reader.int32()
        reader.int32()
        attachment = reader.ref()
        reader.varint()
        slots.append({"name": name, "bone": bone, "attachment": attachment})
    _skip_constraints(reader)
    attachments: list[tuple[int, dict]] = []
    slot_count = reader.varint()
    for _ in range(slot_count):
        slot_index = reader.varint()
        for _item in range(reader.varint()):
            key = reader.ref()
            attachment = _attachment(reader, nonessential, key)
            if attachment is None:
                continue
            if slots[slot_index]["attachment"] != key:
                continue
            if attachment["name"] is None:
                attachment["name"] = key
            if "Disappear" in (attachment["path"] or "") or "Disappear" in (key or ""):
                continue
            attachments.append((slot_index, attachment))
    return {"bones": bones, "slots": slots, "attachments": attachments}


def world_bones(bones: list[dict]) -> list[dict]:
    worlds = []
    for bone in bones:
        rotation = bone["rotation"]
        scale_x = bone["sx"]
        scale_y = bone["sy"]
        shear_x = bone["shx"]
        shear_y = bone["shy"]
        parent = None if bone["parent"] is None else worlds[bone["parent"]]
        if parent is None:
            rotation_y = rotation + 90 + shear_y
            worlds.append(
                {
                    "a": math.cos((rotation + shear_x) * DEG) * scale_x,
                    "b": math.cos(rotation_y * DEG) * scale_y,
                    "c": math.sin((rotation + shear_x) * DEG) * scale_x,
                    "d": math.sin(rotation_y * DEG) * scale_y,
                    "x": bone["x"],
                    "y": bone["y"],
                }
            )
            continue
        pa, pb, pc, pd = parent["a"], parent["b"], parent["c"], parent["d"]
        world_x = pa * bone["x"] + pb * bone["y"] + parent["x"]
        world_y = pc * bone["x"] + pd * bone["y"] + parent["y"]
        mode = bone["mode"]
        if mode == 0:
            rotation_y = rotation + 90 + shear_y
            la = math.cos((rotation + shear_x) * DEG) * scale_x
            lb = math.cos(rotation_y * DEG) * scale_y
            lc = math.sin((rotation + shear_x) * DEG) * scale_x
            ld = math.sin(rotation_y * DEG) * scale_y
            a = pa * la + pb * lc
            b = pa * lb + pb * ld
            c = pc * la + pd * lc
            d = pc * lb + pd * ld
        elif mode == 1:
            rotation_y = rotation + 90 + shear_y
            a = math.cos((rotation + shear_x) * DEG) * scale_x
            b = math.cos(rotation_y * DEG) * scale_y
            c = math.sin((rotation + shear_x) * DEG) * scale_x
            d = math.sin(rotation_y * DEG) * scale_y
        elif mode == 2:
            strength = pa * pa + pc * pc
            if strength > 0.0001:
                strength = abs(pa * pd - pb * pc) / strength
                pa_n, pc_n = pa, pc
                pb_n = pc_n * strength
                pd_n = pa_n * strength
                parent_rotation = math.atan2(pc_n, pa_n) / DEG
            else:
                pa_n = pc_n = 0
                pb_n = pb
                pd_n = pd
                parent_rotation = 90 - math.atan2(pd, pb) / DEG
            rx = rotation + shear_x - parent_rotation
            ry = rotation + shear_y - parent_rotation + 90
            la = math.cos(rx * DEG) * scale_x
            lb = math.cos(ry * DEG) * scale_y
            lc = math.sin(rx * DEG) * scale_x
            ld = math.sin(ry * DEG) * scale_y
            a = pa_n * la - pb_n * lc
            b = pa_n * lb - pb_n * ld
            c = pc_n * la + pd_n * lc
            d = pc_n * lb + pd_n * ld
        else:
            cosine = math.cos(rotation * DEG)
            sine = math.sin(rotation * DEG)
            za = pa * cosine + pb * sine
            zc = pc * cosine + pd * sine
            length = math.sqrt(za * za + zc * zc)
            if length > 0.00001:
                za /= length
                zc /= length
            signed = math.sqrt(za * za + zc * zc)
            if mode == 3 and (pa * pd - pb * pc < 0):
                signed = -signed
            angle = math.pi / 2 + math.atan2(zc, za)
            zb = math.cos(angle) * signed
            zd = math.sin(angle) * signed
            la = math.cos(shear_x * DEG) * scale_x
            lb = math.cos((90 + shear_y) * DEG) * scale_y
            lc = math.sin(shear_x * DEG) * scale_x
            ld = math.sin((90 + shear_y) * DEG) * scale_y
            a = za * la + zb * lc
            b = za * lb + zb * ld
            c = zc * la + zd * lc
            d = zc * lb + zd * ld
        worlds.append({"a": a, "b": b, "c": c, "d": d, "x": world_x, "y": world_y})
    return worlds


def _apply(bone: dict, x: float, y: float) -> tuple[float, float]:
    return bone["a"] * x + bone["b"] * y + bone["x"], bone["c"] * x + bone["d"] * y + bone["y"]


def _mesh_world(attachment: dict, bones: list[dict], slot_bone: dict) -> np.ndarray:
    if attachment["bones"] is None:
        local = np.array(attachment["weights"], dtype=np.float32).reshape(-1, 2)
        world = np.empty_like(local)
        for index, (x, y) in enumerate(local):
            world[index] = _apply(slot_bone, float(x), float(y))
        return world
    points = []
    cursor = 0
    weight = 0
    bone_ids = attachment["bones"]
    weights = attachment["weights"]
    while cursor < len(bone_ids):
        count = bone_ids[cursor]
        cursor += 1
        x = y = 0.0
        for _ in range(count):
            bone = bones[bone_ids[cursor]]
            cursor += 1
            vx, vy, influence = weights[weight], weights[weight + 1], weights[weight + 2]
            weight += 3
            wx, wy = _apply(bone, vx, vy)
            x += wx * influence
            y += wy * influence
        points.append((x, y))
    return np.array(points, dtype=np.float32)


def _region_world(attachment: dict, bone: dict) -> np.ndarray:
    rotation = attachment["rotation"] * DEG
    cosine, sine = math.cos(rotation), math.sin(rotation)
    width, height = attachment["w"] * attachment["sx"], attachment["h"] * attachment["sy"]
    corners = []
    for local_x, local_y in (
        (width / 2, height / 2),
        (-width / 2, height / 2),
        (-width / 2, -height / 2),
        (width / 2, -height / 2),
    ):
        rotated_x = local_x * cosine - local_y * sine + attachment["x"]
        rotated_y = local_x * sine + local_y * cosine + attachment["y"]
        corners.append(_apply(bone, rotated_x, rotated_y))
    return np.array(corners, dtype=np.float32)


def atlas_regions(atlas_text: str) -> dict[str, dict]:
    current = None
    region: dict = {}
    found: dict[str, dict] = {}

    def store() -> None:
        if current and "xy" in region and "size" in region:
            found[current] = region.copy()

    for line in atlas_text.splitlines():
        stripped = line.strip()
        if not stripped or stripped.endswith(".png"):
            continue
        if not line.startswith(" ") and not line.startswith("\t"):
            store()
            current = stripped
            region = {}
            continue
        if stripped.startswith("xy:"):
            left, top = stripped.split(":", 1)[1].split(",")
            region["xy"] = (int(left), int(top))
        elif stripped.startswith("size:"):
            width, height = stripped.split(":", 1)[1].split(",")
            region["size"] = (int(width), int(height))
        elif stripped.startswith("rotate:"):
            region["rotate"] = "true" in stripped
        elif stripped.startswith("orig:"):
            width, height = stripped.split(":", 1)[1].split(",")
            region["orig"] = (int(width), int(height))
        elif stripped.startswith("offset:"):
            left, top = stripped.split(":", 1)[1].split(",")
            region["offset"] = (int(left), int(top))
    store()
    return found


def _piece(page: Image.Image, region: dict) -> Image.Image:
    x, y = region["xy"]
    width, height = region["size"]
    if region.get("rotate"):
        width, height = height, width
    crop = page.crop((x, y, x + width, y + height))
    if region.get("rotate"):
        crop = crop.transpose(Image.Transpose.ROTATE_90)
    return crop


def _paint_quad(canvas: np.ndarray, texture: np.ndarray, dest: np.ndarray, uv: np.ndarray) -> None:
    min_x = max(0, int(np.floor(dest[:, 0].min())))
    max_x = min(canvas.shape[1] - 1, int(np.ceil(dest[:, 0].max())))
    min_y = max(0, int(np.floor(dest[:, 1].min())))
    max_y = min(canvas.shape[0] - 1, int(np.ceil(dest[:, 1].max())))
    if max_x <= min_x or max_y <= min_y:
        return
    xs = np.arange(min_x, max_x + 1)
    ys = np.arange(min_y, max_y + 1)
    grid_x, grid_y = np.meshgrid(xs, ys)
    points = np.stack((grid_x, grid_y), axis=-1).reshape(-1, 2).astype(np.float32)
    matrix = np.stack((dest[1] - dest[0], dest[2] - dest[0]), axis=1)
    try:
        weights = np.linalg.solve(matrix, (points - dest[0]).T).T
    except np.linalg.LinAlgError:
        return
    inside = (weights[:, 0] >= -0.001) & (weights[:, 1] >= -0.001) & (weights.sum(axis=1) <= 1.001)
    if not np.any(inside):
        return
    bary_x = weights[inside, 0]
    bary_y = weights[inside, 1]
    coords = uv[0] + (uv[1] - uv[0]) * bary_x[:, None] + (uv[2] - uv[0]) * bary_y[:, None]
    tex_x = np.clip(coords[:, 0].astype(np.int32), 0, texture.shape[1] - 1)
    tex_y = np.clip(coords[:, 1].astype(np.int32), 0, texture.shape[0] - 1)
    samples = texture[tex_y, tex_x]
    target = points[inside].astype(np.int32)
    destination = canvas[target[:, 1], target[:, 0]]
    alpha = samples[:, 3:4].astype(np.float32) / 255
    visible = alpha[:, 0] > 0.05
    if not np.any(visible):
        return
    mixed = samples[visible, :3].astype(np.float32) * alpha[visible] + destination[visible, :3].astype(np.float32) * (1 - alpha[visible])
    canvas[target[visible, 1], target[visible, 0], :3] = mixed.astype(np.uint8)
    canvas[target[visible, 1], target[visible, 0], 3] = np.maximum(destination[visible, 3], samples[visible, 3])


def render_setup(skel_path: Path, atlas_text: str, page_path: Path, padding: int = 8) -> Image.Image:
    setup = load_setup(skel_path)
    bones = world_bones(setup["bones"])
    page = Image.open(page_path).convert("RGBA")
    regions = atlas_regions(atlas_text)
    pieces = []
    points = []
    for _slot, attachment in setup["attachments"]:
        region = regions.get(attachment["path"])
        if region is None:
            continue
        texture = np.array(_piece(page, region))
        if attachment["kind"] == "region":
            world = _region_world(attachment, bones[setup["slots"][_slot]["bone"]])
            uv = np.array([[texture.shape[1], 0], [0, 0], [0, texture.shape[0]], [texture.shape[1], texture.shape[0]]], dtype=np.float32)
            triangles = ((0, 1, 2), (0, 2, 3))
        else:
            world = _mesh_world(attachment, bones, bones[setup["slots"][_slot]["bone"]])
            uvs = np.array(attachment["uvs"], dtype=np.float32).reshape(-1, 2)
            uv = np.column_stack((uvs[:, 0] * texture.shape[1], (1 - uvs[:, 1]) * texture.shape[0]))
            triangles = tuple(zip(attachment["triangles"][0::3], attachment["triangles"][1::3], attachment["triangles"][2::3]))
        pieces.append((texture, world, uv, triangles))
        points.append(world)
    if not points:
        raise ValueError(f"{skel_path.name} setup pose has no drawable attachments")
    cloud = np.concatenate(points, axis=0)
    minimum = cloud.min(axis=0) - padding
    maximum = cloud.max(axis=0) + padding
    size = np.maximum(1, np.ceil(maximum - minimum).astype(np.int32))
    canvas = np.zeros((int(size[1]), int(size[0]), 4), dtype=np.uint8)
    for texture, world, uv, triangles in pieces:
        screen = np.column_stack((world[:, 0] - minimum[0], maximum[1] - world[:, 1]))
        for triangle in triangles:
            _paint_quad(canvas, texture, screen[list(triangle)], uv[list(triangle)])
    return Image.fromarray(canvas, "RGBA")


def keep_character(pose: Image.Image) -> Image.Image:
    """Drop props left at their setup-pose rest position, away from the body."""
    from scipy import ndimage

    image = np.array(pose)
    mask = image[:, :, 3] > 16
    labels, count = ndimage.label(mask)
    if count <= 1:
        return pose
    counts = ndimage.sum(mask, labels, range(1, count + 1))
    main = int(np.argmax(counts)) + 1
    ys, xs = np.nonzero(labels == main)
    pad = 8
    left, right = max(0, int(xs.min()) - pad), min(mask.shape[1], int(xs.max()) + pad + 1)
    top, bottom = max(0, int(ys.min()) - pad), min(mask.shape[0], int(ys.max()) + pad + 1)
    keep = np.zeros(count + 1, dtype=bool)
    keep[main] = True
    for label, size in enumerate(counts, start=1):
        if size < 8:
            continue
        part_y, part_x = np.nonzero(labels == label)
        if part_x.min() < right and part_x.max() >= left and part_y.min() < bottom and part_y.max() >= top:
            keep[label] = True
    image[:, :, 3] = np.where(keep[labels], image[:, :, 3], 0)
    cropped = Image.fromarray(image, "RGBA")
    box = cropped.getchannel("A").getbbox()
    return cropped.crop(box) if box else cropped
