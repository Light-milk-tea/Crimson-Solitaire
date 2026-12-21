# 能力说明的唯一来源，可反复运行：python tools\power_text.py
# 游戏只在 smartDescription 里填 {Amount}；description 是没有数值时（图鉴、悬停预览）用的，不能带变量。
# 写法：「N」变蓝色数字，『词』变金色关键词，@ 代表当前层数。
import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent / "localization"

# 键: (中名, 中静态, 中动态或 None, 英名, 英静态, 英动态或 None)
TEXT = {
    # ── 通用 ──
    "BLADE_DANCE": ("闪步", "本回合内，攻击牌对它造成的伤害变为「0」。技能和能力造成的伤害照常。", None,
                    "Blade Step", "Attacks deal「0」damage to it this turn. Damage from Skills and Powers is unaffected.", None),
    "SWORN": ("同仇", "有同伴倒下时，获得『力量』。", "有同伴倒下时，获得「@」点『力量』。",
              "Sworn", "Gains『Strength』when an ally dies.", "Gains「@」『Strength』when an ally dies."),
    "CASTER_ARMOR": ("法术护甲", "攻击牌对它造成的伤害降低「40%」。", None,
                     "Arts Armor", "Takes「40%」less damage from Attacks.", None),
    "CHARGE": ("蓄力", "本回合内失去足够多的生命时，下一次重击的伤害减半。", "本回合内再失去「@」点生命，下一次重击的伤害就会减半。",
               "Winding Up", "If it loses enough HP this turn, its next heavy blow deals half damage.", "If it loses「@」more HP this turn, its next heavy blow deals half damage."),
    "FLY": ("升空", "攻击牌对它造成的伤害降低「50%」。如果俯冲被完全『格挡』，它会坠地，跳过下一次行动。", None,
            "Airborne", "Takes「50%」less damage from Attacks. If its Dive is fully『Blocked』, it crashes and skips its next move.", None),
    "FUSE": ("引信", "达到「2」层后，下一次行动是爆炸。在那之前将它击倒就不会爆炸。", None,
             "Fuse", "At「2」stacks, its next move is an explosion. Kill it first and nothing blows up.", None),
    "HOWLING_ARMOR": ("呼啸盔甲", "受到的攻击伤害降低「50%」。每回合减少「1」层。", "受到的攻击伤害降低「50%」，还剩「@」回合。",
                      "Howling Armor", "Takes「50%」less attack damage. Loses「1」stack each turn.", "Takes「50%」less attack damage for「@」more {Amount:plural:turn|turns}."),
    "DETONATOR": ("引爆器", "每当一枚 D12 在你的『手牌』中爆炸，它获得『力量』。", "每当一枚 D12 在你的『手牌』中爆炸，它获得「@」点『力量』。",
                  "Detonator", "Whenever a D12 explodes in your『Hand』, it gains『Strength』.", "Whenever a D12 explodes in your『Hand』, it gains「@」『Strength』."),
    "PHALANX_LINK": ("方阵", "受到的伤害降低「20%」。还有其他方阵战士在场时，改为降低「30%」。", None,
                     "Phalanx", "Takes「20%」less damage, or「30%」less while another Phalanx Soldier is alive.", None),
    "SAND_BARRIER": ("沙障", "拥有『格挡』时，受到的伤害降低「30%」。", None,
                     "Sand Barrier", "Takes「30%」less damage while it has『Block』.", None),
    "SLIP_THROUGH": ("无法阻挡", "它的攻击无视『格挡』。", None,
                     "Unblockable", "Its attacks ignore『Block』.", None),
    "TRAINED_FIST": ("精干", "你的『格挡』低于「8」时，它的连打无视『格挡』。", None,
                     "Trained Fist", "While you have less than「8」『Block』, its Flurry ignores『Block』.", None),
    "VANISH": ("隐没", "无法被选为目标，直到它再次行动。", None,
               "Vanished", "Cannot be targeted until its next move.", None),
    "BLOODBOIL": ("沸血", "每次攻击后，或有同伴倒下时，层数加「1」并获得「1」点『力量』。达到「5」层后不再增加，此后改用两连斩。", None,
                  "Bloodboil", "Gains「1」stack and「1」『Strength』after each attack and whenever an ally dies. At「5」stacks it stops growing and starts attacking twice.", None),
    "COLD": ("寒冷", "每层使你造成的攻击伤害降低「15%」。达到「3」层时清空，如果『手牌』中没有冻结，就加入一张。", None,
             "Cold", "Each stack reduces your attack damage by「15%」. At「3」stacks, it clears and adds a Frozen to your『Hand』if you have none there.", None),
    "ICEBREAK": ("破冰", "你的『手牌』中有冻结时，它造成更多攻击伤害。打出冻结即可解除。", "你的『手牌』中有冻结时，它的攻击伤害提高「@%」。打出冻结即可解除。",
                 "Icebreak", "Deals more attack damage while Frozen is in your『Hand』. Play Frozen to get rid of it.", "Deals「@%」more attack damage while Frozen is in your『Hand』. Play Frozen to get rid of it."),
    "BREAKTHROUGH": ("突进", "你的『格挡』低于「8」时，它的连击无视『格挡』。", None,
                     "Breakthrough", "While you have less than「8」『Block』, its Flurry ignores『Block』.", None),
    "SOLITUDE": ("悼别", "同伴已经倒下。它的连击次数增加，每次攻击都会施加『寒冷』。", None,
                 "Mourning", "Its partner has fallen. It strikes more times per move, and its attacks apply『Cold』.", None),
    # ── 第一幕 ──
    "SLUG_BURST": ("爆裂", "倒下时对你造成伤害，可以被『格挡』。", "倒下时对你造成「@」点伤害，可以被『格挡』。",
                   "Burst", "Deals damage to you on death. Can be『Blocked』.", "Deals「@」damage to you on death. Can be『Blocked』."),
    "STONE_SHELL": ("石壳", "生命第一次归零时不会死亡，而是裂开、孵化一回合，然后带着新的生命飞到空中作战。", None,
                    "Stone Shell", "The first time its HP reaches 0, it cracks open instead of dying, incubates for a turn, then fights from the air with a new HP bar.", None),
    "STONE_STUN": ("震荡", "本回合能打出的牌数受限。", "本回合最多打出「@」张牌。",
                   "Concussed", "You can only play a limited number of cards this turn.", "You can play at most「@」{Amount:plural:card|cards} this turn."),
    "SARKAZ_EMPOWER": ("萨卡兹加持", "下一次攻击伤害提高，并施加「1」层『脆弱』。", "下一次攻击伤害提高「@」点，并施加「1」层『脆弱』。",
                       "Sarkaz Empowerment", "Its next attack deals more damage and applies「1」『Frail』.", "Its next attack deals「@」more damage and applies「1」『Frail』."),
    # ── 第二幕 ──
    "CRUSH_LINE": ("冲破防线", "你的『格挡』低于「8」时，它的冲撞无视『格挡』。", None,
                   "Break the Line", "While you have less than「8」『Block』, its charge ignores『Block』.", None),
    "DOLL_RETORT": ("锁链反噬", "每回合第一次被攻击牌打掉生命时，对你造成伤害。", "每回合第一次被攻击牌打掉生命时，对你造成「@」点伤害。",
                    "Chain Retort", "The first time an Attack costs it HP each turn, it deals damage back.", "The first time an Attack costs it HP each turn, it deals「@」damage back."),
    "JET_HOVER": ("喷气悬停", "攻击牌对它造成的伤害降低「50%」。每次被攻击牌打掉生命，减少「1」层。层数耗尽时坠落，跳过下一次行动。", "攻击牌对它造成的伤害降低「50%」。再被攻击牌打掉「@」次生命就会坠落，跳过下一次行动。",
                  "Jet Hover", "Takes「50%」less damage from Attacks. Loses「1」stack each time an Attack costs it HP. At 0 it crashes and skips its next move.", "Takes「50%」less damage from Attacks. After Attacks cost it HP「@」more {Amount:plural:time|times}, it crashes and skips its next move."),
    "KILLER_EDGE": ("杀手", "它的『突进』无视『格挡』。", None,
                    "Killer", "Its『Lunge』ignores『Block』.", None),
    "NEURAL_INJURY": ("神经损伤", "达到「3」层时清空，并受到「12」点伤害。", None,
                      "Neural Injury", "At「3」stacks, it clears and you take「12」damage.", None),
    "RAMPAGE": ("暴走", "攻击造成未被『格挡』的伤害时，加「1」层并获得「1」点『力量』，最多「6」层。达到「3」层后，每次攻击多打一下。停手时减少「2」层和同样多的『力量』。", None,
                "Rampage", "Gains「1」stack and「1」『Strength』whenever its attack deals unblocked damage, up to「6」. At「3」stacks, its attacks hit an extra time. Pausing removes「2」stacks and that much『Strength』.", None),
    "REFRACTION": ("折射装甲", "攻击牌以外的伤害降低「50%」。", None,
                   "Refractive Plating", "Takes「50%」less damage from anything other than Attacks.", None),
    "SHACKLED": ("禁锢", "受到的攻击伤害提高「25%」。每次攻击后减少「1」层，层数耗尽时挣脱锁链，此后的攻击更重。", "受到的攻击伤害提高「25%」。再攻击「@」次后挣脱锁链，此后的攻击更重。",
                 "Shackled", "Takes「25%」more attack damage. Loses「1」stack after each attack. At 0 it breaks free and hits harder from then on.", "Takes「25%」more attack damage. Breaks free after「@」more {Amount:plural:attack|attacks}, and hits harder from then on."),
    "DUEL": ("决斗", "你没有『格挡』时，你和它对彼此的攻击伤害都提高「50%」。", None,
             "Duel", "While you have no『Block』, you and it deal「50%」more attack damage to each other.", None),
    "ICE_BURIAL": ("冰葬", "倒下时对你造成伤害并施加「1」层『寒冷』。伤害可以被『格挡』。", "倒下时对你造成「@」点伤害并施加「1」层『寒冷』。伤害可以被『格挡』。",
                   "Ice Burial", "On death, deals damage to you and applies「1」『Cold』. The damage can be『Blocked』.", "On death, deals「@」damage to you and applies「1」『Cold』. The damage can be『Blocked』."),
    "CALIBRATE": ("校准", "决定下一次炮击的伤害。它每失去「1」点生命，这个数值就减少「1」，最低「5」。每次炮击之后恢复，并且比上一轮高「8」。", "下一次炮击造成「@」点伤害。它每失去「1」点生命，这个数值就减少「1」，最低「5」。每次炮击之后恢复，并且比上一轮高「8」。",
                  "Calibration", "Sets the damage of its next Barrage. Every「1」HP it loses lowers this by「1」, to a minimum of「5」. Resets after each Barrage,「8」higher than the last.", "Its next Barrage deals「@」damage. Every「1」HP it loses lowers this by「1」, to a minimum of「5」. Resets after each Barrage,「8」higher than the last."),
    "BLOODSCENT": ("血味", "攻击造成未被『格挡』的伤害时，获得『力量』。", "攻击造成未被『格挡』的伤害时，获得「@」点『力量』。",
                   "Bloodscent", "Gains『Strength』whenever its attack deals unblocked damage.", "Gains「@」『Strength』whenever its attack deals unblocked damage."),
    "ALARM": ("警报", "第一次失去生命时，所有敌人获得『力量』和「6」点『格挡』。如果这一下将它击倒，警报不会响。", "第一次失去生命时，所有敌人获得「@」点『力量』和「6」点『格挡』。如果这一下将它击倒，警报不会响。",
              "Alarm", "The first time it loses HP, all enemies gain『Strength』and「6」『Block』. If that hit kills it, the alarm never sounds.", "The first time it loses HP, all enemies gain「@」『Strength』and「6」『Block』. If that hit kills it, the alarm never sounds."),
    "BLOOD_RITE": ("血祭", "在其回合结束时失去「10」点生命。倒下时对你造成伤害，可以被『格挡』。", "在其回合结束时失去「10」点生命。倒下时对你造成「@」点伤害，可以被『格挡』。",
                   "Blood Rite", "Loses「10」HP at the end of its turn. On death, deals damage to you that can be『Blocked』.", "Loses「10」HP at the end of its turn. On death, deals「@」damage to you that can be『Blocked』."),
    "UNCHAINED": ("脱缚", "在其回合结束时，回复生命。", "在其回合结束时，回复「@」点生命。",
                  "Unchained", "Heals at the end of its turn.", "Heals「@」HP at the end of its turn."),
    "WARDEN_COAT": ("狱警外衣", "攻击牌对它造成的伤害降低「45%」。露出杀手的真面目时脱掉。", None,
                    "Warden's Coat", "Takes「45%」less damage from Attacks. Discarded when the killer reveals himself.", None),
    # ── 第三幕 ──
    "ARIA": ("高歌", "本回合攻击伤害提高。", "本回合攻击伤害提高「@」点。",
             "Aria", "Attacks deal more damage this turn.", "Attacks deal「@」more damage this turn."),
    "DORMANT": ("待命", "不会攻击，每回合获得「2」点『力量』。失去生命或层数耗尽时投入战斗。", "不会攻击，每回合获得「2」点『力量』。失去生命，或再过「@」回合，就会投入战斗。",
                "Dormant", "Does not attack. Gains「2」『Strength』each turn. Joins the fight when it loses HP or runs out of stacks.", "Does not attack. Gains「2」『Strength』each turn. Joins the fight when it loses HP, or in「@」{Amount:plural:turn|turns}."),
    "HAUL": ("搬运", "每层使下一次砸台的伤害提高「11」点，砸完清空。它一回合内每失去「30」点生命，减少「1」层。",
             "每层使下一次砸台的伤害提高「11」点，砸完清空。本回合再失去「{Remaining}」点生命，就减少「1」层。",
             "Haul", "Each stack adds「11」damage to its next Slam, which spends them all. Loses「1」stack for every「30」HP it loses in a turn.",
             "Each stack adds「11」damage to its next Slam, which spends them all. Loses「1」stack if it loses「{Remaining}」more HP this turn."),
    "HEAVY_HAMMER": ("蓄锤", "每抡一锤减「1」。归零后，下一锤是粉碎：如果打掉了你的生命，你下回合最多打出「3」张牌。", None,
                     "Hammer Windup", "Drops by「1」with each swing. At 0, the next swing is Crush: if it costs you HP, you can play at most「3」cards next turn.", None),
    "MOMENTUM": ("冲势", "攻击伤害提高，数值等于层数。每次被攻击牌打掉生命，减少「2」层。", "攻击伤害提高「@」点。每次被攻击牌打掉生命，减少「2」层。",
                 "Momentum", "Attacks deal extra damage equal to its stacks. Loses「2」stacks each time an Attack costs it HP.", "Attacks deal「@」more damage. Loses「2」stacks each time an Attack costs it HP."),
    "PHANTOM_VEIL": ("幻纱", "下一次受到的伤害变为「0」。攻击后消散。", "接下来「@」次受到的伤害变为「0」。攻击后消散。",
                     "Phantom Veil", "The next damage it takes becomes「0」. Fades after it attacks.", "The next「@」{Amount:plural:time|times} it takes damage, that damage becomes「0」. Fades after it attacks."),
    "REVENGE": ("复仇", "生命不高于一半时，攻击伤害提高「50%」。", None,
                "Revenge", "At half HP or less, its attacks deal「50%」more damage.", None),
    "UNYIELDING": ("难以击倒", "生命首次降到一半或更低时，获得『格挡』。", "生命首次降到一半或更低时，获得「@」点『格挡』。",
                   "Unyielding", "The first time it drops to half HP or less, gains『Block』.", "The first time it drops to half HP or less, gains「@」『Block』."),
    "SCRIPT_WARD": ("剧本", "场上有「1」名报幕助手时，受到的伤害降低「40%」；有「2」名时降低「70%」。每有一名助手倒下，它失去「25」点生命。", None,
                    "The Script", "Takes「40%」less damage while「1」Announcer is alive, or「70%」less with「2」. Loses「25」HP whenever an Announcer dies.", None),
    "SPOTLIGHT": ("聚光", "你的回合开始时，受到伤害。上回合剩下的『格挡』可以抵挡。", "你的回合开始时，受到「@」点伤害。上回合剩下的『格挡』可以抵挡。",
                  "Spotlight", "At the start of your turn, you take damage. 『Block』left over from last turn absorbs it.", "At the start of your turn, you take「@」damage. 『Block』left over from last turn absorbs it."),
    "UNBLOCKED_MELODY": ("未阻挡的旋律", "你的回合开始时，如果上回合的『格挡』没有剩下，受到伤害。", "你的回合开始时，如果上回合的『格挡』没有剩下，受到「@」点伤害。",
                         "Unblocked Melody", "At the start of your turn, take damage if you have no『Block』left from last turn.", "At the start of your turn, take「@」damage if you have no『Block』left from last turn."),
    # ── 第四幕 ──
    "APPLAUSE": ("喝彩", "每次被攻击牌打掉生命，减少「1」层。层数耗尽时，它立刻改为返场。返场之后重新开始计数。",
                 "再被攻击牌打掉「@」次生命，它就立刻改为返场。返场之后重新开始计数。",
                 "Applause", "Loses「1」stack each time an Attack costs it HP. When it runs out, its next move becomes Encore. The count restarts after Encore.",
                 "After「@」more {Amount:plural:hit|hits} from Attacks that cost it HP, its next move becomes Encore. The count restarts after Encore."),
    "CURTAIN_CALL": ("落幕倒数", "每次行动后减「1」。归零后，下一次行动是落幕。", "再行动「@」次，之后就是落幕。",
                     "Curtain Count", "Drops by「1」after each move. At 0, its next move is Final Toll.", "Final Toll comes after「@」more {Amount:plural:move|moves}."),
    "SET_LINES": ("既定台词", "每回合打出一定数量的牌之后，再打出的每张牌都会让你受到「3」点伤害，可以被『格挡』。", "每回合打出「@」张牌之后，再打出的每张牌都会让你受到「3」点伤害，可以被『格挡』。图标上是本回合还能打出的张数。",
                  "Set Lines", "After you play a set number of cards each turn, every further card deals「3」damage to you. This can be『Blocked』.", "After you play「@」{Amount:plural:card|cards} each turn, every further card deals「3」damage to you. This can be『Blocked』. The icon shows how many you have left this turn."),
    "REDLINE": ("删稿", "你下回合抽牌之后，随机几张手牌在本场战斗中获得『虚无』。", "你下回合抽牌之后，随机「@」张手牌在本场战斗中获得『虚无』。",
                "Redline", "After you draw next turn, random cards in your hand gain『Ethereal』for the rest of combat.", "After you draw next turn, 「@」random {Amount:plural:card|cards} in your hand {Amount:plural:gains|gain} 『Ethereal』for the rest of combat."),
    "INK": ("墨迹", "达到「3」层时，你下回合少抽「2」张牌，然后清空。『格挡』住剧作家的攻击就不会沾上。", None,
            "Ink", "At「3」stacks, draw「2」fewer cards next turn, then it clears. Fully『Blocking』the Playwright's attacks keeps it off you.", None),
}



