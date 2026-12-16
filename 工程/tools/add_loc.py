"""Insert the new encounter, monster, and power strings."""

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "localization"

MONSTERS = {
    "zhs": {
        "WINTER_HOUND": ("冬灵猎犬", {"BITE_MOVE": "扑咬", "POUNCE_MOVE": "扑击"}),
        "MORTAR_GUNNER": ("炮手", {"LOAD_MOVE": "装填", "SHELL_MOVE": "炮击"}),
        "GHOST_LEADER": ("幽灵组长", {"SLIP_MOVE": "渗透", "FADE_MOVE": "隐没", "HUSH_MOVE": "敛息"}),
        "FISTBLADE": ("拳刃武士", {"FLURRY_MOVE": "拳刃", "PRESS_MOVE": "连打", "BRACE_MOVE": "收势"}),
        "SHACKLED_PRISONER": ("普通囚犯", {"JAB_MOVE": "挥拳", "SHOVE_MOVE": "推撞", "BREAK_MOVE": "挣脱", "RIOT_MOVE": "暴起"}),
        "ARCHER_PRISONER": ("射手囚犯", {"AIM_MOVE": "搭箭", "SHOT_MOVE": "射击"}),
        "PHALANX_SOLDIER": ("深池方阵战士", {"THRUST_MOVE": "突刺", "LOCKSTEP_MOVE": "锁阵"}),
        "GRAVESTONE": ("守墓石像", {"SMASH_MOVE": "砸击", "PETRIFY_MOVE": "石化", "RISE_MOVE": "苏醒"}),
        "LOST_COLOSSUS": ("迷路的巨像", {"SLAM_MOVE": "踏碎", "STONE_MOVE": "投石", "BRACE_MOVE": "伫立"}),
        "JET_MAN": ("喷气人", {"SLASH_MOVE": "划砍", "LIFT_MOVE": "升空", "DIVE_MOVE": "俯冲"}),
        "RAT_KING": ("鼠王", {"SING_MOVE": "唱沙", "PRISON_MOVE": "沙狱", "VEIL_MOVE": "沙障"}),
        "JESSELTON": ("杰斯顿·威廉姆斯", {"BOLT_MOVE": "狱警射击", "COAT_MOVE": "整装", "CUT_MOVE": "近身"}),
        "MOUTHPIECE": ("剧团喉舌", {"CALL_MOVE": "报幕", "CUT_MOVE": "点名", "LASH_MOVE": "鞭笞"}),
        "ANNOUNCER": ("报幕助手", {"PROD_MOVE": "催场", "HUSH_MOVE": "压声"}),
        "PLAYWRIGHT": ("剧作家", {"LINE_MOVE": "一行", "PAGE_MOVE": "翻页", "MARGIN_MOVE": "留白"}),
    },
    "eng": {
        "WINTER_HOUND": ("Winterwisp Hound", {"BITE_MOVE": "Bite", "POUNCE_MOVE": "Pounce"}),
        "MORTAR_GUNNER": ("Artillery", {"LOAD_MOVE": "Load", "SHELL_MOVE": "Shell"}),
        "GHOST_LEADER": ("Ghost Leader", {"SLIP_MOVE": "Slip", "FADE_MOVE": "Fade", "HUSH_MOVE": "Hush"}),
        "FISTBLADE": ("Fistblade", {"FLURRY_MOVE": "Flurry", "PRESS_MOVE": "Press", "BRACE_MOVE": "Brace"}),
        "SHACKLED_PRISONER": ("Prisoner", {"JAB_MOVE": "Jab", "SHOVE_MOVE": "Shove", "BREAK_MOVE": "Break Free", "RIOT_MOVE": "Riot"}),
        "ARCHER_PRISONER": ("Prisoner Archer", {"AIM_MOVE": "Nock", "SHOT_MOVE": "Shot"}),
        "PHALANX_SOLDIER": ("Dublinn Phalanx", {"THRUST_MOVE": "Thrust", "LOCKSTEP_MOVE": "Lockstep"}),
        "GRAVESTONE": ("Tombkeeper Statue", {"SMASH_MOVE": "Smash", "PETRIFY_MOVE": "Petrify", "RISE_MOVE": "Rise"}),
        "LOST_COLOSSUS": ("Lost Colossus", {"SLAM_MOVE": "Slam", "STONE_MOVE": "Hurl Stone", "BRACE_MOVE": "Stand"}),
        "JET_MAN": ("Jet", {"SLASH_MOVE": "Slash", "LIFT_MOVE": "Liftoff", "DIVE_MOVE": "Dive"}),
        "RAT_KING": ("Rat King", {"SING_MOVE": "Sand Song", "PRISON_MOVE": "Sand Prison", "VEIL_MOVE": "Sand Veil"}),
        "JESSELTON": ("Jesselton Williams", {"BOLT_MOVE": "Warden Shot", "COAT_MOVE": "Straighten", "CUT_MOVE": "Close In"}),
        "MOUTHPIECE": ("Troupe Mouthpiece", {"CALL_MOVE": "Announce", "CUT_MOVE": "Call Out", "LASH_MOVE": "Lash"}),
        "ANNOUNCER": ("Announcer", {"PROD_MOVE": "Prod", "HUSH_MOVE": "Hush"}),
        "PLAYWRIGHT": ("Playwright", {"LINE_MOVE": "A Line", "PAGE_MOVE": "Turn the Page", "MARGIN_MOVE": "Margin"}),
    },
}

