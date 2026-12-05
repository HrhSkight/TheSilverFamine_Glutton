"""自检：描述里点名了某张卡，就必须在悬停提示里给出那张卡的卡面预览。

判定方法
--------
1. 从 `localization/zhs/cards.json` 取到我们所有卡的中文名 → Entry 的映射；
2. 逐个扫描 `Cards/`、`Relics/`、`Powers/` 下的类文件，读它自己的描述 JSON；
3. 描述里出现**别的卡**的中文名（「」里的、或独立提及的），就要求该 .cs 里出现
   `CardPreview<那张卡的类名>` 或 `FromCard<那张卡的类名>`。

豁免
----
`EXEMPT_WORDS` 里是类别名与通用词（「佳肴」「银质牌」等），它们不是某一张具体的卡。

用法
----
    python tools/check_glutton_hover_cards.py

退出码 0 = PASS；1 = 有缺失（会逐条列出文件、类名、被引用的卡）。
"""

import io
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CODE = os.path.join(ROOT, "src", "Glutton", "GluttonCode")
LOC = os.path.join(ROOT, "src", "Glutton", "Glutton", "localization", "zhs")

# 不是"某一张卡"的词：类别名、资源名、通用说法。
EXEMPT_WORDS = {"佳肴", "银质牌", "银质卡", "餐点", "饱食", "饥涸", "覆甲", "格挡", "力量", "敏捷"}

# 描述里提到就该给预览，但卡面预览由通用机制提供（无需每张卡自己写）的词。
# 目前为空；留作以后加"通用词 → 固定提示"时的挂点。
IMPLICIT_TIPS: dict[str, str] = {}


def entry_to_class(entry: str) -> str:
    return "".join(p.capitalize() for p in entry.split("_"))


def load_json(name: str) -> dict:
    with io.open(os.path.join(LOC, name), encoding="utf-8") as fh:
        return json.load(fh)


def main() -> int:
    cards = load_json("cards.json")
    relics = load_json("relics.json")
    powers = load_json("powers.json")

    title_by_entry = {}
    for key, value in cards.items():
        if key.endswith(".title"):
            title_by_entry[key[: -len(".title")].replace("GLUTTON-", "")] = value
    title_to_entry = {v: k for k, v in title_by_entry.items()}

    targets = [("Cards", entry, f"GLUTTON-{entry}.description") for entry in title_by_entry]
    for table, folder in ((relics, "Relics"), (powers, "Powers")):
        for key in table:
            if key.endswith(".description") and key.startswith("GLUTTON-"):
                targets.append((folder, key[len("GLUTTON-") : -len(".description")], key))

    problems = []
    scanned = 0

    for folder, entry, desc_key in targets:
        cls = entry_to_class(entry)
        path = os.path.join(CODE, folder, cls + ".cs")
        if not os.path.exists(path):
            continue

        scanned += 1
        src = io.open(path, encoding="utf-8").read()
        table = cards if desc_key in cards else relics if desc_key in relics else powers
        desc = table.get(desc_key, "")
        if not desc:
            continue

        own_title = title_by_entry.get(entry, "")

        for title, other in title_to_entry.items():
            if title in EXEMPT_WORDS or len(title) < 2 or title == own_title:
                continue
            if title not in desc:
                continue
            if title in IMPLICIT_TIPS:
                continue

            other_cls = entry_to_class(other)
            # 允许带命名空间前缀的写法，如 CardPreview<Cards.SilverKnife>()
            qualified = r"(?:\w+\.)*" + other_cls
            if re.search(r"CardPreview<\s*" + qualified + r"\s*>", src):
                continue
            if re.search(r"FromCard<\s*" + qualified + r"\s*>", src):
                continue

            problems.append((folder, cls, title, other_cls))

    print(f"扫描 {scanned} 个类/遗物/能力，发现 {len(problems)} 处缺少卡面预览：\n")
    for folder, cls, title, other_cls in problems:
        print(f"  [{folder}] {cls} —— 提到「{title}」，但没有 CardPreview<{other_cls}> / FromCard<{other_cls}>")

    if problems:
        print("\nRESULT: FAIL")
        return 1

    print("RESULT: PASS —— 所有被引用的卡牌都有悬停预览。")
    return 0


if __name__ == "__main__":
    sys.exit(main())
