import json
import struct

PACK = r"C:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟整合运动\ArknightsActs.pck"


def entries():
    with open(PACK, "rb") as handle:
        handle.seek(24)
        base = struct.unpack("<Q", handle.read(8))[0]
        handle.seek(32)
        directory = struct.unpack("<Q", handle.read(8))[0]
        handle.seek(directory)
        count = struct.unpack("<I", handle.read(4))[0]
        found = []
        for _ in range(count):
            length = struct.unpack("<I", handle.read(4))[0]
            raw = handle.read(length)
            path = raw.split(b"\x00", 1)[0].decode()
            offset, size = struct.unpack("<QQ", handle.read(16))
            handle.read(20)
            found.append((path, base + offset, size))
    return found


def load(path_suffix):
    with open(PACK, "rb") as handle:
        for path, offset, size in entries():
            if path.endswith(path_suffix):
                handle.seek(offset)
                return json.loads(handle.read(size))
    raise SystemExit(path_suffix)


def summarize(name):
    data = load(name)
    print("==", name, "nodes", len(data["nodes"]))
    for node in data["nodes"]:
        particle = node.get("ps")
        if not particle:
            continue
        render = particle.get("render") or {}
        if not render.get("enabled"):
            continue
        bursts = particle.get("bursts") or []
        print(node["name"], "dur", particle.get("duration"), "life", particle.get("life"), "size", particle.get("size"), "bursts", bursts[:2], "mat", render.get("mat") or render.get("texture") or render.get("shader"))
        interesting = {key: render[key] for key in render if key in ("tex", "texture", "material", "sheet", "mesh", "mode")}
        print("  render interesting", interesting)
        print("  render keys", list(render))


if __name__ == "__main__":
    summarize("ak/vfx/bigbo_attack_01_start.json")
    summarize("ak/vfx/mortar_attack_01_start.json")
    summarize("ak/vfx/sotisp_attack_01_trail.json")
    summarize("ak/vfx/mocock_attack_01_start.json")

