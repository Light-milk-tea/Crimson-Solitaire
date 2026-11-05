# PRTS

不确定官方名字、敌人编号、装置模型、状态图标或事件配图时，先查 [PRTS](https://prts.wiki/)。查清再决定解包、下载，或告诉用户这个素材不存在。不要用另一张图、另一具骨骼顶上。

站内条目比画廊标题、文件名猜名都准。事件配图以条目模板里的 `Avg_pic_rogue_1_*` 为准。`arkwaifu` 画廊标题是另一套命名，不能用来决定哪张图属于哪个事件。

## 怎么打开

页面地址是 `https://prts.wiki/w/条目标题`。标题里的引号是中文引号 `“”`，敌人和装置经常带这对引号。不带引号的短标题多半是重定向。

这次对上的页面：

| 要查的东西 | 条目标题 |
| --- | --- |
| 不期而遇 | `傀影与猩红孤钻/事件一览` |
| 剧团喉舌 | `“剧团喉舌”` |
| 报幕助手 | `“报幕助手”` |
| 报幕助手骨骼 | `“报幕助手”/spine` |
| 神经损伤术语 | `模板:术语`，编号 `ba.dt.neural` |
| 神经损伤图标所在表 | `元素` |
| 鸭爵 | `鸭爵` |

`报幕助手` 会重定向到 `“报幕助手”`。`神经损伤` 现在重定向到 `元素`，那是现行的元素损伤，不是傀影肉鸽当年单独的一层层计数图标。

## 接口

直接抓 HTML 容易 403。用 `api.php`。某次会 504，同一条再请求一次。

搜索用这个，不要用 `opensearch`。`opensearch` 对 `报幕员` 这类叫法会返回空列表，不代表站内没有。

```text
https://prts.wiki/api.php?action=query&list=search&srsearch=报幕助手&srlimit=5&format=json
```

拿到标题后取维基原文：

```text
https://prts.wiki/api.php?action=parse&page=“报幕助手”&prop=wikitext&format=json
```

页面上挂了哪些文件：

```text
https://prts.wiki/api.php?action=parse&page=元素&prop=images&format=json
```

文件真实地址。标题里的下划线会被站内规范成空格，按返回的 `normalized.to` 再查：

```text
https://prts.wiki/api.php?action=query&titles=文件:图标_元素_sanity.png&prop=imageinfo&iiprop=url|size|mime&format=json
```

敌人、装置页底部的 `{{spine}}` 另有子页面 `条目标题/spine`。里面的 `prefix` 加 `file` 就是骨骼地址。报幕助手这一条是：

```text
https://torappu.prts.wiki/assets/char_spine/trap_054_dancdol/defaultskin/spine/trap_054_dancdol
```

同目录下要 `.skel`、`.atlas`、`.png`。这组文件在客户端里不按 `dancdol` 出现在 AB 文件名上，包名是哈希。先下 PRTS 这套，不必先把整个 `charpack` 扫一遍。

## 条目里读什么

敌人信息模板里的 `id` 是图鉴编号，`index` 是缩写，不是客户端骨骼名。剧团喉舌图鉴 id 是 1209，缩写 `HST`。骨骼名要看 `/spine`，喉舌本体在工程里已经是 `enemy_2019_cshost`。

装置不是敌人。报幕助手的模板是 `{{装置信息}}`，装置 id 是 `trap_054_dancdol`，英文名 Host's Assistant。它没有敌人骨骼。`announcer.tscn` 指向这具骨骼，缩放 0.5。本地解出的 `enemy_3001_upeopl` 是另一具礼帽小人体块，编号对不上，不要拿来顶替。

术语写成 `{{术语|ba.dt.neural|神经损伤}}`。第一段是术语 id，第二段是显示名。图标在 `元素` 页，文件是「图标 元素 sanity.png」，54×54，地址 `https://media.prts.wiki/b/b6/图标_元素_sanity.png`。尖塔里的神经损伤仍是叠满 3 层爆发 12 点，图标用这一张，不改层数规则。

事件一览的按钮模板里，`Avg_pic_rogue_1_数字` 决定配图，`dest` 是场景数组下标，0 是开始。收藏品数值来自语义属性 `#show`，不要从按钮原文里编。

## 已经对过、不要再猜的

- 神经损伤图标：用 SANITY 那张。`NeuralInjuryPower` 指向 `dark_age/images/powers/neural_injury_power.png`。层数规则没改，仍是叠满 3 层爆发 12 点。
- 报幕助手模型：装置 `trap_054_dancdol`。`announcer.tscn` 指向这具骨骼，缩放 0.5，预览动画是 `Idle`。不要再缩喉舌，也不要用 `enemy_3001_upeopl`。
- 鸭爵：灰蕈迷境的精英，图鉴 id 1027，缩写 `DLD`，有自己的 `{{spine}}`。他不是傀影剧团的鸭子。首演和宴会不要借这具模型，除非单独决定要借。现在首演是看客加小惊喜，宴会是看客加重装战士。
- 战斗背景：没有孤钻的平面战斗关卡。小怪和首领房用事件立绘里两张没有中央角色的图：`pic_rogue_1_2` 空大厅，`pic_rogue_1_30` 烛厅。`pic_rogue_1_KV1` 中央站着角色，不用。
- 首领地图头像：在用地图上的十个首领改用骨骼站立姿态整帧，脚本是 `工程/tools/make_boss_icons.py`。卢西恩不再用 `C_Disappear`。站立姿态里离身体很远的武器不会画进头像。没有套用骨骼约束，所以手里的武器如果在静止姿势里是分开的，头像里就不带那把武器。
