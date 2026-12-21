"""问号事件中英文本的唯一来源。运行 python tools/event_text.py 写回 localization。"""
import collections
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent

PRE = "CRIMSON_SOLITAIRE_EVENT_"
CURSE = {"Guilty": "愧疚", "Shame": "羞耻", "Regret": "悔恨", "Clumsy": "笨拙", "Doubt": "疑虑"}


def zh(t):
    for e, c in CURSE.items():
        t = t.replace("{%s}" % e, f"[red]{c}[/red]")
    t = re.sub(r"失去(\d+)点生命上限", r"失去 [red]\1[/red] 点生命上限", t)
    t = re.sub(r"失去(\d+)点生命", r"失去 [red]\1[/red] 点生命", t)
    t = re.sub(r"(失去|获得|多给)(\d+)金币", r"\1 [blue]\2[/blue] [gold]金币[/gold]", t)
    t = re.sub(r"获得(\d+)点生命上限", r"获得 [green]\1[/green] 点生命上限", t)
    t = re.sub(r"回复(\d+)点生命", r"回复 [green]\1[/green] 点生命", t)
    t = re.sub(r"<([^>]+)>", r"[gold]\1[/gold]", t)
    return t


def en(t):
    for e in CURSE:
        t = t.replace("{%s}" % e, f"[red]{e}[/red]")
    t = re.sub(r"([Ll])ose (\d+) (Max HP|HP)", r"\1ose [red]\2[/red] \3", t)
    t = re.sub(r"(\d+) Gold", r"[blue]\1[/blue] [gold]Gold[/gold]", t)
    t = re.sub(r"([Gg])ain (\d+) Max HP", r"\1ain [green]\2[/green] Max HP", t)
    t = re.sub(r"([Hh])eal (\d+) HP", r"\1eal [green]\2[/green] HP", t)
    t = re.sub(r"<([^>]+)>", r"[gold]\1[/gold]", t)
    return t


EV = collections.OrderedDict()


def E(name, opts, pages=None):
    """opts: (键, 中题, 中说明, 英题, 英说明)；键可带 页面>。pages: 页面=(中, 英)，None 表示沿用旧文本。"""
    EV[name] = (opts, pages or {})


BYE = ("离开。", "Leave.")
CARD = ("从 3 张牌里选 1 张加入牌组。", "Choose 1 of 3 cards to add to your deck.")

E("PUPPET_HEART", [
    ("TAKE", "取出心脏", "获得120金币。将一张{Guilty}加入你的牌组。", "Take the heart", "Gain 120 Gold. Add {Guilty} to your deck."),
    ("LEAVE", "让它继续坐着", "回复12点生命。", "Let it sit", "Heal 12 HP."),
])
E("INCENSE_CHAPEL", [
    ("TAKE", "取走宝物", "失去12点生命。获得一件随机遗物。", "Take the treasure", "Lose 12 HP. Obtain a random Relic."),
    ("BREATHE", "深吸一口", "变化 1 张牌。", "Breathe deep", "Transform 1 card."),
    ("LEAVE", "多一事不如少一事", *("离开。",), "Better not", "Leave."),
], {"BREATHE": ("甜味一路漫进脑子里。等你回过神，手上那张牌已经不是原来的样子了。",
                "The sweetness fills your head. When it clears, the card in your hand is not the one you were holding.")})
E("TIN_DETECTIVE", [
    ("SHARE", "交换情报", "失去7点生命上限。获得一件随机遗物。", "Trade notes", "Lose 7 Max HP. Obtain a random Relic."),
    ("HIRE", "雇他查一件旧事", "失去60金币。从牌组中移除 1 张牌。", "Hire him", "Lose 60 Gold. Remove 1 card from your deck."),
    ("LEAVE", "情报一传出去就不值钱了", "离开。", "Keep it to yourself", "Leave."),
], {"HIRE": ("他翻开记事本，划掉一行，撕下那一页交给你。“这条线索是假的。带着它只会拖慢你。”",
             "He opens his notebook, strikes out a line and tears the page free. \"This lead was false. It would only slow you down.\"")})
E("MASKED_BALL", [
    ("DRESS", "换上盛装", "失去35金币。回复20点生命。", "Dress up", "Lose 35 Gold. Heal 20 HP."),
    ("PRAISE", "向舞者献上赞美", "失去50金币。获得7点生命上限。", "Praise a dancer", "Lose 50 Gold. Gain 7 Max HP."),
    ("DANCE", "跳下去", "失去4点生命上限。从牌组中移除 1 张牌。", "Dance on", "Lose 4 Max HP. Remove 1 card from your deck."),
    ("SING", "跟着唱", "失去6点生命。升级 1 张牌。", "Sing along", "Lose 6 HP. Upgrade 1 card."),
    ("UNMASK", "揭开假面", "失去9点生命。获得70金币。", "Lift a mask", "Lose 9 HP. Gain 70 Gold."),
    ("SNEAK", "偷偷逃走", "离开。", "Slip away", "Leave."),
])
E("THORN_CROWN", [
    ("RIGHT", "掰下右半边", "失去8点生命。获得<游禽的右眼>。", "Break off the right half", "Lose 8 HP. Obtain <Right Eye of the Migratory Bird>."),
    ("LEFT", "掰下左半边", "失去8点生命。获得<游禽的左眼>。", "Break off the left half", "Lose 8 HP. Obtain <Left Eye of the Migratory Bird>."),
    ("LEAVE", "不管他", "离开。", "Ignore him", "Leave."),
], {"TAKE": ("荆棘划破了手指。皇冠从中间裂开，另一半掉在地上，碎了。中年人说演皇后的演员跑了，说完自己也跑了。",
             "Thorns cut your fingers. The crown splits down the middle and the other half shatters on the floor. The man says the actress playing the queen has fled, then flees as well.")})
