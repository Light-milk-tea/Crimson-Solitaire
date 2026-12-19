"""把官方的前奏段和循环段接成一首 OGG，并把循环起点写进 Audio/SolitaireMusic.cs。

曲子来自 https://torappu.prts.wiki/assets/audio/music/ 下的 rogue_1 和 act12d6d0，
每首有 _intro.wav 和 _loop.wav（宁静之渊没有前奏）。需要 ffmpeg。

    python make_music.py <放 wav 的目录>
"""
import re
import subprocess
import sys
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "client_spines/pack/CrimsonSolitaire/ak/music"
CODE = ROOT / "Audio/SolitaireMusic.cs"
CLIPS = [
    "m_sys_rglk1phantomcastle", "m_sys_rglk1secretstage", "m_sys_rglk1shop", "m_sys_rglk0suspective",
    "m_bat_rglk1normal1", "m_bat_rglk1normal2", "m_bat_rglk1phantomcastle", "m_bat_rglk1csghost", "m_bat_cswrtr",
]


def seconds(path):
    with wave.open(str(path)) as handle:
        return handle.getnframes() / handle.getframerate()


def main():
    source, rows = Path(sys.argv[1]), []
    for clip in CLIPS:
        loop, intro = source / f"{clip}_loop.wav", source / f"{clip}_intro.wav"
        parts = [intro, loop] if intro.exists() else [loop]
        inputs = [arg for part in parts for arg in ("-i", str(part))]
        join = "".join(f"[{i}:a]" for i in range(len(parts))) + f"concat=n={len(parts)}:v=0:a=1[a]"
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", *inputs, "-filter_complex", join, "-map", "[a]",
                        "-c:a", "libvorbis", "-q:a", "5", str(OUT / f"{clip}_loop.ogg")], check=True)
        start = seconds(intro) if intro.exists() else 0
        rows.append(f'        ["{clip}_loop"] = {start:.6f}')
        print(clip, f"前奏 {start:.2f}s 循环 {seconds(loop):.2f}s")
    text = CODE.read_text(encoding="utf-8")
    text = re.sub(r"(LoopStart = new\(\)\n    \{\n).*?(\n    \};)", lambda m: m[1] + ",\n".join(rows) + m[2], text, flags=re.S)
    CODE.write_text(text, encoding="utf-8", newline="\n")
    for old in OUT.glob("*.ogg"):
        if old.stem.removesuffix("_loop") not in CLIPS:
            old.unlink()
            print("去掉", old.name)


main()
