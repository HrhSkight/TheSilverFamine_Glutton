# 银之灾荒-贪食 / The Silver Famine-Glutton

《杀戮尖塔 2》(Slay the Spire 2) 的自制**角色 Mod**：优雅的品尝家 —— 本体是传说中的饕餮。
他用「吞食」把卡牌吃成**饱食**（战斗结束回血），也要为这份贪欲付出**饥涸**的代价
（每层 -1 力量、战斗结束 -1 生命上限）；另有一条由「银质」标签构成的武器轴，
外加「佳肴」衍生牌体系。

当前版本：**v0.5.4.10**　109 张卡（可进池 92 张）· 34 个能力牌 · 9 件遗物 · 3 瓶药水
设计稿（v5）内容已全部落地；当前工作重心是**多人合作模式适配**。

---

## 一、安装

1. 需要游戏本体 **Slay the Spire 2**（Steam，appid `2868840`），并已安装依赖 **BaseLib**（创意工坊）。
2. 把构建产物目录 `Glutton/`（含 `Glutton.dll`、`Glutton.json`、`Glutton.pck`）整个复制到：

   ```
   <Steam 库>/steamapps/common/Slay the Spire 2/mods/Glutton/
   ```

3. **必须从 Steam 启动游戏**（直接运行 exe 会因 `Steamworks initialization failed: No appID found` 无法进入）。
4. 选人界面出现「银之灾荒-贪食」即安装成功；日志见 `%APPDATA%\SlayTheSpire2\logs\godot.log`。

## 二、从源码构建

前置：.NET SDK 9.0、可访问 NuGet（依赖 `Alchyr.Sts2.BaseLib`、`BSchneppe.StS2.PckPacker`、`Godot.NET.Sdk`）。

```powershell
dotnet build src/Glutton/Glutton.csproj -c Debug
```

构建后会自动做两件事：

- 编译 + 打包 `Glutton.pck`（由 PckPacker 在构建期完成，**不需要安装 Godot 编辑器**）；
- 把 `dll/json/pck` 同步到 `_deploy/Glutton/` 与游戏 `mods/Glutton/`。

游戏正在运行时 `Glutton.dll` 会被占用，可加开关跳过投递：

```powershell
dotnet build src/Glutton/Glutton.csproj -c Debug -p:GluttonDeployToGame=false
```

## 三、提交前的自检（`tools/`）

六条自检全绿才算可以交付，脚本失败时 `exit 1`：

| 脚本 | 作用 |
|---|---|
| `check_glutton_card_vars.py` | 卡面描述占位符与 `DynamicVar` 双向比对，防止「描述里的数字和代码里的数值不同源」 |
| `check_glutton_highlight.py` | 概念词必须 `[gold]` 高亮；`{IfUpgraded:show:…}` 的显示文本要整段包住；`「」` 已全面废弃 |
| `check_glutton_pool.py` | 卡池档位矩阵（每类型的稀有度分布），并说明 Token 牌不参与统计 |
| `check_glutton_assets.py` | 卡图/图标/遗物图与类名 slug 的一致性、尺寸核对 |
| `check_glutton_hover_cards.py` | 描述里点名了某张卡，就必须挂那张卡的悬停预览 |
| `check_glutton_mp.py` | 多人锁步的已知坑：存档字段、选牌上下文、字典序随机、null 断言、本地耗时、static 容器无 `Reset`、逻辑层直接引用节点类型 |
| `scan_glutton_log.py` | 日志归属扫描：栈里有 `at Glutton.` 或出现 `res://Glutton/` 才算本 mod 的，其余按噪声签名归类排行（本机 99.9% 的异常是别的 mod 与日志器回声） |

另有生成类脚本：`gen_glutton_art.py`（占位卡图）、`gen_energy_orb_layers.py`（能量球 5 层）。

## 四、游戏内控制台

装了 mod 即自动开启控制台（`ModManager.IsRunningModded()` 会打开这一开关），按键 `` ` ``/`*`/`'`。

卡牌的 ID 带 mod 前缀，**必须写全**：

```
glutton                        # 把 91 张可进池卡全部加入牌组（下一场战斗生效）
glutton tokens                 # 再加上 17 张 Token 牌（佳肴/银质餐具/前菜/正餐）
card GLUTTON-SILVER_WALTZ      # 单张：生成到战斗中的手牌
card GLUTTON-TASTE DECK        # 单张：直接进牌组
power GLUTTON-SATED_POWER 5 0  # 0 = 玩家自己
```

`glutton` 指令**只能在单人局使用**（多人下改牌组会让两端牌组不一致而踢人）。

## 五、多人（合作）支持状态

本 mod 的效果依赖大量战斗内计数器（银质出牌次数、累计获得饥涸……），这类状态在联机下最容易
出现「两端各算一份、结果不同」——而游戏用的是**确定性锁步**：每回合在 5 个固定点比对校验和，
不一致就直接踢人。目前进度：

- **阶段 A（已做）**：战斗计数按场重置、钩子补归属判定、逻辑路径移除本地动画、随机池显式排序、
  控制台指令多人保护；
- **阶段 B（已做）**：表现层收口到 `Api/GluttonVfx.cs`（返回 `void` + fire-and-forget，用类型禁止
  「逻辑里 await 动画」），去掉了一处会静默漂移的非序列化费用字典；
- **阶段 C（未做）**：双端实测七项验收，需要两台客户端，尚未进行 → **当前版本不建议用于正式多人局**。
  对账手段：v0.7.7 起有只读指令 glutton stats（多人可用），两名玩家各执行一次，比对输出的
  sated / famished / famishedGained / silver / silverTurn 是否完全一致。
  从 v0.7.7/v0.7.8 起这些数全部由引擎战斗历史推导（mod 侧不再持有战斗内数值状态）。

## 六、仓库结构

```
src/Glutton/        Mod 源码（C#）、本地化 JSON、占位美术、csproj 与 manifest
tools/              构建期/提交前的自检与生成脚本
docs/更新日志.md     每个版本的变更、根因与已知未完成项
docs/开发文档.md     代码分层、GluttonFeed 接口、七条约定、常用 API 速查、踩坑表
docs/仓库结构说明.md  工作成果仓库与私有交流资料仓库的分离规则
```

设计稿、需求文档、美术与内容规划清单、API 速查、多人实测清单等**交流资料不在本仓库**，
放在本地私有仓库 `private/`（含 `docs/`、`设计稿/`、`设计探讨阶段/`、`debug/`、`collab/`），不推送。

## 七、已知未完成

- **多人模式**：阶段 C 双端实测未做（见上）。
- **美术**：卡图/图标仍为纯色占位图；角色为 `PlaceholderCharacterModel`，无 Spine 动画，
  选人图标复用铁甲战士；能量球与小图标已换成自制银白主题。
- **正式版角色数值**：初始 56 血、3 能量、5 抽，仍在校准（饥饿轴越强、血量越低的平衡点未定稿）。
- **药水/遗物**：数量已够构筑，但缺少与「饥涸」轴直接联动的遗物（设计稿未包含）。