E("RELEASE", [
    ("LOOK", "走近细看", "失去6点生命。画框上方好像有什么东西在晃。", "Step closer", "Lose 6 HP. Something is swaying above the frame."),
    ("LEAVE", "少看点悲剧", "回复12点生命。", "Fewer tragedies", "Heal 12 HP."),
    ("DOLL>TAKE", "捡起玩偶", "获得<残破的玩偶>和它带来的 8 点生命上限。", "Pick up the doll", "Obtain <Broken Doll> and the 8 Max HP it brings."),
], {"DOLL": ("你走近油画，一只玩偶从上方掉下来，砸中你的肩膀，在你面前摔得四分五裂。",
             "You step up to the painting. A doll drops from above, strikes your shoulder and shatters at your feet.")})
E("TERRACE_STORIES", [
    ("LISTEN", "这么夸张？", *CARD[:1], "You're kidding", CARD[1]),
    ("SWAP", "换他腰上的瓶子", "失去25金币。获得 2 瓶随机药水。", "Trade for his flasks", "Lose 25 Gold. Obtain 2 random Potions."),
], {"SWAP": ("他把瓶子解下来，发誓其中一瓶救过他的命，另一瓶差点要了他的命。只是他忘了哪瓶是哪瓶。",
             "He unhooks the flasks and swears one of them saved his life and the other nearly ended it. He just can't recall which.")})
E("ADVANCE_PARTY", [
    ("TRADE", "交换情报", "升级 1 张牌。", "Trade notes", "Upgrade 1 card."),
    ("SUPPLY", "领取补给", "回复8点生命。获得 1 瓶随机药水。", "Take supplies", "Heal 8 HP. Obtain 1 random Potion."),
], {"SUPPLY": ("他们把急救箱推过来，让你先挑。", "They push the medical kit over and let you choose first.")})
E("GAUL_VETERAN", [
    ("LISTEN", "好好听完", "升级 1 张牌。", "Hear him out", "Upgrade 1 card."),
    ("CORRECT", "纠正皇帝的名字", "失去9点生命。从牌组中移除 1 张牌。", "Correct the emperor's name", "Lose 9 HP. Remove 1 card from your deck."),
], {"LISTEN": ("你没有点破他念错的皇帝名字。演讲结束，他为了感谢倾听，教了你一手当年的本事。",
               "You don't mention that he got the emperor's name wrong. When the speech ends he thanks you by teaching you a trick from the old days."),
    "CORRECT": ("老兵气得发抖，抄起枪托就打，还把你的笔记撕掉一页。撕得倒是恰到好处。",
                "Shaking with rage, the old man swings his rifle butt and tears a page from your notes. It was the right page to lose.")})
E("BOB_FARM", [
    ("BUY", "来一箱", "失去50金币。获得7点生命上限。", "Buy a crate", "Lose 50 Gold. Gain 7 Max HP."),
    ("SINGLE", "来一瓶", "失去15金币。获得 1 瓶随机药水。", "Buy a bottle", "Lose 15 Gold. Obtain 1 random Potion."),
    ("LEAVE", "现在不喝", "离开。", "Not now", "Leave."),
], {"SINGLE": ("伙计从箱底摸出一瓶没贴标签的，说这瓶不是啤酒，算你捡到了。",
               "The clerk digs an unlabeled bottle from the bottom of the crate. It isn't beer, he says. Lucky you.")})
E("COFFIN_PLEA", [
    ("OPEN", "撬开", "失去9点生命。获得<友谊之证>。", "Pry it open", "Lose 9 HP. Obtain <Proof of Friendship>."),
    ("JEWELS", "只拿珠宝", "获得60金币。", "Take only the jewels", "Gain 60 Gold."),
])
E("SAFE_CORNER", [
    ("REST", "稍事休息", "回复20点生命。", "Rest", "Heal 20 HP."),
    ("TRAIN", "强化训练", "升级 1 张牌。", "Train", "Upgrade 1 card."),
    ("EPIC", "讲英雄史诗", "获得5点生命上限。", "Tell an epic", "Gain 5 Max HP."),
    ("COUNT", "清点物资", "获得50金币。", "Count supplies", "Gain 50 Gold."),
], {"INITIAL": ("古堡里危机不断，偶尔还能找到一个角落喘口气。时间只够做一件事。",
                "The castle never lets up, but now and then there is a corner to breathe in. There is only time for one thing.")})
E("COIN_STAGE", [
    ("PAY", "投入硬币", "失去30金币。可能得到金币、治疗或一件遗物，也可能什么都没有。", "Insert a coin", "Lose 30 Gold. You may get Gold, healing or a Relic, or nothing at all."),
    ("LEAVE", "不要浪费时间", "离开。", "Don't waste time", "Leave."),
])
E("HIDDEN_SLATE", [
    ("TAKE", "取下石板", "失去10点生命。获得<《坎德之花》>。", "Take the slate", "Lose 10 HP. Obtain <Flowers of Kand>."),
    ("LEAVE", "只看机关", "获得4点生命上限。", "Study the mechanism", "Gain 4 Max HP."),
], {"TAKE": ("石板离开墙面的一刻，机关弹开，划伤了你的手臂。石板背面写着：艺术不会因为粗莽的外表失去意义。",
             "As the slate leaves the wall a mechanism snaps open and gashes your arm. On its back: art does not lose its meaning for having a rough face.")})
