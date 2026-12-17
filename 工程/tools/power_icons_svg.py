"""能力图标的矢量底稿，全部手写。

照原版能力图标的画法：256 见方，一个符号，每种颜色只有亮暗两块平涂，内部不描线。
外圈的深色粗边和手绘抖动由 make_power_icons.py 统一加，这里只画形状。
"""

STEEL, STEEL_D, WHITE, WHITE_D = "#9aabb8", "#6f8190", "#f1f3f2", "#bcc8cf"
RED, RED_D, WINE, WINE_D = "#dc4a40", "#a93231", "#a3263c", "#74182e"
GOLD, GOLD_D, ORANGE, YELLOW = "#f0c04a", "#c4892b", "#f0852f", "#fbe27a"
BLUE, BLUE_D, ICE, ICE_L, ICE_D = "#4c9fdd", "#2f6fb0", "#86dcf3", "#dff8fd", "#46aed6"
PURPLE, PURPLE_D, LILAC = "#a55fd4", "#7840a8", "#d9a8f2"
GREEN, GREEN_D, TEAL, TEAL_D = "#63bd63", "#3f8c4a", "#52d6bd", "#2f9f92"
BROWN, BROWN_D, BONE, BONE_D = "#9a7048", "#6f4d31", "#ece1c4", "#c7b58d"
SAND, SAND_D, STONE, STONE_D, DARK, DARK_L = "#dfb869", "#b98d45", "#a9a598", "#7f7b70", "#33363f", "#50545f"

_clip = 0


def P(d, fill, extra=""):
    return f'<path d="{d}" fill="{fill}" {extra}/>'


def L(d, color, width, cap="round"):
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linecap="{cap}" stroke-linejoin="round"/>'


def C(x, y, r, fill):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}"/>'


def E(x, y, rx, ry, fill):
    return f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{fill}"/>'


def R(x, y, w, h, fill, r=0):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}"/>'


def G(body, tf):
    return f'<g transform="{tf}">{body}</g>'


def S(d, fill, *shades):
    """形状 d 平涂 fill，再把若干 (形状, 颜色) 裁在它里面，当明暗面。"""
    global _clip
    _clip += 1
    inner = "".join(P(sd, sc) for sd, sc in shades)
    return f'<clipPath id="c{_clip}"><path d="{d}"/></clipPath>{P(d, fill)}<g clip-path="url(#c{_clip})">{inner}</g>'


def circ(x, y, r):
    return f"M{x-r} {y}a{r} {r} 0 1 0 {2*r} 0a{r} {r} 0 1 0 {-2*r} 0Z"


SHIELD = "M128 26C158 46 190 52 218 52C220 128 196 192 128 230C60 192 36 128 38 52C66 52 98 46 128 26Z"
HEART = "M128 222C70 176 32 142 32 94C32 58 58 36 86 36C106 36 120 46 128 62C136 46 150 36 170 36C198 36 224 58 224 94C224 142 186 176 128 222Z"
RIGHT = "M128 0H256V256H128Z"


def shield(a, b, rim=None, rim_d=None):
    if rim:
        inner = G(S(SHIELD, a, (RIGHT, b)), "translate(20 20) scale(.844)")
        return S(SHIELD, rim, (RIGHT, rim_d or rim)) + inner
    return S(SHIELD, a, (RIGHT, b))


def drop(a, b, tf=""):
    d = "M128 24C150 72 200 112 200 160A72 72 0 0 1 56 160C56 112 106 72 128 24Z"
    return S(d, a, ("M128 24C150 72 200 112 200 160A72 72 0 0 1 96 224C150 214 168 160 128 24Z", b))


def flame(outer, inner, core=None):
    out = P("M130 20C146 62 206 92 206 158C206 206 172 236 128 236C84 236 50 206 50 160C50 126 70 108 80 78C92 90 98 100 100 114C116 92 132 62 130 20Z", outer)
    out += P("M134 98C140 126 172 142 172 178C172 206 154 224 128 224C102 224 84 206 84 180C84 160 96 150 102 134C110 142 114 148 116 156C126 142 134 122 134 98Z", inner)
    if core:
        out += P("M130 160C134 174 150 184 150 200C150 214 140 222 128 222C116 222 106 214 106 200C106 186 124 178 130 160Z", core)
    return out


def snowflake(a, b):
    arm = L("M128 128V30", a, 17) + L("M100 48L128 76L156 48", a, 14) + L("M108 84L128 104L148 84", a, 12)
    return "".join(G(arm, f"rotate({60*i} 128 128)") for i in range(6)) + P("M128 104L149 116V140L128 152L107 140V116Z", b)


