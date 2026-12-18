"""首领在地图和历史记录里的头像，用游戏里真实的待机姿势做。

骨架的静止姿势不能用：头发、五官要靠动作才挂上去，剧作家会变成光头。
先在测试台跑 {"Measure":true}，它把每只怪单独画到透明画布上，再：

    python make_boss_icons.py <bench_xxx 目录>

W 的头像是单独做的，这里不碰。
"""

import hashlib
import sys
from pathlib import Path

from PIL import Image, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
from prepare_client_spines import write_ctex, write_png_import

ROOT = Path(__file__).resolve().parents[1]
SPINES = ROOT / "client_spines" / "pack" / "CrimsonSolitaire" / "spines"
OUT = ROOT / "client_spines" / "pack" / "CrimsonSolitaire" / "dark_age" / "images" / "map_nodes"
IMPORTED = ROOT / "client_spines" / "pack" / "CrimsonSolitaire" / "_imported"
MOD = "CrimsonSolitaire"

# 头像: (测试台里的怪, 从头顶往下取多少)。人形的只取半身，缩小了才看得清脸。
BOSSES = {
    "colossus_boss_icon": ("LOST_COLOSSUS", 0.7),
    "jet_boss_icon": ("JET_MAN", 0.62),
    "snow_pair_boss_icon": ("SNOW_DOE", 0.6),
    "wandering_puppet_boss_icon": ("WANDERING_PUPPET", 0.62),
    "the_abandoned_boss_icon": ("ABANDONED", 0.6),
    "lucien_boss_icon": ("LUCIEN", 0.6),
    "sad_lock_boss_icon": ("SAD_LOCK", 1),
    "mouthpiece_boss_icon": ("MOUTHPIECE", 0.5),
    "playwright_boss_icon": ("PLAYWRIGHT", 0.5),
}


def fit(piece: Image.Image) -> Image.Image:
    canvas = Image.new("RGBA", (352, 352), (0, 0, 0, 0))
    scale = 250 / max(piece.size)
    resized = piece.resize(
        (max(1, int(piece.width * scale)), max(1, int(piece.height * scale))),
        Image.Resampling.LANCZOS,
    )
    canvas.paste(resized, ((352 - resized.width) // 2, (352 - resized.height) // 2), resized)
    return canvas


def halo(icon: Image.Image) -> Image.Image:
    alpha = icon.getchannel("A").filter(ImageFilter.MaxFilter(11))
    rim = Image.new("RGBA", icon.size, (236, 224, 196, 0))
    rim.putalpha(alpha)
    return rim


def publish(name: str, image: Image.Image) -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    png_path = OUT / f"{name}.png"
    image.save(png_path)
    digest = hashlib.md5(png_path.read_bytes()).hexdigest()
    ctex_name = f"{name}.png-{digest}.ctex"
    res_png = f"res://{MOD}/dark_age/images/map_nodes/{name}.png"
    res_ctex = f"res://{MOD}/_imported/{ctex_name}"
    write_ctex(png_path, IMPORTED / ctex_name)
    write_png_import(res_png, res_ctex, png_path.with_suffix(".png.import"))


def main() -> None:
    folder = Path(sys.argv[1])
    for name, (monster, part) in BOSSES.items():
        shot = next(path for path in sorted(folder.glob("*.png")) if monster in path.stem)
        pose = Image.open(shot).convert("RGBA")
        solid = pose.getchannel("A").point(lambda a: 255 if a > 40 else 0)
        left, top, right, bottom = solid.getbbox()
        bust = pose.crop((left, top, right, top + int((bottom - top) * part)))
        # 伸到两边的武器会把脸挤小，以头为中心收窄。
        if part < 1:
            head = bust.crop((0, 0, bust.width, bust.height // 2)).getchannel("A").getbbox()
            middle, half = (head[0] + head[2]) // 2, int(bust.height * 0.62)
            bust = bust.crop((max(0, middle - half), 0, min(bust.width, middle + half), bust.height))
        icon = fit(bust.crop(bust.getbbox()))
        publish(name, icon)
        publish(name.replace("_icon", "_icon_outline"), halo(icon))
        print(name, shot.name)


if __name__ == "__main__":
    main()
