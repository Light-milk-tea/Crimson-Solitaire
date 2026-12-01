"""按实测轮廓重定怪物体型。

测试台用 {"Measure":true} 把每只怪单独画到透明画布上，脚底在 (900, 1150)。
这里从那些图里量出躯干（剔掉伸出去的武器和特效），按 TARGET 里的目标身高算缩放，
再把边框、意图、血条宽度一起定下来，写进 tools/bodies.json。repack_pck.py 打包时照它改场景。

    python fit_bodies.py <bench_body 目录>   只改这次量到的怪
    python fit_bodies.py                     不重新量，只把超过上限的压回来
"""

import json
import pathlib
import sys

import numpy as np
from PIL import Image

FOOT = (900, 1150)
HERE = pathlib.Path(__file__).resolve().parent

# 待机时的目标身高（像素，1080p 画面）。原版首领多在 420 到 550，精英 370 到 610，普通怪 200 到 370。
TARGET = {
    # 首领
    "colossus": 440, "jet": 390, "w_mercenary_boss": 340, "howling_apprentice": 340, "nameless_knight": 255, "training_pincerbeast": 185,
    "snow_doe": 320, "frost_stag": 370, "wandering_puppet": 430, "the_abandoned": 440,
    "sad_lock": 540, "mouthpiece": 410, "announcer": 235, "lucien": 390, "ominous_shade": 273, "playwright": 400,
    # 精英
    "bloodboil_elite": 390, "veteran_bruiser": 340, "bully": 330, "gravestone": 350, "rat_king": 330,
    "theater_assembly": 390, "jesselton": 350, "smasher": 410, "crimson_singer": 340, "bombtail": 80,
    # 单独出场、血厚的普通怪
    "sarkaz_greatsword": 330, "sarkaz_lancer": 310, "sarkaz_centurion": 300, "strong_prisoner": 320,
    "laughing_audience": 270, "ghost_leader": 240, "ghost": 210, "sicilian": 250, "bruiser": 255,
    "tiacauh_champion": 310, "icefield_caster": 235, "icefield_berserker": 285, "riftbeast_matriarch": 250,
    "winterwisp_shaman": 245, "imperial_forerunner": 200,
    "mortar_gunner": 240, "archer_prisoner": 245, "phalanx": 265, "fistblade": 260, "avenger": 250, "sarkaz_sentry": 245,
}
# 漂在空中的怪，脚底离地多高。
FLOAT = {"bombtail": 60, "imperial_forerunner": 130}
# 贴图最多放大几倍（texel.json 的精度 × 场景缩放），再大就糊。首领和精英近看得多，放宽一点。
LIMIT, BIG_LIMIT = 1.35, 1.5
BIG = {
    "colossus", "jet", "w_mercenary_boss", "howling_apprentice", "snow_doe", "frost_stag", "wandering_puppet", "the_abandoned",
    "sad_lock", "mouthpiece", "lucien", "playwright", "bloodboil_elite", "veteran_bruiser", "bully", "gravestone",
    "rat_king", "theater_assembly", "jesselton", "smasher", "crimson_singer",
}


def cap(scene, body, texel):
    """超过放大上限就整体按比例缩小。"""
    most = (BIG_LIMIT if scene in BIG else LIMIT) / texel.get(scene, 1.0)
    if body["scale"] <= most:
        return body
    shrink = most / body["scale"]
    return {
        "scale": round(most, 4), "x": round(body["x"] * shrink, 1), "y": round(body["y"] * shrink, 1),
        "w": round(max(body["w"] * shrink, 130)), "h": round(body["h"] * shrink),
    }


def core(alpha):
    """躯干的左右上边界：太细的武器尖、飘带不算。"""
    solid = alpha > 60
    rows = np.where(solid.any(1))[0]
    tall = rows[-1] - rows[0] + 1
    cols = np.where(solid.sum(0) >= tall * 0.22)[0]
    left, right = cols[0], cols[-1] + 1
    inside = solid[:, left:right]
    top = np.where(inside.sum(1) >= (right - left) * 0.16)[0][0]
    return left - FOOT[0], right - FOOT[0], FOOT[1] - top, rows[-1] + 1 - FOOT[1]


def main():
    out = json.loads((HERE / "bodies.json").read_text(encoding="utf-8"))
    texel = json.loads((HERE / "texel.json").read_text(encoding="utf-8"))
    seen = set()
    if len(sys.argv) > 1:
        measure(pathlib.Path(sys.argv[1]), out, seen)
    for scene, body in out.items():
        out[scene] = cap(scene, body, texel)
        if out[scene] != body or scene in seen:
            print(f"{scene:32} 缩放{body['scale']:6.3f} -> {out[scene]['scale']:6.3f}  高{body['h']:4} -> {out[scene]['h']:4}")
    (HERE / "bodies.json").write_text(json.dumps(out, indent=1), encoding="utf-8")


def measure(source, out, seen):
    for line in (source / "bench.jsonl").read_text(encoding="utf-8").splitlines():
        row = json.loads(line)
        if row.get("kind") != "body" or not row["scene"] or row["scene"] in seen:
            continue
        scene = row["scene"]
        seen.add(scene)
        alpha = np.asarray(Image.open(source / f"{row['id']}.png"))[..., 3]
        left, right, top, down = core(alpha)
        grow = TARGET[scene] / top if scene in TARGET else 1.0
        scale = round(row["scale"] * grow, 4)
        left, right, top, down = (value * grow for value in (left, right, top, down))
        shift_y = -(down + FLOAT[scene]) if scene in FLOAT else 0
        out[scene] = {
            "scale": scale,
            "x": round(-(left + right) / 2, 1),
            "y": round(shift_y, 1),
            "w": round(max(right - left, 130)),
            "h": round(top - shift_y),
        }


if __name__ == "__main__":
    main()