def curtain(open_):
    rod = R(20, 26, 216, 20, GOLD, 10) + C(24, 36, 15, GOLD) + C(232, 36, 15, GOLD_D)
    if open_:
        left = "M34 46H120C120 100 100 140 62 162C74 184 78 206 76 230H34Z"
        folds = [("M56 46H74C74 100 62 140 40 160V46Z", WINE_D), ("M96 46H120C120 100 100 140 62 162C88 130 98 90 96 46Z", WINE_D)]
        half = S(left, RED_D, *folds) + R(38, 154, 38, 14, GOLD, 6)
        return half + G(half, "translate(256 0) scale(-1 1)") + rod
    body = "M34 46H222V218C214 232 200 232 191 218C182 232 168 232 159 218C150 232 137 232 128 218C119 232 106 232 97 218C88 232 74 232 65 218C56 232 42 232 34 218Z"
    folds = [(f"M{x} 46H{x+14}V240H{x-2}Z", WINE_D) for x in (56, 88, 120, 152, 184, 212)]
    return S(body, RED_D, *folds) + rod


def skull(a=WHITE, b=WHITE_D):
    out = S("M128 60C170 60 196 88 196 124C196 146 186 158 172 166V192H84V166C70 158 60 146 60 124C60 88 86 60 128 60Z", a, ("M150 50H200V200H150C176 160 176 90 150 50Z", b))
    out += E(102, 128, 16, 18, DARK) + E(154, 128, 16, 18, DARK) + P("M128 144L138 162H118Z", DARK)
    return out + "".join(R(x, 176, 6, 18, DARK) for x in (103, 125, 147))


def sword(blade, blade_d, guard, grip):
    return (S("M128 14L146 40V158H110V40Z", blade, ("M128 14L146 40V158H128Z", blade_d))
            + R(78, 156, 100, 20, guard, 8) + R(116, 176, 24, 44, grip, 4) + C(128, 228, 15, guard))


def link(x, y, rot, a=STEEL, b=STEEL_D):
    return G(f'<rect x="{x-38}" y="{y-22}" width="76" height="44" rx="22" fill="none" stroke="{b}" stroke-width="17"/>'
             f'<path d="M{x-38} {y+2}V{y}a22 22 0 0 1 22-22H{x+16}a22 22 0 0 1 22 22" fill="none" stroke="{a}" stroke-width="17"/>', f"rotate({rot} {x} {y})")


def note(x, y, a, b, s=1.0):
    return G(E(0, 0, 27, 20, a) + P("M-22 12A27 20 0 0 0 27 0L26 8A27 20 0 0 1 -22 12Z", b) + R(15, -112, 12, 112, a), f"translate({x} {y}) scale({s}) rotate(-8)")


def star(x, y, r, fill, inner=.45, n=5, rot=-90):
    import math
    pts = []
    for i in range(n * 2):
        q = r if i % 2 == 0 else r * inner
        t = math.radians(rot + 180 / n * i)
        pts.append(f"{x+q*math.cos(t):.1f} {y+q*math.sin(t):.1f}")
    return P("M" + "L".join(pts) + "Z", fill)


def shard(x, y, w, h, rot, a=ICE, b=ICE_D, c=ICE_L):
    return G(P(f"M0 {-h}L{w} {-h*.35}L{w*.7} {h*.4}H{-w*.7}L{-w} {-h*.35}Z", a) + P(f"M0 {-h}L{w} {-h*.35}L{w*.7} {h*.4}H{w*.1}Z", b)
             + P(f"M0 {-h}L{-w} {-h*.35}L{-w*.5} {-h*.3}Z", c), f"translate({x} {y}) rotate({rot})")


ICONS = {}


def icon(fn):
    ICONS[fn.__name__] = fn
    return fn


@icon
def applause():  # 抛上台的玫瑰
    stem = L("M118 132C128 172 126 204 112 236", GREEN_D, 14)
    leaf = S("M122 186C140 158 176 156 204 170C186 200 150 210 122 186Z", GREEN, ("M122 186L204 170C186 200 150 210 122 186Z", GREEN_D))
    bloom = S("M60 74C68 36 104 18 132 26C166 20 196 48 190 88C186 126 156 150 122 148C84 146 54 116 60 74Z", RED,
              ("M190 60C200 120 150 160 100 144C150 138 176 110 170 40Z", RED_D))
    return stem + leaf + bloom + L("M92 92C86 66 112 48 134 56C160 64 160 98 134 104C116 106 108 90 122 80", WINE_D, 10) + L("M82 112C100 128 134 130 158 112", WINE_D, 9)