E("HIDDEN_BEDROOM", [
    ("REST", "先休息", "回复25点生命。", "Rest first", "Heal 25 HP."),
    ("TAKE", "拿走雕塑", "获得一件随机遗物。将一张{Shame}加入你的牌组。", "Take the sculpture", "Obtain a random Relic. Add {Shame} to your deck."),
], {"TAKE": ("底座上写着：过激的表达依然是追求美的一叶扁舟。你把它夹在腋下出门时，总觉得床上有人在看你。",
             "The base reads: even an extreme expression is a small boat in search of beauty. As you carry it out, you feel watched from the bed.")})
E("DURIN_CELLAR", [
    ("SIP", "喝三分之一桶", "失去6点生命。获得50金币。", "A third of a barrel", "Lose 6 HP. Gain 50 Gold."),
    ("HALF", "喝半桶", "失去12点生命。升级 2 张牌。", "Half a barrel", "Lose 12 HP. Upgrade 2 cards."),
    ("BARREL", "喝一桶", "失去18点生命。获得一件随机遗物和 1 瓶随机药水。", "A whole barrel", "Lose 18 HP. Obtain a random Relic and 1 random Potion."),
    ("LEAVE", "身体要紧", "离开。", "Mind your health", "Leave."),
], {"HALF": ("他们说你喝得像个真正的杜林人。酒劲上来，你忽然想通了好几件事。",
             "They say you drink like a true Durin. As the drink takes hold, several things suddenly make sense."),
    "BARREL": ("这是剧团长珍藏了五百年的陈酿。他们鼓着掌送上一件宝物，外加一瓶没喝完的。",
               "This was the troupe master's five-hundred-year vintage. They applaud, and hand you a treasure along with an unfinished bottle.")})
E("ZALAK_CELLAR", [
    ("DEEP", "用力翻", "失去11点生命。获得一件随机遗物，或获得90金币。", "Dig hard", "Lose 11 HP. Obtain a random Relic, or gain 90 Gold."),
    ("SHALLOW", "随便翻翻", "失去4点生命。获得 1 瓶随机药水，或获得45金币。", "Poke around", "Lose 4 HP. Obtain 1 random Potion, or gain 45 Gold."),
    ("LEAVE", "就这样吧", "离开。", "Let it be", "Leave."),
], {"FOOD": ("你挖到一包食物，里面裹着一只还没开封的瓶子。三个札拉克咽了口口水。",
             "You find a parcel of food with an unopened bottle wrapped inside. The three Zalaks swallow hard.")})
E("STORY_BOXES", [
    ("LISTEN", "听个故事", "失去50金币。一半机会获得一件随机遗物，否则回复15点生命。", "Hear a story", "Lose 50 Gold. Even odds: obtain a random Relic, or heal 15 HP."),
    ("STEAL", "趁她翻页拿走一只", "获得一件随机遗物。将一张{Regret}加入你的牌组。", "Take one while she turns the page", "Obtain a random Relic. Add {Regret} to your deck."),
    ("LEAVE", "算了", "离开。", "Never mind", "Leave."),
], {"STEAL": ("她没有抬头。“那只盒子的主人，是个怎样的人呢？”你走出很远，还在想这个问题。",
              "She does not look up. \"And who did that box belong to, I wonder?\" You are still wondering long after you leave.")})
E("TWO_EMPERORS", [
    ("SCOLD", "怒斥科西嘉一世", CARD[0], "Denounce Corsica I", CARD[1]),
    ("PRAISE", "赞美科西嘉一世", "失去90金币。从 3 张稀有牌里选 1 张加入牌组。", "Praise Corsica I", "Lose 90 Gold. Choose 1 of 3 Rare cards to add to your deck."),
    ("BOTH", "说两位都不是皇帝", "失去8点生命。从牌组中移除 1 张牌。", "Say neither is an emperor", "Lose 8 HP. Remove 1 card from your deck."),
], {"BOTH": ("两人第一次站到了同一边，举着权杖追了你三条走廊。跑掉的时候，你顺手扔了些用不上的东西。",
             "For the first time they agree on something, and chase you down three corridors with their scepters. You drop some dead weight as you run.")})
E("STONE_SWORD", [
    ("BREAK", "把剑折断，拿走宝石", "获得110金币。将一张{Clumsy}加入你的牌组。", "Snap the sword, keep the gems", "Gain 110 Gold. Add {Clumsy} to your deck."),
    ("STONE", "连石头一起举", "失去8点生命。获得8点生命上限。", "Lift the stone too", "Lose 8 HP. Gain 8 Max HP."),
    ("LEAVE", "剑和王位没有必然联系", "回复12点生命。", "A sword doesn't make a king", "Heal 12 HP."),
], {"BREAK": ("宝剑断成两截，剑柄上的宝石归了你。骑士叹了口气，扭头离开。你的手麻了很久。",
              "The sword snaps, and the gems in its hilt are yours. The knight sighs and walks away. Your hands stay numb for a long time."),
    "STONE": ("你和骑士一起发力，连石头带剑举过了头顶，然后一起栽倒。骑士晕了过去。你倒是学会了怎么扛住重量。",
              "You and the knight heave stone and sword overhead together, then topple together. He is out cold. You, at least, have learned to bear weight.")})
