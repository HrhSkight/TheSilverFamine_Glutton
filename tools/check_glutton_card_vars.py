# -*- coding: utf-8 -*-
"""卡面数值一致性自检：确保描述里的每个 {占位符} 都有对应的 DynamicVar。

规则（对齐原版）：
  * 卡牌描述里的数字必须写成 {Var:diff()} / {Var:energyIcons()} 这类占位符，
    这样升级时引擎才会高亮变化的数值。
  * 占位符名必须等于 CanonicalVars 里那个变量的 Name：
      DamageVar -> Damage        BlockVar  -> Block
      CardsVar  -> Cards         HitCountVar -> HitCount
      EnergyVar("X", n) -> X     IntVar("X", n) -> X
      PowerVar<T> -> T 的类型名（如 SatedPower / FamishedPower / StrengthPower）

用法：python tools/check_glutton_card_vars.py
退出码：0 = 全部一致；1 = 有不一致（会列出卡名与缺失的变量）。
"""
from __future__ import annotations

import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
CARDS_DIR = ROOT / "src/Glutton/GluttonCode/Cards"
LOC_ZH = ROOT / "src/Glutton/Glutton/localization/zhs/cards.json"

DEFAULT_NAMES = {
    "DamageVar": "Damage",
    "BlockVar": "Block",
    "CardsVar": "Cards",
    "EnergyVar": "Energy",
    "HitCountVar": "HitCount",
    "StarsVar": "Stars",
    "DoomVar": "Doom",
    # 以下均取自 `DynamicVar` 各子类的 `defaultName` 常量（反编译源 `MegaCrit.Sts2.Core.Localization.DynamicVars`）。
    "MaxHpVar": "MaxHp",
    "HealVar": "Heal",
    "GoldVar": "Gold",
    "HpLossVar": "HpLoss",
    "ForgeVar": "Forge",
    "SummonVar": "Summon",
    "RepeatVar": "Repeat",
    "OstyDamageVar": "OstyDamage",
    # 计算伤害三件套：卡面通常只显示 CalculatedDamage 与 ExtraDamage
    # （原版 ANGUISH 的描述就是 {CalculatedDamage:diff()} + {ExtraDamage:diff()}），
    # CalculationBase 是内部输入值，不参与显示。
    "CalculationBaseVar": "CalculationBase",
    "ExtraDamageVar": "ExtraDamage",
    "CalculatedDamageVar": "CalculatedDamage",
}

# 声明了但允许不出现在描述里的变量（内部输入值，原版也不显示）
ALLOWED_UNUSED = {"CalculationBase", "ExtraDamage"}

# 引擎会在 AddExtraArgsToDescription 里自动注入的额外参数，不需要在 CanonicalVars 声明
EXTRA_ARGS = {"IfUpgraded", "IsTargeting", "TargetType", "CardType", "energyPrefix", "singleStarIcon",
              # SilverGauntlet.AddExtraArgsToDescription 注入的本回合银质出牌计数
              "SilverPlayed"}


def upper_snake(name: str) -> str:
    return re.sub(r"(?<!^)(?=[A-Z])", "_", name).upper()


def declared_vars(src: str) -> set[str]:
    names: set[str] = set()
    for m in re.finditer(r"new\s+(\w+Var)\s*<\s*([\w.]+)\s*>\s*\(\s*(?:\"(\w+)\")?", src):
        cls, generic, named = m.group(1), m.group(2), m.group(3)
        if cls == "PowerVar":
            names.add(generic.split(".")[-1])
        else:
            names.add(named or DEFAULT_NAMES.get(cls, cls))
    # 第一个参数既可能是字面数字（8 / 8m），也可能是常量或表达式（BaseDamage + _increasedDamage），
    # 两种都算"声明了这个变量"，否则用常量写基值的卡会被误判成"描述用了未声明的变量"。
    for m in re.finditer(
        r"new\s+(\w+Var)\s*\(\s*(?:\"(\w+)\"\s*,\s*)?(?:-?\d|[A-Za-z_]\w*(?:\.\w+)*)", src
    ):
        cls, named = m.group(1), m.group(2)
        names.add(named or DEFAULT_NAMES.get(cls, cls))
    # CalculatedDamageVar 的第一个参数是 ValueProp（不是数字），上面两条规则都匹配不到，
    # 但它确实声明了一个变量（名字固定为 CalculatedDamage），单独认一下。
    if re.search(r"new\s+CalculatedDamageVar\s*\(", src):
        names.add("CalculatedDamage")
    return names


def placeholders(text: str) -> set[str]:
    return set(re.findall(r"\{([A-Za-z_]\w*)(?::[^}]*)?\}", text))


def main() -> int:
    zh = json.loads(LOC_ZH.read_text(encoding="utf-8"))
    problems: list[str] = []
    checked = 0

    for cs in sorted(CARDS_DIR.glob("*.cs")):
        src = cs.read_text(encoding="utf-8")
        key = f"GLUTTON-{upper_snake(cs.stem)}.description"
        text = zh.get(key)
        if text is None:
            problems.append(f"{cs.stem}: 缺少本地化 key {key}")
            continue
        used = placeholders(text)
        have = declared_vars(src)
        missing = used - have - EXTRA_ARGS
        unused = have - used - ALLOWED_UNUSED
        if missing:
            problems.append(f"{cs.stem}: 描述用了未声明的变量 {sorted(missing)}（已声明 {sorted(have)}）")
        if unused:
            problems.append(f"{cs.stem}: 声明了但描述里没用的变量 {sorted(unused)}")
        checked += 1

    # 反向：检查有没有本地化 key 找不到对应卡（防止改名后留孤儿）
    for key in zh:
        if not key.endswith(".description"):
            continue
        want = key[len("GLUTTON-"):-len(".description")]
        if not any(upper_snake(p.stem) == want for p in CARDS_DIR.glob("*.cs")):
            problems.append(f"孤儿本地化 key：{key}")

    if problems:
        print("FAIL")
        for p in problems:
            print("  -", p)
        return 1

    print(f"PASS：{checked} 张卡的描述占位符与 DynamicVar 完全一致，无孤儿 key")
    return 0


if __name__ == "__main__":
    sys.exit(main())
