"""Repack on top of a finished CrimsonSolitaire.pck.

pack_pck.py needs the full client unpack, which is gone. This one keeps every file of the
base pck and lays client_spines/pack plus localization over it.

    python repack_pck.py <base.pck> <out.pck>
"""

import glob
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack_pck


TEXTY = (".tscn", ".tres", ".import", ".json", ".atlas")
EXT = re.compile(r"(\.png-[0-9a-f]{32}|\.(png|import|ctex|tscn|tres|json|wav|ogg|skel|atlas|spatlas|spskel))+.*$")


def slim(files):
    """Keep only what the code can reach, and drop source PNGs that already have an imported texture."""
    data = dict(files)
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    words, pieces = set(), set()
    for path in glob.glob(os.path.join(root, "**", "*.cs"), recursive=True):
        if os.sep + "obj" + os.sep not in path:
            with open(path, encoding="utf-8-sig") as handle:
                source = handle.read()
            words.update(re.findall(r"[A-Za-z0-9_]+", source))
            # Paths built at run time only show up as fragments of string literals.
            for literal in re.findall(r'"([^"\n]+)"', source):
                pieces.update(x for x in re.findall(r"[a-z0-9_]+", literal) if len(x) >= 8 and "_" in x.strip("_"))
    live, queue = set(), []

    def add(path):
        if path in data and path not in live:
            live.add(path)
            queue.append(path)

    folders = {}
    for path in data:
        folders.setdefault(os.path.dirname(path), []).append(path)
        stem = EXT.sub("", os.path.basename(path)).replace("_outline", "")
        if "/localization/" in path or "/stage/" in path or stem == "mod_image" or stem in words or any(piece in stem for piece in pieces):
            add(path)
    while queue:
        path = queue.pop()
        if "/spines/" in path:
            # Atlas pages are named inside the atlas, not by a res:// path.
            for other in folders[os.path.dirname(path)]:
                add(other)
        if path.endswith(".png"):
            add(path + ".import")
        if "/vfx/" in path and path.endswith(".json"):
            # 特效文件里只写贴图的短名，贴图在旁边的 tex 目录。
            for name in re.findall(r'"([\w.\-]+)"', data[path].decode("utf-8")):
                add(f"{os.path.dirname(path)}/tex/{name}.png")
        if path.endswith(TEXTY):
            for ref in re.findall(r"res://([^\"\]\s]+)", data[path].decode("utf-8", "replace")):
                ref = ref.split("::", 1)[0]
                add(ref)
                add(ref + ".import")
    kept = []
    for path, blob in files:
        if path not in live:
            continue
        if path.endswith(".png") and path + ".import" in live:
            continue
        if path.endswith(".wav") and path[:-4] + ".ogg" in data:
            continue
        kept.append((path, blob))
    # 同一张图换过之后，旧包里的导入文件还在，但已经没有 .import 指向它。
    used = set()
    for path, blob in kept:
        if path.endswith(TEXTY):
            used.update(re.findall(r"res://([^\"\]\s]+)", blob.decode("utf-8", "replace")))
    return [(path, blob) for path, blob in kept if not path.endswith(".ctex") or path in used]


def fit_scene(text, body):
    """按 bodies.json 改一只怪的缩放、边框和各个标记点。"""
    h = body["h"]
    values = {
        "Bounds": {"position": (-body["w"] / 2, -h), "size": (body["w"], h)},
        "IntentPos": {"position": (0, -h - 45)},
        "CenterPos": {"position": (0, -h / 2)},
        "OrbPos": {"position": (0, -h * 0.7)},
        "TalkPos": {"position": (body["w"] * 0.25, -h * 0.85)},
        "Visuals": {"position": (body["x"], body["y"]), "scale": (-body["scale"], body["scale"])},
    }
    blocks = re.split(r"(?=^\[node )", text, flags=re.M)
    for i, block in enumerate(blocks):
        name = re.match(r'\[node name="(\w+)"', block)
        for key, (x, y) in values.get(name[1] if name else "", {}).items():
            block, hits = re.subn(rf"^{key} = Vector2\(.*?\)", f"{key} = Vector2({x:.4g}, {y:.4g})", block, flags=re.M)
            if hits != 1:
                raise SystemExit(f"{name[1]}.{key}: {hits}")
        blocks[i] = block
    return "".join(blocks)


def fit_bodies(files):
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "bodies.json"), encoding="utf-8") as handle:
        bodies = json.load(handle)
    for i, (path, data) in enumerate(files):
        name = os.path.basename(path)[:-5]
        if "/creature_visuals/" in path and path.endswith(".tscn") and name in bodies:
            files[i] = (path, fit_scene(data.decode("utf-8"), bodies[name]).encode("utf-8"))


def main() -> None:
    base, out = sys.argv[1], sys.argv[2]
    if os.path.abspath(base) == os.path.abspath(out):
        raise SystemExit("base and out must differ")
    files = []
    with open(base, "rb") as handle:
        for path, offset, size in pack_pck.read_pack(base):
            handle.seek(offset)
            files.append((path, handle.read(size)))
    before = dict(files)
    pack_pck.add_client_spines(files)
    overlay = []
    pack_pck.add_localization(overlay)
    # 特效整套重做过，旧包里的同名文件要换掉，不再使用的由 slim() 去除。
    pack_pck.add_client_vfx(overlay)
    index = {path: i for i, (path, _) in enumerate(files)}
    for path, data in overlay:
        if path in index:
            files[index[path]] = (path, data)
        else:
            files.append((path, data))
    after = dict(files)
    if len(after) != len(files):
        raise SystemExit("duplicate paths")
    for path in sorted(after):
        if path not in before:
            print("  new    ", path)
        elif before[path] != after[path]:
            print("  changed", path)
    files = slim(files)
    fit_bodies(files)
    count, size = pack_pck.pack(files, out)
    print("base", len(before), "packed", count, size, out)


if __name__ == "__main__":
    main()
