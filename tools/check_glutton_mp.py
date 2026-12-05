"""多人（合作）模式的静态自检。

背景：这游戏的联机是**确定性锁步** —— 客户端只广播"打了哪张牌/选了哪个目标"，
伤害、格挡、随机全部各端本地算，然后每回合在 5 个固定点比对校验和，不一致就把人踢出去。
所以真正致命的不是"没同步"，而是"两端算出来的数不一样"，而且这种偏差往往**不抛异常**，
只在某一端悄悄少加一层饱食、多抽一张牌。

这个脚本只能查"代码形状"层面的已知坑，查不出语义分歧。它的价值是**防回归**：
把我们已经踩过的坑固化成规则，以后改动时自动拦住。

规则（FAIL = 必须改；WARN = 人工确认）：
  R1  [SavedSpireField]           —— BaseLib 那套会改引擎 NetId 位宽，多人下禁用
  R2  CardSelectCmd 传 new BlockingPlayerChoiceContext() 当选择上下文
  R3  ModelDb.AllCards / AllRelics 等直接枚举（字典插入序）却紧接着随机取
  R4  逻辑路径里的 null 断言（`CombatState!` / `xxx!`）
  R5  Task.Delay / ConfigureAwait / async void（本地耗时进逻辑路径）
  R6  Mechanics 里的 static 容器没有对应的 Reset* 清理入口
  R7  逻辑层（Cards/Powers/Mechanics）直接引用 Godot/游戏节点类型 ——
      表现层必须走 Api/GluttonVfx.cs，否则又是一个"逻辑里等本地动画"的口子

用法：python tools/check_glutton_mp.py     返回 0 = 无 FAIL
"""

import io
import os
import re
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "Glutton", "GluttonCode")

fails = []
warns = []


def rel(p):
    return os.path.relpath(p, os.path.join(ROOT, "..", "..")).replace("\\", "/")


files = []
for base, _, names in os.walk(ROOT):
    for n in names:
        if n.endswith(".cs"):
            files.append(os.path.join(base, n))


def scan(name, pattern, kind, message, skip_comment=True, lookahead=0, lookahead_pattern=None):
    rx = re.compile(pattern)
    ahead = re.compile(lookahead_pattern) if lookahead_pattern else None
    for f in files:
        text = io.open(f, encoding="utf-8-sig", errors="replace").read().splitlines()
        for i, line in enumerate(text, 1):
            stripped = line.strip()
            if skip_comment and (stripped.startswith("//") or stripped.startswith("*") or stripped.startswith("/*")):
                continue
            if not rx.search(line):
                continue
            # 允许"下一行就补了 OrderBy"的写法（链式调用换行很常见）
            if ahead and any(ahead.search(text[j]) for j in range(i, min(i + lookahead + 1, len(text)))):
                continue
            (fails if kind == "FAIL" else warns).append("%s(%d): %s" % (rel(f), i, message))


# R1 BaseLib 的存档字段会改 NetId 位宽
scan("R1", r"SavedSpireField", "FAIL", "R1 使用了 SavedSpireField（多人下改 NetId 位宽）")

# R2 选牌命令的上下文必须来自钩子
scan("R2", r"CardSelectCmd\.\w+\(\s*new\s+BlockingPlayerChoiceContext", "FAIL",
     "R2 CardSelectCmd 传了本地新建的 BlockingPlayerChoiceContext")

# R3 字典插入序 + 随机 = 两端可能取到不同元素（下一两行补了 OrderBy 就不算）
scan("R3", r"(ModelDb\.All(Cards|Relics|Powers|Potions)|\.All\b)\s*\.\s*(Where|ToList|First)",
     "WARN", "R3 直接枚举内容库（字典序），若紧接着随机取需先 OrderBy",
     lookahead=3, lookahead_pattern=r"OrderBy")

# R4 逻辑路径的 null 断言
scan("R4", r"\bCombatState!|\bOwner!\s*\.|\bplayer!\s*\.", "FAIL",
     "R4 逻辑路径里出现 null 断言（单端抛异常 = 分歧）")

# R5 本地耗时
scan("R5", r"Task\.Delay|ConfigureAwait\(|async\s+void", "FAIL",
     "R5 逻辑路径里出现本地耗时/未观察的 async")

# R6 static 容器必须有清理入口
feed = os.path.join(ROOT, "Mechanics", "GluttonFeed.cs")
if os.path.exists(feed):
    text = io.open(feed, encoding="utf-8-sig", errors="replace").read()
    has_static_container = re.search(r"private\s+static\s+readonly\s+(Dictionary|HashSet)", text)
    has_reset = re.search(r"public\s+static\s+void\s+Reset\w*\s*\(", text)
    if has_static_container and not has_reset:
        fails.append("Mechanics/GluttonFeed.cs: R6 有 static 容器但没有 Reset* 清理入口")

# R7 逻辑层不许直接碰 Godot / 游戏节点（表现层收口在 Api/GluttonVfx.cs）
LOGIC_DIRS = ("Cards", "Powers", "Mechanics")
NODE_REF = re.compile(r"using\s+Godot|MegaCrit\.Sts2\.Core\.Nodes")
for f in files:
    parts = os.path.dirname(f).replace("\\", "/").split("/")
    if not any(d in parts for d in LOGIC_DIRS):
        continue
    for i, line in enumerate(io.open(f, encoding="utf-8-sig", errors="replace").read().splitlines(), 1):
        stripped = line.strip()
        if stripped.startswith("//") or stripped.startswith("*"):
            continue
        if NODE_REF.search(line):
            fails.append("%s(%d): R7 逻辑层引用了 Godot/节点类型（应走 Api/GluttonVfx.cs）" % (rel(f), i))

print("=== FAIL (%d) ===" % len(fails))
for m in fails:
    print("  " + m)
print("=== WARN (%d) ===" % len(warns))
for m in warns:
    print("  " + m)

if fails:
    print("RESULT: FAIL")
    sys.exit(1)

print("RESULT: PASS" + ("（有 WARN 需人工确认）" if warns else ""))
