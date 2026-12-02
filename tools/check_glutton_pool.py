# -*- coding: utf-8 -*-
"""
卡池结构自检：商店与奖励的稀有度回绕都依赖「每种牌型在各稀有度上都有牌」。

规则（来自 MegaCrit.Sts2.Core.Factories.CardFactory）：
  - CreateForMerchant 需要 Attack/Skill/Power 都有 Common/Uncommon/Rare 三档可抽；
  - CreateForReward 用 GetNextHighestRarityWithWrapping，缺档时会把骰点向上塌并。
缺档的典型症状：商店 `Can't generate valid rarity for merchant card type Skill`，
或奖励里反复出现同一两张高稀有度牌。

用法：python tools/check_glutton_pool.py   （退出码 1 = 结构不合格）
"""
import re
import sys
from pathlib import Path

CARDS_DIR = Path(r"G:\DeepSeek Harness\STS2_ModMake\src\Glutton\GluttonCode\Cards")
PATTERN = re.compile(
    r":\s*base\(\s*(?P<cost>[^,]+),\s*CardType\.(?P<type>\w+),\s*CardRarity\.(?P<rarity>\w+)"
)

TYPE_ORDER = ["Attack", "Skill", "Power"]
RARITY_ORDER = ["Basic", "Common", "Uncommon", "Rare", "Token"]

REQUIRED = {
    # 商店固定要 Attack×2 / Skill×2 / Power×1，稀有度只走 Common/Uncommon/Rare
    ("Attack", "Common"): 2,
    ("Attack", "Uncommon"): 1,
    ("Attack", "Rare"): 1,
    ("Skill", "Common"): 2,
    ("Skill", "Uncommon"): 2,
    ("Skill", "Rare"): 1,
    ("Power", "Common"): 1,
    ("Power", "Rare"): 1,
}


def main() -> int:
    matrix: dict[tuple[str, str], list[str]] = {}
    for path in sorted(CARDS_DIR.glob("*.cs")):
        text = path.read_text(encoding="utf-8")
        m = PATTERN.search(text)
        if not m:
            print(f"[skip] {path.name}: 找不到 base(cost, CardType, CardRarity ...)")
            continue
        key = (m.group("type"), m.group("rarity"))
        matrix.setdefault(key, []).append(path.stem)

    print(f"{'类型':<8}" + "".join(f"{r:<10}" for r in RARITY_ORDER))
    for t in TYPE_ORDER:
        row = f"{t:<8}"
        for r in RARITY_ORDER:
            row += f"{len(matrix.get((t, r), [])):<10}"
        print(row)
    print()

    problems = []
    for (t, r), need in REQUIRED.items():
        have = matrix.get((t, r), [])
        if len(have) < need:
            problems.append(f"缺档：{t}/{r} 需要 ≥{need}，实际 {len(have)}")

    if problems:
        print("结构不合格：")
        for p in problems:
            print("  -", p)
        return 1

    total = sum(len(v) for v in matrix.values())
    print(f"结构合格（{total} 张卡，{len(matrix)} 个 (类型,稀有度) 组合）")
    return 0


if __name__ == "__main__":
    sys.exit(main())
