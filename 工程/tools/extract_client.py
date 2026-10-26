"""Extract readable assets from the official Arknights PC client.

Bundles since v2.5 use LZ4AK. This script patches UnityPy, then writes
audio, textures, and text assets into the unpack folder. Prefabs stay as
names in a manifest because their spine bytes live in external archives.
"""

import sys
from pathlib import Path

import UnityPy
import UnityPy.helpers.CompressionHelper as compression
from UnityPy.enums.BundleFile import CompressionFlags

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(TOOLS))
import lz4ak

compression.DECOMPRESSION_MAP[CompressionFlags.LZHAM] = lz4ak.decompress_lz4ak

CLIENT = Path(r"C:\downloadapps\Hypergryph Launcher\games\Arknights\Arknights_Data\StreamingAssets\AB\Windows")
OUT = Path(r"c:\Users\23625\Desktop\玩家动力\杀戮尖塔2mod\明日方舟解包")


def safe_name(name: str) -> str:
    return name.replace("\\", "/").replace(":", "_").lstrip("/")


def export_bundle(bundle: Path) -> tuple[int, list[str]]:
    relative = bundle.relative_to(CLIENT).as_posix()
    destination = OUT / Path(relative).with_suffix("")
    destination.mkdir(parents=True, exist_ok=True)
    env = UnityPy.load(str(bundle))
    written = 0
    containers = sorted(env.container)
    for obj in env.objects:
        kind = obj.type.name
        if kind == "AudioClip":
            clip = obj.read()
            for filename, blob in clip.samples.items():
                target = destination / safe_name(filename)
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(blob)
                written += 1
        elif kind == "Texture2D":
            texture = obj.read()
            name = texture.m_Name or f"texture_{obj.path_id}"
            image = texture.image
            if image is None:
                continue
            target = destination / f"{safe_name(name)}.png"
            image.save(target)
            written += 1
        elif kind == "TextAsset":
            text = obj.read()
            name = text.m_Name or f"text_{obj.path_id}"
            raw = text.m_Script
            if isinstance(raw, (bytes, bytearray)):
                blob = bytes(raw)
            else:
                blob = str(raw).encode("utf-8", "surrogateescape")
            target = destination / safe_name(name)
            if target.suffix == "":
                target = target.with_suffix(".bytes")
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(blob)
            written += 1
    manifest = destination / "_containers.txt"
    manifest.write_text("\n".join(containers), encoding="utf-8")
    return written, containers


def bundles_under(*parts: str) -> list[Path]:
    root = CLIENT.joinpath(*parts)
    return sorted(path for path in root.rglob("*.ab") if path.is_file())


def main() -> None:
    requested = sys.argv[1:]
    groups = {
        "music": bundles_under("audio", "sound_beta_2", "music", "rogue_1")
        + bundles_under("audio", "sound_beta_2", "music", "rogue_2"),
        "enemy-audio": bundles_under("audio", "sound_beta_2", "enemy"),
        "effects": bundles_under("battle", "prefabs", "effects"),
        "icons": bundles_under("arts", "enemies") + bundles_under("arts", "ui", "rogueliketopic"),
        "enemy-art": bundles_under("refs", "arts"),
        "fx-art": bundles_under("refs", "fx"),
        "enemy-sfx": sorted((CLIENT / "audio" / "sound_beta_2").glob("enmy_snd_*.ab")),
    }
    chosen = []
    for name in requested or ["music", "enemy-audio", "icons"]:
        chosen.extend(groups[name])
    print(f"bundles {len(chosen)}")
    for index, bundle in enumerate(chosen, 1):
        try:
            count, _ = export_bundle(bundle)
            print(f"{index}/{len(chosen)} {bundle.relative_to(CLIENT).as_posix()} -> {count}")
        except Exception as error:
            print(f"{index}/{len(chosen)} FAIL {bundle.name}: {error}")


if __name__ == "__main__":
    main()