E("FATE_BOX", [
    ("ACCEPT", "打开盒子", "获得一件随机遗物。一半机会同时将一张{Doubt}加入你的牌组。", "Open the box", "Obtain a random Relic. Even odds: also add {Doubt} to your deck."),
    ("COINS", "拿石台下的财宝", "获得80金币。", "Take the coins below", "Gain 80 Gold."),
], {"COMEDY": ("盒子里传出一阵掌声。如果你的生活是一出戏，这一幕是喜剧。",
               "Applause rises from the box. If your life is a play, this act is a comedy."),
    "TRAGEDY": ("盒子里传出一声叹息。如果你的生活是一出戏，这一幕是悲剧。",
                "A sigh rises from the box. If your life is a play, this act is a tragedy.")})
E("HISTORY_GIFT", [
    ("TAKE", "拿一件当纪念", "获得一件随机遗物。将一张{Regret}加入你的牌组。", "Keep a memento", "Obtain a random Relic. Add {Regret} to your deck."),
    ("COPY", "读完那份手稿", "失去10点生命。升级 2 张牌。", "Read the manuscript", "Lose 10 HP. Upgrade 2 cards."),
    ("BURY", "替他合上眼睛", "获得5点生命上限。", "Close his eyes", "Gain 5 Max HP."),
], {"COPY": ("字迹越往后越潦草，最后几页像是用指甲写的。你读完时天已经快亮了，眼睛疼得厉害。",
             "The writing grows wilder, and the last pages look scratched in with a fingernail. Dawn is near when you finish, and your eyes ache."),
    "BURY": ("是先有剧本还是先有那段历史，已经没人说得清。至少这一场，可以落幕了。",
             "Whether the script came first or the history did, no one can say now. This scene, at least, can end.")})
E("HIRED_ADVENTURER", [
    ("TIP", "意思意思", "失去20金币。" + CARD[0], "A small tip", "Lose 20 Gold. " + CARD[1]),
    ("PAY", "重金酬谢", "失去50金币。从 3 张牌里选 1 张加入牌组，更容易出现稀有牌。", "Pay well", "Lose 50 Gold. Choose 1 of 3 cards to add to your deck, with better odds of Rares."),
    ("SINCERE", "真诚拜托", "四分之一的机会获得 2 瓶随机药水。他多半不会回来。", "Ask sincerely", "25% chance to obtain 2 random Potions. He probably won't be back."),
], {"CAME": ("你几乎要放弃的时候，走廊那头扔过来一个包裹，附了张字条：“算我欠你们的。”里面是 2 瓶药水。",
             "You have all but given up when a parcel comes sliding down the corridor with a note: \"I owed you one.\" Inside are 2 Potions.")})
E("RED_SHOES", [
    ("DANCE", "接受邀请", "失去80金币。获得一件随机遗物。", "Accept", "Lose 80 Gold. Obtain a random Relic."),
    ("DAWN", "一直跳到天亮", "失去7点生命。变化 2 张牌。", "Dance until dawn", "Lose 7 HP. Transform 2 cards."),
    ("LEAVE", "摇手拒绝", "离开。", "Decline", "Leave."),
], {"DAWN": ("你不记得跳了多久，只记得每转一圈，手里的东西就换一个样子。停下来的时候，鞋底已经磨穿了。",
             "You don't remember how long you danced, only that with each turn the things in your hands had changed. When you stop, your soles are worn through.")})
AG_Z = "再付 [blue]35[/blue] [gold]金币[/gold]。这次把握更大。"
AG_E = "Pay another [blue]35[/blue] [gold]Gold[/gold]. Better odds this time."
opts = [
    ("PLAY", "来一首", "失去35金币。三成机会获得一件随机遗物。失败后可以再试，机会逐次提高。", "Play one", "Lose 35 Gold. 30% chance to obtain a random Relic. You may retry on a failure, with better odds each time."),
    ("LEAVE", "不打扰了", "离开。", "Move along", "Leave."),
]
odds = {1: ("一半机会", "50% chance"), 2: ("七成机会", "70% chance"), 3: ("这次一定", "Guaranteed this time")}
for i, (oz, oe) in odds.items():
    fz = f"失去35金币。{oz}获得一件随机遗物。" if i < 3 else "失去35金币。获得一件随机遗物。"
    fe = f"Lose 35 Gold. {oe} to obtain a random Relic." if i < 3 else "Lose 35 Gold. Obtain a random Relic."
    opts += [(f"AGAIN{i}>PLAY", "再试一次", fz, "Try again", fe),
             (f"AGAIN{i}>GIFT", "收下补偿", "获得 1 瓶随机药水。", "Take the consolation", "Obtain 1 random Potion.")]
E("WANDERING_MUSICIAN", opts, {
    "INITIAL": ("流浪乐手循着剧团的足迹而来。他可以现场作曲，每次都要一点辛苦费。至于能不能写成，他自己也说不准。",
                "A wandering musician has followed the troupe's trail here. He will compose on the spot for a small fee each time. Whether it comes out is another matter."),
    "AGAIN1": ("他憋出几个词，说现在还不是灵感爆发的时候。", "He squeezes out a few words and says inspiration hasn't struck yet."),
    "AGAIN2": ("他写满三张纸，又全部揉掉。“快了，快了。”", "He fills three pages and crumples them all. \"Close. Very close.\""),
    "AGAIN3": ("他盯着天花板，忽然笑了出来。“我听见了。再给我一点时间。”", "He stares at the ceiling and suddenly laughs. \"I can hear it. Just a little longer.\""),
    "GIFT": ("他承认败了，拨了拨琴弦，从琴盒里翻出一瓶东西当作赔礼。", "He concedes defeat, plucks a string and digs a bottle out of his case as an apology."),
    "LEAVE": ("琴声在你身后断断续续地响着。", "The music stutters on behind you.")})