POWERS = {
    "zhs": {
        "SHACKLED_POWER": ("禁锢", "攻击伤害降低。层数耗尽后挣脱。"),
        "PHALANX_LINK_POWER": ("方阵", "附近每有一名方阵战士，受到的伤害降低 20%，最多 40%。"),
        "SCRIPT_WARD_POWER": ("剧本", "报幕助手还在场上时，不受伤害。助手倒下时，这份保护挡不住那一下反噬。"),
        "SPOTLIGHT_POWER": ("聚光", "你造成的攻击伤害降低 15%。你的回合开始时受到 3 点伤害。"),
        "WARDEN_COAT_POWER": ("狱警外衣", "受到的伤害降低 35%。换成杀手之后，这层外衣会脱掉。"),
        "SAND_BARRIER_POWER": ("沙障", "还留有格挡时，受到的伤害降低 30%。"),
        "INK_POWER": ("行文", "你造成的攻击伤害降低 20%。你的回合结束后少一层。"),
    },
    "eng": {
        "SHACKLED_POWER": ("Shackled", "Attack damage is reduced. Breaking the last stack sets the prisoner free."),
        "PHALANX_LINK_POWER": ("Phalanx", "Each other phalanx soldier reduces damage taken by 20%, up to 40%."),
        "SCRIPT_WARD_POWER": ("The Script", "While an Announcer is on the field, this takes no damage. An Announcer's death still cuts through."),
        "SPOTLIGHT_POWER": ("Spotlight", "Your attack damage is reduced by 15%. You take 3 damage at the start of your turn."),
        "WARDEN_COAT_POWER": ("Warden's Coat", "Damage taken is reduced by 35%. The coat comes off when the killer steps out."),
        "SAND_BARRIER_POWER": ("Sand Barrier", "While this still has Block, damage taken is reduced by 30%."),
        "INK_POWER": ("Ink", "Your attack damage is reduced by 20%. Lose 1 stack at the end of your turn."),
    },
}

