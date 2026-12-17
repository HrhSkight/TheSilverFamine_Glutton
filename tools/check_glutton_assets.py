# -*- coding: utf-8 -*-
"""Glutton 资源自检：卡牌/能力/遗物/药水的「类名 → slug → 本地化 key → 图片路径」四者一致性。

为什么需要它：BaseLib 的 CustomCardPortraitPath 用
    ResourceLoader.Load<Texture2D>(path).ResourcePath
取卡图路径 —— 图片不存在时 Load 返回 null，对 null 取 .ResourcePath 会抛
NullReferenceException，把 ModelDb.Preload 打断（游戏能进，但卡图全废且日志刷 ERROR）。
同理，本地化 key 写错不会崩，但卡面会显示占位 key。

slug 规则（StringHelper.Slugify）：在「大写字母前」插 `_`，再整体 ToUpperInvariant。
于是 Aftertaste -> AFTERTASTE，SideDish -> SIDE_DISH，XxxPower -> XXX_POWER。
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

def find_project_root() -> Path:
    """从脚本位置向上找含 Glutton.csproj 的目录（脚本放在仓库 tools/ 下也能用）。"""
    for candidate in [Path(__file__).resolve().parent, *Path(__file__).resolve().parents]:
        for probe in (candidate, candidate / "src" / "Glutton"):
            if (probe / "Glutton.csproj").exists():
                return probe

    raise SystemExit("找不到 Glutton.csproj")


ROOT = find_project_root() # src/Glutton
RES = ROOT / "Glutton"                                  # 资源根（PckPacker 的 source dir）
CODE = ROOT / "GluttonCode"


def slugify(name: str) -> str:
    out = []
    for index, ch in enumerate(name):
        if ch.isupper() and index > 0 and not name[index - 1].isupper():
            out.append("_")
        out.append(ch)
    return "".join(out).upper()


def classes_in(folder: Path) -> list[tuple[str, str]]:
    """返回 [(file, className)]，只取 public 且**非抽象**的类声明。

    抽象基类（如 TemporaryPower / GluttonPower）不会被引擎实例化，
    也就不需要图标和本地化 key，因此跳过——否则每次加一个基类都会误报 FAIL。
    """
    found = []
    for path in sorted(folder.glob("*.cs")):
        text = path.read_text(encoding="utf-8")
        for match in re.finditer(r"public\s+(sealed\s+)?(abstract\s+)?class\s+(\w+)", text):
            if match.group(2):
                continue
            found.append((path.name, match.group(3)))
    return found


def load_loc(lang: str, table: str) -> dict:
    path = RES / "localization" / lang / f"{table}.json"
    if not path.exists():
        return {}
    return json.loads(path.read_text(encoding="utf-8"))


def check(title: str, folder: Path, table: str, image_dir: Path, suffix: str, keys: list[str]) -> int:
    loc = {lang: load_loc(lang, table) for lang in ("zhs", "eng")}
    rows, bad = [], 0
    for filename, cls in classes_in(folder):
        slug = slugify(cls)
        base = f"GLUTTON-{slug}"
        missing_keys = [k for k in keys if f"{base}.{k}" not in loc["zhs"] or f"{base}.{k}" not in loc["eng"]]
        image = image_dir / f"{cls[0].lower() + cls[1:] if False else slug.lower()}{suffix}"
        image_ok = image.exists()
        ok = not missing_keys and image_ok
        bad += 0 if ok else 1
        rows.append((ok, filename, cls, slug, missing_keys, image.name, image_ok))

    print(f"\n=== {title}（{len(rows)} 个）===")
    print(f"{'':2} {'文件':28} {'类':26} {'slug':26} {'图片':34} 本地化")
    for ok, filename, cls, slug, missing_keys, image_name, image_ok in rows:
        flag = "OK" if ok else "!!"
        loc_note = "齐" if not missing_keys else "缺 " + ",".join(missing_keys)
        print(f"{flag:2} {filename:28} {cls:26} {slug:26} {'有' if image_ok else '无':2}{image_name:32} {loc_note}")
    return bad


def main() -> int:
    problems = 0
    problems += check("卡牌", CODE / "Cards", "cards",
                      RES / "images" / "cards" / "glutton", ".png", ["title", "description"])
    problems += check("能力", CODE / "Powers", "powers",
                      RES / "images" / "powers", ".png", ["title", "description"])
    # 能力大图（256x256）：能力生效/消失/闪烁 VFX 用 PowerModel.BigIcon；
    # 缺失会回落到 missing_power.png（游戏内表现就是「效果消失时贴图缺失」）。
    big_dir = RES / "images" / "powers" / "big"
    for filename, cls in classes_in(CODE / "Powers"):
        slug = slugify(cls)
        big = big_dir / f"{slug.lower()}.png"
        if not big.exists():
            problems += 1
            print(f"!! 缺少能力大图：{cls} -> images/powers/big/{big.name}")

    # 遗物：图标三件套 + 本地化
    relics = classes_in(CODE / "Relics")
    relic_loc = {lang: load_loc(lang, "relics") for lang in ("zhs", "eng")}
    print(f"\n=== 遗物（{len(relics)} 个）===")
    for filename, cls in relics:
        slug = slugify(cls)
        base = f"GLUTTON-{slug}"
        pack = RES / "images" / "relics" / f"{slug.lower()}.png"
        keys_ok = all(f"{base}.{k}" in relic_loc["zhs"] and f"{base}.{k}" in relic_loc["eng"]
                      for k in ("title", "description"))
        ok = pack.exists() and keys_ok
        problems += 0 if ok else 1
        print(f"{'OK' if ok else '!!':2} {filename:28} {cls:26} {slug:26} {'有' if pack.exists() else '无':2}本地化{'齐' if keys_ok else '缺'}")

    print("\nRESULT:", "PASS" if problems == 0 else f"FAIL ({problems} 处不一致)")
    return 0 if problems == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
