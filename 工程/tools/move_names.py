"""怪物招式名的唯一来源：怪物图鉴的按钮上会显示。运行 python tools/move_names.py 写回中英 monsters.json。

没写在这里的招式（同一招的第二段、换了意图的变体）不会出现在图鉴里。
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "localization"
PREFIX = "CRIMSON_SOLITAIRE_MONSTER_"

NAMES = {
    "AVENGER": "SLASH 斩击/Slash; STANCE 架势/Stance; TWIN 复仇连斩/Vengeful Cuts",
    "SARKAZ_CENTURION": "ORDER 号令/Command; CLEAVE 横扫/Cleave; CHOP 重劈/Chop",
    "SARKAZ_LANCER": "THRUST 连刺/Twin Thrust; SPRINT 冲锋准备/Sprint; IMPALE 贯穿/Impale",
    "SARKAZ_GREATSWORD": "SWEEP 回旋斩/Sweep; HEFT 举剑/Heft; CLEAVE 巨剑劈落/Greatsword Cleave",
    "SARKAZ_GRUDGE": "WAIT 待命/Vigil; BOLT 怨念弹/Grudge Bolts; CURSE 咒怨/Curse",
    "SARKAZ_HEXBLADE": "WAIT 待命/Vigil; SLASH 魔剑/Hex Slash; WARD 护咒/Ward; RUNE 刻印/Rune",
    "SARKAZ_CASTER": "CHANNEL 引导/Channel; SACRIFICE 献祭/Sacrifice",
    "SARKAZ_WARRIOR": "CLEAVE 斩击/Cleave; GUARD 戒备/Guard",
    "SMASHER": "SLAM 锤击/Slam; CRUSH 粉碎/Crush; BRACE 蓄势/Brace",
    "JESSELTON": "BOLT 狱警射击/Warden Shot; COAT 整装/Straighten; CUT 近身/Close In; LUNGE 突刺/Lunge; FLURRY 连环杀招/Killing Flurry; SHEATHE 收刀/Sheathe",
    "THEATER_ASSEMBLY": "HAUL 搬运/Haul; LOAD 加载/Load; SLAM 砸台/Slam; SPILL 倾倒/Spill",
    "SAD_LOCK": "SLAM 双锁/Twin Lock; MEND 自愈/Mend; TOLL 落幕/Final Toll; TWIN_TOLL 双锁落幕/Twin Final Toll",
    "OMINOUS_SHADE": "CUT 影斩/Shade Cut; SHROUD 遮影/Shroud; STAB 连刺/Stab",
    "LUCIEN": "CUT 血钻/Blood Diamond; SKILL 环斩/Ring Cut; SLIP_SUMMON 唤影/Call the Shade; SLIP 错位/Slip; SLIP_ENCORE 影子返场/Shade Encore; FINALE 终场/Finale",
    "ANNOUNCER": "PROD 催场/Prod; HUSH 压声/Hush",
    "MOUTHPIECE": "CALL 报幕/Announce; CUT 点名/Call Out; LASH 鞭笞/Lash; RECITE 念白/Recite; TEAR 撕掉剧本/Tear Up the Script",
    "LITTLE_SURPRISE": "DRIFT 飘近/Drift; HOVER 悬停/Hover; BURST 拆礼/Unwrap",
    "LAUGHING_AUDIENCE": "SLASH 喝彩/Cheer; ENCORE 再来一出/Encore; PELT 投掷/Pelt",
    "SHACKLED_PRISONER": "JAB 挥拳/Jab; SHOVE 推撞/Shove; BREAK 挣脱/Break Free; RIOT 暴起/Riot",
    "STRONG_PRISONER": "SWING 抡锁/Swing; BREAK 挣脱/Break Free; SMASH 重砸/Smash; POUND 连砸/Pound",
    "FISTBLADE": "FLURRY 拳刃/Fistblades; PRESS 逼近/Press; BRACE 闪步/Blade Step",
    "BOXER_PRISONER": "PUNCH 直拳/Punch; BREAK 挣脱/Break Free; HAYMAKER 重拳/Haymaker; FLURRY 连拳/Flurry",
    "ARCHER_PRISONER": "SHOT 射击/Shot; AIM 搭箭/Nock; FREE_SHOT 破甲箭/Piercing Shot; VOLLEY 连射/Volley",
    "PHALANX_SOLDIER": "THRUST 突刺/Thrust; LOCKSTEP 锁阵/Lockstep; ADVANCE 推进/Advance",
    "DUBLINN_FLYER": "STRAFE 扫射/Strafe; DIVE 俯冲/Dive; DAZED 坠地/Grounded; SLASH 劈砍/Slash; RELAUNCH 再次升空/Relaunch",
    "DUBLINN_EVOCATOR": "IGNITE 点燃/Ignite; FIREBALL 火球/Fireball; SPARK 火花/Spark",
    "DUBLINN_HOUND": "BITE 撕咬/Bite; PROWL 环伺/Prowl; POUNCE 扑击/Pounce",
    "DUBLINN_GUARD": "BASH 盾击/Bash; FORTIFY 固守/Fortify; HEAVY 重击/Heavy Blow",
    "WIZARD_PRISONER": "CHANT 吟唱/Chant; BOLT 法术弹/Arts Bolts; CURSE 诅咒/Curse",
    "BOMBTAIL": "DROP 投弹/Drop; PASS 掠过/Pass",
    "BULLY": "STARE 瞪视/Stare; CHARGE 冲撞/Charge; GRAB 揪住/Grab",
    "GRAVESTONE": "SMASH 砸击/Smash; RUBBLE 碎石/Rubble; PETRIFY 石化/Petrify; RISE 苏醒/Rise; AIR_SMASH 凌空砸击/Falling Smash; QUAKE 震地/Quake",
    "RAT_KING": "SING 唱沙/Singing Sand; PRISON 沙狱/Sand Prison; VEIL 沙障/Sand Veil",
    "FROST_STAG": "GUARD 顶角/Antler Guard; FLURRY 连斩/Flurry; MOURNING_FLURRY 悼别连斩/Mourning Flurry",
    "SNOW_DOE": "SLASH 寒刃/Cold Blade; GUARD 凝霜/Frost Guard; FLURRY 风雪/Snowstorm",
    "ABANDONED": "SLASH 斩击/Slash; FLURRY 连打/Flurry; REST 停手/Rest",
    "WANDERING_PUPPET": "PLAY 拨弦/Pluck; NOTE 弱音/Soft Note; CHORD 和弦/Chord; TUTTI 齐奏/Tutti",
    "BRUISER": "BREATH 提劲/Psych Up; FLURRY 连拳/Flurry; BRACE 顶撞/Shove",
    "WINTER_HOUND": "BITE 扑咬/Bite; PROWL 环伺/Prowl; POUNCE 扑击/Pounce",
    "BLOODBOIL_APPRENTICE": "SLASH 劈砍/Slash; REND 撕裂/Rend; GUARD 架盾/Guard; TWIN 连斩/Twin Slash",
    "MORTAR_GUNNER": "LOAD 装填/Load; SHELL 炮击/Shell; PISTOL 近射/Point Blank",
    "GHOST": "SLIP 渗透/Slip; LUNGE 突袭/Lunge; FADE 隐没/Fade; STEP 闪步/Blade Step",
    "GHOST_LEADER": "SLIP 渗透/Slip; LUNGE 突袭/Lunge; FADE 隐没/Fade; STEP 闪步/Blade Step",
    "BLOODBOIL_ELITE": "SLASH 劈砍/Slash; REND 撕裂/Rend; GUARD 架盾/Guard; FRENZY 愈战愈勇/Frenzy",
    "VETERAN_BRUISER": "FLURRY 连打/Flurry; HAYMAKER 重拳/Haymaker; GUARD 架势/Stance",
    "SICILIAN": "SHOT 瞄准射击/Aimed Shot; SHOT_AGAIN 连射/Burst; FALL_BACK 后撤/Fall Back",
    "W_MERCENARY": "GIFT 见面礼/A Little Gift; GRENADE 榴弹连射/Grenades; STEP 边退边打/Parting Shot; FINALE 礼花/Fireworks; PARTY 狂欢/Party Time",
    "TIACAUH_CHAMPION": "SLASH 劈砍/Slash; TAUNT 叫阵/Challenge; CRUSH 决胜一击/Deciding Blow",
    "ICEFIELD_CASTER": "BOLT 冰刺/Ice Spike; WARD 冰障/Ice Ward",
    "ICEFIELD_BERSERKER": "CHOP 寒斧/Frost Axe; FRENZY 狂斩/Frenzy; ROAR 战吼/War Cry",
    "IMPERIAL_FORERUNNER": "MARK 标定/Mark; SPARK 电击/Shock; BARRAGE 炮击/Barrage",
    "RIFTBEAST_MATRIARCH": "BITE 撕咬/Maul; POUNCE 扑杀/Pounce; PROWL 环伺/Prowl",
    "WINTERWISP_SHAMAN": "CURSE 咒缚/Hex; LEECH 汲血/Leech; RITE 血祭/Blood Rite",
    "JET_MAN": "SLASH 划砍/Slash; LIFT 升空/Liftoff; DIVE 俯冲/Dive; CRASH 坠地/Crash; STRAFE 扫射/Strafe",
    "LOST_COLOSSUS": "SLAM 踏碎/Stomp; STONE 投石/Hurl Stone; BRACE 伫立/Stand; CRUSH 碾压/Crush; BOULDER 举石/Heave Boulder",
    "HOWLING_APPRENTICE": "BASH 撞盾/Shield Bash; GUARD 举盾/Brace; HOWL 呼啸/Howl",
    "NAMELESS_KNIGHT": "SLASH 劈砍/Slash; GUARD 盾击/Shield Strike; HEAVY 重斩/Heavy Slash",
    "TRAINING_PINCERBEAST": "BITE 钳咬/Bite; CURL 蜷缩/Curl Up; POUNCE 扑击/Pounce",
    "CRIMSON_SINGER": "SONG 高歌/Aria; REFRAIN 副歌/Refrain; TRILL 颤音/Trill; ENCORE 返场/Encore",
    "PLAYWRIGHT": "LINE 一行/A Line; MARGIN 批注/Annotate; PAGE 翻页/Turn the Page; CLIMAX 高潮/Climax; NEW_CHAPTER 另起一章/New Chapter; QUILL 笔锋/Quill; REVISE 改稿/Revise; FINALE 终幕/Final Act",
    "SARKAZ_SENTRY": "STAB 突刺/Stab; PATROL 巡逻/Patrol; FLURRY 连刺/Flurry",
}


def main():
    for lang, side in (("zhs", 0), ("eng", 1)):
        path = ROOT / lang / "monsters.json"
        old = json.loads(path.read_text(encoding="utf-8"))
        table = {k: v for k, v in old.items() if ".moves." not in k}
        # 台词之类不是招式名的键原样留下。
        table.update({k: v for k, v in old.items() if ".moves." in k and not k.endswith(".title")})
        for monster, line in NAMES.items():
            assert f"{PREFIX}{monster}.name" in table, monster
            for item in line.split("; "):
                move, names = item.split(" ", 1)
                table[f"{PREFIX}{monster}.moves.{move}.title"] = names.split("/")[side]
        lost = [k for k in old if k not in table]
        path.write_text(json.dumps(dict(sorted(table.items())), ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
        print(lang, len(old), "->", len(table), "去掉", lost)


main()
