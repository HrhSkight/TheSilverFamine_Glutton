"""把「游戏内现状」写回设计表（原处修改）。

做三件事：
  1. 备份原工作簿到 _scratch/2026-12-05/
  2. 用 C# 源码 + zhs 本地化重算每张卡的 类型/稀有度/费用/描述/升级，覆盖 `卡牌设定` 对应行（缺的追加）
  3. 新增 `修订记录V6` sheet，记录本轮同步与改动
"""
import io
import json
import os
import re
import shutil

import openpyxl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
XLSX = os.path.join(ROOT, "private", "设计探讨阶段", "STS2-贪食角色设计_草案v5.xlsx")
BACKUP = os.path.join(ROOT, "_scratch", "2026-12-05", "STS2-贪食角色设计_草案v5_备份.xlsx")
CARDS = os.path.join(ROOT, "src", "Glutton", "GluttonCode", "Cards")
LOC = os.path.join(ROOT, "src", "Glutton", "Glutton", "localization", "zhs", "cards.json")

BASE = re.compile(
    r"base\(\s*(?P<cost>[^,]+?)\s*,\s*CardType\.(?P<type>\w+)\s*(?:,\s*CardRarity\.(?P<rarity>\w+)\s*)?,"
)
VARDEF = re.compile(
    r'new\s+(?P<t>\w+Var)(?:<(?P<g>\w+)>)?\(\s*(?:(?P<q>") (?P<n>\w+) (?P=q) \s*,\s*)?(?P<v>-?\d+(?:\.\d+)?)m?'.replace(" ", "")
)
UPD = re.compile(r'DynamicVars(?:\["(?P<a>\w+)"\]|\.(?P<b>\w+))\.UpgradeValueBy\((?P<d>-?\d+(?:\.\d+)?)')
UPANY = re.compile(r'(?<!")UpgradeValueBy\((?P<d>-?\d+(?:\.\d+)?)')
DEFAULT = {
    "DamageVar": "Damage", "BlockVar": "Block", "CardsVar": "Cards", "HitCountVar": "HitCount",
    "EnergyVar": "Energy", "HealVar": "Heal", "MaxHpVar": "MaxHp", "RepeatVar": "Repeat",
    "ForgeVar": "Forge", "SummonVar": "Summon", "OstyDamageVar": "OstyDamage", "GoldVar": "Gold",
    "HpLossVar": "HpLoss", "CalculatedDamageVar": "CalculatedDamage", "CalculatedVar": "",
    "CalculationBaseVar": "CalculationBase", "ExtraDamageVar": "ExtraDamage",
}
TYPE_ZH = {"Attack": "攻击", "Skill": "技能", "Power": "能力", "Status": "状态", "Curse": "诅咒"}
KW_ZH = {"Exhaust": "消耗", "Retain": "保留", "Innate": "固有", "Ethereal": "虚无", "Unplayable": "不能被打出", "Eternal": "永恒", "Sly": "奇巧"}
RAR_ZH = {"Basic": "基础", "Common": "普通", "Uncommon": "罕见", "Rare": "稀有",
          "Ancient": "先古", "Token": "TOKEN", "Status": "状态", "Curse": "诅咒"}


def slug_of(cls):
    return re.sub(r"(?<!^)(?=[A-Z])", "_", cls).upper()


def fmt(v):
    return str(int(v)) if abs(v - int(v)) < 1e-9 else f"{v:g}"


