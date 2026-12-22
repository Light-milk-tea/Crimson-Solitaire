"""生成联机剧本并启动两个沙盒进程。用法：python coop.py <名字> <幕 1-4> [只打包含此词的遭遇] [回合数]
      python coop.py <名字> events <幕 1-3> [只测包含此词的事件] [遍数]
      python coop.py <名字> next      带初幕从第三幕走进第四幕

每场：两人各打一张攻击，只给第二个人格挡，再空过几个回合，中途回满血，最后直接获胜，并核对两边状态。
"""
import json, os, pathlib, re, subprocess, sys, time

ROOT = pathlib.Path(os.path.expandvars(r"%TEMP%")) / "cs_audit"
BOX = ROOT / "sandbox"
HERE = pathlib.Path(__file__).parent
# 会自爆的怪活不满全程，单独少打几回合。
SHORT = {"SURPRISE_WEAK": 2, "FIST_SURPRISE_NORMAL": 2}
ACTS = ["SUNSET_COURT", "HOMELAND", "BLOOD_MOON", "THIRST_HALL"]


def fights(act):
    rows = {}
    for bench in ("bench_reg",):
        path = ROOT / bench / "bench.jsonl"
        for line in path.read_text(encoding="utf-8").splitlines() if path.exists() else []:
            row = json.loads(line)
            if row["kind"] == "fight" and row["act"] == act:
                rows[row["id"]] = row
    return list(rows.items())


def script(act, only, turns):
    lines = ["players IRONCLAD SILENT", f"host: act {act + 1}"]
    for n, (fight, row) in enumerate(f for f in fights(act) if only in f[0]):
        # 联机血量翻倍。每回合平均削一点，留最后一口气，让换阶段和死亡触发都发生。
        biggest = max(int(hp) for hp in re.findall(r"/(\d+)b", row["turns"][0]["intents"]))
        chip = max(1, int(biggest * 2 / (turns + 1.5)))
        rounds = next((n for key, n in SHORT.items() if fight.endswith("ENCOUNTER_" + key)), turns)
        lines += ["host: heal 999", "client1: heal 999", f"host: fight {fight} {1000 + n}", "all: wait combat-started",
                  "host: card STRIKE_IRONCLAD", "host: play STRIKE_IRONCLAD 2",
                  "client1: card STRIKE_SILENT", "client1: play STRIKE_SILENT 2"]
        for turn in range(rounds):
            lines.append("client1: block 40" if turn % 2 else "host: block 40")
            lines += ["all: endturn", "all: wait turn-started", "host: heal 999", "client1: heal 999", f"host: damage {chip}"]
        lines += ["all: expect in-sync", "host: win"]
    return "\n".join(lines) + "\n"


def events(act, only, passes):
    source = (HERE.parent / "工程/SunsetCourt/Events.cs").read_text(encoding="utf-8-sig")
    block = re.search(rf"Type\[\] Act{['One', 'Two', 'Three'][act]} =(.*?)\];", source, re.S).group(1)
    lines = ["players IRONCLAD SILENT", f"host: act {act + 1}"]
    # 信物只给一个人，另一个人的对应选项是锁着的。
    lines += [f"host: relic add CRIMSON_SOLITAIRE_RELIC_{r}" for r in ("BROKEN_DOLL", "KAND_FLOWER", "FRIENDSHIP_PROOF")]
    for n in range(passes):
        for kind in re.findall(r"typeof\((\w+)\)", block):
            if only not in kind:
                continue
            body = re.search(rf"class {kind} : (\w+)(.*?)\n}}", source, re.S)
            fights = body.group(1) == "FightEvent" or "Fight<" in body.group(2)
            slug = re.sub(r"(?<!^)([A-Z])", r"_\1", kind).upper()
            lines += ["host: heal 999", "client1: heal 999", "host: gold 200", "client1: gold 60", f"host: crimsonevent CRIMSON_SOLITAIRE_EVENT_{slug}"]
            if fights and n % 2 == 0:
                lines += ["all: wait combat-started", "all: endturn", "all: wait turn-started", "host: win", "all: wait 4"]
            lines += ["all: wait 7", "all: expect in-sync"]
    return "\n".join(lines) + "\n"


def nextact():
    lines = ["players IRONCLAD SILENT", "host: act 3", "client1: relic add CRIMSON_SOLITAIRE_RELIC_FIRST_PAGE", "host: crimsonnext", "all: wait 3", "all: expect in-sync",
             "host: fight CRIMSON_SOLITAIRE_ENCOUNTER_PLAYWRIGHT_BOSS 7", "all: wait combat-started", "all: endturn", "all: wait turn-started", "all: expect in-sync", "host: win"]
    return "\n".join(lines) + "\n"


