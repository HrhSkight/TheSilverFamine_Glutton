# -*- coding: utf-8 -*-
"""贪食先古对话 / 结局对话自检。

校验 `localization/{zhs,eng}/ancients.json` 是否满足 BaseLib 的读取规则：
- 每个先古的对话段连续（index 0..N），每行恰好一个 `.ancient`/`.char` 说话人；
- 首行是否有 `r` 后缀决定整段是否可重复，段内不允许混用；
- 非末行必须有 `.next`，末行不应有 `.next`；
- 非建筑师：index 0/1/2 为第 0/1/2 次造访，index 3 起可重复（`-visit 3`）；
- 建筑师：胜场 0/1/2/3 对应 index 0..3；index 0/1/2/3 的 `-endattack` 依次为
  Architect/Both/Architect/Architect。index 2 与 index 3 的角色攻击由
  ArchitectDialogueAttackCuePatch 在索引 1 的贪食台词后的选项播放，建筑师攻击则由
  原版 WinRun 的 EndAttackers 播放；
- 中英文键集合与每段行数一致。
"""

from __future__ import annotations

import json
import sys
from pathlib import Path


ANCIENTS = [
    ("NEOW", False),
    ("DARV", False),
    ("VAKUU", False),
    ("TEZCATARA", False),
    ("TANX", False),
    ("OROBAS", False),
    ("PAEL", False),
    ("NONUPEIPE", False),
    ("THE_ARCHITECT", True),
]
GROUP = "GLUTTON-GLUTTON"
LANGUAGES = ("zhs", "eng")


def find_project_root() -> Path:
    for candidate in [Path(__file__).resolve().parent, *Path(__file__).resolve().parents]:
        for probe in (candidate, candidate / "src" / "Glutton"):
            if (probe / "Glutton.csproj").exists():
                return probe
    raise SystemExit("找不到 Glutton.csproj")


ROOT = find_project_root()
RES = ROOT / "Glutton"


def load_loc(lang: str) -> tuple[dict[str, str], list[str]]:
    path = RES / "localization" / lang / "ancients.json"
    if not path.exists():
        raise SystemExit(f"缺少 {path}")

    duplicates: list[str] = []

    def hook(pairs: list[tuple[str, object]]) -> dict[str, object]:
        result: dict[str, object] = {}
        for key, value in pairs:
            if key in result:
                duplicates.append(key)
            result[key] = value
        return result

    data = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=hook)
    if not isinstance(data, dict):
        raise SystemExit(f"{path} 顶层必须是对象")
    for key, value in data.items():
        if not isinstance(value, str) or not value:
            raise SystemExit(f"{lang}: {key} 的值必须是非空字符串")
    return data, duplicates


def parse_dialogues(loc: dict[str, str], ancient: str, errors: list[str]) -> list[dict[str, object]]:
    prefix = f"{ancient}.talk.{GROUP}."
    dialogues: list[dict[str, object]] = []
    index = 0
    while True:
        first = f"{prefix}{index}-0"
        first_has_r = (first + "r.ancient") in loc or (first + "r.char") in loc
        first_has_plain = (first + ".ancient") in loc or (first + ".char") in loc
        if not first_has_r and not first_has_plain:
            break

        suffix = "r" if first_has_r else ""
        lines: list[str] = []
        line_index = 0
        while True:
            base = f"{prefix}{index}-{line_index}{suffix}"
            speakers = [
                speaker for speaker in ("ancient", "char") if f"{base}.{speaker}" in loc
            ]
            if not speakers:
                break
            if len(speakers) != 1:
                errors.append(f"{ancient} index {index} 行 {line_index}: 同时存在 .ancient 和 .char")
            lines.append(speakers[0])
            if line_index == 0 and suffix == "":
                if f"{prefix}{index}-0r.ancient" in loc or f"{prefix}{index}-0r.char" in loc:
                    errors.append(f"{ancient} index {index}: 首行没有 r 但存在 r 版本")
            # 检查混合 r 后缀
            other_suffix = "" if suffix == "r" else "r"
            other_base = f"{prefix}{index}-{line_index}{other_suffix}"
            if f"{other_base}.ancient" in loc or f"{other_base}.char" in loc:
                errors.append(f"{ancient} index {index} 行 {line_index}: r 后缀混用")
            line_index += 1

        dialogues.append(
            {
                "index": index,
                "repeating": bool(suffix),
                "lines": len(lines),
                "speakers": lines,
            }
        )
        for line_index in range(len(lines)):
            base = f"{prefix}{index}-{line_index}{suffix}"
            has_next = f"{base}.next" in loc
            if line_index < len(lines) - 1:
                if not has_next:
                    errors.append(f"{ancient} index {index} 行 {line_index}: 缺少 .next")
                elif not loc[f"{base}.next"].strip():
                    errors.append(f"{ancient} index {index} 行 {line_index}: .next 为空")
            elif has_next:
                errors.append(f"{ancient} index {index} 行 {line_index}: 末行不应有 .next")
        index += 1

    return dialogues


def emulate_choice(
    dialogues: list[dict[str, object]], visits: int
) -> dict[str, object] | None:
    """模拟 BaseLib AncientDialogueSet.GetValidDialogues 的角色专属筛选。"""
    exact = [d for d in dialogues if d["index"] == visits and not d["repeating"]]
    if exact:
        return exact[0]
    exact_repeat = [d for d in dialogues if d["index"] == visits and d["repeating"]]
    if exact_repeat:
        return exact_repeat[0]
    repeating = [
        d
        for d in dialogues
        if d["repeating"] and visits >= int(d["index"])
    ]
    return repeating[0] if repeating else None


