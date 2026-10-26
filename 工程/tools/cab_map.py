"""Map UnityFS internal CAB names to bundle paths without unpacking payloads."""

import json
import struct
import sys
from pathlib import Path

import UnityPy.helpers.CompressionHelper as compression
from UnityPy.enums.BundleFile import ArchiveFlags, CompressionFlags

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(TOOLS))
import lz4ak

compression.DECOMPRESSION_MAP[CompressionFlags.LZHAM] = lz4ak.decompress_lz4ak

CLIENT = Path(r"C:\downloadapps\Hypergryph Launcher\games\Arknights\Arknights_Data\StreamingAssets\AB\Windows")
CACHE = TOOLS / "cab_map.json"


def _cstring(handle) -> bytes:
    data = bytearray()
    while True:
        char = handle.read(1)
        if not char or char == b"\x00":
            break
        data.extend(char)
    return bytes(data)


def directory_names(path: Path) -> list[str]:
    with path.open("rb") as handle:
        signature = _cstring(handle)
        if signature != b"UnityFS":
            return []
        version = struct.unpack(">I", handle.read(4))[0]
        _cstring(handle)
        engine = _cstring(handle).decode("utf-8", "replace")
        size, compressed, uncompressed, flags = struct.unpack(">QIII", handle.read(20))
        del size
        if version >= 7:
            position = handle.tell()
            aligned = (position + 15) & ~15
            handle.seek(aligned)
        if flags & ArchiveFlags.BlocksInfoAtTheEnd:
            handle.seek(path.stat().st_size - compressed)
        blob = handle.read(compressed)
    comp = CompressionFlags(flags & ArchiveFlags.CompressionTypeMask)
    if comp != CompressionFlags.NONE:
        blob = compression.DECOMPRESSION_MAP[comp](blob, uncompressed)
    offset = 16
    block_count = struct.unpack_from(">i", blob, offset)[0]
    offset += 4 + block_count * 10
    node_count = struct.unpack_from(">i", blob, offset)[0]
    offset += 4
    names = []
    for _ in range(node_count):
        offset += 20
        end = blob.index(b"\x00", offset)
        names.append(blob[offset:end].decode("utf-8", "replace"))
        offset = end + 1
    del engine
    return names


def main() -> None:
    mapping: dict[str, str] = {}
    files = [path for path in CLIENT.rglob("*.ab") if path.is_file()]
    failed = 0
    for index, path in enumerate(files, 1):
        try:
            names = directory_names(path)
        except Exception:
            failed += 1
            continue
        relative = path.relative_to(CLIENT).as_posix()
        for name in names:
            if name.startswith("CAB-"):
                mapping[name] = relative
        if index % 1000 == 0:
            print(f"{index}/{len(files)} mapped {len(mapping)} failed {failed}", flush=True)
    CACHE.write_text(json.dumps(mapping, ensure_ascii=False), encoding="utf-8")
    print(f"done {len(mapping)} cabs from {len(files)} bundles, failed {failed}")


if __name__ == "__main__":
    main()
