# 《杀戮尖塔2》Mod 开发文档集 · 索引

> 本目录是"学习阶段"的产出：把 StS2 Mod 的**加载机制、工程搭建、内容制作方法、素材规范、框架选型、协作流程**整理成可查阅的文档。
> 依据 `target.txt` 的要求，**在用户确认本套文档之前不进入正式实现阶段**（`设计稿\` 当前为空）。

生成时间：2026-12-01 · 对应游戏版本：`0.114.0`（commit `a7b9a9c0`）· 文档 11 篇 + 研究笔记 6 篇

---

## 一、按用途查

| 我想…… | 看这个 |
|---|---|
| 先搞懂"一个 Mod 到底是什么、游戏怎么把它装进去" | [01_机制总览](01_机制总览_Mod如何被加载.md) |
| 把开发环境跑起来、建一个能编译的工程 | [02_环境与工程](02_环境与工程_从零到产物.md) |
| 加卡牌 / 能力 / 遗物 / 药水 / 事件 / 遭遇 | [03_内容制作方法](03_内容制作方法_卡牌能力遗物药水事件.md) |
| 做一个**新角色**（含 Spine 动画、选人界面） | [04_角色制作方法](04_角色制作方法.md) |
| 写本地化、放图片、算资源路径 | [05_本地化与资源规范](05_本地化与资源规范.md) |
| 决定用 BaseLib 还是 RitsuLib、工程怎么定调 | [06_框架选型与工程决策](06_框架选型与工程决策.md) |
| 看一个真实 Mod 是怎么写的（哪些照抄、哪些避开） | [07_范例解剖_LittleWizard](07_范例解剖_LittleWizard.md) |
| 我们的工程怎么推进、怎么提交、危险动作有哪些 | [08_开发流程与git规范](08_开发流程与git规范.md) |
| 环境到底能不能用（10 项实测记录） | [09_可行性验证报告](09_可行性验证报告.md) |
| **我需要你拍板的问题** | [10_待确认问题清单](10_待确认问题清单.md) |
| **写卡牌时查具体 API**（目标选择器 / 命令 / 变量 / 钩子） | [api/01_原版API实现速查](api/01_原版API实现速查.md) |
| 设计阶段的讨论与决议（D1~D14） | [design/00_README_设计阶段索引](design/00_README_设计阶段索引.md) |

**推荐阅读顺序**：00 → 01 → 09（先看"能不能做"）→ 02 → 03/04（要做的东西）→ 05 → 06 → 07 → 08 → 10（回答问题）。

---

## 二、原始资料（附录）

`research/` 下是**外部资料的原文摘录与逐条标注**，是上面这些文档的依据。写代码时遇到细节对不上，回来查这里。

| 文件 | 内容 | 来源强度 |
|---|---|---|
| `10_baselib_core.md` | BaseLib Features / 工程搭建 / 本地化四页 / 自定义枚举与关键词 / 配置系统 | 一半为官方 wiki 直抓，工程搭建一节为搜索索引间接来源（已逐条标注） |
| `11_baselib_models.md` | `CustomCardModel` / `CustomCharacterModel` / `CustomRelicModel` / `CustomOrbModel` / `CustomTemporaryPowerModel` / `CustomEventModel` / `CustomEncounterModel` / `CustomActModel` / `CustomAncientModel`，29 段原文代码 | 官方 wiki 直抓；**角色页是 Stub，多处标"页面未说明"** |
| `12_baselib_hooks_scenes.md` | 钩子接口 / 命令式做法 / 场景注入 / 三个视觉基类 / `SpireField` | 官方 wiki 直抓 |
| `13_baselib_source.md` | **BaseLib 3.4.9 源码逐类通读**（101KB，含签名与关键实现） | 源码直接阅读，**最可靠** |
| `14_ritsulib.md` | RitsuLib 的 API 与定位（66KB） | 官方仓库文档，见文件内 ⚠️ 标注 |
| `15_littlewizard_example.md` | 真实 Mod（小巫师）逐文件解剖（1949 行，含行号） | 源码直接阅读 |

> ⚠️ **关于来源强度**：`github.com` / `raw.githubusercontent.com` 在本机的 `web_fetch` 工具下被网络层拦截（`fetch failed`），但对子代理与 PowerShell 直连可用（`codeload.github.com` 拉 zip 成功）。因此凡是"GitHub Wiki"的内容，早期只能靠搜索缓存摘要，**可靠度低于** `13_baselib_source.md`（源码直读）。冲突时**以源码与游戏本体反编译结果为准**。
> B 站教程（`相关资料.txt` 的 3 条）有反爬，**未取得内容**；已用官方 Wiki + BaseLib 源码 + 真实 Mod 源码替代，信息量更足。

---

## 三、本机已确认的关键事实（结论先行）

1. **Mod = 一个目录，最多三个文件**：`<id>.json`（清单）+ `<id>.dll`（代码）+ `<id>.pck`（资源）。游戏按 `<id>` 找文件，**id 与文件名、pck 内资源根目录名四者必须一致**。
2. **放哪里**：本地 Mod 放 `Slay the Spire 2\mods\<任意目录名>\`；创意工坊 Mod 在 `steamapps\workshop\content\2868840\<workshopid>\`。本机已装 **BaseLib v3.4.9** 与 **RitsuLib 0.6.16**（都是允许依赖，且都已安装）。
3. **不需要装 Godot / MegaDot**：用 NuGet 的 `Godot.NET.Sdk 4.5.1` 编译，用 `BSchneppe.StS2.PckPacker 0.1.1` 生成 `.pck`（实测产出 Godot 4.5.1 格式 pck；png 自动转 ctex、json 原样透传）。**这是本次最重要的可行性结论。**
4. **内容注册靠 `ModelDb` 扫描程序集**：所有继承 `AbstractModel` 的非抽象类会被自动实例化，ID 由**类名 slug** 决定 → 类名即全局唯一键。
5. **命名三件套**：类名 → `UPPER_SNAKE`（本地化键，含 `<PREFIX>-`）→ 同一串小写（图片文件名，下划线保留）。
6. **本地化是"合并"而非"替换"**，且 pck 内路径必须是 `res://<modid>/localization/<语言码>/<表名>.json`。
7. **`ModAnalyzers` 会拦构建**：新角色缺 `characters.json` 与对话 key 时直接编译失败（`error STS001`），但它同时是**免费的自检器**（报错直接给出正确键名）。
8. **无 Godot 的两个硬限制**：不支持 `.tscn`（PckPacker 会整体跳过打包）、无 Spine 导入。

---

## 四、当前状态

| 阶段 | 状态 |
|---|---|
| 机制与工具链摸底 | ✅ 完成 |
| 学习文档集（00–10） | ✅ 完成，**待你确认** |
| git 仓库 | 待初始化（首提交在确认后） |
| 正式工程 + 设计稿实现 | ⏸ **等你确认 + 提供设计稿** |

**下一步**：回答 [10_待确认问题清单](10_待确认问题清单.md) 的 Q1（mod 前缀）与 Q2（设计稿内容），其余可说"按默认"。

---

## 五、目录约定

```
STS2_ModMake/
  target.txt 允许的mod依赖.txt 相关资料.txt 示例mod.txt 路径.txt   ← 用户提供的输入（只读）
  设计稿/                    ← 用户提供需求（当前为空）
  docs/                      ← 本套文档（进 git）
    research/                ← 原始资料摘录（进 git）
  _reference/                ← 第三方源码 / 反编译产物（不进 git，可重新生成）
  _build_test_temp/          ← 构建实验目录（不进 git）
  _deploy/                   ← 未来构建产物落地处（不进 git）
```

---

*本索引由学习阶段生成，随文档更新。*
