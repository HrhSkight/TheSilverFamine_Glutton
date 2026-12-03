# -*- coding: utf-8 -*-
"""
卡池结构自检：只断言「引擎真的会因此报错」的条件，不发明设计稿里没有的档位。

引擎事实（MegaCrit.Sts2.Core.Factories.CardFactory）：
  - CreateForMerchant 固定要 Attack×2 / Skill×2 / Power×1，稀有度只从 Common/Uncommon/Rare 里选；
    某类型可选牌不足 N 张时抛 InvalidOperationException: Can't generate valid rarity for merchant card type X。
  - CreateForReward 用 GetNextHighestRarityWithWrapping：骰到的稀有度若在本池缺失，会向上塌并到更高档。
    这只影响分布体感（某一档牌会显得特别多），不会崩，因此只做警告。

用法：python tools/check_glutton_pool.py   （退出码 1 = 会崩）
"""
import re
import sys
from pathlib import Path

CARDS_DIR = Path(r"G:\DeepSeek Harness\STS2_ModMake\src\Glutton\GluttonCode\Cards")
PATTERN = re.compile(
    r"base\(\s*[^,]+,\s*CardType\.(?P<type>\w+),\s*CardRarity\.(?P<rarity>\w+)"
)

TYPE_ORDER = ["Attack", "Skill", "Power"]
RARITY_ORDER = ["Basic", "Common", "Uncommon", "Rare", "Token"]
SHOP_RARITIES = {"Common", "Uncommon", "Rare"}

# 商店每次固定生成的数量（超出的部分从同类里随机，不足即崩）
SHOP_NEEDS = {"Attack": 2, "Skill": 2, "Power": 1}


def main() -> int:
    matrix: dict[str, list[str]] = {}
    skipped: list[str] = []
    scanned = 0
    for path in sorted(CARDS_DIR.glob("*.cs")):
        scanned += 1
        source = path.read_text(encoding="utf-8")
        # v0.2.4：即使自己写了 base(...)，只要显式标了 Token 池就必须算 Token 牌。
        # 灾荒（Famine）就是这种：它是状态牌、不能继承 GluttonTokenCard（稀有度要 Status），
        # 于是直接在自己身上写 [Pool(typeof(TokenCardPool))] 把它挪出奖励池。
        if "Pool(typeof(TokenCardPool))" in source:
            print(f"[skip] {path.name}: 显式 [Pool(typeof(TokenCardPool))]（Token 牌，不进奖励/商店）")
            skipped.append(path.stem)
            continue
        m = PATTERN.search(source)
        if not m:
            # 这些是 GluttonTokenCard / GourmetCard 的派生类：base(...) 写在基类里，
            # 稀有度是 CardRarity.Token，本来就不进奖励/商店池，跳过是正确的。
            print(f"[skip] {path.name}: 无 base(..., CardType.X, CardRarity.Y)（Token 牌，走基类）")
            skipped.append(path.stem)
            continue
        matrix.setdefault(m.group("type"), []).append(m.group("rarity"))

    print("已实现卡牌的稀有度矩阵")
    for t in TYPE_ORDER:
        counts = [str(matrix.get(t, []).count(r)) for r in RARITY_ORDER]
        print(f"  {t:<7} " + "  ".join(f"{r}={c}" for r, c in zip(RARITY_ORDER, counts)))
    print()

    blockers: list[str] = []
    for t, need in SHOP_NEEDS.items():
        available = [r for r in matrix.get(t, []) if r in SHOP_RARITIES]
        if len(available) < need:
            blockers.append(
                f"商店会崩：{t} 需要 ≥{need} 张 Common/Uncommon/Rare，实际 {len(available)} 张"
            )

    warnings: list[str] = []
    for t in TYPE_ORDER:
        present = {r for r in matrix.get(t, []) if r in SHOP_RARITIES}
        missing = SHOP_RARITIES - present
        if present and missing:
            warnings.append(
                f"{t} 缺 {'/'.join(sorted(missing))} 档 → 该档骰点会向上塌并（不崩，但分布偏斜）"
            )

    if warnings:
        print("分布提醒：")
        for w in warnings:
            print("  -", w)
        print()

    if blockers:
        print("结构不合格：")
        for b in blockers:
            print("  -", b)
        return 1

    total = sum(len(v) for v in matrix.values())
    print(f"结构合格：{total} 张卡，商店所需的三类牌都够抽。")
    print(
        f"（扫描 {scanned} 个卡文件：主池内联 base 的 {total} 张 + Token 池走基类的 {len(skipped)} 张"
        f" = {scanned} 张。Token 牌不进奖励/商店，故不参与上面的矩阵统计。）"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