def main() -> int:
    errors: list[str] = []
    locs: dict[str, dict[str, str]] = {}

    for lang in LANGUAGES:
        loc, duplicates = load_loc(lang)
        locs[lang] = loc
        for dup in sorted(set(duplicates)):
            errors.append(f"{lang}: 重复键 {dup}")

    if set(locs["zhs"]) != set(locs["eng"]):
        only_zh = sorted(set(locs["zhs"]) - set(locs["eng"]))
        only_en = sorted(set(locs["eng"]) - set(locs["zhs"]))
        if only_zh:
            errors.append(f"仅中文有 {len(only_zh)} 键，如 {only_zh[:5]}")
        if only_en:
            errors.append(f"仅英文有 {len(only_en)} 键，如 {only_en[:5]}")

    print(f"=== 贪食先古对话（{len(ANCIENTS)} 位先古）===")
    for ancient, is_architect in ANCIENTS:
        per_lang_dialogues: dict[str, list[dict[str, object]]] = {}
        for lang in LANGUAGES:
            loc = locs[lang]
            dialogues = parse_dialogues(loc, ancient, errors)
            per_lang_dialogues[lang] = dialogues
            prefix = f"{ancient}.talk.{GROUP}."
            if len(dialogues) != 4:
                errors.append(f"{lang} {ancient}: 期望 4 段对话，实际 {len(dialogues)}")
            for i, d in enumerate(dialogues):
                expected_repeat = i == 3
                if bool(d["repeating"]) != expected_repeat:
                    errors.append(
                        f"{lang} {ancient} index {i}: 期望重复={expected_repeat}，实际 {d['repeating']}"
                    )
            if is_architect:
                for i in range(4):
                    key = f"{prefix}{i}-endattack"
                    expected = ("Architect", "Both", "Architect", "Architect")[i]
                    if loc.get(key) != expected:
                        errors.append(f"{lang} {ancient}: {key} 应为 {expected}")
                    visit_key = f"{prefix}{i}-visit"
                    if visit_key in loc and loc[visit_key] != str(i):
                        errors.append(f"{lang} {ancient}: {visit_key} 应为 {i}（或不写）")
                # index 2 与重复段的【角色攻击】由 ArchitectDialogueAttackCuePatch
                # 在索引 1 的贪食台词后的选项上播放。
                for cue_index in (2, 3):
                    speakers = per_lang_dialogues[lang][cue_index]["speakers"]
                    if len(speakers) < 2 or speakers[1] != "char":
                        errors.append(
                            f"{lang} {ancient}: index {cue_index} 第 2 行必须为贪食台词，"
                            f"实际 {speakers}"
                        )
                # 重复段固定为「建筑师 / 贪食 / 建筑师」三行。
                repeat_speakers = per_lang_dialogues[lang][3]["speakers"]
                if repeat_speakers != ["ancient", "char", "ancient"]:
                    errors.append(
                        f"{lang} {ancient}: 重复段说话人必须为 ancient/char/ancient，"
                        f"实际 {repeat_speakers}"
                    )
            else:
                for i in range(4):
                    key = f"{prefix}{i}-visit"
                    if loc.get(key) != str(i):
                        errors.append(f"{lang} {ancient}: {key} 应为 {i}")
                    if f"{prefix}{i}-endattack" in loc:
                        errors.append(f"{lang} {ancient}: 非建筑师不应有 {i}-endattack")

        # 中英文段数/行数/说话人一致
        if [d["lines"] for d in per_lang_dialogues["zhs"]] != [
            d["lines"] for d in per_lang_dialogues["eng"]
        ]:
            errors.append(f"{ancient}: 中英文段行数不一致")
        if [d["speakers"] for d in per_lang_dialogues["zhs"]] != [
            d["speakers"] for d in per_lang_dialogues["eng"]
        ]:
            errors.append(f"{ancient}: 中英文说话人顺序不一致")

        # 访问次数 0..8 都应有可显示的专属/可重复对话
        for visits in range(0, 9):
            chosen = emulate_choice(per_lang_dialogues["zhs"], visits)
            if chosen is None:
                errors.append(f"{ancient}: 第 {visits} 次访问无可用对话")
                continue
            expected = min(visits, 3)
            if chosen["index"] != expected:
                errors.append(
                    f"{ancient}: 第 {visits} 次访问应选 index {expected}，实际 {chosen['index']}"
                )

        summary = ", ".join(
            f"{d['index']}{'r' if d['repeating'] else ''}({d['lines']})" for d in per_lang_dialogues["zhs"]
        )
        print(f"OK {ancient:<14} {summary}")

    # 可选：提示不属于 GLUTTON-GLUTTON 的键，防止误写组名
    unknown = []
    for lang in LANGUAGES:
        for key in locs[lang]:
            if ".talk.GLUTTON-GLUTTON." not in key:
                unknown.append(f"{lang}:{key}")
    if unknown:
        errors.append(f"出现非 GLUTTON-GLUTTON 组键（{len(unknown)} 个），如 {unknown[:3]}")

    if errors:
        print("\n=== FAIL (%d) ===" % len(errors))
        for error in errors:
            print("  " + error)
        print("RESULT: FAIL")
        return 1

    print(f"\nzhs/en keys: {len(locs['zhs'])} / {len(locs['eng'])}")
    print("RESULT: PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