E("TABLE_YOUTH", [
    ("TRADE", "把钱都给他", "失去所有金币（至少 40）。获得一件随机遗物。", "Give him everything", "Lose all your Gold (at least 40). Obtain a random Relic."),
    ("COAX", "伸手拉他出来", "失去5点生命。" + CARD[0], "Pull him out", "Lose 5 HP. " + CARD[1]),
    ("LEAVE", "先出来再说话", "离开。", "Come out first", "Leave."),
], {"COAX": ("他咬了你一口，随后愣住了，大概没想到你没有松手。临走前他把藏在袖子里的东西塞给了你。",
             "He bites you, then freezes, perhaps surprised you didn't let go. Before he leaves he presses something from his sleeve into your hand.")})
E("TROUPE_PAST", [
    ("PAY", "我的确很想知道", "失去45金币。听一段导师的故事，再选一样收获。", "I do want to know", "Lose 45 Gold. Hear about his mentors, then choose what to take from it."),
    ("LEAVE", "还是算了", "离开。", "Never mind", "Leave."),
    ("ASK>BLADE", "问问刀舞", "升级 2 张牌。", "Ask about the Blade Dance", "Upgrade 2 cards."),
    ("ASK>FLOWER", "问问白英花", "获得7点生命上限。", "Ask about the Nightshade", "Gain 7 Max HP."),
    ("ASK>SHADOW", "问问影子", "从 3 张牌里选 1 张加入牌组，更容易出现稀有牌。", "Ask about the Shadow", "Choose 1 of 3 cards to add to your deck, with better odds of Rares."),
    ("ASK>ADULT", "问问那位大人", "获得30金币和 1 瓶随机药水。", "Ask about the Master", "Gain 30 Gold and obtain 1 random Potion."),
], {"ADULT": ("她把钱退回一部分，又塞给你一只瓶子，说那位大人的事她一个字都不能讲。希望一切不会太晚。",
              "She returns part of the money, adds a bottle, and says she cannot speak one word about that person. Let us hope it is not too late.")})
E("SCAPEGOAT", [
    ("FAMILIAR", "这个故事很耳熟", "你有<友谊之证>。获得一件随机遗物。", "This sounds familiar", "You have <Proof of Friendship>. Obtain a random Relic."),
    ("FAMILIAR_LOCKED", "已锁定", "需要<友谊之证>。", "Locked", "Requires <Proof of Friendship>."),
    ("GUIDE", "为他带路", "失去8点生命。获得75金币。", "Guide him", "Lose 8 HP. Gain 75 Gold."),
    ("WARY", "保持警惕", "回复12点生命。", "Stay wary", "Heal 12 HP."),
], {"FAMILIAR": ("你告诉他，友人已经自由了。他沉默了很久，从领口解下一件旧物交给你。",
                 "You tell him his friend is already free. After a long silence he unfastens an old keepsake from his collar and hands it to you."),
    "GUIDE": ("路上他把经过讲完，付了说好的报酬，最后请你不要问村民后来去了哪里。",
              "On the way he tells you everything and pays as promised. Then he asks you not to inquire where the villagers went.")})
E("STALL_VENDOR", [
    ("SHOW", "让他看看石板", "你有<《坎德之花》>。获得120金币。", "Show him the slate", "You have <Flowers of Kand>. Gain 120 Gold."),
    ("SHOW_LOCKED", "已锁定", "需要<《坎德之花》>。", "Locked", "Requires <Flowers of Kand>."),
    ("BUY", "挑一件像样的", "失去90金币。获得一件随机遗物。", "Pick something decent", "Lose 90 Gold. Obtain a random Relic."),
    ("BOTTLES", "买两只旧瓶子", "失去35金币。获得 2 瓶随机药水。", "Buy two old bottles", "Lose 35 Gold. Obtain 2 random Potions."),
    ("LEAVE", "不买废品", "离开。", "No junk", "Leave."),
], {"INITIAL": ("一个脏兮兮的菲林在空地上摆摊，推销他从城堡里搜来的“奇珍异宝”。你怎么看都像破烂。",
                "A grubby Feline has set up a stall of \"rare treasures\" scavenged from the castle. They all look like junk to you."),
    "BOTTLES": ("他吹掉瓶口的灰，保证里面的东西“大概没过期”。", "He blows the dust off and assures you the contents are \"probably not expired\".")})
E("CONNOISSEUR", [
    ("GIVE", "把石板送给她", "失去<《坎德之花》>。获得<《世间的美与丑》>。", "Give her the slate", "Lose <Flowers of Kand>. Obtain <Beauty and Ugliness>."),
    ("GIVE_LOCKED", "已锁定", "需要<《坎德之花》>。", "Locked", "Requires <Flowers of Kand>."),
    ("SHOW", "只让她看看", "获得6点生命上限。", "Only let her look", "Gain 6 Max HP."),
    ("SHOW_LOCKED", "已锁定", "需要<《坎德之花》>。", "Locked", "Requires <Flowers of Kand>."),
    ("REFUSE", "凭什么让你看", "离开。", "Why should I", "Leave."),
], {"INITIAL": ("古堡深处，一位衣装得体的女士拦住你。她认出了你身上那块石板，问能不能让她品鉴一番。",
                "Deep in the castle a well-dressed woman stops you. She has recognized the slate you carry, and asks to appraise it."),
    "GIVE": ("她说您确实是一位好人，把一本装订精美的书放到你手里。", "She says you are truly a good person, and places a finely bound book in your hands."),
    "SHOW": ("她看了很久，带着略微虚假的笑容付了报酬。", "She looks for a long time, then pays you with a slightly false smile.")})
