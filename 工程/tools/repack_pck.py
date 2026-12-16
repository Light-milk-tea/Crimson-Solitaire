"""Repack on top of a finished CrimsonSolitaire.pck.

pack_pck.py needs the full client unpack, which is gone. This one keeps every file of the
base pck and lays client_spines/pack plus localization over it.

    python repack_pck.py <base.pck> <out.pck>
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pack_pck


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
    count, size = pack_pck.pack(files, out)
    print("base", len(before), "packed", count, size, out)


if __name__ == "__main__":
    main()