ENCOUNTERS = {
    "zhs": {
        "WINTER_KENNEL_WEAK": ("冬灵围栏", "{character}被[gold]{encounter}[/gold]的猎犬扑倒了。"),
        "FIST_DRILL_WEAK": ("拳刃操练", "{character}倒在了[gold]{encounter}[/gold]的拳刃下。"),
        "SALUTE_NORMAL": ("礼炮", "{character}被[gold]{encounter}[/gold]的炮弹掀翻了。"),
        "GHOST_LEAD_NORMAL": ("渗透组长", "{character}没能看清[gold]{encounter}[/gold]。"),
        "BLADE_COURT_NORMAL": ("庭前拳刃", "{character}被[gold]{encounter}[/gold]围住了。"),
        "PRISON_YARD_NORMAL": ("放风", "{character}没能走出[gold]{encounter}[/gold]。"),
        "LEADER_LINE_NORMAL": ("组长带队", "{character}被[gold]{encounter}[/gold]拆开了。"),
        "INFILTRATION_ELITE": ("深入渗透", "{character}在[gold]{encounter}[/gold]里失去了踪影。"),
        "BATTERY_ELITE": ("炮位", "{character}被[gold]{encounter}[/gold]的齐射淹没了。"),
        "COLOSSUS_BOSS": ("开门请当心", "{character}被[gold]{encounter}[/gold]的石块砸倒了。"),
        "JET_BOSS": ("大盗当头", "{character}被[gold]{encounter}[/gold]从天上撞了下来。"),
        "WINTER_HOUNDS_WEAK": ("猎犬出栏", "{character}被[gold]{encounter}[/gold]拖倒了。"),
        "SHACKLES_WEAK": ("戴枷", "{character}倒在了[gold]{encounter}[/gold]的拳头下。"),
        "PREMIERE_NORMAL": ("首演", "{character}被[gold]{encounter}[/gold]挤下了舞台。"),
        "CONVERSION_NORMAL": ("感化", "{character}没能从[gold]{encounter}[/gold]里脱身。"),
        "MASON_NORMAL": ("雕匠与石像", "{character}被[gold]{encounter}[/gold]的方阵挡住了。"),
        "KENNEL_NORMAL": ("斗兽笼", "{character}被[gold]{encounter}[/gold]围猎了。"),
        "AUDIENCE_BRAWL_NORMAL": ("起哄", "{character}被[gold]{encounter}[/gold]的看客推倒了。"),
        "GRAVESTONE_ELITE": ("守墓", "{character}被[gold]{encounter}[/gold]砸进了石堆。"),
        "RAT_KING_ELITE": ("烟花秀", "{character}被[gold]{encounter}[/gold]的沙暴吞没了。"),
        "PHALANX_ELITE": ("深池方阵", "{character}没能敲开[gold]{encounter}[/gold]。"),
        "SHACKLED_HALL_WEAK": ("廊下", "{character}在[gold]{encounter}[/gold]里被绊住了。"),
        "GHOST_PAIR_WEAK": ("双影", "{character}跟丢了[gold]{encounter}[/gold]。"),
        "CRISIS_NORMAL": ("危机四伏", "{character}没能逃出[gold]{encounter}[/gold]。"),
        "FACTORY_NORMAL": ("礼物工坊", "{character}被[gold]{encounter}[/gold]的礼物砸中了。"),
        "BLADE_GALLERY_NORMAL": ("看台拳刃", "{character}倒在了[gold]{encounter}[/gold]的看台上。"),
        "RED_FOG_NORMAL": ("红雾弥漫", "{character}迷失在[gold]{encounter}[/gold]里。"),
        "DRESS_REHEARSAL_ELITE": ("终场彩排", "{character}被[gold]{encounter}[/gold]的道具压住了。"),
        "JESSELTON_ELITE": ("无序盛宴", "{character}被[gold]{encounter}[/gold]换了身份的人放倒了。"),
        "PLAYWRIGHT_ELITE": ("再启新篇", "{character}被[gold]{encounter}[/gold]写进了下一页。"),
        "MOUTHPIECE_BOSS": ("诸事不顺", "{character}被[gold]{encounter}[/gold]报出了名字。"),
    },
    "eng": {
        "WINTER_KENNEL_WEAK": ("Winter Kennel", "{character} was pulled down by [gold]{encounter}[/gold]."),
        "FIST_DRILL_WEAK": ("Fistblade Drill", "{character} fell to the blades of [gold]{encounter}[/gold]."),
        "SALUTE_NORMAL": ("Salute", "{character} was thrown by the shells of [gold]{encounter}[/gold]."),
        "GHOST_LEAD_NORMAL": ("Lead Infiltration", "{character} never saw [gold]{encounter}[/gold] clearly."),
        "BLADE_COURT_NORMAL": ("Courtyard Blades", "{character} was surrounded by [gold]{encounter}[/gold]."),
        "PRISON_YARD_NORMAL": ("Yard Time", "{character} did not walk out of [gold]{encounter}[/gold]."),
        "LEADER_LINE_NORMAL": ("Leader's Line", "{character} was taken apart by [gold]{encounter}[/gold]."),
        "INFILTRATION_ELITE": ("Deep Infiltration", "{character} disappeared inside [gold]{encounter}[/gold]."),
        "BATTERY_ELITE": ("Battery", "{character} was buried by the volley of [gold]{encounter}[/gold]."),
        "COLOSSUS_BOSS": ("Mind the Door", "{character} was crushed by the stones of [gold]{encounter}[/gold]."),
        "JET_BOSS": ("Thief Overhead", "{character} was knocked out of the air by [gold]{encounter}[/gold]."),
        "WINTER_HOUNDS_WEAK": ("Hounds Loose", "{character} was dragged down by [gold]{encounter}[/gold]."),
        "SHACKLES_WEAK": ("In Irons", "{character} fell to the fists of [gold]{encounter}[/gold]."),
        "PREMIERE_NORMAL": ("Premiere", "{character} was shoved off the stage of [gold]{encounter}[/gold]."),
        "CONVERSION_NORMAL": ("Conversion", "{character} could not get free of [gold]{encounter}[/gold]."),
        "MASON_NORMAL": ("Mason and Statue", "{character} was stopped by the line of [gold]{encounter}[/gold]."),
        "KENNEL_NORMAL": ("Beast Cage", "{character} was hunted down by [gold]{encounter}[/gold]."),
        "AUDIENCE_BRAWL_NORMAL": ("Heckling", "{character} was pushed over by the crowd of [gold]{encounter}[/gold]."),
        "GRAVESTONE_ELITE": ("Tombkeeping", "{character} was driven into the stones of [gold]{encounter}[/gold]."),
        "RAT_KING_ELITE": ("Fireworks", "{character} was swallowed by the sand of [gold]{encounter}[/gold]."),
        "PHALANX_ELITE": ("Dublinn Phalanx", "{character} could not break [gold]{encounter}[/gold]."),
        "SHACKLED_HALL_WEAK": ("Under the Gallery", "{character} was tripped inside [gold]{encounter}[/gold]."),
        "GHOST_PAIR_WEAK": ("Two Shades", "{character} lost track of [gold]{encounter}[/gold]."),
        "CRISIS_NORMAL": ("Crisis", "{character} could not escape [gold]{encounter}[/gold]."),
        "FACTORY_NORMAL": ("Gift Workshop", "{character} was struck by the gifts of [gold]{encounter}[/gold]."),
        "BLADE_GALLERY_NORMAL": ("Gallery Blades", "{character} fell in the gallery of [gold]{encounter}[/gold]."),
        "RED_FOG_NORMAL": ("Red Fog", "{character} was lost in [gold]{encounter}[/gold]."),
        "DRESS_REHEARSAL_ELITE": ("Dress Rehearsal", "{character} was pinned by the props of [gold]{encounter}[/gold]."),
        "JESSELTON_ELITE": ("Disorderly Feast", "{character} was cut down by the changing face of [gold]{encounter}[/gold]."),
        "PLAYWRIGHT_ELITE": ("Begin Again", "{character} was written onto the next page of [gold]{encounter}[/gold]."),
        "MOUTHPIECE_BOSS": ("All Goes Awry", "{character} was named by [gold]{encounter}[/gold]."),
    },
}


