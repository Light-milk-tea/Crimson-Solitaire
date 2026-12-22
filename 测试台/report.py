"""汇总测试台结果：按幕和房型列出每场的平均回合数、掉血、单回合最大掉血和异常。"""
import json, sys, os, collections, statistics as st
root = os.path.join(os.environ["LOCALAPPDATA"], "Temp", "cs_audit")
rows, bad = collections.defaultdict(list), []
for name in sys.argv[1:]:
    path = os.path.join(root, "bench_" + name, "bench.jsonl")
    last = None
    for line in open(path, encoding="utf8"):
        d = json.loads(line); last = d["kind"]
        if d["kind"] == "fight":
            d["set"] = "原版" if name.startswith("v") else "本作"
            rows[d["act"], {"Monster": "弱" if d["weak"] else "普通", "Elite": "精英", "Boss": "首领"}[d["room"]], d["set"], d["id"].replace("CRIMSON_SOLITAIRE_ENCOUNTER_", "")].append(d)
            if d["problem"]: bad.append((d["id"], d["repeat"], d["problem"][:400]))
        elif d["kind"] in ("crash", "nocard"): bad.append((name, d["kind"], str(d)[:600]))
    if last != "done": bad.append((name, "未跑完", last))
order = {"弱": 0, "普通": 1, "精英": 2, "首领": 3}
for key in sorted(rows, key=lambda k: (k[0], order[k[1]], k[2], st.mean(x["lost"] for x in rows[k]))):
    r = rows[key]
    print(f"{key[0]+1}幕 {key[1]:<3}{key[2]} {key[3]:<34} 血{st.mean(x['enemyHp'] for x in r):>5.0f}  回合{st.mean(x['rounds'] for x in r):>5.1f}  掉血{st.mean(x['lost'] for x in r):>6.1f}  最重{max(x['worst'] for x in r):>4}")
print("\n异常", len(bad))
for b in bad: print(b)

# 再扫一遍游戏自己的日志，资源缺失和抛出的异常不会让战斗失败，只会出现在这里。
import glob, re
for name in sys.argv[1:]:
    seen = collections.Counter()
    for log in glob.glob(os.path.join(root, "sandbox", "appdata_" + name, "**", "godot*.log"), recursive=True):
        for line in open(log, encoding="utf8", errors="replace"):
            if re.search(r"No loader found|缺少|could not find '|\[ERROR\]|Exception", line) or (line.startswith("[WARN]") and "No loc" in line):
                seen[re.sub(r"0x[0-9a-f]+|\d{4,}", "#", line.strip())[:220]] += 1
    print(f"\n{name} 日志问题 {len(seen)}")
    for line, count in seen.most_common(15): print(count, line)