def parse(path):
    s = io.open(path, encoding="utf-8").read()
    m = BASE.search(s)
    if not m:
        return None
    cost = m.group("cost").strip()
    if "HasEnergyCostX" in s:
        cost = "X"
    upd = re.search(r"EnergyCost\.UpgradeBy\((-?\d+)", s)
    cost_up = fmt(int(cost) + int(upd.group(1))) if upd and cost.isdigit() else cost

    consts = {n: int(v) for n, v in re.findall(r"const int (\w+) = (-?\d+);", s)}
    # 实例字段的初值（没有初始化器的按 0）：用于解析 new DamageVar(BaseDamage + _increasedDamage) 这类表达式。
    fields = {n: 0 for n in re.findall(r"private\s+int\s+(_\w+)", s)}
    for n, v in re.findall(r"private\s+int\s+(_\w+)\s*=\s*(-?\d+);", s):
        fields[n] = int(v)

    def eval_expr(expr):
        # 只去掉数字字面量尾巴上的 m（decimal 后缀）。不能整串 replace("m","")——会把 BaseDamage 里的 m 也删掉。
        e = re.sub(r"(?<=\d)m\b", "", expr)
        for n, v in consts.items():
            e = re.sub(rf"\b{n}\b", str(v), e)
        for n, v in fields.items():
            e = re.sub(rf"\b{n}\b", str(v), e)
        if not re.fullmatch(r"[\d\s+\-*/().]+", e):
            return None
        try:
            return float(eval(e, {"__builtins__": {}}, {}))
        except Exception:
            return None

    variables = {}
    TYPES = ("DamageVar", "BlockVar", "PowerVar", "CardsVar", "HitCountVar",
             "IntVar", "EnergyVar", "RepeatVar", "MaxHpVar",
             "CalculationBaseVar", "ExtraDamageVar", "DynamicVar")
    # ① 带显式名字：new XxxVar("Name", 表达式)
    for vm in re.finditer(r'new\s+(\w+Var)(?:<([\w.]+)>)?\(\s*"(\w+)"\s*,\s*([^,)]+)', s):
        t, g, n, expr = vm.group(1), vm.group(2), vm.group(3), vm.group(4)
        if t not in TYPES:
            continue
        val = eval_expr(expr)
        if val is not None:
            variables.setdefault(n, [val, 0.0])
    # ② 无名：new XxxVar(表达式, ...) / new PowerVar<T>(表达式)
    for vm in re.finditer(r"new\s+(\w+Var)(?:<([\w.]+)>)?\(\s*([^,\)]+)", s):
        t, g, expr = vm.group(1), vm.group(2), vm.group(3)
        if t not in TYPES or expr.strip().startswith('"'):
            continue
        name = g if t == "PowerVar" else DEFAULT.get(t, "")
        if name and "." in name:
            name = name.rsplit(".", 1)[-1]
        if not name:
            continue
        val = eval_expr(expr)
        if val is not None:
            variables.setdefault(name, [val, 0.0])

    for um in UPD.finditer(s):
        name = um.group("a") or um.group("b")
        if name in variables:
            variables[name][1] += float(um.group("d"))
    # 无归属前缀的 UpgradeValueBy：落到第一个变量（只处理真的没有 DynamicVars 前缀的那些）
    for um in UPANY.finditer(s):
        lead = s[max(0, um.start() - 60):um.start()]
        if "DynamicVars" in lead:
            continue
        if variables:
            first = next(iter(variables))
            variables[first][1] += float(um.group("d"))
            break

    kw = re.search(r"CanonicalKeywords\s*=>\s*\[(?P<body>[^\]]*)\]", s)
    keywords = re.findall(r"CardKeyword\.(\w+)", kw.group("body")) if kw else []
    upm = re.search(r"OnUpgrade\(\)\s*=>?\s*(?P<body>[^;]*;|\{[^}]*\})", s, re.S)
    up_body = upm.group("body") if upm else ""
    up_keywords = re.findall(r"AddKeyword\(CardKeyword\.(\w+)", up_body)
    up_removed = re.findall(r"RemoveKeyword\(CardKeyword\.(\w+)", up_body)
    return {
        "cls": os.path.basename(path)[:-3],
        "type": m.group("type"),
        "rarity": m.group("rarity") or "Token",
        "cost": cost,
        "cost_up": cost_up,
        "vars": variables,
        "keywords": keywords,
        "up_keywords": up_keywords,
        "up_removed": up_removed,
    }