@icon
def aria():
    return (P("M84 46L208 22V66L84 90Z", GOLD) + P("M84 70L208 46V66L84 90Z", GOLD_D) + R(84, 50, 17, 142, GOLD) + R(191, 30, 17, 138, GOLD_D)
            + G(E(66, 192, 38, 28, GOLD) + P("M36 208A38 28 0 0 0 104 192L102 206A38 28 0 0 1 36 208Z", GOLD_D), "rotate(-14 66 192)")
            + G(E(173, 168, 38, 28, GOLD) + P("M143 184A38 28 0 0 0 211 168L209 182A38 28 0 0 1 143 184Z", GOLD_D), "rotate(-14 173 168)"))


@icon
def blade_dance():  # 闪步
    boot = "M112 34H184V130C196 150 230 158 232 186V204H104C100 168 112 120 112 34Z"
    return (S(boot, BLUE, ("M156 34H184V130C196 150 230 158 232 186H170C150 150 156 100 156 34Z", BLUE_D)) + R(102, 204, 132, 20, DARK_L, 6)
            + R(106, 34, 84, 22, WHITE, 8) + L("M28 84H88", ICE_L, 13) + L("M46 124H90", ICE_L, 13) + L("M18 164H84", ICE_L, 13) + L("M40 202H80", ICE_L, 13))


@icon
def bloodboil():
    return drop(RED, RED_D) + C(104, 170, 24, "#f58a72") + C(150, 142, 15, "#f58a72") + C(148, 194, 12, "#f58a72") + C(98, 164, 8, WHITE) + C(122, 112, 9, "#f58a72")


@icon
def breakthrough():
    left = "M118 40C94 52 66 58 44 58C44 124 62 178 108 212L92 160L122 126L96 88Z"
    right = "M150 40C172 52 196 58 214 58C214 124 196 180 140 220L128 172L154 132L130 92Z"
    return P(left, STEEL) + P(right, STEEL_D) + G(R(10, 118, 168, 20, ORANGE) + P("M170 88L250 128L170 168L184 128Z", ORANGE) + P("M184 128H250L170 168Z", RED), "rotate(-20 128 128)")


@icon
def cold():
    return snowflake(ICE, ICE_L)


