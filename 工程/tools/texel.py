"""量每具骨骼的贴图精度：缩放为 1 时，一个贴图像素被画成几个骨骼单位。写进 texel.json。

真实放大倍数 = 这个数 × 场景缩放。超过 fit_bodies.py 里的上限就会糊。
    python texel.py
"""
import json
import math
import re
import tempfile
from pathlib import Path

import add_client_monsters as client

HERE = Path(__file__).resolve().parent
EXTRA = {
    "reunion_guerrilla_sarkaz_warrior": "enemy_1084_sotidm", "reunion_guerrilla_sarkaz_caster": "enemy_1085_sotiwz",
    
}


def roster():
    text = (HERE / "prepare_client_spines.py").read_text(encoding="utf-8")
    found = dict(re.findall(r'\("(\w+)", "(enemy_\w+)"', text))
    found.update({scene: row[0] for scene, row in client.ROSTER.items()})
    found.update(EXTRA)
    return found


def regions(path):
    found, name = {}, None
    for line in path.read_text(encoding="utf-8").splitlines():
        if ":" not in line:
            name = line.strip() or None
            continue
        key, value = (part.strip() for part in line.split(":", 1))
        if name and key in ("size", "bounds", "orig", "offsets") and not name.endswith(".png"):
            numbers = [int(float(v)) for v in value.split(",")]
            found[name] = numbers[-2:]
    return found


def worlds(bones):
    found = {}
    for bone in bones:
        r = math.radians(bone.get("rotation", 0))
        sx, sy = bone.get("scaleX", 1), bone.get("scaleY", 1)
        a, b, c, d = math.cos(r) * sx, -math.sin(r) * sy, math.sin(r) * sx, math.cos(r) * sy
        x, y = bone.get("x", 0), bone.get("y", 0)
        if bone.get("parent") in found:
            pa, pb, pc, pd, px, py = found[bone["parent"]]
            a, b, c, d, x, y = pa * a + pb * c, pa * b + pb * d, pc * a + pd * c, pc * b + pd * d, pa * x + pb * y + px, pc * x + pd * y + py
        found[bone["name"]] = (a, b, c, d, x, y)
    return found


def area(points, triangles):
    total = 0
    for i in range(0, len(triangles), 3):
        (ax, ay), (bx, by), (cx, cy) = (points[k] for k in triangles[i:i + 3])
        total += abs((bx - ax) * (cy - ay) - (cx - ax) * (by - ay)) / 2
    return total


def measure(folder, enemy):
    data = json.loads((folder / f"{enemy}.json").read_text(encoding="utf-8"))
    size = regions(folder / f"{enemy}.atlas")
    world, order = worlds(data["bones"]), [bone["name"] for bone in data["bones"]]
    slots = {slot["name"]: slot for slot in data["slots"]}
    drawn = pixels = 0
    skins = data["skins"] if isinstance(data["skins"], list) else [{"attachments": v} for v in data["skins"].values()]
    for skin in skins:
        for slot, items in skin.get("attachments", {}).items():
            a, b, c, d, x, y = world[slots[slot]["bone"]]
            for name, item in items.items():
                region = size.get(item.get("path", item.get("name", name)))
                if not region or name != slots[slot].get("attachment"):
                    continue
                w, h = region
                if item.get("type", "region") == "region":
                    drawn += abs(a * d - b * c) * item["width"] * item["height"] * abs(item.get("scaleX", 1) * item.get("scaleY", 1))
                    pixels += w * h
                elif item["type"] == "mesh":
                    uvs, raw, points = item["uvs"], item["vertices"], []
                    if len(raw) == len(uvs):
                        points = [(a * raw[i] + b * raw[i + 1] + x, c * raw[i] + d * raw[i + 1] + y) for i in range(0, len(raw), 2)]
                    else:
                        i = 0
                        while i < len(raw):
                            px = py = 0
                            for k in range(int(raw[i])):
                                bone, vx, vy, weight = raw[i + 1 + k * 4:i + 5 + k * 4]
                                A, B, C, D, X, Y = world[order[int(bone)]]
                                px += (A * vx + B * vy + X) * weight
                                py += (C * vx + D * vy + Y) * weight
                            points.append((px, py))
                            i += 1 + int(raw[i]) * 4
                    drawn += area(points, item["triangles"])
                    pixels += area([(uvs[i] * w, uvs[i + 1] * h) for i in range(0, len(uvs), 2)], item["triangles"])
    return round(math.sqrt(drawn / pixels), 3)


def main():
    names = roster()
    folder = Path(tempfile.gettempdir()) / "cs_audit" / "skels"
    folder.mkdir(parents=True, exist_ok=True)
    missing = {enemy for enemy in names.values() if not (folder / enemy).exists()}
    known = set(json.loads((HERE / "enemy_index.json").read_text(encoding="utf-8")))
    if missing & known:
        client.extract(missing & known, folder)
    out = {}
    for scene, enemy in names.items():
        if enemy not in known:
            continue
        if not (folder / enemy / f"{enemy}.json").exists():
            client.animations(folder / enemy / f"{enemy}.skel")
        out[scene] = measure(folder / enemy, enemy)
    (HERE / "texel.json").write_text(json.dumps(out, indent=1), encoding="utf-8")
    bodies = json.loads((HERE / "bodies.json").read_text(encoding="utf-8"))
    print("没量到", [scene for scene in bodies if scene not in out])
    for scene, body in sorted(bodies.items(), key=lambda kv: -out.get(kv[0], 0) * kv[1]["scale"]):
        print(f"{scene:34} 真实倍数 {out.get(scene, 0) * body['scale']:.2f}  缩放 {body['scale']:.2f}  身高 {body['h']}  精度 {out.get(scene)}")


if __name__ == "__main__":
    main()