def _render_if_upgraded(body, up):
    """`{IfUpgraded:show:A|B}`：升级取 A、未升级取 B。

    只看一段（没有 `|`）时，引擎的语义是"仅在升级后追加这段文本"，
    所以未升级应当渲染成空串 —— 否则像「罪与罚」的 `2X{IfUpgraded:show:+1}`
    会把基础态写成 `2X+1`（表里的数字错误就是这么来的）。
    """
    if "|" not in body:
        return body if up else ""
    return body.split("|")[0] if up else body.split("|")[-1]


def render(text, variables, up):
    text = re.sub(r"\[/?[a-zA-Z]+\]", "", text or "")
    text = re.sub(
        r"\{IfUpgraded:show:([^{}]*)\}",
        lambda m: _render_if_upgraded(m.group(1), up),
        text,
    )

    def diff(m):
        name = m.group(1)
        if name == "CalculatedDamage":
            b, d = variables.get("CalculationBase", (0, 0))
            eb, ed = variables.get("ExtraDamage", (0, 0))
            return fmt(b + eb + ((d + ed) if up else 0))
        if name not in variables:
            return "?"
        base, delta = variables[name]
        return fmt(base + (delta if up else 0))

    text = re.sub(r"\{(\w+):diff\(\)\}", diff, text)

    def energy(m):
        base, delta = variables.get(m.group(1), (0, 0))
        return f"{fmt(base + (delta if up else 0))} 能量"

    text = re.sub(r"\{(\w+):energyIcons\(\)\}", energy, text)
    return re.sub(r"\s+", " ", text).strip()