E("LEITHANIAN_INVITE", [
    ("ATTEND", "顶替他去", "获得130金币。将一张{Doubt}加入你的牌组。", "Go in his place", "Gain 130 Gold. Add {Doubt} to your deck."),
    ("SKIP", "不去", "回复18点生命。", "Stay home", "Heal 18 HP."),
])
E("DOOR_ARGUMENT", [
    ("ENTER", "推门而入", "失去10点生命。获得<恍悟>。", "Open the door", "Lose 10 HP. Obtain <Epiphany>."),
    ("EAVESDROP", "在门外听完", "升级 1 张牌。", "Listen from outside", "Upgrade 1 card."),
], {"ENTER": ("门后有什么东西擦着你飞过去。等你站稳，屋里空无一人，地上只有一根折断的长杖。争吵像是错觉。",
              "Something streaks past you as the door opens. When you find your feet the room is empty but for a broken staff. The argument might have been imagined."),
    "EAVESDROP": ("争吵声渐渐变成了排练。你把其中几句台词记了下来。", "The argument slowly turns into a rehearsal. You note down a few of the lines.")})
opts = []
for page, left in (("", "三"), ("HIT1>", "两"), ("HIT2>", "一")):
    n = {"三": 3, "两": 2, "一": 1}[left]
    gz = f"失去4点生命。再护住{left}次就能冲过去，获得一件随机遗物。" if n > 1 else "失去4点生命。冲过去，获得一件随机遗物。"
    if n == 3:
        gz = "失去4点生命。连续护住三次后，获得一件随机遗物。"
    ge = {3: "Lose 4 HP. Protect it three times in a row to obtain a random Relic.",
          2: "Lose 4 HP. Two more times to break through and obtain a random Relic.",
          1: "Lose 4 HP. Break through and obtain a random Relic."}[n]
    opts += [(page + "GUARD", "护住玩偶", gz, "Protect the doll", ge),
             (page + "DROP", "把玩偶丢给它们", "失去<残破的玩偶>。回复10点生命。", "Throw them the doll", "Lose <Broken Doll>. Heal 10 HP.")]
E("DOLL_CHASE", opts, {
    "HIT1": ("一个玩偶打中了你的脸。它们还在往前挤。", "A doll hits you in the face. They keep pressing forward."),
    "HIT2": ("玩偶们扯着你的耳朵，想把细线绑到你身上。前面就是走廊的尽头。", "The dolls pull at your ears, trying to tie threads to you. The end of the corridor is just ahead."),
    "SCISSORS": ("你护着玩偶冲到走廊另一头。一个拿羽毛笔的年轻人看了你一眼，递来一把剪刀和一件谢礼。为什么是剪刀？再抬头时，人已经不见了。",
                 "You burst out the far end with the doll in your arms. A young man with a quill glances at you, then hands you a pair of scissors and a gift. Why scissors? When you look up, he is gone."),
    "DROP": ("玩偶们把它围在中间，安静下来。你趁机离开，没有回头。", "The dolls gather around it and fall silent. You slip away without looking back.")})
E("WINDOW_LETTER", [
    ("ASK", "收下信", "获得<空白遗书>。", "Take the letter", "Obtain <Blank Will>."),
    ("CATCH", "伸手抓住他", "从牌组中移除 1 张牌。", "Reach for him", "Remove 1 card from your deck."),
], {"INITIAL": ("阶梯上，一个有些熟悉的人影站在窗边。他回头道谢，把一封信递到你面前。",
                "On the stairs, a half-familiar figure stands by the window. He turns to thank you and holds out a letter."),
    "ASK": ("信纸上一个字也没有。你抬头想问他的名字，他带着笑容，从窗口退了下去。", "There is not a word on the page. You look up to ask his name. Smiling, he steps back out of the window."),
    "CATCH": ("你只抓住了那封信的一角。纸从指缝里滑走，连同你一直放不下的什么东西。",
              "You catch only a corner of the letter. It slips through your fingers, and something you had been carrying goes with it.")})
E("DONT_DISTURB_THEM", [
    ("LISTEN", "靠近听听", "与写字的囚犯战斗。胜利后可以拿走<死囚之舞>。", "Move closer", "Fight the writing prisoners. If you win, you may take <Dance of the Condemned>."),
    ("LEAVE", "别打扰他们", "离开。", "Leave them be", "Leave."),
    ("AFTER>TAKE", "收下死囚之舞", "获得<死囚之舞>。它会在血月长廊引出后续。", "Take it", "Obtain <Dance of the Condemned>. It leads to something in the Blood Moon Gallery."),
    ("AFTER>BURN", "拿它生火", "回复12点生命。", "Burn it for warmth", "Heal 12 HP."),
], {"INITIAL": ("你误入一处地牢。囚犯全都沉默不语，有人在墙上刻字，有人握着笔，纸页翻动的声音整齐得像一个人。",
                "You stumble into a dungeon. The prisoners are silent. Some carve at the walls, some hold pens, and the pages turn in unison as if by one hand."),
    "BURN": ("火苗吞掉了那些没写完的句子。地牢深处有人笑了一声。", "The flames swallow the unfinished sentences. Somewhere deeper in the dungeon, someone laughs.")})