def merge(path: Path, entries: dict) -> None:
    data = json.loads(path.read_text(encoding="utf-8"))
    data.update(entries)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def monster_entries(language: str) -> dict:
    entries = {}
    for key, (name, moves) in MONSTERS[language].items():
        entries[f"CRIMSON_SOLITAIRE_MONSTER_{key}.name"] = name
        for move, title in moves.items():
            entries[f"CRIMSON_SOLITAIRE_MONSTER_{key}.moves.{move}.title"] = title
            short = move.removesuffix("_MOVE")
            entries[f"CRIMSON_SOLITAIRE_MONSTER_{key}.moves.{short}.title"] = title
    return entries


def power_entries(language: str) -> dict:
    entries = {}
    for key, (title, description) in POWERS[language].items():
        entries[f"CRIMSON_SOLITAIRE_POWER_{key}.title"] = title
        entries[f"CRIMSON_SOLITAIRE_POWER_{key}.description"] = description
    return entries


def encounter_entries(language: str) -> dict:
    entries = {}
    for key, (title, loss) in ENCOUNTERS[language].items():
        entries[f"CRIMSON_SOLITAIRE_ENCOUNTER_{key}.title"] = title
        entries[f"CRIMSON_SOLITAIRE_ENCOUNTER_{key}.loss"] = loss
    return entries


def main() -> None:
    for language in ("zhs", "eng"):
        merge(ROOT / language / "monsters.json", monster_entries(language))
        merge(ROOT / language / "powers.json", power_entries(language))
        merge(ROOT / language / "encounters.json", encounter_entries(language))
        print(language)


if __name__ == "__main__":
    main()
