"""日志归属扫描：把 godot.log 里成千上万条异常按"是不是我们的"分类。

为什么需要：探伤 2026-12-05 的扫描里，8,400 条异常只有 2 条落进本 mod 的代码路径，
其余 99.9% 是某个 Necrobinder 皮肤 mod 的 MegaSpine 签名不匹配 + Godot 日志器自身的 NRE
回声。**异常条数在本机完全不能当严重度指标**，按关键字 `Exception` 筛会 99.9% 误报。

归属判据（来自探伤报告 §噪声白名单）：
  A. 资源级：`ERROR:`/`WARNING:` 行里出现 `res://Glutton/`（图标/本地化缺失都长这样，不是异常）
  B. 异常级：异常块内出现 `at Glutton.` 或 `res://Glutton/`
  C. 日志级：`[Glutton] WARN|ERROR` 行

块切分：从异常头开始，遇到空行 / 下一条日志头（`^[` 或 `^(ERROR|WARNING|INFO)`）/ 下一个异常头就结束
（早期版本用固定 40 行窗口，会把邻居块的 `at Glutton.` 也算进来，误报 138 条）。

用法：
  python tools/scan_glutton_log.py
  python tools/scan_glutton_log.py --log <path> --all
返回码：0 = 没有归属本 mod 的错误；1 = 有。
"""

import argparse
import collections
import io
import os
import re
import sys

DEFAULT_LOG = os.path.join(os.environ.get("APPDATA", ""), "SlayTheSpire2", "logs", "godot.log")

EXC_HEAD = re.compile(r"(System\.\w*Exception|Unhandled exception|### Logger exception ###)")
LOG_HEAD = re.compile(r"^(\[|\s*\[|ERROR:|WARNING:|INFO:|Godot Engine )")
OURS_STACK = re.compile(r"at Glutton\.")
OURS_PATH = re.compile(r"res://Glutton/")
OURS_LOG = re.compile(r"^\s*\[Glutton\]\s*(WARN|ERROR)")

NOISE = [
    (re.compile(r"MegaAnimationState\.SetAnimation"), "Necrobinder 皮肤 mod：MegaSpine 签名不匹配"),
    (re.compile(r"ExceptionUtils\.LogException|OnExceptionLoggerException"), "Godot 日志器自身 NRE（上一条的回声）"),
    (re.compile(r"trying to log another exception"), "日志器故障回声"),
    (re.compile(r"### Logger exception ###"), "日志器故障回声（同一 bug 的第三条回声）"),
    (re.compile(r"Invalid Task ID"), "引擎线程池，不归属任何 mod"),
    (re.compile(r"Cannot get path of node as it is not in a scene tree"), "Godot 节点生命周期"),
    (re.compile(r"Parent node is busy setting up children"), "Godot UI 切屏"),
    (re.compile(r"NSpineAutoPlayer's parent's skeleton data"), "皮肤 mod：Spine 动画数量不匹配"),
    (re.compile(r"RID allocations of type .* were leaked at exit"), "退出时的资源统计"),
]


def collect_block(lines, i):
    """从异常头 i 收集这一块，返回 (j, text)。"""
    block = [lines[i]]
    j = i + 1
    while j < len(lines):
        cur = lines[j]
        if cur.strip() == "":
            break
        if EXC_HEAD.search(cur):
            break
        if LOG_HEAD.match(cur) and not cur.startswith((" ", "[0]", "[1]", "[2]")):
            break
        block.append(cur)
        j += 1
    return j, "\n".join(block)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--log", default=DEFAULT_LOG)
    ap.add_argument("--all", action="store_true")
    args = ap.parse_args()

    if not os.path.exists(args.log):
        print("找不到日志：" + args.log)
        return 2

    lines = io.open(args.log, encoding="utf-8", errors="replace").read().splitlines()

    resource = []   # A：res://Glutton/ 的 ERROR/WARNING 行
    ours = []       # B/C
    noise = collections.Counter()
    other = collections.Counter()
    total = 0

    i = 0
    while i < len(lines):
        line = lines[i]

        # A 资源级（H1 那类不是异常，是 ERROR 行）
        if ("ERROR" in line or "WARNING" in line) and OURS_PATH.search(line):
            resource.append((i + 1, line.strip()))
            i += 1
            continue

        # C 我们的 logger
        if OURS_LOG.search(line):
            ours.append((i + 1, line.strip(), "本 mod logger"))
            i += 1
            continue

        if not EXC_HEAD.search(line):
            i += 1
            continue

        j, blob = collect_block(lines, i)
        total += 1

        if OURS_STACK.search(blob) or OURS_PATH.search(blob):
            msg = next((b.strip() for b in blob.splitlines() if "Exception" in b), line.strip())
            frame = next((b.strip() for b in blob.splitlines() if "at Glutton." in b), "")
            ours.append((i + 1, msg, frame))
        else:
            hit = next((label for rx, label in NOISE if rx.search(blob)), None)
            if hit:
                noise[hit] += 1
            else:
                sig = re.sub(r"\s+", " ", line)[:110]
                frame = next((b.strip() for b in blob.splitlines() if "at " in b.strip()), "(无托管栈)")
                other[sig + " | " + frame] += 1

        i = max(j, i + 1)

    print("日志：%s" % args.log)
    print("异常块合计：%d" % total)
    print("")
    print("A 资源级（res://Glutton/ 的 ERROR/WARNING）：%d 条" % len(resource))
    for ln, txt in resource[:20]:
        print("  L%-7d %s" % (ln, txt))
    print("")
    print("B/C 归属本 mod：%d 条" % len(ours))
    for ln, msg, frame in ours[:30]:
        print("  L%-7d %s" % (ln, msg))
        if frame:
            print("            %s" % frame)
    print("")
    print("已知噪声：%d 条（%d 类）" % (sum(noise.values()), len(noise)))
    if args.all:
        for label, n in noise.most_common():
            print("  %6d  %s" % (n, label))

    if other:
        print("")
        print("未归属的其它异常：%d 条（%d 类，需人工判断）" % (sum(other.values()), len(other)))
        for sig, n in other.most_common(12):
            print("  %6d  %s" % (n, sig))

    return 1 if (ours or resource) else 0


if __name__ == "__main__":
    sys.exit(main())