def check(name):
    """选过选项却没走到结尾的事件，就是会把人卡住的。"""
    run = ROOT / f"coop_{name}"
    for peer in ("host", "client1"):
        rows = [json.loads(line) for line in (run / f"out_{peer}" / "bench.jsonl").read_text(encoding="utf-8").splitlines()]
        open_id, chosen, ended, stuck = None, set(), 0, []
        for row in rows:
            if row["problem"]:
                stuck.append((row["id"], row["problem"][:200]))
            elif row["kind"] == "hidden":
                print("  界面被盖住", row["id"], row["screen"], "地图开着" if row["map"] else "", row["self"], row["stack"])
            elif row["kind"] == "coop_begin":
                if open_id:
                    stuck.append((open_id, "没有走到结尾"))
                open_id = row["id"]
            elif row["kind"] == "coop_end":
                open_id, ended = None, ended + 1
            else:
                chosen.add(row["option"])
        if open_id:
            stuck.append((open_id, "没有走到结尾"))
        last = (run / f"{peer}.log").read_text(encoding="utf-8").splitlines()[-2][:400]
        print(peer, "走完", ended, "个事件，选过", len(chosen), "个选项，卡住", stuck, "\n   ", last)


def main():
    name, mode, rest = sys.argv[1], sys.argv[2], sys.argv[3:]
    if mode == "check":
        return check(name)
    if mode == "events":
        text = events(int(rest[0]) - 1, rest[1] if len(rest) > 1 else "", int(rest[2]) if len(rest) > 2 else 3)
    elif mode == "next":
        text = nextact()
    else:
        text = script(int(mode) - 1, rest[0] if rest else "", int(rest[1]) if len(rest) > 1 else 7)
    # 一场联机就是两个游戏。还有别的在跑就不开，多了整台电脑都会卡死。
    alive = subprocess.run(["tasklist", "/fi", "imagename eq SlayTheSpire2.exe", "/nh"], capture_output=True).stdout.count(b"SlayTheSpire2")
    if alive:
        sys.exit(f"还有 {alive} 个游戏在跑，等它们结束再开。")
    run = ROOT / f"coop_{name}"
    if run.exists():
        subprocess.run(["cmd", "/c", "rmdir", "/s", "/q", str(run)], check=True)
    (run / "sync").mkdir(parents=True)
    (run / "play.txt").write_text(text, encoding="utf-8", newline="\n")
    games = []
    for index, peer in enumerate(("host", "client1")):
        settings = run / peer / "SlayTheSpire2" / "default" / "1"
        settings.mkdir(parents=True)
        (settings / "settings.save").write_bytes((BOX / "settings_template.save").read_bytes())
        out = run / f"out_{peer}"
        out.mkdir()
        (run / f"{peer}.json").write_text(json.dumps({"Out": out.as_posix(), "Coop": True, "Peer": index if mode == "events" else -1,
             "Acts": [f"CRIMSON_SOLITAIRE_ACT_{a}_ACT" for a in (ACTS[:3] if mode == "next" else ACTS)]}), encoding="utf-8")
        games.append(subprocess.Popen([str(BOX / "SlayTheSpire2.exe"), "--force-steam=off", f"--bench={(run / (peer + '.json')).as_posix()}",
                          f"--scenario={(run / 'play.txt').as_posix()}", f"--mp-peer={peer}", "--mp-port=33900", f"--mp-sync={run / 'sync'}",
                          "--seed=CRIMSONCO", "--fast-mode=Instant", f"--log-file={(run / (peer + '.log')).as_posix()}"],
                         cwd=BOX, env={**os.environ, "APPDATA": str(run / peer)},
                         creationflags=subprocess.BELOW_NORMAL_PRIORITY_CLASS))
    # 等两边都退出才算完，最多 15 分钟。
    limit = time.time() + 900
    while time.time() < limit and any(game.poll() is None for game in games):
        time.sleep(2)
    for game in games:
        if game.poll() is None:
            print("超时，强制关闭")
            game.kill()
    print(run)
    for peer in ("host", "client1"):
        lines = (run / f"{peer}.log").read_text(encoding="utf-8", errors="replace").splitlines()
        print(peer, *[line[:300] for line in lines if re.search(r"in-sync|desync|diverg|FAIL|result|Scenario", line)][-6:], sep="\n   ")


main()
