"""导出 v5 设计表「卡牌设定」与游戏内现状，做差异比对（只读，不改文件）。"""
import io
import json
import os
import re

import openpyxl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
XLSX = os.path.join(ROOT, "private", "设计探讨阶段", "STS2-贪食角色设计_草案v5.xlsx")
CARDS = os.path.join(ROOT, "src", "Glutton", "GluttonCode", "Cards")
LOC = os.path.join(ROOT, "src", "Glutton", "Glutton", "localization", "zhs", "cards.json")
OUT = os.path.join(ROOT, "_scratch", "sheet", "_design_compare.txt")

BASE = re.compile(
    r"base\(\s*(?P<cost>[^,]+?)\s*,\s*CardType\.(?P<type>\w+)\s*,\s*(?:CardRarity\.(?P<rarity>\w+)\s*,|TargetType\.)"
)
SLUG = re.compile(r"\[Pool\(typeof\((\w+)\)\)\]")


def game_cards():
    loc = json.load(io.open(LOC, encoding="utf-8"))
    out = []
    for name in sorted(os.listdir(CARDS)):
        if not name.endswith(".cs"):
            continue
        cls = name[:-3]
        src = io.open(os.path.join(CARDS, name), encoding="utf-8").read()
        m = BASE.search(src)
        if not m:
            continue
        slug = re.sub(r"(?<!^)(?=[A-Z])", "_", cls).upper()
        title = loc.get(f"GLUTTON-{slug}.title", "?")
        cost = m.group("cost").strip()
        if "HasEnergyCostX" in src:
            cost = "X"
        up = re.search(r"EnergyCost\.UpgradeBy\((-?\d+)", src)
        out.append(
            {
                "cls": cls,
                "slug": slug,
                "title": title,
                "type": m.group("type"),
                "rarity": m.group("rarity") or "Token",
                "cost": cost,
                "cost_up": (str(int(cost) + int(up.group(1))) if up and cost.isdigit() else cost),
                "token": bool(SLUG.search(src)) and "TokenCardPool" in src,
            }
        )
    return out


def sheet_rows():
    wb = openpyxl.load_workbook(XLSX)
    ws = wb["卡牌设定"]
    rows = []
    for r in range(2, ws.max_row + 1):
        vals = [ws.cell(r, c).value for c in range(1, ws.max_column + 1)]
        if any(v not in (None, "") for v in vals):
            rows.append((r, vals))
    return rows


def main():
    cards = game_cards()
    rows = sheet_rows()
    by_title = {c["title"]: c for c in cards}
    COST = re.compile(r"^\s*(?P<cost>[X\d]+)\s*c\s*[,，]", re.IGNORECASE)
    RA = {"普通": "Common", "罕见": "Uncommon", "稀有": "Rare", "先古": "Ancient", "基础": "Basic",
          "特殊": "Token", "状态": "Status", "TOKEN": "Token"}
    EXPECT = {"攻击": "Attack", "技能": "Skill", "能力": "Power", "状态": "Status"}

    L = []
    L.append("## 差异表（名称 | 类型 表/游戏 | 稀有度 表/游戏 | 费用 表/游戏 | 判定）")
    miss_sheet, miss_game, diff_rows = [], [], []
    for r, vals in rows:
        if len(vals) < 4 or not vals[0] or vals[0] == "名称":
            continue
        name = str(vals[0]).strip()
        if name.endswith("系列卡牌") or name.startswith("围绕"):
            continue
        typ, rar, desc = str(vals[1] or "").strip(), str(vals[2] or "").strip(), str(vals[3] or "")
        m = COST.match(desc)
        s_cost = m.group("cost") if m else "?"
        s_rar = RA.get(rar, rar)
        g = by_title.get(name)
        if not g:
            miss_game.append((r, name, typ, rar, s_cost))
            continue
        flags = []
        if s_rar and s_rar != g["rarity"]:
            flags.append(f"稀有度 {s_rar}≠{g['rarity']}")
        if typ and EXPECT.get(typ, typ) != g["type"]:
            flags.append(f"类型 {typ}≠{g['type']}")
        if s_cost != "?" and s_cost != g["cost"]:
            flags.append(f"费用 {s_cost}≠{g['cost']}")
        L.append(
            f"{r} | {name} | {typ}/{g['type']} | {s_rar}/{g['rarity']} | {s_cost}/{g['cost']} | "
            + ("; ".join(flags) if flags else "一致")
        )
        if flags:
            diff_rows.append((name, flags))

    L.append("")
    L.append(f"## 表里有、游戏里没有（{len(miss_game)} 条）——名称不一致或未实现")
    for r, name, typ, rar, cost in miss_game:
        L.append(f"- 行{r} {name} | {typ} | {rar} | {cost}c")

    L.append("")
    sheet_names = {str(v[0]).strip() for _, v in rows if v and v[0]}
    L.append("## 游戏里有、表里没有")
    for c in cards:
        if c["title"] not in sheet_names:
            L.append(f"- {c['title']} ({c['cls']}) | {c['type']} | {c['rarity']} | {c['cost']}c")

    L.append("")
    L.append(f"## 汇总：需要修正 {len(diff_rows)} 张，表内缺 {len(miss_game)} 条，游戏侧多 {sum(1 for c in cards if c['title'] not in sheet_names)} 张")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    io.open(OUT, "w", encoding="utf-8", newline="").write("\n".join(L) + "\n")
    print("\n".join(L))


if __name__ == "__main__":
    main()
