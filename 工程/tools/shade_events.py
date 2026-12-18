"""给底图偏亮的事件图压一层柔和的暗影，让标题和说明的浅色字读得清。

    python shade_events.py          写进 client_spines/pack
    python shade_events.py <图片>   只出对照图

原画不重绘：只在文字背后按亮度压暗，暗处不动。底图取自 _backup 里的旧包和 client_spines/pack。
"""

import hashlib
import io
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(TOOLS))
import pack_pck
from prepare_client_spines import write_ctex, write_png_import

ROOT = TOOLS.parent
BASE = ROOT.parent.parent / "_backup/游戏内旧版_2026-12-26/CrimsonSolitaire.pck"
PACK = ROOT / "client_spines/pack/CrimsonSolitaire"
# 自己新加的图留一份没压过的原图在这里，重复运行才不会越压越暗。
ORIGINALS = TOOLS / "event_originals"

# 文字块在画面里的范围（左、上、右、下，占整幅的比例），以及允许的亮度。
TEXT = (0.47, 0.17, 0.92, 0.45)
LIMIT = 62


def originals():
    found = {path.stem: Image.open(path).convert("RGB") for path in sorted(ORIGINALS.glob("*.png"))}
    index = {path: (offset, size) for path, offset, size in pack_pck.read_pack(str(BASE))}
    with open(BASE, "rb") as handle:
        def read(path):
            handle.seek(index[path][0])
            return handle.read(index[path][1])

        for path in sorted(index):
            if "/images/events/" not in path or not path.endswith(".png.import"):
                continue
            name = path.split("/")[-1][: -len(".png.import")]
            ctex = re.search(r'path="res://(.+?)"', read(path).decode())[1]
            blob = read(ctex)
            found.setdefault(name, Image.open(io.BytesIO(blob[blob.find(b"RIFF"):])).convert("RGB"))
    return found


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def shade(image):
    """返回压暗后的图；本来就够暗的返回 None。"""
    pixels = np.asarray(image, np.float32)
    height, width = pixels.shape[:2]
    left, top, right, bottom = TEXT
    luma = pixels @ np.array([0.299, 0.587, 0.114], np.float32)
    behind = luma[int(top * height):int(bottom * height), int(left * width):int(right * width)]
    if np.percentile(behind, 75) <= LIMIT + 12:
        return None

    # 亮度先抹平再算，压出来是一片均匀的阴影，不会把画里的线条也带出来。
    small = Image.fromarray(luma.astype(np.uint8)).resize((40, 22), Image.BOX).resize((width, height), Image.BICUBIC)
    local = np.maximum(np.asarray(small, np.float32), np.percentile(behind, 60))
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    x, y = x / width, y / height
    mask = smooth((x - left + 0.17) / 0.17) * smooth((right + 0.17 - x) / 0.17) * smooth((y - top + 0.17) / 0.14) * smooth((bottom + 0.24 - y) / 0.24)
    factor = 1 - mask * (1 - np.clip(LIMIT / np.maximum(local, 1), 0, 1))
    return Image.fromarray(np.clip(pixels * factor[..., None], 0, 255).astype(np.uint8))


def main() -> None:
    done = [(name, image, shaded) for name, image in originals().items() if (shaded := shade(image)) is not None]
    print(len(done), [name for name, _, _ in done])
    if len(sys.argv) > 1:
        sheet = Image.new("RGB", (4 * 400, -(-len(done) // 2) * 225))
        for i, (_, before, after) in enumerate(done):
            sheet.paste(before.resize((400, 225)), (i % 2 * 800, i // 2 * 225))
            sheet.paste(after.resize((400, 225)), (i % 2 * 800 + 400, i // 2 * 225))
        sheet.save(sys.argv[1])
        return
    folder = PACK / "images/events"
    folder.mkdir(parents=True, exist_ok=True)
    for name, _, after in done:
        path = folder / f"{name}.png"
        after.save(path)
        res = f"res://CrimsonSolitaire/images/events/{name}.png"
        ctex = f"{name}.png-{hashlib.md5(res.encode()).hexdigest()}.ctex"
        write_ctex(path, PACK / "_imported" / ctex)
        write_png_import(res, f"res://CrimsonSolitaire/_imported/{ctex}", path.with_suffix(".png.import"))


if __name__ == "__main__":
    main()
