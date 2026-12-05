# -*- coding: utf-8 -*-
"""v0.2.1 can do ③ 的一致性审计：词条高亮是否统一。

检查三件事：
  1. 概念词是否全部被 [gold]…[/gold] 包住（或位于 {IfUpgraded:show:…} 参数内被整段包住）。
  2. 是否还有「」框住概念词的旧写法（用户点名的反例）。
  3. 同一张卡里同一个概念词是否出现"有的高亮有的没高亮"。
"""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(r"G:\DeepSeek Harness\STS2_ModMake")
LOC = ROOT / "src" / "Glutton" / "Glutton" / "localization"

# 概念词 -> 允许它出现在参数里（不进 [gold]）的场景已经通过整段包裹处理，这里按全词扫描
CONCEPTS = ["饱食", "饥涸", "吞食", "银质", "佳肴", "主动消耗", "格挡", "力量", "虚弱", "易伤", "保留", "状态牌"]
GOLD = re.compile(r"\[gold\].*?\[/gold\]", re.S)
# 花括号里是变量名/格式器参数（如 {SatedPower:diff()}、{IfUpgraded:show:…|…}），
# 不是给玩家看的文字，审计时要整段挖掉，否则 "SatedPower" 会被误判成没高亮的 "Sated"。
BRACE = re.compile(r"\{[^{}]*\}")
# {IfUpgraded:show:A|B} 的 A/B 是显示文本（不是变量名），若其中含概念词就必须整段被 [gold] 包住。
IFUP = re.compile(r"\{IfUpgraded:show:([^{}]*)\}")
QUOTED_TERM = re.compile(r"「([^」]+)」")
# 关键词（消耗/保留/虚无/固有/不可打出）由卡面徽章渲染，描述正文里再写一遍就会显示成两遍——
# 这是 v0.3.3 与 v0.5.2 两次反馈的同一个坑，所以固化成检查项：描述开头不得以关键词词条起头。
KEYWORD_HEAD = {
    "zhs": re.compile(r"^(?:\[gold\])?(?:消耗|保留|虚无|固有|不可打出|不能被打出)(?:\[/gold\])?[。\s]"),
    "eng": re.compile(r"^(?:\[gold\])?(?:Exhaust|Retain|Ethereal|Innate|Unplayable)(?:\[/gold\])?[.\s]"),
}


def strip_gold(s: str) -> str:
    """把 [gold]…[/gold] 与 {…} 全部挖空，剩下的文本里出现的概念词就是没被高亮的。"""
    s = GOLD.sub(lambda m: "\u0000" * len(m.group(0)), s)
    return BRACE.sub(lambda m: "\u0000" * len(m.group(0)), s)


def audit(path: pathlib.Path, concepts, lang: str):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    bad = []
    quoted = []
    kw_dup = []
    for key, val in data.items():
        if not key.endswith(".description"):
            continue
        body = val.replace("\u0000", "")
        # 「」已全面废弃（v0.6.5 用户口径：卡名也要走高亮，不用括号框定），
        # 描述里只要还剩括号就是漏改。
        for m in QUOTED_TERM.finditer(val):
            quoted.append((key, m.group(0)))
        if KEYWORD_HEAD[lang].match(val.strip()):
            kw_dup.append((key, val.strip().splitlines()[0]))
        masked = strip_gold(val)
        for c in concepts:
            # 挖空后的残留 = 未高亮出现
            if c in masked:
                bad.append((key, c))
        # show 参数里含概念词却没被 [gold] 包住（如 "a Gourmet" 裸写）
        for m in IFUP.finditer(val):
            shown = m.group(1)
            if any(c in shown for c in concepts) and val[max(0, m.start() - 6):m.start()] != "[gold]":
                bad.append((key, f"{{IfUpgraded:show:{shown}}} 未被 [gold] 包裹"))
    return bad, quoted, kw_dup, len(data)


def main():
    problems = 0
    for lang, concepts in (("zhs", CONCEPTS), ("eng", ["Sated", "Famished", "Devour", "devour", "Silver", "Gourmet", "Block", "Strength", "Weak", "Vulnerable", "Retain"])):
        for table in ("cards.json", "relics.json", "powers.json", "static_hover_tips.json", "potions.json"):
            p = LOC / lang / table
            bad, quoted, kw_dup, total = audit(p, concepts, lang)
        print(f"=== {lang}/{table} ({total} keys) ===")
        for key, c in bad:
            print(f"  [未高亮] {key}: {c}")
        for key, q in quoted:
            print(f"  [括号已废弃] {key}: {q} —— 卡名与概念词都改用 [gold]...[/gold]")
        for key, head in kw_dup:
            print(f"  [关键词重复] {key}: 描述开头又写了一遍关键词 -> {head}")
        problems += len(bad) + len(quoted) + len(kw_dup)
    print()
    print("PASS" if problems == 0 else f"FAIL: {problems} 处不一致")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())