def main():
    os.makedirs(os.path.dirname(BACKUP), exist_ok=True)
    if not os.path.exists(BACKUP):
        shutil.copy2(XLSX, BACKUP)
        print("备份 ->", BACKUP)
    else:
        print("备份已存在，保留原件")

    loc = json.load(io.open(LOC, encoding="utf-8"))
    cards = []
    for name in sorted(os.listdir(CARDS)):
        if name.endswith(".cs"):
            c = parse(os.path.join(CARDS, name))
            if c:
                cards.append(c)

    wb = openpyxl.load_workbook(XLSX)
    ws = wb["卡牌设定"]
    rows = {}
    for r in range(10, ws.max_row + 1):
        v = ws.cell(r, 1).value
        if v:
            rows[str(v).strip()] = r

    added, updated, missing = [], [], []
    for c in cards:
        slug = slug_of(c["cls"])
        title = loc.get(f"GLUTTON-{slug}.title")
        desc = loc.get(f"GLUTTON-{slug}.description", "")
        if not title:
            missing.append(c["cls"])
            continue
        def head(cost):
            return "不可打出，" if cost.startswith("-1") else f"{cost}c，"

        d_base = head(c["cost"]) + render(desc, c["vars"], False)
        d_up = head(c["cost_up"]) + render(desc, c["vars"], True)
        if c["up_keywords"]:
            d_up += "（升级后获得" + "、".join(KW_ZH.get(k, k) for k in c["up_keywords"]) + "）"
        if c["up_removed"]:
            d_up += "（升级后失去" + "、".join(KW_ZH.get(k, k) for k in c["up_removed"]) + "）"
        note_parts = [c["cls"]]
        if c["keywords"]:
            note_parts.append("关键词：" + "、".join(KW_ZH.get(k, k) for k in c["keywords"]))
        note = "｜".join(note_parts)
        row = rows.get(title)
        if row is None:
            row = ws.max_row + 1
            added.append(title)
            old_note = None
        else:
            old_note = ws.cell(row, 6).value
        ws.cell(row, 1, title)
        ws.cell(row, 2, TYPE_ZH.get(c["type"], c["type"]))
        ws.cell(row, 3, RAR_ZH.get(c["rarity"], c["rarity"]))
        ws.cell(row, 4, d_base)
        ws.cell(row, 5, d_up)
        keep = str(old_note).strip() if old_note else ""
        # 备注列以本次生成的为准（旧值只用来保留"未实现"这类人工标记），
        # 否则每跑一次就会把上一版备注再拼一遍，越积越长。
        if "未实现" in keep:
            note = f"{note}｜未实现（v6 保留设计，游戏内无此卡）"
        ws.cell(row, 6, note)
        updated.append(title)

    # 表里有、游戏里没有的（除已废弃的），在备注里标记
    untouched = [n for n in rows if n not in set(updated)]
    for n in untouched:
        r = rows[n]
        ws.cell(r, 6, "未实现（v6 保留设计，游戏内无此卡）")

    # 修订记录 V6
    if "修订记录V6" in wb.sheetnames:
        del wb["修订记录V6"]
    log = wb.create_sheet("修订记录V6")
    log.append(["#", "类别", "对象", "改动"])
    entries = [
        ("同步", "全部 102 张卡", "名称/类型/稀有度/费用/描述/升级 一律以游戏内现状为准重写（原处修改）"),
        ("稀有度", "沉沦/忍耐/挑拣/烘焙/失态/可圈可点", "罕见 → 普通（按 v5 设计稿）"),
        ("稀有度", "银弹倾泻/试吃/餐桌礼仪", "普通 → 罕见（按 v5 设计稿）"),
        ("费用", "银之食客", "1c(固有) → 2(1)c（v0.5.11 反馈，已落游戏，表内同步）"),
        ("费用", "厌恶", "1c → 0c（v0.5.0 预改动，已落游戏，表内同步）"),
        ("稀有度", "灾荒", "TOKEN → 状态（游戏内为 Status 稀有度 + Token 池，表内改为「状态」并备注）"),
        ("效果", "银枪列队", "「所有攻击牌」→「所有状态牌和攻击牌」变为银质火铳"),
        ("同步", "初始血量", "56（D7 修订，v0.6.5 起）"),
        ("备注", "未实现卡", "饱和：表内保留设计，备注标记未实现"),
        ("同步", "v0.8.0 全表", "按 v0.8预改动.txt 的 13 条改完后，122 行重新从游戏同步（描述/数值/稀有度/费用）"),
        ("同步器", "解析修正", "常量与字段初始化器参与求值、CalculatedDamage 按 基础+额外 合成、泛型实参取末段、[gold]等标记全部剥离"),
        ("机制", "饥涸 / 吞食（v0.9 分支）", "饥涸不再顶掉吞食的饱食：吞食照常获得饱食，若有饥涸则同时减 1 层"),
        ("数值", "罪与罚", "结算量 X → 2X（升级仍为层数 +1，即 2X+1）——v0.9 预改动 #1"),
        ("数值", "饮鸩止渴", "获得的饥涸 1 → 2 层 ——v0.9 预改动 #2"),
        ("订正", "就地取材（v0.9.2）", "「无法触发」的真因不是判定条件，而是 GourmetKit.CreateRandom 把 ModelDb 原型直接加进牌堆（v0.8.0 加权改造丢了 CreateCard 那步）→ CanonicalModelException；已补实例化，Forage 判定还原"),
        ("回归", "v0.9.2 连坐修复", "同一函数还影响 即兴/饱食/烘焙/值得称赞/大宴会!；「银质烤箱」走 GetDistinctForCombat 本就正确，作为对照组"),
    ]
    for i, e in enumerate(entries, 1):
        log.append([i, e[0], e[1], e[2]])
    log.column_dimensions["B"].width = 10
    log.column_dimensions["C"].width = 34
    log.column_dimensions["D"].width = 90

    # 角色设定：补初始血量
    rs = wb["角色设定"]
    if not any(rs.cell(r, 1).value == "初始血量" for r in range(1, rs.max_row + 1)):
        rs.cell(5, 1, "初始血量")
        rs.cell(5, 2, 56)

    wb.save(XLSX)
    print(f"覆盖 {len(updated)} 行（新增 {len(added)} 行：{added}）")
    print(f"未实现 {len(untouched)} 条：{untouched}")
    print(f"缺中文名 {len(missing)}：{missing}")
    print("已保存 ->", XLSX)


if __name__ == "__main__":
    main()