def paint(text, english):
    text = text.replace("@", "{Amount}")
    if english:
        # 英文里标记两侧要有空格，标点前除外。
        text = re.sub(r"(?<=[\w%.,)])([「『])", r" \1", text)
        text = re.sub(r"([」』])(?=[\w「『({])", r"\1 ", text)
    text = text.replace("「", "[blue]").replace("」", "[/blue]")
    return text.replace("『", "[gold]").replace("』", "[/gold]")


# 同一个能力在特定怪物身上多出来的说明：键的后缀 → (中文, 英文)。
EXTRA = {
    "UNBLOCKED_MELODY": {"puppetDescription": (
        "你的回合开始时，如果上回合的『格挡』没有剩下，受到「@」点伤害。\n失去一半生命后，它会改用齐奏：每段伤害等于旋律层数。齐奏被完全『格挡』时，旋律减少「4」层，最低降到开场层数。",
        "At the start of your turn, take「@」damage if you have no『Block』left from last turn.\nBelow half HP, it plays Tutti instead of Chord: each hit deals damage equal to its Melody. Fully『Blocking』Tutti lowers Melody by「4」, but never below its starting amount.")},
}


def write():
    for lang, offset in (("zhs", 0), ("eng", 3)):
        table = {}
        for key, row in TEXT.items():
            title, plain, smart = row[offset:offset + 3]
            assert "@" not in plain and "{" not in plain, key
            prefix = f"CRIMSON_SOLITAIRE_POWER_{key}_POWER."
            table[prefix + "title"] = title
            table[prefix + "description"] = paint(plain, lang == "eng")
            if smart:
                table[prefix + "smartDescription"] = paint(smart, lang == "eng")
            for suffix, pair in EXTRA.get(key, {}).items():
                table[prefix + suffix] = paint(pair[offset // 3], lang == "eng")
        path = ROOT / lang / "powers.json"
        path.write_text(json.dumps(table, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    source = "\n".join(p.read_text(encoding="utf-8-sig") for p in ROOT.parent.rglob("*.cs") if "obj" not in p.parts)
    names = {re.sub(r"(?<!^)(?=[A-Z])", "_", n).upper() for n in re.findall(r"class (\w+)Power : ModPowerTemplate", source)}
    print("缺文本", sorted(names - set(TEXT)), "多余", sorted(set(TEXT) - names), "共", len(TEXT))


write()