E("REVENGE_PLAY", [
    ("READ", "看看他在写什么", "与守着稿子的疯子战斗。胜利后获得一件随机遗物，并可以拿走<初幕>。", "See what he is writing", "Fight the madmen guarding the script. If you win, obtain a random Relic, and you may take <First Page>."),
    ("LEAVE", "合上不看", "离开。", "Look away", "Leave."),
    ("AFTER>TAKE", "带走初幕", "获得<初幕>。击败血月长廊的首领后，你将进入第四幕：渴欲大厅。", "Take the First Page", "Obtain <First Page>. After you beat the boss of the Blood Moon Gallery, you will enter Act 4: the Hall of Thirst."),
    ("AFTER>BURN", "烧掉它", "回复20点生命。故事到血月长廊为止。", "Burn it", "Heal 20 HP. The story ends with the Blood Moon Gallery."),
], {"INITIAL": ("昏暗的房间里，一个年轻人用羽毛笔蘸着颜色古怪的墨水书写。纸页的开头，和你在地牢里见过的那一页对得上。",
                "In a dim room a young man writes with a quill dipped in strangely colored ink. The opening of his page matches the one you found in the dungeon."),
    "BURN": ("纸烧得很慢，像是在等你改变主意。", "The paper burns slowly, as if waiting for you to change your mind.")})
E("SLEEPING_STATUES", [
    ("WAKE", "唤醒石像", "与一尊石像战斗。胜利后额外获得一件随机遗物。", "Wake them", "Fight a statue. If you win, also obtain a random Relic."),
    ("LEAVE", "轻轻带上门", "离开。", "Close the door softly", "Leave."),
], {"FOUGHT": ("最近的那尊石像碎成一地。其余的仍旧闭着眼睛，你不打算再喊第二声。", "The nearest statue lies in pieces. The others keep their eyes shut. You decide not to call out again."),
    "LEAVE": ("不要惊扰沉睡的石像，特别是它们有一大群的时候。", "Do not disturb sleeping statues, least of all when there are so many of them.")})
E("CHAINED_GIRL", [
    ("HELP", "给她一点血", "与两名萨卡兹打一场硬仗。胜利后额外获得一件随机遗物。", "Give her some blood", "Fight two Sarkaz. They are tough. If you win, also obtain a random Relic."),
    ("LEAVE", "她被锁着是有原因的", "离开。", "She's chained for a reason", "Leave."),
], {"FOUGHT": ("阴影散去，锁链空荡荡地垂着。石柱下面压着她没来得及带走的东西。", "The shadows disperse and the chains hang empty. Beneath the pillar is something she had no time to take."),
    "LEAVE": ("身后传来刺耳的尖啸。你庆幸自己没有多管闲事。", "A piercing shriek follows you out. You are glad you minded your own business.")})
E("SHADOW_KNIGHTS", [
    ("ACCEPT", "倒要看看你在搞什么鬼", "与两名无名独立骑士战斗，这一仗极其艰难。胜利后额外获得两件随机遗物。", "Let's see what you're up to", "Fight two Nameless Knights. This is extremely hard. If you win, also obtain two random Relics."),
    ("LEAVE", "多一事不如少一事", "离开。", "Better not", "Leave."),
], {"FOUGHT": ("骑士们退回阴影里，像演员谢幕一样欠了欠身。那个声音感谢你为枯燥的剧目添了些戏剧性。", "The knights withdraw into the shadows, bowing like actors at a curtain call. The voice thanks you for adding some drama to a dull program."),
    "LEAVE": ("那个声音叹了口气，骑士们遁入阴影。", "The voice sighs, and the knights melt into the shadows.")})
E("MAD_ARTISTS", [
    ("OPEN", "进去看看", "与两名骇笑看客战斗。胜利后额外获得一件随机遗物。", "Go in", "Fight two Laughing Audience members. If you win, also obtain a random Relic."),
    ("LEAVE", "悄悄离开", "离开。", "Tiptoe away", "Leave."),
], {"FOUGHT": ("甜腻的味道散了。衣着体面的艺术家倒了一地，画架后面还藏着一件完好的作品。", "The sweet smell fades. Well-dressed artists lie all over the floor, and one intact piece is hidden behind the easel."),
    "LEAVE": ("呼救声停了。你没有回去确认原因。", "The cries stop. You do not go back to find out why.")})
E("DUCK_PREMIERE", [
    ("CHASE", "把鸭子赶下去", "与一名骇笑看客和两个“小惊喜”战斗。胜利后额外获得80金币。", "Chase it off", "Fight a Laughing Audience member and two Little Surprises. If you win, also gain 80 Gold."),
    ("LEAVE", "看完这场舞", "离开。", "Watch the dance", "Leave."),
], {"FOUGHT": ("鸭子从后台溜了，撒出来的钱倒是没带走。", "The duck slips out backstage, leaving behind the money it threw."),
    "LEAVE": ("鸭子的舞蹈，意外地不错。", "The duck dances surprisingly well.")})
E("DUCK_BANQUET", [
    ("GRAB", "抓住他", "与一名骇笑看客和一名深池方阵战士战斗。胜利后额外获得 2 瓶随机药水。", "Grab him", "Fight a Laughing Audience member and a Dublinn Phalanx. If you win, also obtain 2 random Potions."),
    ("LEAVE", "劝大家散了", "离开。", "Tell everyone to leave", "Leave."),
], {"FOUGHT": ("鸭爵又一次溜走了。桌上的珍酿还剩两瓶没开。", "The Duck Lord escapes again. Two bottles of the good stuff are still unopened on the table."),
    "LEAVE": ("你劝艺术家们早点回去，这里可不是什么好地方。没有人听你的。", "You urge the artists to go home; this is no place to linger. Nobody listens.")})