@icon
def crush_line():  # 撞开的砖墙
    bricks = ""
    for row, y in enumerate((52, 92, 132, 172)):
        for x in range(-60 + (row % 2) * 34, 260, 68):
            x0, x1 = max(26, x), min(230, x + 62)
            if x1 - x0 > 14:
                bricks += R(x0, y, x1 - x0, 34, ("#c4684c", "#a34f3a")[(x // 34 + row) % 2], 4)
    return P("M22 48H234V210H22Z", BROWN_D) + bricks + star(128, 128, 84, DARK, .5, 9) + star(128, 128, 56, YELLOW, .45, 9)


@icon
def curtain_call():
    return curtain(True)


@icon
def doll_retort():  # 提线木偶
    strings = "".join(L(d, BONE_D, 6) for d in ("M58 48L80 176", "M198 48L176 176", "M128 48V96"))
    bar = G(R(28, 30, 200, 22, BROWN, 8) + R(117, 12, 22, 58, BROWN_D, 8), "")
    body = S("M102 144H154L170 214H86Z", WINE, ("M128 140H180V220H128Z", WINE_D)) + L("M104 156L80 180", BONE, 15) + L("M152 156L176 180", BONE_D, 15) + L("M110 214V238", BONE, 16) + L("M146 214V238", BONE_D, 16)
    head = S(circ(128, 116, 36), BONE, ("M134 70H180V160H134C152 140 152 96 134 70Z", BONE_D)) + C(114, 112, 7, DARK) + C(142, 112, 7, DARK) + P("M108 128H148L142 140L135 130L128 140L121 130L114 140Z", DARK)
    return strings + bar + body + head


@icon
def dormant():
    return (S("M22 112C60 176 196 176 234 112C224 170 180 206 128 206C76 206 32 170 22 112Z", BLUE, ("M128 100H240V210H128Z", BLUE_D))
            + "".join(L(d, WHITE, 13) for d in ("M54 184L36 212", "M98 204L90 236", "M158 204L166 236", "M202 184L220 212"))
            + L("M96 52H152L100 108H158", WHITE, 15))


@icon
def charge():  # 往里收的力道
    out = C(128, 128, 44, YELLOW) + C(128, 128, 26, WHITE)
    for a in range(0, 360, 90):
        out += G(P("M88 22L128 62L168 22L156 12L128 38L100 12Z", ORANGE), f"rotate({a + 45} 128 128)")
        out += G(P("M108 6L128 26L148 6Z", RED), f"rotate({a + 45} 128 128)")
    return out


@icon
def fly():
    out = ""
    for d, c in (("M40 60C96 26 180 30 238 58C214 92 170 102 122 104Z", WHITE), ("M44 84C96 86 160 92 214 104C188 136 146 140 106 134Z", WHITE_D),
                 ("M46 108C88 124 134 134 182 142C156 170 122 172 90 160Z", WHITE), ("M46 128C74 154 108 168 144 176C118 200 88 196 68 180Z", WHITE_D)):
        out += P(d, c)
    return out + P("M40 60C20 90 24 150 68 214C80 196 74 178 82 158C96 128 84 88 72 66Z", WHITE)


@icon
def fuse():
    stick = lambda x, a, b: S(f"M{x} 96H{x+48}V228H{x}Z", a, (f"M{x+28} 90H{x+50}V230H{x+28}Z", b)) + R(x, 88, 48, 16, BONE, 5)
    return (L("M128 92C128 50 164 66 178 40", BONE_D, 11) + stick(52, RED, RED_D) + stick(156, RED, RED_D) + stick(104, RED, RED_D) + R(44, 146, 168, 24, DARK_L, 4)
            + star(186, 38, 32, ORANGE, .5, 8) + star(186, 38, 18, YELLOW, .5, 8))


@icon
def haul():
    return (P("M128 24L230 74L128 124L26 74Z", "#c99a63") + P("M26 74L128 124V236L26 182Z", BROWN) + P("M230 74L128 124V236L230 182Z", BROWN_D)
            + P("M70 45L172 96V128L188 120V88L88 36Z", BONE_D) + L("M44 104L110 206", BROWN_D, 13) + L("M212 104L146 206", "#553a25", 13))


@icon
def heavy_hammer():
    return G(R(114, 96, 28, 144, BROWN, 8) + R(130, 96, 12, 144, BROWN_D, 5) + S("M40 30H216L228 46V100L216 116H40L28 100V46Z", STEEL, ("M20 78H240V120H20Z", STEEL_D))
             + R(100, 26, 56, 94, DARK_L, 5) + R(28, 40, 20, 66, WHITE_D, 5), "rotate(28 128 128)")


@icon
def howling_armor():
    d = "M72 30L96 30C104 62 152 62 160 30L184 30L214 62L196 96C196 116 208 124 208 146C200 176 188 200 184 228H72C68 200 56 176 48 146C48 124 60 116 60 96L42 62Z"
    return (S(d, STEEL, ("M128 40H230V230H128Z", STEEL_D)) + P("M66 92C84 78 112 80 124 96V128C104 142 78 138 64 122Z", WHITE_D) + P("M190 92C172 78 144 80 132 96V128C152 142 178 138 192 122Z", STEEL)
            + L("M26 164H168C194 164 194 130 170 134", TEAL, 14) + L("M48 194H204C232 194 230 226 208 222", TEAL, 14))


@icon
def ink():
    return (S("M58 128H158V150C184 160 188 184 188 206V228H28V206C28 184 32 160 58 150Z", DARK_L, ("M28 186H190V232H28Z", PURPLE_D), ("M130 120H190V232H150C160 200 150 160 130 150Z", DARK)) + R(50, 112, 116, 22, STEEL, 6)
            + S("M112 150C108 96 146 36 230 18C226 82 184 128 132 134L122 156Z", WHITE, ("M116 150C130 100 170 50 230 18C226 82 184 128 132 134Z", WHITE_D)) + L("M116 146C134 102 164 66 198 44", STEEL_D, 6))


@icon
def jet_hover():
    tank = S("M62 62C62 28 118 28 118 62V164H62Z", STEEL, ("M94 20H120V170H94Z", STEEL_D)) + R(58, 96, 64, 16, ORANGE) + P("M70 164H110L118 182H62Z", DARK_L)
    fire = P("M64 182H116C116 206 102 218 90 246C78 218 64 206 64 182Z", ORANGE) + P("M76 182H104C104 198 96 206 90 222C84 206 76 198 76 182Z", YELLOW)
    one = fire + tank
    return R(110, 76, 36, 20, DARK_L) + R(110, 126, 36, 20, DARK_L) + one + G(one, "translate(76 0)")


@icon
def killer_edge():
    return G(S("M128 8C152 50 156 110 148 160H108C100 110 104 50 128 8Z", WHITE, ("M128 8C152 50 156 110 148 160H128Z", STEEL)) + P("M128 8C139 28 145 50 149 74L136 96L126 82L114 100L106 78C110 50 116 28 128 8Z", RED)
             + P("M72 156H184L172 180H84Z", DARK_L) + R(114, 178, 28, 58, WINE, 8), "rotate(38 128 128)")


@icon
def momentum():
    ch = lambda x, a, b: P(f"M{x} 44H{x+42}L{x+92} 128L{x+42} 212H{x}L{x+50} 128Z", a) + P(f"M{x+50} 128H{x+92}L{x+42} 212H{x}Z", b)
    return ch(18, GOLD_D, "#94621f") + ch(78, ORANGE, "#c4611f") + ch(138, RED, RED_D)


@icon
def neural_injury():
    d = "M66 60C80 30 120 24 136 38C166 24 204 42 208 74C236 88 240 130 218 148C218 178 188 194 164 184C148 206 108 206 98 186C66 194 36 172 42 142C18 124 26 82 66 60Z"
    return (S(d, PURPLE, ("M24 130C80 170 180 160 240 110V220H24Z", PURPLE_D)) + "".join(L(q, LILAC, 9) for q in ("M72 80C92 70 108 82 104 100", "M62 132C80 118 98 126 100 142", "M176 72C160 80 160 98 178 104", "M190 138C176 132 164 142 168 158"))
            + P("M150 54L96 134H128L108 216L176 118H140L166 54Z", YELLOW))


@icon
def phalanx_link():
    one = lambda x, y, a, b, r: G(S(f"M{x} {y}C{x+22} {y+10} {x+44} {y+10} {x+66} {y}V{y+92}C{x+66} {y+124} {x+48} {y+142} {x+33} {y+152}C{x+18} {y+142} {x} {y+124} {x} {y+92}Z", a, (f"M{x+33} {y-10}H{x+80}V{y+160}H{x+33}Z", b))
                                  + R(x + 27, y + 24, 12, 90, r) + R(x + 12, y + 54, 42, 12, r), "")
    return one(20, 40, GREEN_D, "#2f6b3a", BONE_D) + one(170, 40, GREEN_D, "#2f6b3a", BONE_D) + G(one(95, 58, GREEN, GREEN_D, BONE), "translate(-19 -18) scale(1.15)")


@icon
def phantom_veil():  # 半面具
    veil = S("M36 62C90 20 170 20 222 62C236 130 214 196 178 238C170 214 158 226 148 236C138 218 122 220 112 238C100 216 88 224 78 236C46 196 22 130 36 62Z", PURPLE_D, ("M150 20H240V240H176C200 170 190 90 150 20Z", "#5c2f86"))
    mask = S("M60 78C98 54 158 54 196 78C200 116 188 150 158 156C142 158 136 142 128 134C120 142 114 158 98 156C68 150 56 116 60 78Z", WHITE, ("M128 50H200V160H128Z", WHITE_D))
    return veil + mask + P("M78 98C94 86 112 92 116 108C104 120 84 118 78 98Z", DARK) + P("M178 98C162 86 144 92 140 108C152 120 172 118 178 98Z", DARK)


@icon
def rampage():
    claw = lambda x: P(f"M{x+44} 18C{x+48} 90 {x+20} 170 {x-26} 238C{x-6} 164 {x+2} 92 {x+10} 40Z", RED) + P(f"M{x+44} 18C{x+48} 90 {x+20} 170 {x-26} 238C{x+8} 170 {x+30} 90 {x+44} 18Z", RED_D)
    return claw(48) + claw(112) + claw(176)


@icon
def refraction():
    return (L("M14 150L100 126", WHITE, 13) + P("M150 110L246 84V108L150 122Z", RED) + P("M150 122L246 108V134L152 132Z", GOLD) + P("M152 132L246 134V160L156 142Z", GREEN) + P("M156 142L246 160V188L160 152Z", BLUE)
            + S("M112 40L196 206H28Z", ICE, ("M112 40L196 206H112Z", ICE_D)) + P("M112 78L160 184H64Z", ICE_L))


@icon
def revenge():  # 烧着的骷髅；碎心会和原版的易伤弄混
    return flame(RED, ORANGE) + G(skull(), "translate(35 62) scale(.73)")


@icon
def sworn():  # 立着的墓碑，前面烧着火
    slab = "M66 226V104C66 58 92 30 128 30C164 30 190 58 190 104V226Z"
    return (S(slab, STONE, ("M128 20C176 30 176 90 160 240H220V20Z", STONE_D)) + R(118, 58, 20, 74, DARK, 4) + R(96, 78, 64, 20, DARK, 4)
            + G(flame(RED, ORANGE, YELLOW), "translate(48 104) scale(.62)") + R(36, 218, 184, 22, DARK_L, 8))


@icon
def sand_barrier():
    dunes = [("M20 118C70 88 104 138 144 112C180 92 206 128 240 108V250H20Z", "#c08f45"), ("M20 160C64 132 100 180 144 156C180 138 200 170 240 152V250H20Z", "#93672f")]
    return S(SHIELD, "#ecca82", *dunes) + C(86, 80, 7, WHITE) + C(122, 92, 5, WHITE) + C(166, 78, 7, WHITE) + C(144, 58, 5, WHITE)


@icon
def script_ward():
    return (S("M58 46H190V212H58Z", BONE, ("M150 40H196V220H150Z", BONE_D)) + "".join(R(80, y, w, 11, BROWN) for y, w in ((82, 88), (106, 64), (130, 88), (154, 48)))
            + R(38, 26, 180, 30, BONE_D, 15) + R(38, 202, 180, 30, BONE_D, 15) + C(40, 41, 15, BROWN) + C(216, 41, 15, BROWN) + C(40, 217, 15, BROWN) + C(216, 217, 15, BROWN) + star(170, 168, 28, RED, .8, 12) + C(170, 168, 13, RED_D))


@icon
def shackled():
    return (link(76, 66, 28) + link(132, 106, 52) + S(circ(164, 170, 64), DARK_L, ("M120 226A64 64 0 0 0 214 130A72 72 0 0 1 120 226Z", DARK)) + C(142, 146, 13, STEEL))


@icon
def unchained():
    return link(68, 176, -40) + link(188, 80, -40) + L("M104 84L84 54", YELLOW, 13) + L("M130 70V30", YELLOW, 13) + L("M152 172L172 202", YELLOW, 13) + L("M126 186V226", YELLOW, 13)


@icon
def slip_through():  # 幽灵
    d = "M40 226V120C40 62 78 26 128 26C178 26 216 62 216 120V226L187 198L158 226L128 198L98 226L69 198Z"
    return S(d, TEAL, ("M150 10H220V230H160C190 160 180 80 150 26Z", TEAL_D)) + E(98, 112, 15, 22, DARK) + E(156, 112, 15, 22, DARK) + E(128, 158, 12, 15, DARK)


@icon
def slug_burst():
    return (star(128, 116, 112, ORANGE, .62, 10) + star(128, 116, 74, YELLOW, .62, 10)
            + S("M24 210C30 170 64 150 92 118C120 84 168 86 186 124C196 150 206 158 232 160C244 186 230 210 204 210Z", DARK_L, ("M24 210C80 180 170 190 240 176V214H24Z", DARK)) + L("M196 158L190 122", DARK_L, 9) + L("M216 160L222 124", DARK_L, 9)
            + C(108, 142, 12, ORANGE) + C(144, 126, 13, ORANGE) + C(152, 162, 9, ORANGE))


@icon
def solitude():  # 两支蜡烛，灭了一支
    candle = lambda x, y, a, b: S(f"M{x} {y}H{x+56}V222H{x}Z", a, (f"M{x+34} {y-4}H{x+60}V226H{x+34}Z", b)) + L(f"M{x+28} {y}V{y-14}", DARK_L, 7)
    return (candle(46, 142, BONE_D, "#9c8d68") + candle(150, 104, BONE, BONE_D) + R(30, 216, 196, 20, GOLD_D, 8) + L("M74 112C62 96 88 84 76 64", STEEL, 10)
            + P("M178 14C186 42 204 52 204 74C204 90 192 98 178 98C164 98 152 90 152 74C152 58 174 44 178 14Z", ORANGE) + P("M178 52C182 66 190 70 190 80C190 88 184 92 178 92C172 92 166 88 166 80C166 72 176 66 178 52Z", YELLOW))


@icon
def spotlight():
    return (P("M104 108L172 74L246 200C220 236 130 246 92 214Z", "#fdf0a8") + P("M138 91L172 74L246 200C230 222 200 232 168 234Z", YELLOW)
            + G(S("M58 34H142V104C142 118 58 118 58 104Z", DARK_L, ("M108 20H150V130H108Z", DARK)) + R(50, 96, 100, 20, GOLD, 8) + R(78, 14, 44, 24, STEEL_D, 6), "rotate(-26 100 70)"))


@icon
def stone_shell():
    d = "M128 20C180 20 214 96 214 146C214 202 176 236 128 236C80 236 42 202 42 146C42 96 76 20 128 20Z"
    return S(d, STONE, ("M150 16C190 90 190 190 128 240H220V16Z", STONE_D), ("M42 116L84 136L104 108L136 142L162 112L190 138L216 118V136L190 160L162 134L136 166L104 132L84 160L42 138Z", ORANGE)) + E(92, 76, 12, 18, "#c6c2b4")


@icon
def stone_stun():
    return L("M128 132C128 118 150 118 150 136C150 162 108 164 104 134C100 96 154 84 178 116C204 158 160 206 112 198C66 190 54 138 74 104", PURPLE, 18) + star(56, 62, 32, YELLOW) + star(198, 52, 38, GOLD) + star(210, 204, 26, YELLOW)


@icon
def trained_fist():
    skin, skin_d = "#e7a877", "#bd7a50"
    fingers = "".join(R(x, 52 + dy, 42, 74, skin, 18) for x, dy in ((38, 10), (82, 0), (126, 2), (170, 14)))
    return (S("M44 104H212V150C212 178 194 192 176 194H80C58 192 44 178 44 150Z", skin, ("M44 156H212V200H44Z", skin_d)) + fingers + P("M80 70h4v48h-4zM124 66h4v52h-4zM168 70h4v48h-4z", skin_d)
            + S("M56 128C96 112 140 118 154 136C162 156 140 168 112 162L56 164Z", skin, ("M56 150C100 150 140 156 156 146V170H56Z", skin_d)) + P("M74 190H182L190 236H66Z", WHITE) + P("M70 210H186L188 222H68Z", WHITE_D) + R(36, 88, 178, 18, WHITE, 6))


@icon
def unblocked_melody():
    broken = P("M116 36C92 48 60 54 36 54C36 126 56 180 112 216L96 164L124 130L98 92Z", BLUE) + P("M140 36C164 48 196 54 220 54C220 126 200 182 136 226L124 176L152 134L126 94Z", BLUE_D)
    return broken + G(note(102, 184, WHITE, WHITE_D, 1.35) + P("M121 34C146 60 172 64 168 106C158 88 142 82 128 84Z", WHITE), "translate(4 6)")


@icon
def unyielding():
    return shield(STEEL, STEEL_D, GOLD, GOLD_D) + G(S(HEART, RED, ("M128 62C160 100 170 160 128 222C186 176 224 142 224 94V30H150Z", RED_D)), "translate(66 66) scale(.48)")


@icon
def warden_coat():
    coat = "M84 30L128 50L172 30L222 66L236 178H200L194 116V232H62V116L56 178H20L34 66Z"
    return (S(coat, "#3f5876", ("M128 30H240V240H128Z", "#2d415b")) + P("M84 30L128 50L128 108L92 70Z", WHITE_D) + P("M172 30L128 50V108L164 70Z", STEEL_D) + P("M118 58H138L144 108L128 126L112 108Z", RED_D)
            + "".join(C(x, y, 8, GOLD) for y in (146, 176, 206) for x in (106, 150)) + R(20, 160, 38, 18, GOLD, 4) + R(198, 160, 38, 18, GOLD_D, 4))


@icon
def vanish():  # 一团烟
    d = "M66 206C30 206 18 172 42 152C22 122 50 92 82 102C84 60 144 48 160 86C196 72 226 106 208 136C242 150 232 204 192 206Z"
    return S(d, LILAC, ("M20 180C80 190 180 190 200 130C240 130 250 210 200 210H40Z", PURPLE)) + L("M88 144C92 124 120 124 122 142", PURPLE, 10) + L("M142 150C148 128 176 134 174 152", PURPLE, 10) + star(74, 48, 20, WHITE, .3, 4) + star(198, 46, 26, WHITE, .3, 4)


@icon
def sarkaz_empower():  # 萨卡兹的角
    horn = S("M112 204C52 206 18 158 24 100C28 66 44 42 70 22C62 62 74 104 122 142Z", DARK_L, ("M112 204C52 206 18 158 24 100C40 150 70 176 118 178Z", DARK)) + L("M36 126L66 112", PURPLE, 8) + L("M56 158L86 138", PURPLE, 8)
    return horn + G(horn, "translate(256 0) scale(-1 1)") + G(flame(PURPLE, LILAC, WHITE), "translate(58 62) scale(.55 .74)")


@icon
def icebreak():
    pick = G(R(116, 60, 24, 180, BROWN, 8) + R(130, 60, 10, 180, BROWN_D, 5) + S("M20 100C56 44 200 44 236 100C190 78 164 78 150 84H106C92 78 66 78 20 100Z", STEEL, ("M20 100C66 62 190 62 236 100C190 78 164 78 150 84H106C92 78 66 78 20 100Z", STEEL_D)), "translate(-6 -14) rotate(38 128 128)")
    return shard(60, 206, 26, 58, -20) + shard(104, 216, 24, 46, 6) + shard(28, 170, 14, 34, -44) + pick


@icon
def caster_armor():
    return shield(PURPLE, PURPLE_D, STEEL, STEEL_D) + star(128, 122, 58, LILAC, .32, 4) + star(128, 122, 34, WHITE, .4, 4, -45) + C(128, 122, 10, PURPLE_D)


@icon

@icon
def detonator():  # 压杆起爆器
    box = S("M46 128H210V226H46Z", RED, ("M128 120H220V236H128Z", RED_D))
    lid = S("M36 108H220V136H36Z", STEEL, ("M128 100H230V140H128Z", STEEL_D))
    rod = R(117, 50, 22, 64, STEEL_D) + R(68, 26, 120, 30, DARK_L, 12) + R(68, 26, 120, 13, "#6b7079", 6)
    face = L("M82 160L104 182M104 160L82 182", WHITE, 11) + L("M152 160L174 182M174 160L152 182", WHITE, 11) + L("M92 206H164", WHITE, 11)
    return rod + box + lid + face


@icon
def duel():  # 插在决斗圈里的剑
    ring = f'<ellipse cx="128" cy="196" rx="104" ry="36" fill="none" stroke="{RED}" stroke-width="20"/>'
    front = f'<path d="M24 196A104 36 0 0 0 232 196" fill="none" stroke="{RED_D}" stroke-width="20"/>'
    blade = S("M110 96H146V196L128 214L110 196Z", WHITE, ("M128 90H150V220H128Z", WHITE_D))
    return ring + blade + R(74, 78, 108, 20, GOLD, 8) + R(116, 34, 24, 46, BROWN, 4) + C(128, 28, 15, GOLD) + front


@icon
def ice_burial():  # 墓碑形的冰
    stone = S("M66 214V104C66 58 92 34 128 34C164 34 190 58 190 104V214Z", ICE, ("M128 20H200V224H128Z", ICE_D))
    return shard(46, 196, 24, 60, -18) + shard(210, 196, 24, 60, 18) + stone + R(116, 74, 24, 96, ICE_L, 4) + R(92, 96, 72, 22, ICE_L, 4) + R(34, 206, 188, 24, WHITE, 10)


@icon
def calibrate():  # 瞄准框
    ring = f'<circle cx="128" cy="128" r="74" fill="none" stroke="{ORANGE}" stroke-width="22"/>'
    ticks = "".join(G(R(117, 18, 22, 62, WHITE, 5), f"rotate({90*i} 128 128)") for i in range(4))
    return ring + ticks + C(128, 128, 20, RED)


@icon
def bloodscent():  # 滴血的獠牙
    gum = S("M30 48C70 28 186 28 226 48L214 104C170 88 86 88 42 104Z", WINE, ("M128 20H236V120H128Z", WINE_D))
    fang = lambda x: S(f"M{x-28} 82H{x+28}C{x+26} 130 {x+12} 164 {x} 188C{x-12} 164 {x-26} 130 {x-28} 82Z", BONE, (f"M{x} 70H{x+34}V200H{x}Z", BONE_D))
    return fang(82) + fang(174) + gum + G(drop(RED, RED_D), "translate(94 164) scale(.27)")


@icon
def blood_rite():  # 盛血的杯
    bowl = S("M52 74H204C204 136 176 166 128 166C80 166 52 136 52 74Z", GOLD, ("M128 60H214V176H128Z", GOLD_D))
    return R(116, 156, 24, 50, GOLD_D) + R(78, 200, 100, 24, GOLD, 8) + bowl + E(128, 76, 76, 20, RED) + E(128, 80, 52, 11, WINE) + G(drop(RED, RED_D), "translate(92 2) scale(.28)")


@icon
def alarm():  # 摇响的铃
    bell = S("M128 34C176 34 190 74 190 118C190 154 204 170 218 188H38C52 170 66 154 66 118C66 74 80 34 128 34Z", GOLD, ("M134 24C176 60 164 150 176 200H226V24Z", GOLD_D))
    return C(128, 206, 24, ORANGE) + bell + R(30, 180, 196, 20, GOLD_D, 10) + C(128, 32, 15, GOLD_D) + L("M36 64C22 84 18 104 20 126", RED, 14) + L("M220 64C234 84 238 104 236 126", RED, 14)


@icon
def set_lines():  # 台词本：几行字，后面的被框死
    page = S("M52 26H204V230H52Z", BONE, ("M160 20H210V236H160Z", BONE_D))
    return page + "".join(R(74, y, w, 14, BROWN, 4) for y, w in ((52, 108), (80, 84), (108, 100))) + R(66, 144, 124, 62, RED, 8) + R(82, 158, 92, 12, WHITE, 4) + R(82, 180, 60, 12, WHITE, 4)


@icon
def redline():  # 被红笔划掉的稿子
    page = S("M44 40H176V226H44Z", BONE, ("M136 30H184V236H136Z", BONE_D))
    pen = G(S("M-15 -92H15V44L0 78L-15 44Z", RED, ("M2 -100H22V84H2Z", RED_D)) + P("M-15 44H15L0 78Z", DARK_L) + R(-15, -92, 30, 20, WHITE), "translate(190 98) rotate(34)")
    return page + "".join(R(64, y, 90, 13, BROWN, 4) for y in (66, 98, 130, 162)) + L("M50 142L104 118L92 158L160 126", RED, 15) + pen
