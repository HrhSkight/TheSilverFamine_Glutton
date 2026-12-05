"""检测（并可选修复）被"UTF-8 当 GBK 读、再按 UTF-8 写回"弄乱的文件。

判定依据：GBK 二次编码后常见的字符集合（这些字几乎不会出现在正常中文里），
以及"能用 gbk 编回去、再用 utf-8 解出更干净文本"这个可逆性测试。

用法：
    python tools/fix_mojibake.py          # 只报告
    python tools/fix_mojibake.py --write  # 就地修复
"""

import io
import os
import sys

ROOT = "."
EXTS = (".md", ".cs", ".json", ".py", ".txt")
SKIP_DIRS = {".git", "bin", "obj", ".godot", "_scratch", "_reference", "_deploy",
             "_build_test_temp", "_temp_gamedata", "artwork"}

# 二次编码后高频出现的"怪字"。
# 注意：只放**正常中文技术文档里几乎不会成串出现**的字，别把 存/是/有/时 这种常用字放进来，
# 否则"存档""是否有"会把正常文件全判成脏的（第一版就这么误报过 20 多个文件）。
MARKERS = set("銆锛鐨鏄鍜鎴涔璁鍏涘璇婧愮爜鈥鏈夋椂")

WRITE = "--write" in sys.argv


def marker_score(s):
    return sum(1 for ch in s if ch in MARKERS)


def try_repair(text):
    """把"UTF-8 字节被当成 GBK 解出来"的文本还原。"""
    try:
        raw = text.encode("gbk")
    except UnicodeEncodeError:
        return None
    try:
        return raw.decode("utf-8")
    except UnicodeDecodeError:
        return None


hits = []
for base, dirs, names in os.walk(ROOT):
    dirs[:] = [d for d in dirs if d not in SKIP_DIRS]
    for n in names:
        if not n.endswith(EXTS):
            continue
        p = os.path.join(base, n)
        try:
            text = io.open(p, encoding="utf-8-sig", errors="strict").read()
        except (UnicodeDecodeError, OSError):
            continue
        score = marker_score(text)
        if score < 3:
            continue
        fixed = try_repair(text)
        if fixed is None:
            hits.append((p, score, "无法可逆还原"))
            continue
        new_score = marker_score(fixed)
        if new_score >= score:
            hits.append((p, score, "还原后没有变干净（%d -> %d），跳过" % (score, new_score)))
            continue
        hits.append((p, score, "可修复（脏字 %d -> %d）" % (score, new_score)))
        if WRITE:
            io.open(p, "w", encoding="utf-8", newline="").write(fixed)

for p, score, note in sorted(hits):
    print("%-46s %4d  %s" % (p.replace("\\", "/"), score, note))
print("合计 %d 个文件可疑%s" % (len(hits), "，已修复" if WRITE else "（未写入，加 --write 生效）"))