E("MOCK_PUPPET", [
    ("TEACH", "我来教教你", "与鼠王和暴鸰战斗。胜利后额外获得100金币。", "Let me teach you", "Fight the Rat King and Bombtail. If you win, also gain 100 Gold."),
    ("LEAVE", "继续看戏", "离开。", "Keep watching", "Leave."),
], {"FOUGHT": ("乌萨斯人客气地点了点头，扶起他的雇主走了。鸭爵留下一袋钱，说这是“出场费”。", "The Ursus man nods politely, helps his employer up and leaves. The Duck Lord tosses you a purse: \"appearance fee\"."),
    "LEAVE": ("可能这就是有钱人的生活吧。你倒是很好奇这只鸭子和大帝的私人关系。", "Perhaps this is how the rich live. You do wonder what lies between this duck and Emperor.")})
E("URSUS_WAREHOUSE", [
    ("RUMMAGE", "翻箱倒柜", "与鼠王战斗。胜利后额外获得一件随机遗物。", "Rummage", "Fight the Rat King. If you win, also obtain a random Relic."),
    ("LEAVE", "让他一个人待着", "离开。", "Leave him alone", "Leave."),
], {"FOUGHT": ("他捡起照片，擦掉上面的灰，没有再看你一眼。你带走了箱底的东西。", "He picks up the photograph, wipes the dust from it and does not look at you again. You take what was at the bottom of the crate."),
    "LEAVE": ("每个人都有自己难以回首的过去。", "Everyone has a past they find hard to look back on.")})

DROP = ["QUIET_CORNER"]
GONE = {("WANDERING_MUSICIAN", "AGAIN"), ("CONNOISSEUR", "ONE"), ("CONNOISSEUR", "BOTH"), ("DOOR_ARGUMENT", "LEAVE"), ("DOLL_CHASE", "HIT"), ("DOLL_CHASE", "FLEE"), ("FATE_BOX", "ACCEPT")}
LOCKED = {"HP": ("你的生命太低了。", "Your HP is too low."),
          "MAX_HP": ("你的生命上限太低了。", "Your Max HP is too low."),
          "GOLD": ("你的金币不够。", "You don't have enough Gold.")}

for li, (lang, fmt) in enumerate((("zhs", zh), ("eng", en))):
    p = ROOT / "localization" / lang / "events.json"
    raw = p.read_bytes().decode("utf-8-sig")
    crlf = "\r\n" in raw
    old = json.loads(raw, object_pairs_hook=collections.OrderedDict)
    new = collections.OrderedDict()
    for k, (z, e) in LOCKED.items():
        new[f"{PRE}LOCKED.{k}.title"] = "已锁定" if li == 0 else "Locked"
        new[f"{PRE}LOCKED.{k}.description"] = (z, e)[li]
    names = {k.split(".")[0][len(PRE):] for k in old if k.startswith(PRE)} - {"LOCKED"}
    miss = names - set(EV) - set(DROP)
    if miss:
        raise SystemExit(f"没写：{miss}")
    for name, (opts, pages) in EV.items():
        b = PRE + name
        new[b + ".title"] = old[b + ".title"]
        need = {"INITIAL"} | {o[0].split(">")[0] for o in opts if ">" in o[0]}
        init = pages.get("INITIAL")
        new[f"{b}.pages.INITIAL.description"] = init[li] if init else old[f"{b}.pages.INITIAL.description"]
        for o in opts:
            page, key = o[0].split(">") if ">" in o[0] else ("INITIAL", o[0])
            new[f"{b}.pages.{page}.options.{key}.title"] = o[1 + 2 * li]
            new[f"{b}.pages.{page}.options.{key}.description"] = fmt(o[2 + 2 * li])
        for pg in {k.split(".")[2] for k in old if k.startswith(b + ".pages.")} | set(pages):
            if pg == "INITIAL" or (name, pg) in GONE:
                continue
            v = pages[pg][li] if pg in pages else old.get(f"{b}.pages.{pg}.description")
            if v:
                new[f"{b}.pages.{pg}.description"] = v
    if lang == "zhs":  # 原版中文的数字标记两侧不留空格（tight）
        new = {k: re.sub(r"(?<=[\u4e00-\u9fff]) (?=[\d\[])|(?<=[\d\]]) (?=[\u4e00-\u9fff\[])", "", v) for k, v in new.items()}
    t = json.dumps(new, ensure_ascii=False, indent=2) + "\n"
    p.write_bytes((t.replace("\n", "\r\n") if crlf else t).encode("utf-8"))
    print(lang, len(old), "->", len(new))

# 核对：代码里每个 Pick 都有文本；多余的页面列出来
src = (ROOT / "SunsetCourt/Events.cs").read_text(encoding="utf-8")
d = json.loads((ROOT / "localization/zhs/events.json").read_text(encoding="utf-8-sig"))
for m in re.finditer(r"public sealed class (\w+) : (?:SunsetEvent|FightEvent<\w+>)\n\{(.*?)\n\}", src, re.S):
    n = re.sub(r"(?<!^)(?=[A-Z])", "_", m[1]).upper()
    ends = set(re.findall(r'(?:End|Turn)\("(\w+)"', m[2])) | set(re.findall(r'end: "(\w+)"', m[2]))
    keys = set(re.findall(r'Pick\("(\w+)"', m[2])) | set(re.findall(r'FightKey => "(\w+)"', m[2]))
    have = {k.split(".options.")[1].split(".")[0] for k in d if k.startswith(PRE + n + ".") and ".options." in k}
    pages = {k.split(".")[2] for k in d if k.startswith(PRE + n + ".pages.")}
    if keys - have:
        print("缺选项", n, keys - have)
    if ends - pages:
        print("缺页面", n, ends - pages)
    stale = pages - ends - keys - have - {"INITIAL", "FOUGHT"}
    if stale:
        print("可能多余的页面", n, stale)
